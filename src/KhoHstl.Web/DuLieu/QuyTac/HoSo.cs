using System.Text.RegularExpressions;
using KhoHstl.GiaoDien;
using KhoHstl.NghiepVu;
using Microsoft.EntityFrameworkCore;

namespace KhoHstl.DuLieu;

/// <summary>Thời gian của hồ sơ ghi theo ngày/tháng/năm, tháng/năm hoặc năm.</summary>
public static partial class ThoiGianHoSo
{
    [GeneratedRegex(@"^(?:([0-9]{1,2})/)?(?:([0-9]{1,2})/)?([0-9]{4})$")]
    private static partial Regex Mau();

    /// <summary>"15/03/2024", "03/2024" hoặc "2024" → 2024. Sai định dạng → null.</summary>
    public static int? NamCua(string? s) => Mau().Match((s ?? "").Trim()) is { Success: true } m ? int.Parse(m.Groups[3].Value) : null;

    /// <summary>"15/03/2012" → (ngày, ngày); "03/2012" → (đầu tháng, cuối tháng); "2012" → (01/01, 31/12). Sai → null.</summary>
    public static (DateOnly Tu, DateOnly Den)? KhoangCua(string? s)
    {
        if (Mau().Match((s ?? "").Trim()) is not { Success: true } m) return null;
        var nam = int.Parse(m.Groups[3].Value);
        if (nam < 1) return null;
        try
        {
            if (m.Groups[2].Success) { var d = new DateOnly(nam, int.Parse(m.Groups[2].Value), int.Parse(m.Groups[1].Value)); return (d, d); }
            if (!m.Groups[1].Success) return (new(nam, 1, 1), new(nam, 12, 31));
            var t = int.Parse(m.Groups[1].Value);
            return (new(nam, t, 1), new(nam, t, DateTime.DaysInMonth(nam, t)));
        }
        catch (ArgumentOutOfRangeException) { return null; }
    }

    /// <summary>(ngày đầu, ngày cuối) dùng cho tìm kiếm theo ngày. Thiếu một đầu thì lấy đầu kia.</summary>
    public static (DateOnly? Tu, DateOnly? Den) KhoangTim(string? batDau, string? ketThuc)
    {
        var (a, b) = (KhoangCua(batDau), KhoangCua(ketThuc));
        (a, b) = (a ?? b, b ?? a);
        if (a is null || b is null) return (null, null);
        return a.Value.Tu <= b.Value.Den ? (a.Value.Tu, b.Value.Den) : (b.Value.Tu, a.Value.Den);
    }

    /// <summary>Câu báo lỗi, hoặc null nếu ghi đúng.</summary>
    public static string? Loi(string? s)
    {
        if (Mau().Match((s ?? "").Trim()) is not { Success: true } m)
            return "Ghi theo dạng ngày/tháng/năm, tháng/năm hoặc năm (ví dụ 15/03/2024, 03/2024, 2024).";
        if (m.Groups[2].Success) return KhoangCua(s) is null ? "Ngày không hợp lệ." : null;
        return m.Groups[1].Success && int.Parse(m.Groups[1].Value) is < 1 or > 12 ? "Tháng không hợp lệ." : null;
    }
}

public partial class Phong
{
    public override string ToString() => $"Phông {So} - {Ten}";
    /// <summary>Số hồ sơ, tính khi mở danh sách.</summary>
    [System.ComponentModel.DataAnnotations.Schema.NotMapped] public int SoHoSo { get; set; }
    public int SoTiepTheo(KhoDb db, bool soQuanLy) =>
        (db.HoSo.Where(h => h.PhongId == Id).Max(h => soQuanLy ? h.SoQuanLy : h.HoSoSo) ?? 0) + 1;
}

public partial class DotNopLuu
{
    public override string ToString() => $"Đợt nộp lưu số {Id} - {DonVi.Ten}";
    [System.ComponentModel.DataAnnotations.Schema.NotMapped] public int SoHoSo { get; set; }
    [System.ComponentModel.DataAnnotations.Schema.NotMapped] public bool XoaDuoc { get; set; }
    public bool SuaDuoc => TrangThai == CacTrangThai.NHAP;
    public IQueryable<HoSo> HoSoHieuLuc(KhoDb db) => db.HoSo.Where(h => h.DotNopLuuId == Id && h.TrangThai != HoSo.CacTrangThai.HUY_NHAP);
}

public partial class DotNhapKho
{
    public override string ToString() => $"Đợt nhập kho số {Id}";
    [System.ComponentModel.DataAnnotations.Schema.NotMapped] public int SoHoSo { get; set; }
    public bool KiemNhiem => NguoiNhanId == NguoiBanGiaoId;
}

public partial class HoSo : ICoKiemTra, ITinhTruocKhiLuu
{
    public override string ToString()
    {
        var td = TieuDe.EnumerateRunes().Take(60).Aggregate("", (a, r) => a + r);
        return $"Hồ sơ {(HoSoSo is { } n && n != 0 ? $"số {n}" : Ma)}: {td}";
    }

    /// <summary>Năm đầu tiên hồ sơ được đưa vào danh sách xét hủy; null nếu hệ thống không tự tính được. QĐ 424 Đ9 k3: thời hạn
    /// tính theo năm kể từ năm kết thúc công việc; chi nhánh xác nhận cộng thêm một năm (kết thúc 2015, 10 năm → 2026).</summary>
    public int? NamHetHan => ThoiHanLoai != "SO_NAM" || ThoiHanSoNam is null or 0 || NamKetThuc is null or 0 || CanRaSoat.Length > 0
        ? null : NamKetThuc + ThoiHanSoNam + CauHinh.Chung.HO_SO_HET_HAN_CONG_THEM_NAM;

