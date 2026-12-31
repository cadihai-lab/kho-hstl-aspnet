using KhoHstl.GiaoDien;

namespace KhoHstl.DuLieu;

public partial class PhieuYeuCau : ICoKiemTra
{
    public override string ToString() => $"Phiếu yêu cầu số {Id}";
    public bool CanHoanTra => HinhThuc is CacHinhThuc.TAI_CHO or CacHinhThuc.MANG_RA;
    public string TenDonVi => BenNgoai ? CoQuan : DonVi?.Ten ?? "";
    public bool SuaDuoc => TrangThai is CacTrangThai.NHAP or CacTrangThai.TRA_LAI;

    public void KiemTra(KhoDb db)
    {
        static LoiNghiepVu Loi(string o, string s) => new(s) { TheoO = { [o] = s } };
        if (BenNgoai)
        {
            if (CoQuan == "") throw Loi("co_quan", "Ghi cơ quan, đơn vị của người ngoài Agribank.");
            if (GiayGioiThieu == "") throw Loi("giay_gioi_thieu", "Người ngoài Agribank phải có giấy giới thiệu hoặc công văn đề nghị (QĐ 424 Đ14).");
            if (GiayToTuyThan == "") throw Loi("giay_to_tuy_than", "Ghi loại, số giấy tờ tùy thân (QĐ 424 Đ14).");
        }
        else if (DonViId is null) throw Loi("don_vi", "Chọn đơn vị công tác.");
        if (KhongDangNhap)
        {
            if (BenNgoai) throw new LoiNghiepVu("Người ngoài Agribank liên hệ cán bộ lưu trữ để lập phiếu.");
            if (SoDienThoai.Trim() == "") throw Loi("so_dien_thoai", "Ghi số điện thoại để cán bộ lưu trữ liên hệ.");
        }
        if (CanHoanTra && HanTra is null) throw Loi("han_tra", "Ghi thời gian sử dụng đến ngày nào.");
    }
}

public partial class GiaoNhan { public override string ToString() => $"Giao nhận theo phiếu số {PhieuId}"; }
public partial class BienBanHuHong { public override string ToString() => $"Biên bản {LoaiHienThi.ToLowerInvariant()} số {Id}"; }

public partial class DotKiemKe { public override string ToString() => $"Đợt kiểm kê số {Id} - {Ten}"; }

public partial class HopKiemKe
{
    /// <summary>Nhóm hồ sơ để rời tại một tầng kệ (không có hộp).</summary>
    public bool DeRoi => HopId is null;
    public string Ma => HopId is not null ? Hop!.Ma : ViTri.Ma;
    public override string ToString() => HopId is not null ? Hop!.ToString() : $"Hồ sơ để rời tại {ViTri.Ma}";
}

public partial class DotDieuChuyen : ICoKiemTra
{
    public override string ToString() => $"Điều chuyển số {Id}: {GiaTri.Chu(Tu)} → {GiaTri.Chu(Den)}";
    public object? Tu => Loai == CacLoai.HOP ? TuHop : TuDonVi;
    public object? Den => Loai switch { CacLoai.HOP => DenHop, CacLoai.NGOAI => NoiNhan, _ => DenDonVi };

    public void KiemTra(KhoDb db)
    {
        static LoiNghiepVu Loi(string o, string s) => new(s) { TheoO = { [o] = s } };
        switch (Loai)
        {
            case CacLoai.DON_VI:
                if (TuDonViId is null || DenDonViId is null) throw Loi("den_don_vi", "Chọn đơn vị có hồ sơ và đơn vị nhận.");
                if (TuDonViId == DenDonViId) throw Loi("den_don_vi", "Đơn vị nhận phải khác đơn vị giao.");
                break;
            case CacLoai.HOP:
                if (TuHopId is null || DenHopId is null) throw Loi("den_hop", "Chọn hộp nguồn và hộp đích.");
                if (TuHopId == DenHopId) throw Loi("den_hop", "Hộp đích phải khác hộp nguồn.");
                if (!db.Hop.Find(DenHopId)!.ConSuDung) throw Loi("den_hop", "Hộp đích đã ngừng sử dụng.");
                break;
            case CacLoai.NGOAI:
                if (TuDonViId is null) throw Loi("tu_don_vi", "Chọn đơn vị có hồ sơ.");
                if (NoiNhan.Trim() == "") throw Loi("noi_nhan", "Ghi kho, chi nhánh nhận.");
                break;
        }
    }
}

public partial class DotXetHuy
{
    public override string ToString() => $"Đợt xét hủy số {Id} - {Ten}";
    public bool DangMo => TrangThai is not (CacTrangThai.HOAN_TAT or CacTrangThai.DUNG);
    public string TenPhongIn => TenPhongKhoi.Length > 0 ? TenPhongKhoi : Phong?.Ten ?? "";
}

public partial class DongDanhMuc
{
    public override string ToString() => $"{HoSo} ({LyDoHienThi})";
    /// <summary>Ý kiến của thành viên đang mở trang (không lưu ở đây).</summary>
    [System.ComponentModel.DataAnnotations.Schema.NotMapped] public bool ToiGiu { get; set; }
    [System.ComponentModel.DataAnnotations.Schema.NotMapped] public string ToiLyDo { get; set; } = "";
}
public partial class ThanhVienHoiDong { public override string ToString() => $"{HoTen} - {VaiTroHienThi}"; }
public partial class YKienGiuLai { public override string ToString() => $"{ThanhVien.HoTen}: {(GiuLai ? "giữ lại" : "đồng ý hủy")} {Dong.HoSo}"; }
