using System.Text.RegularExpressions;
using KhoHstl.DuLieu;
using Microsoft.EntityFrameworkCore;

namespace KhoHstl.NghiepVu;

/// <summary>
/// Kho thử riêng cho chế độ Thực hành (người dùng chọn phương án A, 06/12/2026). Mỗi người thực hành có một schema thuc_hanh_&lt;id&gt; trong cùng
/// CSDL, chép toàn bộ dữ liệu của chi nhánh (mật khẩu bị vô hiệu, không chép nhật ký, không chép tệp đính kèm). Quyền khi thực hành chỉ là vai
/// trò đang tập. Đợt, người "khác" và danh mục mẫu là dữ liệu giả, dựng bằng chính các hàm nghiệp vụ.
/// </summary>
public static partial class KhoThu
{
    public static readonly TimeSpan HET_HAN = TimeSpan.FromHours(12);

    [GeneratedRegex(@"^thuc_hanh_[0-9]+\z")] private static partial Regex Mau();
    public static string Ten(long nguoiDungId) => $"thuc_hanh_{nguoiDungId}";
    public static string HopLe(string ten) => Mau().IsMatch(ten) ? ten : throw new InvalidOperationException("Tên kho thử không hợp lệ");

    /// <summary>Từ đây mọi lệnh SQL đi vào kho `ten`; null là về kho thật. Dữ liệu và quyền đã đọc ở kho cũ bị bỏ.</summary>
    public static void VaoKho(this KhoDb db, string? ten)
    {
        db.ChangeTracker.Clear();
        db.NguCanh.XoaBoNhoQuyen();
        db.NguCanh.KhoThu = ten;
    }

    public static List<long> DsKho(KhoDb db) => db.Database.SqlQueryRaw<long>("EXEC dbo.thuc_hanh_ds").ToList();

    /// <summary>Xóa kho thử và phiên của người đó. Gọi được nhiều lần.</summary>
    public static void XoaKho(KhoDb db, long nguoiDungId)
    {
        db.Database.ExecuteSql($"EXEC dbo.thuc_hanh_xoa {nguoiDungId}");
        db.ThucHanhPhien.Where(p => p.NguoiDungId == nguoiDungId).ExecuteDelete();
    }

    /// <summary>Xóa kho thử quá 12 giờ không dùng và kho mồ côi (không còn phiên). Trả về số kho đã xóa.</summary>
    public static int DonHetHan(KhoDb db)
    {
        var han = Gio.BayGio() - HET_HAN;
        var phien = db.ThucHanhPhien.AsNoTracking().ToList();
        var con = phien.Where(p => p.CapNhat >= han).Select(p => (long)p.NguoiDungId).ToHashSet();
        var bo = phien.Select(p => (long)p.NguoiDungId).Union(DsKho(db)).Where(i => !con.Contains(i)).ToList();
        foreach (var i in bo) XoaKho(db, i);
        return bo.Count;
    }

    /// <summary>Dựng kho thử mới cho người dùng với tình huống `ma`. Trả về tên kho.</summary>
    public static string BatDau(KhoDb db, NguoiDung nd, string ma)
    {
        if (nd.DonViId is null) throw new LoiNghiepVu("Tài khoản chưa có đơn vị công tác nên chưa thực hành được");
        XoaKho(db, nd.Id);
        var ten = Ten(nd.Id);
        db.Database.ExecuteSql($"EXEC dbo.thuc_hanh_tao {nd.Id}");
        db.VaoKho(ten);
        try { TinhHuong.Gieo(db, nd.Id, ma); }
        finally { db.VaoKho(null); }
        db.Add(new ThucHanhPhien { NguoiDungId = checked((int)nd.Id), MaKichBan = ma, TenSchema = ten, CapNhat = Gio.BayGio() });
        db.SaveChanges();
        return ten;
    }
}

/// <summary>Tình huống mẫu cho chế độ Thực hành. "Người khác" là tài khoản giả, để quy tắc "không tự kiểm soát, không tự duyệt" vẫn đúng như
/// khi làm thật. Không đặt số hiệu, ký hiệu, số phông hay thời hạn bảo quản thật: người học tự gõ; mục danh mục là mục mẫu giả lập.</summary>
public static class TinhHuong
{
    /// <summary>GiaiDoan: 0 chưa có đợt; 1 đợt đã gửi, chờ tiếp nhận; 2 đã nhập, chờ kiểm soát; 3 đã kiểm soát, chờ phê duyệt.</summary>
    public sealed record Kieu(string VaiTro, bool ToanChiNhanh, int GiaiDoan, string Trang);
    public static readonly Dictionary<string, Kieu> DS = new()
    {
        ["lap_ho_so"] = new("CAN_BO_LAP_HO_SO", false, 0, "ho_so_dang_lap"), ["luu_tru_nhap"] = new("CAN_BO_LUU_TRU", true, 1, "dot_nop_luu_ds"),
        ["kiem_soat"] = new("CAN_BO_LUU_TRU", true, 2, "dot_nop_luu_ds"), ["lanh_dao"] = new("LANH_DAO_LUU_TRU", true, 3, "dot_nop_luu_ds"),
    };