    /// <summary>Nơi hồ sơ đang nằm: vị trí của hộp/cặp/bìa, hoặc vị trí để rời.</summary>
    [System.ComponentModel.DataAnnotations.Schema.NotMapped] public ViTri? ViTriThuc => HopId is not null ? Hop!.ViTri : ViTri;
    public string MaNoiDat => HopId is not null ? Hop!.Ma : ViTriId is not null ? $"để rời {ViTri!.Ma}" : "";
    public string NoiDat => HopId is not null ? $"{Hop!.LoaiHienThi} số {Hop.Ma} · {Hop.ViTri.Ma}" : ViTriId is not null ? $"Để rời · {ViTri!.Ma}" : "";
    [System.ComponentModel.DataAnnotations.Schema.NotMapped] public bool DaKetThuc { get; set; }
    public string SoTapHienThi => TapSo is { } t && t != 0 ? $"Tập {t}/{GiaTri.Chu(TongSoTap)}" : "";

    public void GanThoiHanTuDanhMuc()
    {
        ThoiHanLoai = LoaiHoSo!.LoaiThoiHan;
        ThoiHanSoNam = LoaiHoSo.SoNam;
        ThoiHanHienThi = LoaiHoSo.ThoiHanHienThi;
    }

    public void KiemTra(KhoDb db)
    {
        static LoiNghiepVu Loi(string o, string s) => new(s) { TheoO = { [o] = s } };
        Ma = Ma.Trim();
        if (DonViId != 0 && Ma.Length > 0)
        {
            var ma = Ma.ToUpperInvariant();
            if (db.HoSo.Any(h => h.DonViId == DonViId && h.Ma.ToUpper() == ma && h.Id != Id && h.TrangThai != CacTrangThai.HUY_NHAP))
                throw Loi("ma", "Mã hồ sơ đã có trong đơn vị này.");
        }
        if (ThoiGianHoSo.NamCua(ThoiGianKetThuc) < ThoiGianHoSo.NamCua(ThoiGianBatDau)) throw Loi("thoi_gian_ket_thuc", "Thời gian kết thúc trước thời gian bắt đầu.");
        if (TapSo is null != TongSoTap is null) throw Loi("tong_so_tap", "Ghi cả tập số và tổng số tập, hoặc để trống cả hai.");
        if (TapSo is { } t && t != 0 && TongSoTap is { } n && n != 0 && t > n) throw Loi("tap_so", "Tập số lớn hơn tổng số tập.");
    }

    /// <summary>Kiểm tra cả từng ô lẫn quy tắc chung, cho dữ liệu không đi qua biểu mẫu (nhập từ tệp, tự điền). Trả về (ô, câu lỗi).</summary>
    public List<(string O, string Loi)> KiemTraDayDu(KhoDb db)
    {
        var loi = new List<(string, string)>();
        if (TieuDe.Length == 0) loi.Add(("tieu_de", "Trường này không được để trống."));
        foreach (var (o, v) in new[] { ("thoi_gian_bat_dau", ThoiGianBatDau), ("thoi_gian_ket_thuc", ThoiGianKetThuc) })
        {
            if (v.Length == 0) continue;
            List<string> l = [];
            if (ThoiGianHoSo.Loi(v) is { } s) l.Add(s);
            if (v.Length > 10) l.Add($"Giá trị này chỉ có tối đa 10 kí tự (hiện có {v.Length})");
            if (l.Count > 0) loi.Add((o, string.Join(' ', l)));
        }
        try { KiemTra(db); }
        catch (LoiNghiepVu e) { foreach (var (o, s) in e.TheoO) loi.Add((o, s)); }
        return loi;
    }

    public void TinhTruocKhiLuu()
    {
        TimKiem = NghiepVu.TimKiem.TaoCot(Ma, TieuDe, GhiChu);
        TimKiemCongKhai = NghiepVu.TimKiem.TaoCot(Ma, TieuDe);
        (NgayBatDauTim, NgayKetThucTim) = ThoiGianHoSo.KhoangTim(ThoiGianBatDau, ThoiGianKetThuc);
        if (ThoiGianKetThuc.Length > 0 || Nguon != CacNguon.DU_LIEU_CU) NamKetThuc = ThoiGianHoSo.NamCua(ThoiGianKetThuc);
    }

    // Kết quả tìm trong mục lục văn bản (TimKiem.GanVanBanKhop), không lưu.
    [System.ComponentModel.DataAnnotations.Schema.NotMapped] public List<VanBanHoSo> VanBanKhop { get; private set; } = [];
    public int SoVanBanKhop { get; private set; }
    public int SoDongMucLuc { get; private set; }
    internal void DatVanBanKhop(List<VanBanHoSo> ds, int khop, int tong) => (VanBanKhop, SoVanBanKhop, SoDongMucLuc) = (ds, khop, tong);
}

public partial class VanBanHoSo : ITinhTruocKhiLuu
{
    public void TinhTruocKhiLuu() => TimKiem = NghiepVu.TimKiem.TaoCot(SoKyHieu, TrichYeu, TacGia, GhiChu);
}

public partial class DeXuatXoa { public override string ToString() => $"Đề xuất xóa hồ sơ {HoSoId}"; }
