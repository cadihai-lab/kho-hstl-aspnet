using Microsoft.EntityFrameworkCore;

namespace KhoHstl.DuLieu;

public partial class KhoDb
{
    public DbSet<DonVi> DonVi => Set<DonVi>();
    public DbSet<NguoiDung> NguoiDung => Set<NguoiDung>();
    public DbSet<Quyen> Quyen => Set<Quyen>();
    public DbSet<VaiTro> VaiTro => Set<VaiTro>();
    public DbSet<PhanCong> PhanCong => Set<PhanCong>();
    public DbSet<NhatKyHeThong> NhatKyHeThong => Set<NhatKyHeThong>();
    public DbSet<BangDanhMuc> BangDanhMuc => Set<BangDanhMuc>();
    public DbSet<NhomHoSo> NhomHoSo => Set<NhomHoSo>();
    public DbSet<LoaiHoSo> LoaiHoSo => Set<LoaiHoSo>();
    public DbSet<ViTri> ViTri => Set<ViTri>();
    public DbSet<Hop> Hop => Set<Hop>();
    public DbSet<DiChuyenHop> DiChuyenHop => Set<DiChuyenHop>();
    public DbSet<SoRaVaoKho> SoRaVaoKho => Set<SoRaVaoKho>();
    public DbSet<SoBanGiaoChiaKhoa> SoBanGiaoChiaKhoa => Set<SoBanGiaoChiaKhoa>();
    public DbSet<Phong> Phong => Set<Phong>();
    public DbSet<DotNopLuu> DotNopLuu => Set<DotNopLuu>();
    public DbSet<DotNhapKho> DotNhapKho => Set<DotNhapKho>();
    public DbSet<HoSo> HoSo => Set<HoSo>();
    public DbSet<VanBanHoSo> VanBanHoSo => Set<VanBanHoSo>();
    public DbSet<ChungTuKetThuc> ChungTuKetThuc => Set<ChungTuKetThuc>();
    public DbSet<LapKhongDangNhap> LapKhongDangNhap => Set<LapKhongDangNhap>();
    public DbSet<DeXuatXoa> DeXuatXoa => Set<DeXuatXoa>();
    public DbSet<PhieuYeuCau> PhieuYeuCau => Set<PhieuYeuCau>();
    public DbSet<GiaoNhan> GiaoNhan => Set<GiaoNhan>();
    public DbSet<BienBanHuHong> BienBanHuHong => Set<BienBanHuHong>();
    public DbSet<DongBienBan> DongBienBan => Set<DongBienBan>();
    public DbSet<DotXetHuy> DotXetHuy => Set<DotXetHuy>();
    public DbSet<DongDanhMuc> DongDanhMuc => Set<DongDanhMuc>();
    public DbSet<ThanhVienHoiDong> ThanhVienHoiDong => Set<ThanhVienHoiDong>();
    public DbSet<YKienGiuLai> YKienGiuLai => Set<YKienGiuLai>();
    public DbSet<TepDot> TepDot => Set<TepDot>();
    public DbSet<DotKiemKe> DotKiemKe => Set<DotKiemKe>();
    public DbSet<HopKiemKe> HopKiemKe => Set<HopKiemKe>();
    public DbSet<DongKiemKe> DongKiemKe => Set<DongKiemKe>();
    public DbSet<DotDieuChuyen> DotDieuChuyen => Set<DotDieuChuyen>();
    public DbSet<DongDieuChuyen> DongDieuChuyen => Set<DongDieuChuyen>();
    public DbSet<ThucHanhPhien> ThucHanhPhien => Set<ThucHanhPhien>();