    private static VaiTro VaiTro(KhoDb db, string ma) => db.VaiTro.First(v => v.Ma == ma);

    private static NguoiDung NguoiGia(KhoDb db, string ma, string ten, string vaiTro, DonVi? dv)
    {
        var u = new NguoiDung { Username = $"thuc_hanh_gia_{ma}", HoTen = $"{ten} (người giả)", DonVi = dv, BatBuocDoiMatKhau = false, Password = "!" + Guid.NewGuid() };
        db.Add(u);
        db.Add(new PhanCong { NguoiDung = u, VaiTro = VaiTro(db, vaiTro), TuNgay = Gio.HomNay() });
        db.SaveChanges();
        return u;
    }

    /// <summary>Chạy khi đã vào kho thử.</summary>
    public static void Gieo(KhoDb db, long nguoiId, string ma)
    {
        var (kb, nay) = (DS[ma], Gio.HomNay());
        var nguoi = db.NguoiDung.Include(u => u.DonVi).First(u => u.Id == nguoiId);
        db.NguCanh.NguoiDung = nguoi;
        var goc = db.DonVi.Where(d => d.DonViChaId == null).OrderBy(d => d.Id).FirstOrDefault() ?? nguoi.DonVi!;
        // Chỉ giữ vai trò đang tập: quyền thật của người này (bản sao trong kho thử) bị bỏ.
        db.PhanCong.Where(p => p.NguoiDungId == nguoiId).ExecuteDelete();
        db.Add(new PhanCong { NguoiDungId = nguoiId, VaiTro = VaiTro(db, kb.VaiTro), DonViPhamViId = kb.ToanChiNhanh ? null : nguoi.DonViId, BaoGomDonViCon = true, TuNgay = nay });
        // Danh mục giả đang hiệu lực, để mở hồ sơ được (danh mục thật không bị đụng tới).
        var bang = new BangDanhMuc { SoQuyetDinh = "THỰC HÀNH (giả lập)", NgayQuyetDinh = nay, NguoiKy = "Giả lập", HieuLucTu = nay, TrichYeu = "Danh mục giả lập dùng để thực hành, không phải danh mục của chi nhánh", NguoiTao = nguoi };
        var nhom = new NhomHoSo { Bang = bang, Ten = "Nhóm mẫu (giả lập)", ThuTu = 1 };
        var muc = Enumerable.Range(1, 3).Select(i => new LoaiHoSo { Bang = bang, Nhom = nhom, Stt = i, Ma = $"M{i}", Ten = $"Mục mẫu {i} (giả lập)", LoaiThoiHan = LoaiHoSo.CacLoaiThoiHan.VINH_VIEN }).ToList();
        db.AddRange([bang, nhom, .. muc]);
        db.SaveChanges();
        db.BangDanhMuc.Where(b => b.Id == bang.Id).ExecuteUpdate(s => s.SetProperty(b => b.TrangThai, BangDanhMuc.CacTrangThai.HIEU_LUC));
        db.Entry(bang).Reload();
        if (kb.GiaiDoan == 0) return;

        var dv = new DonVi { Ma = "TH-GIA", Ten = "Phòng thực hành (giả lập)", Loai = DonVi.CacLoai.PHONG, DonViCha = goc, ThuTu = 9999 };
        var nvl = NguoiGia(db, "lap", "Cán bộ lập hồ sơ", "CAN_BO_LAP_HO_SO", dv);
        var dot = new DotNopLuu { DonVi = dv, NguoiLap = nvl, CanCu = "Đợt mẫu để thực hành" };
        db.Add(dot);
        db.SaveChanges();
        string[] ten = ["Hồ sơ mẫu A (giả lập)", "Hồ sơ mẫu B (giả lập)"];
        var ds = ten.Select((t, i) => HoSoDichVu.ThemVaoDot(db, new HoSo
        {
            TieuDe = t, LoaiHoSo = muc[0], NgayMo = new(nay.Year, 1, 15), HinhThuc = HoSo.CacHinhThuc.GIAY, SoToTrang = 3 * (i + 1), ThoiGianBatDau = $"01/{nay.Year}", ThoiGianKetThuc = $"02/{nay.Year}",
        }, dot.Id, nvl)).ToList();
        HoSoDichVu.GuiDot(db, dot.Id, nvl);
        if (kb.GiaiDoan == 1) return;

        var ntn = NguoiGia(db, "nhap", "Cán bộ lưu trữ nhập", "CAN_BO_LUU_TRU", null);
        var phong = new Phong { So = "TH", Ten = "Phông thực hành (giả lập)", DonVi = dv };
        db.Add(phong);
        db.SaveChanges();
        HoSoDichVu.TiepNhanDot(db, dot.Id, ntn, phong, ds.Select((h, i) => (h.Id, i + 1)).ToDictionary(x => x.Id, x => (x.Item2, x.Item2)), ds.Select((h, i) => (h.Id, i + 1)).ToDictionary(x => x.Id, x => $"GIA-{x.Item2:00}"));
        if (kb.GiaiDoan == 2) return;
        HoSoDichVu.KiemSoatDot(db, dot.Id, NguoiGia(db, "ks", "Cán bộ lưu trữ kiểm soát", "CAN_BO_LUU_TRU", null), true);
    }
}
