namespace KhoHstl.DuLieu;

/// <summary>Đơn vị, bộ phận trong chi nhánh (phòng, phòng giao dịch, tổ...).</summary>
public partial class DonVi : IThucThe
{
    public static class CacLoai
    {
        public const string CHI_NHANH = "CHI_NHANH";
        public const string HOI_SO = "HOI_SO";
        public const string PHONG = "PHONG";
        public const string PGD = "PGD";
        public const string TO = "TO";
        public const string KHAC = "KHAC";
        public static readonly LuaChon TatCa = new(("CHI_NHANH", "Chi nhánh"), ("HOI_SO", "Hội sở"), ("PHONG", "Phòng"), ("PGD", "Phòng giao dịch"), ("TO", "Tổ"), ("KHAC", "Khác"));
    }

    public long Id { get; set; }
    public string Ma { get; set; } = "";
    public string Ten { get; set; } = "";
    public string LoaiHienThi => CacLoai.TatCa.Nhan(Loai);
    public string Loai { get; set; } = CacLoai.PHONG;
    public long? DonViChaId { get; set; }
    public virtual DonVi? DonViCha { get; set; }
    public int ThuTu { get; set; }
    public bool ConHieuLuc { get; set; } = true;
    [TuDongKhiTao] public DateTime NgayTao { get; set; }
    [TuDongKhiLuu] public DateTime NgayCapNhat { get; set; }
    public virtual ICollection<DonVi> DsDonViCon { get; set; } = [];
    public virtual ICollection<NguoiDung> DsNguoidungSet { get; set; } = [];
    public virtual ICollection<PhanCong> DsPhancongSet { get; set; } = [];
    public virtual ICollection<ViTri> DsVitriSet { get; set; } = [];
    public virtual ICollection<Hop> DsHopSet { get; set; } = [];
    public virtual Phong? PhongLuuTru { get; set; }
    public virtual ICollection<DotNopLuu> DsDotNopLuu { get; set; } = [];
    public virtual ICollection<HoSo> DsHoSo { get; set; } = [];
}
