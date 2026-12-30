namespace KhoHstl.DuLieu;

/// <summary>Người dùng hệ thống. Không xóa tài khoản; chỉ khóa (is_active = False).</summary>
public partial class NguoiDung : IThucThe
{
    public long Id { get; set; }
    public string Password { get; set; } = "";
    public DateTime? LastLogin { get; set; }
    public bool IsSuperuser { get; set; }
    public string Username { get; set; } = "";
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public string Email { get; set; } = "";
    public bool IsStaff { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime DateJoined { get; set; } = Gio.BayGio();
    public string HoTen { get; set; } = "";
    public string ChucVu { get; set; } = "";
    public long? DonViId { get; set; }
    public virtual DonVi? DonVi { get; set; }
    public int SoLanDangNhapSai { get; set; }
    public DateTime? KhoaDen { get; set; }
    public bool BatBuocDoiMatKhau { get; set; } = true;
    public virtual ICollection<PhanCong> DsPhanCong { get; set; } = [];
    public virtual ICollection<ThanhVienHoiDong> DsHoiDongXetHuy { get; set; } = [];
}

/// <summary>Một quyền thao tác. Danh sách quyền do từng giai đoạn phát triển bổ sung.</summary>
public partial class Quyen : IThucThe
{
    public long Id { get; set; }
    public string Ma { get; set; } = "";
    public string Ten { get; set; } = "";
    public string Nhom { get; set; } = "";
    public virtual ICollection<VaiTro> DsVaiTro { get; set; } = [];
}

/// <summary>Vai trò</summary>
public partial class VaiTro : IThucThe
{
    public long Id { get; set; }
    public string Ma { get; set; } = "";
    public string Ten { get; set; } = "";
    public string MoTa { get; set; } = "";
    public string Nguon { get; set; } = "";
    public virtual ICollection<Quyen> DsQuyen { get; set; } = [];
    public virtual ICollection<PhanCong> DsPhanCong { get; set; } = [];
}

/// <summary>Giao một vai trò cho một người trong một phạm vi đơn vị, có thời hạn.</summary>
public partial class PhanCong : IThucThe
{
    public long Id { get; set; }
    public long NguoiDungId { get; set; }
    public virtual NguoiDung NguoiDung { get; set; } = null!;
    public long VaiTroId { get; set; }
    public virtual VaiTro VaiTro { get; set; } = null!;
    public long? DonViPhamViId { get; set; }
    public virtual DonVi? DonViPhamVi { get; set; }
    public bool BaoGomDonViCon { get; set; } = true;
    public DateOnly TuNgay { get; set; } = Gio.HomNay();
    public DateOnly? DenNgay { get; set; }
    public string VanBanPhanCong { get; set; } = "";
    public long? NguoiTaoId { get; set; }
    public virtual NguoiDung? NguoiTao { get; set; }
    [TuDongKhiTao] public DateTime NgayTao { get; set; }
    public DateTime? ThoiDiemKetThuc { get; set; }
    public long? NguoiKetThucId { get; set; }
    public virtual NguoiDung? NguoiKetThuc { get; set; }
}