    private static void CauHinh(ModelBuilder b)
    {
        b.Entity<DonVi>(e =>
        {
            e.ToTable("to_chuc_donvi", t =>
            {
                t.HasCheckConstraint("to_chuc_donvi_thu_tu_khong_am", "[thu_tu] >= 0");
            });
            e.Property(x => x.Ma).HasMaxLength(20);
            e.HasIndex(x => x.Ma).IsUnique().HasFilter(null);
            e.Property(x => x.Ten).HasMaxLength(255);
            e.Property(x => x.Loai).HasMaxLength(20);
            e.HasOne(x => x.DonViCha).WithMany(x => x.DsDonViCon).HasForeignKey(x => x.DonViChaId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<NguoiDung>(e =>
        {
            e.ToTable("tai_khoan_nguoidung", t =>
            {
                t.HasCheckConstraint("tai_khoan_nguoidung_so_lan_dang_nhap_sai_khong_am", "[so_lan_dang_nhap_sai] >= 0");
            });
            e.Property(x => x.Password).HasMaxLength(128);
            e.Property(x => x.Username).HasMaxLength(150);
            e.HasIndex(x => x.Username).IsUnique().HasFilter(null);
            e.Property(x => x.FirstName).HasMaxLength(150);
            e.Property(x => x.LastName).HasMaxLength(150);
            e.Property(x => x.Email).HasMaxLength(254);
            e.Property(x => x.HoTen).HasMaxLength(150);
            e.Property(x => x.ChucVu).HasMaxLength(150);
            e.HasOne(x => x.DonVi).WithMany(x => x.DsNguoidungSet).HasForeignKey(x => x.DonViId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<Quyen>(e =>
        {
            e.ToTable("tai_khoan_quyen", t =>
            {
                // không có ràng buộc riêng
            });
            e.Property(x => x.Ma).HasMaxLength(80);
            e.HasIndex(x => x.Ma).IsUnique().HasFilter(null);
            e.Property(x => x.Ten).HasMaxLength(255);
            e.Property(x => x.Nhom).HasMaxLength(80);
        });
        b.Entity<VaiTro>(e =>
        {
            e.ToTable("tai_khoan_vaitro", t =>
            {
                // không có ràng buộc riêng
            });
            e.Property(x => x.Ma).HasMaxLength(50);
            e.HasIndex(x => x.Ma).IsUnique().HasFilter(null);
            e.Property(x => x.Ten).HasMaxLength(255);
            e.Property(x => x.Nguon).HasMaxLength(255);
            e.HasMany(x => x.DsQuyen).WithMany(x => x.DsVaiTro).UsingEntity("tai_khoan_vaitro_quyen", r => r.HasOne(typeof(Quyen)).WithMany().HasForeignKey("quyen_id").OnDelete(DeleteBehavior.Restrict), l => l.HasOne(typeof(VaiTro)).WithMany().HasForeignKey("vaitro_id").OnDelete(DeleteBehavior.Restrict), j => j.HasKey("vaitro_id", "quyen_id"));
        });
        b.Entity<PhanCong>(e =>
        {
            e.ToTable("tai_khoan_phancong", t =>
            {
                // không có ràng buộc riêng
            });
            e.HasOne(x => x.NguoiDung).WithMany(x => x.DsPhanCong).HasForeignKey(x => x.NguoiDungId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.VaiTro).WithMany(x => x.DsPhanCong).HasForeignKey(x => x.VaiTroId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.DonViPhamVi).WithMany(x => x.DsPhancongSet).HasForeignKey(x => x.DonViPhamViId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.VanBanPhanCong).HasMaxLength(255);
            e.HasOne(x => x.NguoiTao).WithMany().HasForeignKey(x => x.NguoiTaoId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.NguoiKetThuc).WithMany().HasForeignKey(x => x.NguoiKetThucId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<NhatKyHeThong>(e =>
        {
            e.ToTable("nhat_ky_nhatkyhethong", t =>
            {
                // không có ràng buộc riêng
            });
            e.HasIndex(x => x.ThoiGian);
            e.HasOne(x => x.NguoiDung).WithMany().HasForeignKey(x => x.NguoiDungId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.TenDangNhap).HasMaxLength(150);
            e.Property(x => x.DiaChiIp).HasMaxLength(39);
            e.Property(x => x.HanhDong).HasMaxLength(30);
            e.HasIndex(x => x.HanhDong);
            e.Property(x => x.DoiTuong).HasMaxLength(100);
            e.HasIndex(x => x.DoiTuong);
            e.Property(x => x.DoiTuongId).HasMaxLength(64);
            e.Property(x => x.HashTruoc).HasMaxLength(64);
            e.Property(x => x.Hash).HasMaxLength(64);
            e.HasIndex(x => x.Hash).IsUnique().HasFilter(null);
        });
        b.Entity<BangDanhMuc>(e =>
        {
            e.ToTable("danh_muc_bangdanhmuc", t =>
            {
                // không có ràng buộc riêng
            });
            e.Property(x => x.SoQuyetDinh).HasMaxLength(100);
            e.HasIndex(x => x.SoQuyetDinh).IsUnique().HasFilter(null);
            e.Property(x => x.NguoiKy).HasMaxLength(150);
            e.Property(x => x.TrichYeu).HasMaxLength(500);
            e.HasOne(x => x.ThayThe).WithMany(x => x.DsBiThayTheBoi).HasForeignKey(x => x.ThayTheId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.TepQuyetDinh).HasMaxLength(100);
            e.HasOne(x => x.NguoiNhapCuoi).WithMany().HasForeignKey(x => x.NguoiNhapCuoiId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.TrangThai).HasMaxLength(20);
            e.HasOne(x => x.NguoiTao).WithMany().HasForeignKey(x => x.NguoiTaoId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.NguoiGhiNhan).WithMany().HasForeignKey(x => x.NguoiGhiNhanId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<NhomHoSo>(e =>
        {
            e.ToTable("danh_muc_nhomhoso", t =>
            {
                t.HasCheckConstraint("danh_muc_nhomhoso_thu_tu_khong_am", "[thu_tu] >= 0");
            });
            e.HasOne(x => x.Bang).WithMany(x => x.DsNhom).HasForeignKey(x => x.BangId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.Ten).HasMaxLength(300);
            e.HasIndex(x => new { x.BangId, x.Ten }, "nhom_duy_nhat_trong_bang").IsUnique();
        });
        b.Entity<LoaiHoSo>(e =>
        {
            e.ToTable("danh_muc_loaihoso", t =>
            {
                t.HasCheckConstraint("danh_muc_loaihoso_stt_khong_am", "[stt] >= 0");
                t.HasCheckConstraint("danh_muc_loaihoso_so_nam_khong_am", "[so_nam] >= 0");
                t.HasCheckConstraint("so_nam_khop_loai_thoi_han", "([loai_thoi_han] = 'SO_NAM' AND [so_nam] IS NOT NULL) OR ([loai_thoi_han] <> 'SO_NAM' AND [so_nam] IS NULL)");
            });
            e.HasOne(x => x.Bang).WithMany(x => x.DsLoaiHoSo).HasForeignKey(x => x.BangId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Nhom).WithMany(x => x.DsLoaiHoSo).HasForeignKey(x => x.NhomId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.Ma).HasMaxLength(30);
            e.Property(x => x.LoaiThoiHan).HasMaxLength(20);
            e.Property(x => x.ThoiHanNguyenVan).HasMaxLength(300);
            e.Property(x => x.GhiChu).HasMaxLength(500);
            e.HasIndex(x => new { x.BangId, x.Ma }, "ma_loai_ho_so_duy_nhat_trong_bang").IsUnique();
            e.HasIndex(x => new { x.BangId, x.Stt }, "stt_duy_nhat_trong_bang").IsUnique();
        });
        b.Entity<ViTri>(e =>
        {
            e.ToTable("kho_vitri", t =>
            {
                t.HasCheckConstraint("kho_vitri_suc_chua_hop_khong_am", "[suc_chua_hop] >= 0");
            });
            e.Property(x => x.Ma).HasMaxLength(50);
            e.HasIndex(x => x.Ma).IsUnique().HasFilter(null);
            e.Property(x => x.Ten).HasMaxLength(200);
            e.Property(x => x.Loai).HasMaxLength(10);
            e.HasOne(x => x.ViTriCha).WithMany(x => x.DsViTriCon).HasForeignKey(x => x.ViTriChaId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Kho).WithMany().HasForeignKey(x => x.KhoId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.DonViQuanLy).WithMany(x => x.DsVitriSet).HasForeignKey(x => x.DonViQuanLyId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.TenPhong).HasMaxLength(255);
            e.Property(x => x.GhiChu).HasMaxLength(500);
        });
        b.Entity<Hop>(e =>
        {
            e.ToTable("kho_hop", t =>
            {
                // không có ràng buộc riêng
            });
            e.Property(x => x.Ma).HasMaxLength(50);
            e.HasIndex(x => x.Ma).IsUnique().HasFilter(null);
            e.Property(x => x.Loai).HasMaxLength(5);
            e.HasOne(x => x.ViTri).WithMany(x => x.DsHop).HasForeignKey(x => x.ViTriId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.DonVi).WithMany(x => x.DsHopSet).HasForeignKey(x => x.DonViId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.TuHoSo).HasMaxLength(50);
            e.Property(x => x.DenHoSo).HasMaxLength(50);
            e.Property(x => x.GhiChu).HasMaxLength(500);
            e.HasOne(x => x.NguoiTao).WithMany().HasForeignKey(x => x.NguoiTaoId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<DiChuyenHop>(e =>
        {
            e.ToTable("kho_dichuyenhop", t =>
            {
                // không có ràng buộc riêng
            });
            e.HasOne(x => x.Hop).WithMany(x => x.DsLichSu).HasForeignKey(x => x.HopId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.TuViTri).WithMany().HasForeignKey(x => x.TuViTriId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.DenViTri).WithMany().HasForeignKey(x => x.DenViTriId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.LyDo).HasMaxLength(500);
            e.HasOne(x => x.NguoiThucHien).WithMany().HasForeignKey(x => x.NguoiThucHienId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<SoRaVaoKho>(e =>
        {
            e.ToTable("kho_soravaokho", t =>
            {
                // không có ràng buộc riêng
            });
            e.HasOne(x => x.Kho).WithMany(x => x.DsSoRaVao).HasForeignKey(x => x.KhoId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.MucDich).HasMaxLength(500);
            e.Property(x => x.HoTen).HasMaxLength(300);
            e.Property(x => x.GhiChu).HasMaxLength(500);
            e.HasOne(x => x.NguoiGhi).WithMany().HasForeignKey(x => x.NguoiGhiId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.TrangThai).HasMaxLength(20);
            e.HasIndex(x => x.TrangThai);
            e.HasOne(x => x.NguoiDuyet).WithMany().HasForeignKey(x => x.NguoiDuyetId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.LanhDaoDuyet).HasMaxLength(300);
            e.Property(x => x.LyDoTuChoi).HasMaxLength(500);
            e.HasIndex(x => x.MaXacMinh).IsUnique().HasFilter(null);
        });
        b.Entity<SoBanGiaoChiaKhoa>(e =>
        {
            e.ToTable("kho_sobangiaochiakhoa", t =>
            {
                // không có ràng buộc riêng
            });
            e.HasOne(x => x.Kho).WithMany(x => x.DsSoChiaKhoa).HasForeignKey(x => x.KhoId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.Loai).HasMaxLength(20);
            e.Property(x => x.LyDo).HasMaxLength(500);
            e.Property(x => x.NguoiQuanLyKho).HasMaxLength(200);
            e.Property(x => x.NguoiGiuDuPhong).HasMaxLength(300);
            e.Property(x => x.DiaChiGui).HasMaxLength(300);
            e.Property(x => x.GhiChu).HasMaxLength(500);
            e.HasOne(x => x.NguoiGhi).WithMany().HasForeignKey(x => x.NguoiGhiId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.NguoiNhan).WithMany().HasForeignKey(x => x.NguoiNhanId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.MaXacMinh).IsUnique().HasFilter(null);
        });
        b.Entity<Phong>(e =>
        {
            e.ToTable("ho_so_phong", t =>
            {
                // không có ràng buộc riêng
            });
            e.Property(x => x.So).HasMaxLength(30);
            e.HasIndex(x => x.So).IsUnique().HasFilter(null);
            e.Property(x => x.Ten).HasMaxLength(255);
            e.HasOne(x => x.DonVi).WithOne(x => x.PhongLuuTru).HasForeignKey<Phong>(x => x.DonViId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<DotNopLuu>(e =>
        {
            e.ToTable("ho_so_dotnopluu", t =>
            {
                // không có ràng buộc riêng
            });
            e.HasOne(x => x.DonVi).WithMany(x => x.DsDotNopLuu).HasForeignKey(x => x.DonViId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.CanCu).HasMaxLength(500);
            e.Property(x => x.TrangThai).HasMaxLength(20);
            e.HasOne(x => x.NguoiLap).WithMany().HasForeignKey(x => x.NguoiLapId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.NguoiGui).WithMany().HasForeignKey(x => x.NguoiGuiId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.NguoiTiepNhan).WithMany().HasForeignKey(x => x.NguoiTiepNhanId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.NguoiKiemSoat).WithMany().HasForeignKey(x => x.NguoiKiemSoatId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.NguoiDuyet).WithMany().HasForeignKey(x => x.NguoiDuyetId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.BanQuet).HasMaxLength(100);
        });
        b.Entity<DotNhapKho>(e =>
        {
            e.ToTable("ho_so_dotnhapkho", t =>
            {
                // không có ràng buộc riêng
            });
            e.HasOne(x => x.NguoiBanGiao).WithMany().HasForeignKey(x => x.NguoiBanGiaoId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.NguoiNhan).WithMany().HasForeignKey(x => x.NguoiNhanId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.TinhTrang).HasMaxLength(500);
            e.Property(x => x.TrangThai).HasMaxLength(20);
            e.Property(x => x.BanQuet).HasMaxLength(100);
        });
        b.Entity<HoSo>(e =>
        {
            e.ToTable("ho_so_hoso", t =>
            {
                t.HasCheckConstraint("ho_so_hoso_nam_ket_thuc_khong_am", "[nam_ket_thuc] >= 0");
                t.HasCheckConstraint("ho_so_hoso_so_to_trang_khong_am", "[so_to_trang] >= 0");
                t.HasCheckConstraint("ho_so_hoso_tap_so_khong_am", "[tap_so] >= 0");
                t.HasCheckConstraint("ho_so_hoso_tong_so_tap_khong_am", "[tong_so_tap] >= 0");
                t.HasCheckConstraint("ho_so_hoso_thoi_han_so_nam_khong_am", "[thoi_han_so_nam] >= 0");
                t.HasCheckConstraint("ho_so_hoso_so_quan_ly_khong_am", "[so_quan_ly] >= 0");
                t.HasCheckConstraint("ho_so_hoso_ho_so_so_khong_am", "[ho_so_so] >= 0");
                t.HasCheckConstraint("trong_kho_phai_co_noi_dat", "[trang_thai] <> 'TRONG_KHO' OR [hop_id] IS NOT NULL OR [vi_tri_id] IS NOT NULL");
                t.HasCheckConstraint("khong_vua_trong_hop_vua_de_roi", "[hop_id] IS NULL OR [vi_tri_id] IS NULL");
            });
            e.HasOne(x => x.DonVi).WithMany(x => x.DsHoSo).HasForeignKey(x => x.DonViId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.Ma).HasMaxLength(60);
            e.HasOne(x => x.LoaiHoSo).WithMany(x => x.DsHoSo).HasForeignKey(x => x.LoaiHoSoId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.ThoiGianBatDau).HasMaxLength(10);
            e.Property(x => x.ThoiGianKetThuc).HasMaxLength(10);
            e.Property(x => x.HinhThuc).HasMaxLength(10);
            e.Property(x => x.ThoiHanLoai).HasMaxLength(20);
            e.Property(x => x.ThoiHanHienThi).HasMaxLength(300);
            e.Property(x => x.ThoiHanCanCu).HasMaxLength(300);
            e.HasOne(x => x.Phong).WithMany(x => x.DsHoSo).HasForeignKey(x => x.PhongId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.TrangThai).HasMaxLength(20);
            e.Property(x => x.Nguon).HasMaxLength(20);
            e.HasOne(x => x.DotNopLuu).WithMany(x => x.DsHoSo).HasForeignKey(x => x.DotNopLuuId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.DotNhapKho).WithMany(x => x.DsHoSo).HasForeignKey(x => x.DotNhapKhoId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Hop).WithMany(x => x.DsHoSo).HasForeignKey(x => x.HopId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ViTri).WithMany(x => x.DsHoSoDeRoi).HasForeignKey(x => x.ViTriId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.SoCuThoiGian).HasMaxLength(200);
            e.Property(x => x.SoCuNgayKetThuc).HasMaxLength(100);
            e.Property(x => x.SoCuViTri).HasMaxLength(200);
            e.Property(x => x.SoCuNguon).HasMaxLength(300);
            e.Property(x => x.TimKiem).UseCollation("Latin1_General_100_BIN2");
            e.Property(x => x.TimKiemCongKhai).UseCollation("Latin1_General_100_BIN2");
            e.HasOne(x => x.NguoiTao).WithMany().HasForeignKey(x => x.NguoiTaoId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.PhongId, x.HoSoSo }, "ho_so_so_duy_nhat_trong_phong").IsUnique().HasFilter("[ho_so_so] IS NOT NULL AND [phong_id] IS NOT NULL");
            e.HasIndex(x => new { x.PhongId, x.SoQuanLy }, "so_quan_ly_duy_nhat_trong_phong").IsUnique().HasFilter("[so_quan_ly] IS NOT NULL AND [phong_id] IS NOT NULL");
            e.HasIndex(x => new { x.DonViId, x.Ma });
        });
        b.Entity<VanBanHoSo>(e =>
        {
            e.ToTable("ho_so_vanbanhoso", t =>
            {
                t.HasCheckConstraint("ho_so_vanbanhoso_stt_khong_am", "[stt] >= 0");
            });
            e.HasOne(x => x.HoSo).WithMany(x => x.DsVanBan).HasForeignKey(x => x.HoSoId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.SoKyHieu).HasMaxLength(100);
            e.Property(x => x.TacGia).HasMaxLength(300);
            e.Property(x => x.ToSo).HasMaxLength(20);
            e.Property(x => x.GhiChu).HasMaxLength(300);
            e.HasOne(x => x.NguoiGhi).WithMany().HasForeignKey(x => x.NguoiGhiId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.TimKiem).UseCollation("Latin1_General_100_BIN2");
            e.HasIndex(x => new { x.HoSoId, x.Stt }, "stt_van_ban_duy_nhat").IsUnique();
        });
        b.Entity<ChungTuKetThuc>(e =>
        {
            e.ToTable("ho_so_chungtuketthuc", t =>
            {
                // không có ràng buộc riêng
            });
            e.HasKey(x => x.HoSoId); e.Property(x => x.HoSoId).ValueGeneratedNever();
            e.HasOne(x => x.HoSo).WithOne(x => x.ChungTuKetThuc).HasForeignKey<ChungTuKetThuc>(x => x.HoSoId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.TuSo).HasMaxLength(20);
            e.Property(x => x.DenSo).HasMaxLength(20);
            e.Property(x => x.SoTrung).HasMaxLength(500);
            e.Property(x => x.SoKhuyet).HasMaxLength(500);
            e.HasOne(x => x.NguoiLap).WithMany().HasForeignKey(x => x.NguoiLapId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<LapKhongDangNhap>(e =>
        {
            e.ToTable("ho_so_lapkhongdangnhap", t =>
            {
                // không có ràng buộc riêng
            });
            e.HasKey(x => x.HoSoId); e.Property(x => x.HoSoId).ValueGeneratedNever();
            e.HasOne(x => x.HoSo).WithOne(x => x.LapKhongDangNhap).HasForeignKey<LapKhongDangNhap>(x => x.HoSoId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.HoTen).HasMaxLength(150);
            e.Property(x => x.ChucVu).HasMaxLength(150);
            e.Property(x => x.SoDienThoai).HasMaxLength(20);
            e.Property(x => x.IpTao).HasMaxLength(39);
            e.Property(x => x.MaSuaBam).HasMaxLength(64);
            e.HasIndex(x => x.MaSuaBam).IsUnique().HasFilter(null);
        });
        b.Entity<DeXuatXoa>(e =>
        {
            e.ToTable("ho_so_dexuatxoa", t =>
            {
                // không có ràng buộc riêng
            });
            e.HasOne(x => x.HoSo).WithMany(x => x.DsDeXuatXoa).HasForeignKey(x => x.HoSoId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.TrangThai).HasMaxLength(20);
            e.HasOne(x => x.NguoiDeXuat).WithMany().HasForeignKey(x => x.NguoiDeXuatId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.TrangThaiHsLucDeXuat).HasMaxLength(20);
            e.HasOne(x => x.NguoiDuyet).WithMany().HasForeignKey(x => x.NguoiDuyetId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.NoiDatCu).HasMaxLength(300);
            e.HasIndex(x => new { x.HoSoId }, "mot_de_xuat_xoa_cho_duyet_moi_ho_so").IsUnique().HasFilter("[trang_thai] = 'CHO_DUYET'");
        });
        b.Entity<PhieuYeuCau>(e =>
        {
            e.ToTable("khai_thac_phieuyeucau", t =>
            {
                t.HasCheckConstraint("khai_thac_phieuyeucau_so_luong_khong_am", "[so_luong] >= 0");
                t.HasCheckConstraint("phieu_co_nguoi_lap_hoac_khong_dang_nhap", "[nguoi_lap_id] IS NOT NULL OR [khong_dang_nhap] = 1");
            });
            e.HasOne(x => x.NguoiLap).WithMany().HasForeignKey(x => x.NguoiLapId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.SoDienThoai).HasMaxLength(30);
            e.Property(x => x.IpLap).HasMaxLength(39);
            e.HasOne(x => x.NguoiSuDung).WithMany().HasForeignKey(x => x.NguoiSuDungId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.HoTen).HasMaxLength(150);
            e.Property(x => x.ChucVu).HasMaxLength(150);
            e.HasOne(x => x.DonVi).WithMany().HasForeignKey(x => x.DonViId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.CoQuan).HasMaxLength(255);
            e.Property(x => x.GiayGioiThieu).HasMaxLength(150);
            e.Property(x => x.GiayToTuyThan).HasMaxLength(150);
            e.Property(x => x.HinhThuc).HasMaxLength(20);
            e.Property(x => x.VanBanDeNghi).HasMaxLength(100);
            e.Property(x => x.SoVanBan).HasMaxLength(150);
            e.Property(x => x.TrangThai).HasMaxLength(20);
            e.HasOne(x => x.NguoiKiemTra).WithMany().HasForeignKey(x => x.NguoiKiemTraId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.NguoiDuyet).WithMany().HasForeignKey(x => x.NguoiDuyetId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.BanQuet).HasMaxLength(100);
            e.HasMany(x => x.DsHoSo).WithMany(x => x.DsPhieuKhaiThac).UsingEntity("khai_thac_phieuyeucau_ho_so", r => r.HasOne(typeof(HoSo)).WithMany().HasForeignKey("hoso_id").OnDelete(DeleteBehavior.Restrict), l => l.HasOne(typeof(PhieuYeuCau)).WithMany().HasForeignKey("phieuyeucau_id").OnDelete(DeleteBehavior.Restrict), j => j.HasKey("phieuyeucau_id", "hoso_id"));
        });
        b.Entity<GiaoNhan>(e =>
        {
            e.ToTable("khai_thac_giaonhan", t =>
            {
                t.HasCheckConstraint("khai_thac_giaonhan_so_luong_khong_am", "[so_luong] >= 0");
            });
            e.HasOne(x => x.Phieu).WithOne(x => x.GiaoNhan).HasForeignKey<GiaoNhan>(x => x.PhieuId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.NguoiGiao).WithMany().HasForeignKey(x => x.NguoiGiaoId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.NguoiKyBanSao).HasMaxLength(200);
            e.Property(x => x.NguoiTra).HasMaxLength(150);
            e.Property(x => x.ChucVuTra).HasMaxLength(150);
            e.HasOne(x => x.NguoiNhanLai).WithMany().HasForeignKey(x => x.NguoiNhanLaiId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.BanQuet).HasMaxLength(100);
        });
        b.Entity<BienBanHuHong>(e =>
        {
            e.ToTable("khai_thac_bienbanhuhong", t =>
            {
                // không có ràng buộc riêng
            });
            e.HasOne(x => x.GiaoNhan).WithMany(x => x.DsBienBan).HasForeignKey(x => x.GiaoNhanId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.Loai).HasMaxLength(10);
            e.Property(x => x.HoTen).HasMaxLength(150);
            e.Property(x => x.ChucVu).HasMaxLength(150);
            e.Property(x => x.DiaChi).HasMaxLength(255);
            e.Property(x => x.DonViCongTac).HasMaxLength(255);
            e.HasOne(x => x.NguoiLap).WithMany().HasForeignKey(x => x.NguoiLapId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.BanQuet).HasMaxLength(100);
        });
        b.Entity<DongBienBan>(e =>
        {
            e.ToTable("khai_thac_dongbienban", t =>
            {
                t.HasCheckConstraint("khai_thac_dongbienban_so_trang_khong_am", "[so_trang] >= 0");
            });
            e.HasOne(x => x.BienBan).WithMany(x => x.DsDong).HasForeignKey(x => x.BienBanId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.SoKyHieu).HasMaxLength(150);
            e.Property(x => x.GhiChu).HasMaxLength(255);
        });
        b.Entity<DotXetHuy>(e =>
        {
            e.ToTable("xet_huy_dotxethuy", t =>
            {
                t.HasCheckConstraint("xet_huy_dotxethuy_nam_xet_khong_am", "[nam_xet] >= 0");
            });
            e.Property(x => x.Ten).HasMaxLength(255);
            e.HasOne(x => x.ChiNhanh).WithMany().HasForeignKey(x => x.ChiNhanhId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Phong).WithMany().HasForeignKey(x => x.PhongId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.TenPhongKhoi).HasMaxLength(255);
            e.Property(x => x.TmTongSoXacDinh).HasMaxLength(100);
            e.Property(x => x.TmTongSoChinhLy).HasMaxLength(100);
            e.Property(x => x.TmThoiGian).HasMaxLength(200);
            e.Property(x => x.QdHoiDongSo).HasMaxLength(150);
            e.Property(x => x.NoiHop).HasMaxLength(255);
            e.Property(x => x.CanCuHop).HasMaxLength(500);
            e.Property(x => x.BieuQuyet).HasMaxLength(20);
            e.Property(x => x.ThamDinhSo).HasMaxLength(200);
            e.Property(x => x.QdHuySo).HasMaxLength(60);
            e.Property(x => x.QdHuyNguoiKy).HasMaxLength(200);
            e.Property(x => x.HuyNoi).HasMaxLength(255);
            e.Property(x => x.HuyPhuongPhap).HasMaxLength(255);
            e.Property(x => x.TrangThai).HasMaxLength(20);
            e.HasOne(x => x.NguoiLap).WithMany().HasForeignKey(x => x.NguoiLapId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<DongDanhMuc>(e =>
        {
            e.ToTable("xet_huy_dongdanhmuc", t =>
            {
                // không có ràng buộc riêng
            });
            e.HasOne(x => x.Dot).WithMany(x => x.DsDong).HasForeignKey(x => x.DotId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.HoSo).WithMany(x => x.DsDongXetHuy).HasForeignKey(x => x.HoSoId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.LyDo).HasMaxLength(20);
            e.HasOne(x => x.NguoiThem).WithMany().HasForeignKey(x => x.NguoiThemId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<ThanhVienHoiDong>(e =>
        {
            e.ToTable("xet_huy_thanhvienhoidong", t =>
            {
                // không có ràng buộc riêng
            });
            e.HasOne(x => x.Dot).WithMany(x => x.DsThanhVien).HasForeignKey(x => x.DotId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.HoTen).HasMaxLength(150);
            e.Property(x => x.ChucVu).HasMaxLength(255);
            e.Property(x => x.VaiTro).HasMaxLength(10);
            e.HasOne(x => x.NguoiDung).WithMany(x => x.DsHoiDongXetHuy).HasForeignKey(x => x.NguoiDungId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.NguoiGhi).WithMany().HasForeignKey(x => x.NguoiGhiId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.DotId, x.NguoiDungId }, "xet_huy_mot_tai_khoan_mot_thanh_vien").IsUnique().HasFilter("[con_hieu_luc] = 1 AND [nguoi_dung_id] IS NOT NULL");
        });
        b.Entity<YKienGiuLai>(e =>
        {
            e.ToTable("xet_huy_ykiengiulai", t =>
            {
                // không có ràng buộc riêng
            });
            e.HasOne(x => x.ThanhVien).WithMany(x => x.DsYKien).HasForeignKey(x => x.ThanhVienId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Dong).WithMany(x => x.DsYKien).HasForeignKey(x => x.DongId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.ThanhVienId, x.DongId }, "xet_huy_mot_y_kien_mot_dong").IsUnique();
        });
        b.Entity<TepDot>(e =>
        {
            e.ToTable("xet_huy_tepdot", t =>
            {
                // không có ràng buộc riêng
            });
            e.HasOne(x => x.Dot).WithMany(x => x.DsTep).HasForeignKey(x => x.DotId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.Loai).HasMaxLength(20);
            e.Property(x => x.Tep).HasMaxLength(100);
            e.Property(x => x.TenGoc).HasMaxLength(255);
            e.HasOne(x => x.NguoiTai).WithMany().HasForeignKey(x => x.NguoiTaiId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<DotKiemKe>(e =>
        {
            e.ToTable("kiem_ke_dotkiemke", t =>
            {
                // không có ràng buộc riêng
            });
            e.Property(x => x.Ten).HasMaxLength(255);
            e.Property(x => x.Loai).HasMaxLength(10);
            e.HasOne(x => x.PhamVi).WithMany().HasForeignKey(x => x.PhamViId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.CanCu).HasMaxLength(500);
            e.Property(x => x.TrangThai).HasMaxLength(20);
            e.HasOne(x => x.NguoiLap).WithMany().HasForeignKey(x => x.NguoiLapId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<HopKiemKe>(e =>
        {
            e.ToTable("kiem_ke_hopkiemke", t =>
            {
                // không có ràng buộc riêng
            });
            e.HasOne(x => x.Dot).WithMany(x => x.DsHop).HasForeignKey(x => x.DotId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Hop).WithMany().HasForeignKey(x => x.HopId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.ViTri).WithMany().HasForeignKey(x => x.ViTriId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.SaiViTri).HasMaxLength(255);
            e.Property(x => x.TinhTrang).HasMaxLength(500);
            e.HasOne(x => x.NguoiKiem).WithMany().HasForeignKey(x => x.NguoiKiemId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.DotId, x.HopId }, "mot_hop_mot_lan_moi_dot").IsUnique().HasFilter("[hop_id] IS NOT NULL");
            e.HasIndex(x => new { x.DotId, x.ViTriId }, "mot_tang_de_roi_mot_lan_moi_dot").IsUnique().HasFilter("[hop_id] IS NULL");
        });
        b.Entity<DongKiemKe>(e =>
        {
            e.ToTable("kiem_ke_dongkiemke", t =>
            {
                // không có ràng buộc riêng
            });
            e.HasOne(x => x.HopKiemKe).WithMany(x => x.DsDong).HasForeignKey(x => x.HopKiemKeId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.HoSo).WithMany().HasForeignKey(x => x.HoSoId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.MoTa).HasMaxLength(500);
            e.Property(x => x.KetQua).HasMaxLength(10);
            e.Property(x => x.GhiChu).HasMaxLength(500);
        });
        b.Entity<DotDieuChuyen>(e =>
        {
            e.ToTable("dieu_chuyen_dotdieuchuyen", t =>
            {
                // không có ràng buộc riêng
            });
            e.Property(x => x.Loai).HasMaxLength(10);
            e.Property(x => x.TruongHop).HasMaxLength(10);
            e.Property(x => x.CanCu).HasMaxLength(500);
            e.HasOne(x => x.TuDonVi).WithMany().HasForeignKey(x => x.TuDonViId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.DenDonVi).WithMany().HasForeignKey(x => x.DenDonViId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.TuHop).WithMany().HasForeignKey(x => x.TuHopId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.DenHop).WithMany().HasForeignKey(x => x.DenHopId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.NoiNhan).HasMaxLength(255);
            e.Property(x => x.TrangThai).HasMaxLength(20);
            e.HasOne(x => x.NguoiLap).WithMany().HasForeignKey(x => x.NguoiLapId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.NguoiXacNhan).WithMany().HasForeignKey(x => x.NguoiXacNhanId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.BanQuet).HasMaxLength(100);
        });
        b.Entity<DongDieuChuyen>(e =>
        {
            e.ToTable("dieu_chuyen_dongdieuchuyen", t =>
            {
                // không có ràng buộc riêng
            });
            e.HasOne(x => x.Dot).WithMany(x => x.DsDong).HasForeignKey(x => x.DotId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.HoSo).WithMany(x => x.DsDieuChuyen).HasForeignKey(x => x.HoSoId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.DonViCu).WithMany().HasForeignKey(x => x.DonViCuId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.HopCu).WithMany().HasForeignKey(x => x.HopCuId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.TrangThaiCu).HasMaxLength(20);
        });
        b.Entity<ThucHanhPhien>(e =>
        {
            e.ToTable("thuc_hanh_thuchanhphien", t =>
            {
                t.HasCheckConstraint("thuc_hanh_thuchanhphien_nguoi_dung_id_khong_am", "[nguoi_dung_id] >= 0");
            });
            e.HasIndex(x => x.NguoiDungId).IsUnique().HasFilter(null);
            e.Property(x => x.MaKichBan).HasMaxLength(40);
            e.Property(x => x.TenSchema).HasMaxLength(60);
        });
    }
}
