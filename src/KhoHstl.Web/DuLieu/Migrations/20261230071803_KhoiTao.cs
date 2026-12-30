using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KhoHstl.DuLieu.Migrations
{
    /// <inheritdoc />
    public partial class KhoiTao : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "dbo");

            migrationBuilder.CreateTable(
                name: "phien_dang_nhap",
                schema: "dbo",
                columns: table => new
                {
                    ma_bam = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    nguoi_dung_id = table.Column<long>(type: "bigint", nullable: true),
                    het_han = table.Column<DateTime>(type: "datetime2(6)", nullable: false),
                    du_lieu = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_phien_dang_nhap", x => x.ma_bam);
                });

            migrationBuilder.CreateTable(
                name: "tai_khoan_quyen",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ma = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    ten = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    nhom = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tai_khoan_quyen", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "tai_khoan_vaitro",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ma = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ten = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    mo_ta = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    nguon = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tai_khoan_vaitro", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "thuc_hanh_thuchanhphien",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    nguoi_dung_id = table.Column<int>(type: "int", nullable: false),
                    ma_kich_ban = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    ten_schema = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    bat_dau = table.Column<DateTime>(type: "datetime2(6)", nullable: false),
                    cap_nhat = table.Column<DateTime>(type: "datetime2(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_thuc_hanh_thuchanhphien", x => x.id);
                    table.CheckConstraint("thuc_hanh_thuchanhphien_nguoi_dung_id_khong_am", "[nguoi_dung_id] >= 0");
                });

            migrationBuilder.CreateTable(
                name: "to_chuc_donvi",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ma = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ten = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    loai = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    don_vi_cha_id = table.Column<long>(type: "bigint", nullable: true),
                    thu_tu = table.Column<int>(type: "int", nullable: false),
                    con_hieu_luc = table.Column<bool>(type: "bit", nullable: false),
                    ngay_tao = table.Column<DateTime>(type: "datetime2(6)", nullable: false),
                    ngay_cap_nhat = table.Column<DateTime>(type: "datetime2(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_to_chuc_donvi", x => x.id);
                    table.CheckConstraint("to_chuc_donvi_thu_tu_khong_am", "[thu_tu] >= 0");
                    table.ForeignKey(
                        name: "FK_to_chuc_donvi_to_chuc_donvi_don_vi_cha_id",
                        column: x => x.don_vi_cha_id,
                        principalSchema: "dbo",
                        principalTable: "to_chuc_donvi",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "tai_khoan_vaitro_quyen",
                schema: "dbo",
                columns: table => new
                {
                    vaitro_id = table.Column<long>(type: "bigint", nullable: false),
                    quyen_id = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tai_khoan_vaitro_quyen", x => new { x.vaitro_id, x.quyen_id });
                    table.ForeignKey(
                        name: "FK_tai_khoan_vaitro_quyen_tai_khoan_quyen_quyen_id",
                        column: x => x.quyen_id,
                        principalSchema: "dbo",
                        principalTable: "tai_khoan_quyen",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_tai_khoan_vaitro_quyen_tai_khoan_vaitro_vaitro_id",
                        column: x => x.vaitro_id,
                        principalSchema: "dbo",
                        principalTable: "tai_khoan_vaitro",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ho_so_phong",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    so = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ten = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    don_vi_id = table.Column<long>(type: "bigint", nullable: true),
                    con_su_dung = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ho_so_phong", x => x.id);
                    table.ForeignKey(
                        name: "FK_ho_so_phong_to_chuc_donvi_don_vi_id",
                        column: x => x.don_vi_id,
                        principalSchema: "dbo",
                        principalTable: "to_chuc_donvi",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "kho_vitri",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ma = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ten = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    loai = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    vi_tri_cha_id = table.Column<long>(type: "bigint", nullable: true),
                    kho_id = table.Column<long>(type: "bigint", nullable: true),
                    don_vi_quan_ly_id = table.Column<long>(type: "bigint", nullable: true),
                    ten_phong = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    suc_chua_hop = table.Column<int>(type: "int", nullable: true),
                    con_su_dung = table.Column<bool>(type: "bit", nullable: false),
                    ghi_chu = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    so_do = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ngay_tao = table.Column<DateTime>(type: "datetime2(6)", nullable: false),
                    ngay_cap_nhat = table.Column<DateTime>(type: "datetime2(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_kho_vitri", x => x.id);
                    table.CheckConstraint("kho_vitri_suc_chua_hop_khong_am", "[suc_chua_hop] >= 0");
                    table.ForeignKey(
                        name: "FK_kho_vitri_kho_vitri_kho_id",
                        column: x => x.kho_id,
                        principalSchema: "dbo",
                        principalTable: "kho_vitri",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_kho_vitri_kho_vitri_vi_tri_cha_id",
                        column: x => x.vi_tri_cha_id,
                        principalSchema: "dbo",
                        principalTable: "kho_vitri",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_kho_vitri_to_chuc_donvi_don_vi_quan_ly_id",
                        column: x => x.don_vi_quan_ly_id,
                        principalSchema: "dbo",
                        principalTable: "to_chuc_donvi",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "tai_khoan_nguoidung",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    password = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    last_login = table.Column<DateTime>(type: "datetime2(6)", nullable: true),
                    is_superuser = table.Column<bool>(type: "bit", nullable: false),
                    username = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    first_name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    last_name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    email = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: false),
                    is_staff = table.Column<bool>(type: "bit", nullable: false),
                    is_active = table.Column<bool>(type: "bit", nullable: false),
                    date_joined = table.Column<DateTime>(type: "datetime2(6)", nullable: false),
                    ho_ten = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    chuc_vu = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    don_vi_id = table.Column<long>(type: "bigint", nullable: true),
                    so_lan_dang_nhap_sai = table.Column<int>(type: "int", nullable: false),
                    khoa_den = table.Column<DateTime>(type: "datetime2(6)", nullable: true),
                    bat_buoc_doi_mat_khau = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tai_khoan_nguoidung", x => x.id);
                    table.CheckConstraint("tai_khoan_nguoidung_so_lan_dang_nhap_sai_khong_am", "[so_lan_dang_nhap_sai] >= 0");
                    table.ForeignKey(
                        name: "FK_tai_khoan_nguoidung_to_chuc_donvi_don_vi_id",
                        column: x => x.don_vi_id,
                        principalSchema: "dbo",
                        principalTable: "to_chuc_donvi",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "danh_muc_bangdanhmuc",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    so_quyet_dinh = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ngay_quyet_dinh = table.Column<DateOnly>(type: "date", nullable: false),
                    nguoi_ky = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    hieu_luc_tu = table.Column<DateOnly>(type: "date", nullable: false),
                    trich_yeu = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    thay_the_id = table.Column<long>(type: "bigint", nullable: true),
                    tep_quyet_dinh = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    nguoi_nhap_cuoi_id = table.Column<long>(type: "bigint", nullable: true),
                    nguoi_da_sua = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    trang_thai = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    nguoi_tao_id = table.Column<long>(type: "bigint", nullable: true),
                    ngay_tao = table.Column<DateTime>(type: "datetime2(6)", nullable: false),
                    nguoi_ghi_nhan_id = table.Column<long>(type: "bigint", nullable: true),
                    thoi_diem_ghi_nhan = table.Column<DateTime>(type: "datetime2(6)", nullable: true),
                    ds_nguoi_da_sua = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_danh_muc_bangdanhmuc", x => x.id);
                    table.ForeignKey(
                        name: "FK_danh_muc_bangdanhmuc_danh_muc_bangdanhmuc_thay_the_id",
                        column: x => x.thay_the_id,
                        principalSchema: "dbo",
                        principalTable: "danh_muc_bangdanhmuc",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_danh_muc_bangdanhmuc_tai_khoan_nguoidung_nguoi_ghi_nhan_id",
                        column: x => x.nguoi_ghi_nhan_id,
                        principalSchema: "dbo",
                        principalTable: "tai_khoan_nguoidung",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_danh_muc_bangdanhmuc_tai_khoan_nguoidung_nguoi_nhap_cuoi_id",
                        column: x => x.nguoi_nhap_cuoi_id,
                        principalSchema: "dbo",
                        principalTable: "tai_khoan_nguoidung",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_danh_muc_bangdanhmuc_tai_khoan_nguoidung_nguoi_tao_id",
                        column: x => x.nguoi_tao_id,
                        principalSchema: "dbo",
                        principalTable: "tai_khoan_nguoidung",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ho_so_dotnhapkho",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    nguoi_ban_giao_id = table.Column<long>(type: "bigint", nullable: false),
                    nguoi_nhan_id = table.Column<long>(type: "bigint", nullable: true),
                    tinh_trang = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    ghi_chu = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    trang_thai = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ngay_tao = table.Column<DateTime>(type: "datetime2(6)", nullable: false),
                    thoi_diem_nhap_kho = table.Column<DateTime>(type: "datetime2(6)", nullable: true),
                    ban_quet = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ho_so_dotnhapkho", x => x.id);
                    table.ForeignKey(
                        name: "FK_ho_so_dotnhapkho_tai_khoan_nguoidung_nguoi_ban_giao_id",
                        column: x => x.nguoi_ban_giao_id,
                        principalSchema: "dbo",
                        principalTable: "tai_khoan_nguoidung",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ho_so_dotnhapkho_tai_khoan_nguoidung_nguoi_nhan_id",
                        column: x => x.nguoi_nhan_id,
                        principalSchema: "dbo",
                        principalTable: "tai_khoan_nguoidung",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ho_so_dotnopluu",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    don_vi_id = table.Column<long>(type: "bigint", nullable: false),
                    can_cu = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    ghi_chu = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    trang_thai = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    nguoi_lap_id = table.Column<long>(type: "bigint", nullable: true),
                    ngay_tao = table.Column<DateTime>(type: "datetime2(6)", nullable: false),
                    nguoi_gui_id = table.Column<long>(type: "bigint", nullable: true),
                    thoi_diem_gui = table.Column<DateTime>(type: "datetime2(6)", nullable: true),
                    ly_do_tra_lai = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    nguoi_tiep_nhan_id = table.Column<long>(type: "bigint", nullable: true),
                    thoi_diem_tiep_nhan = table.Column<DateTime>(type: "datetime2(6)", nullable: true),
                    nguoi_kiem_soat_id = table.Column<long>(type: "bigint", nullable: true),
                    thoi_diem_kiem_soat = table.Column<DateTime>(type: "datetime2(6)", nullable: true),
                    nguoi_duyet_id = table.Column<long>(type: "bigint", nullable: true),
                    thoi_diem_duyet = table.Column<DateTime>(type: "datetime2(6)", nullable: true),
                    ban_quet = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ho_so_dotnopluu", x => x.id);
                    table.ForeignKey(
                        name: "FK_ho_so_dotnopluu_tai_khoan_nguoidung_nguoi_duyet_id",
                        column: x => x.nguoi_duyet_id,
                        principalSchema: "dbo",
                        principalTable: "tai_khoan_nguoidung",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ho_so_dotnopluu_tai_khoan_nguoidung_nguoi_gui_id",
                        column: x => x.nguoi_gui_id,
                        principalSchema: "dbo",
                        principalTable: "tai_khoan_nguoidung",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ho_so_dotnopluu_tai_khoan_nguoidung_nguoi_kiem_soat_id",
                        column: x => x.nguoi_kiem_soat_id,
                        principalSchema: "dbo",
                        principalTable: "tai_khoan_nguoidung",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ho_so_dotnopluu_tai_khoan_nguoidung_nguoi_lap_id",
                        column: x => x.nguoi_lap_id,
                        principalSchema: "dbo",
                        principalTable: "tai_khoan_nguoidung",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ho_so_dotnopluu_tai_khoan_nguoidung_nguoi_tiep_nhan_id",
                        column: x => x.nguoi_tiep_nhan_id,
                        principalSchema: "dbo",
                        principalTable: "tai_khoan_nguoidung",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ho_so_dotnopluu_to_chuc_donvi_don_vi_id",
                        column: x => x.don_vi_id,
                        principalSchema: "dbo",
                        principalTable: "to_chuc_donvi",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "khai_thac_phieuyeucau",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    nguoi_lap_id = table.Column<long>(type: "bigint", nullable: true),
                    khong_dang_nhap = table.Column<bool>(type: "bit", nullable: false),
                    so_dien_thoai = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ip_lap = table.Column<string>(type: "nvarchar(39)", maxLength: 39, nullable: true),
                    nguoi_su_dung_id = table.Column<long>(type: "bigint", nullable: true),
                    ho_ten = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    chuc_vu = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    don_vi_id = table.Column<long>(type: "bigint", nullable: true),
                    ben_ngoai = table.Column<bool>(type: "bit", nullable: false),
                    co_quan = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    giay_gioi_thieu = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    giay_to_tuy_than = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    hinh_thuc = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    muc_dich = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    noi_dung = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    so_luong = table.Column<int>(type: "int", nullable: false),
                    han_tra = table.Column<DateOnly>(type: "date", nullable: true),
                    ghi_chu = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    da_duyet_van_ban = table.Column<bool>(type: "bit", nullable: false),
                    van_ban_de_nghi = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    so_van_ban = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    trang_thai = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ngay_tao = table.Column<DateTime>(type: "datetime2(6)", nullable: false),
                    thoi_diem_gui = table.Column<DateTime>(type: "datetime2(6)", nullable: true),
                    nguoi_kiem_tra_id = table.Column<long>(type: "bigint", nullable: true),
                    thoi_diem_kiem_tra = table.Column<DateTime>(type: "datetime2(6)", nullable: true),
                    nguoi_duyet_id = table.Column<long>(type: "bigint", nullable: true),
                    thoi_diem_duyet = table.Column<DateTime>(type: "datetime2(6)", nullable: true),
                    y_kien = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ban_quet = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_khai_thac_phieuyeucau", x => x.id);
                    table.CheckConstraint("khai_thac_phieuyeucau_so_luong_khong_am", "[so_luong] >= 0");
                    table.CheckConstraint("phieu_co_nguoi_lap_hoac_khong_dang_nhap", "[nguoi_lap_id] IS NOT NULL OR [khong_dang_nhap] = 1");
                    table.ForeignKey(
                        name: "FK_khai_thac_phieuyeucau_tai_khoan_nguoidung_nguoi_duyet_id",
                        column: x => x.nguoi_duyet_id,
                        principalSchema: "dbo",
                        principalTable: "tai_khoan_nguoidung",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_khai_thac_phieuyeucau_tai_khoan_nguoidung_nguoi_kiem_tra_id",
                        column: x => x.nguoi_kiem_tra_id,
                        principalSchema: "dbo",
                        principalTable: "tai_khoan_nguoidung",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_khai_thac_phieuyeucau_tai_khoan_nguoidung_nguoi_lap_id",
                        column: x => x.nguoi_lap_id,
                        principalSchema: "dbo",
                        principalTable: "tai_khoan_nguoidung",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_khai_thac_phieuyeucau_tai_khoan_nguoidung_nguoi_su_dung_id",
                        column: x => x.nguoi_su_dung_id,
                        principalSchema: "dbo",
                        principalTable: "tai_khoan_nguoidung",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_khai_thac_phieuyeucau_to_chuc_donvi_don_vi_id",
                        column: x => x.don_vi_id,
                        principalSchema: "dbo",
                        principalTable: "to_chuc_donvi",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "kho_hop",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ma = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    loai = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: false),
                    vi_tri_id = table.Column<long>(type: "bigint", nullable: false),
                    don_vi_id = table.Column<long>(type: "bigint", nullable: false),
                    tu_ho_so = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    den_ho_so = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    ghi_chu = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    con_su_dung = table.Column<bool>(type: "bit", nullable: false),
                    nguoi_tao_id = table.Column<long>(type: "bigint", nullable: true),
                    ngay_tao = table.Column<DateTime>(type: "datetime2(6)", nullable: false),
                    ngay_cap_nhat = table.Column<DateTime>(type: "datetime2(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_kho_hop", x => x.id);
                    table.ForeignKey(
                        name: "FK_kho_hop_kho_vitri_vi_tri_id",
                        column: x => x.vi_tri_id,
                        principalSchema: "dbo",
                        principalTable: "kho_vitri",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_kho_hop_tai_khoan_nguoidung_nguoi_tao_id",
                        column: x => x.nguoi_tao_id,
                        principalSchema: "dbo",
                        principalTable: "tai_khoan_nguoidung",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_kho_hop_to_chuc_donvi_don_vi_id",
                        column: x => x.don_vi_id,
                        principalSchema: "dbo",
                        principalTable: "to_chuc_donvi",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "kho_sobangiaochiakhoa",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    kho_id = table.Column<long>(type: "bigint", nullable: false),
                    thoi_gian = table.Column<DateTime>(type: "datetime2(6)", nullable: false),
                    loai = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ly_do = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    nguoi_quan_ly_kho = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    nguoi_giu_du_phong = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    dia_chi_gui = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    ghi_chu = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    nguoi_ghi_id = table.Column<long>(type: "bigint", nullable: false),
                    thoi_diem_ghi = table.Column<DateTime>(type: "datetime2(6)", nullable: false),
                    nguoi_nhan_id = table.Column<long>(type: "bigint", nullable: true),
                    thoi_diem_xac_nhan = table.Column<DateTime>(type: "datetime2(6)", nullable: true),
                    ma_xac_minh = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_kho_sobangiaochiakhoa", x => x.id);
                    table.ForeignKey(
                        name: "FK_kho_sobangiaochiakhoa_kho_vitri_kho_id",
                        column: x => x.kho_id,
                        principalSchema: "dbo",
                        principalTable: "kho_vitri",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_kho_sobangiaochiakhoa_tai_khoan_nguoidung_nguoi_ghi_id",
                        column: x => x.nguoi_ghi_id,
                        principalSchema: "dbo",
                        principalTable: "tai_khoan_nguoidung",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_kho_sobangiaochiakhoa_tai_khoan_nguoidung_nguoi_nhan_id",
                        column: x => x.nguoi_nhan_id,
                        principalSchema: "dbo",
                        principalTable: "tai_khoan_nguoidung",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "kho_soravaokho",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    kho_id = table.Column<long>(type: "bigint", nullable: false),
                    ngay = table.Column<DateOnly>(type: "date", nullable: false),
                    gio_vao = table.Column<TimeOnly>(type: "time(6)", nullable: false),
                    gio_ra = table.Column<TimeOnly>(type: "time(6)", nullable: true),
                    muc_dich = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    ho_ten = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    ghi_chu = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    nguoi_ghi_id = table.Column<long>(type: "bigint", nullable: false),
                    thoi_diem_ghi = table.Column<DateTime>(type: "datetime2(6)", nullable: false),
                    trang_thai = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    nguoi_duyet_id = table.Column<long>(type: "bigint", nullable: true),
                    lanh_dao_duyet = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    thoi_diem_duyet = table.Column<DateTime>(type: "datetime2(6)", nullable: true),
                    ly_do_tu_choi = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    ma_xac_minh = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_kho_soravaokho", x => x.id);
                    table.ForeignKey(
                        name: "FK_kho_soravaokho_kho_vitri_kho_id",
                        column: x => x.kho_id,
                        principalSchema: "dbo",
                        principalTable: "kho_vitri",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_kho_soravaokho_tai_khoan_nguoidung_nguoi_duyet_id",
                        column: x => x.nguoi_duyet_id,
                        principalSchema: "dbo",
                        principalTable: "tai_khoan_nguoidung",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_kho_soravaokho_tai_khoan_nguoidung_nguoi_ghi_id",
                        column: x => x.nguoi_ghi_id,
                        principalSchema: "dbo",
                        principalTable: "tai_khoan_nguoidung",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "kiem_ke_dotkiemke",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ten = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    loai = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    pham_vi_id = table.Column<long>(type: "bigint", nullable: false),
                    can_cu = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    thanh_phan = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ket_luan = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    trang_thai = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ly_do_dung = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    nguoi_lap_id = table.Column<long>(type: "bigint", nullable: false),
                    ngay_tao = table.Column<DateTime>(type: "datetime2(6)", nullable: false),
                    ngay_ket_thuc = table.Column<DateTime>(type: "datetime2(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_kiem_ke_dotkiemke", x => x.id);
                    table.ForeignKey(
                        name: "FK_kiem_ke_dotkiemke_kho_vitri_pham_vi_id",
                        column: x => x.pham_vi_id,
                        principalSchema: "dbo",
                        principalTable: "kho_vitri",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_kiem_ke_dotkiemke_tai_khoan_nguoidung_nguoi_lap_id",
                        column: x => x.nguoi_lap_id,
                        principalSchema: "dbo",
                        principalTable: "tai_khoan_nguoidung",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "nhat_ky_nhatkyhethong",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    thoi_gian = table.Column<DateTime>(type: "datetime2(6)", nullable: false),
                    nguoi_dung_id = table.Column<long>(type: "bigint", nullable: true),
                    ten_dang_nhap = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    dia_chi_ip = table.Column<string>(type: "nvarchar(39)", maxLength: 39, nullable: true),
                    hanh_dong = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    doi_tuong = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    doi_tuong_id = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    mo_ta = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    du_lieu_truoc = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    du_lieu_sau = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    hash_truoc = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    hash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_nhat_ky_nhatkyhethong", x => x.id);
                    table.ForeignKey(
                        name: "FK_nhat_ky_nhatkyhethong_tai_khoan_nguoidung_nguoi_dung_id",
                        column: x => x.nguoi_dung_id,
                        principalSchema: "dbo",
                        principalTable: "tai_khoan_nguoidung",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "tai_khoan_phancong",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    nguoi_dung_id = table.Column<long>(type: "bigint", nullable: false),
                    vai_tro_id = table.Column<long>(type: "bigint", nullable: false),
                    don_vi_pham_vi_id = table.Column<long>(type: "bigint", nullable: true),
                    bao_gom_don_vi_con = table.Column<bool>(type: "bit", nullable: false),
                    tu_ngay = table.Column<DateOnly>(type: "date", nullable: false),
                    den_ngay = table.Column<DateOnly>(type: "date", nullable: true),
                    van_ban_phan_cong = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    nguoi_tao_id = table.Column<long>(type: "bigint", nullable: true),
                    ngay_tao = table.Column<DateTime>(type: "datetime2(6)", nullable: false),
                    thoi_diem_ket_thuc = table.Column<DateTime>(type: "datetime2(6)", nullable: true),
                    nguoi_ket_thuc_id = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tai_khoan_phancong", x => x.id);
                    table.ForeignKey(
                        name: "FK_tai_khoan_phancong_tai_khoan_nguoidung_nguoi_dung_id",
                        column: x => x.nguoi_dung_id,
                        principalSchema: "dbo",
                        principalTable: "tai_khoan_nguoidung",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_tai_khoan_phancong_tai_khoan_nguoidung_nguoi_ket_thuc_id",
                        column: x => x.nguoi_ket_thuc_id,
                        principalSchema: "dbo",
                        principalTable: "tai_khoan_nguoidung",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_tai_khoan_phancong_tai_khoan_nguoidung_nguoi_tao_id",
                        column: x => x.nguoi_tao_id,
                        principalSchema: "dbo",
                        principalTable: "tai_khoan_nguoidung",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_tai_khoan_phancong_tai_khoan_vaitro_vai_tro_id",
                        column: x => x.vai_tro_id,
                        principalSchema: "dbo",
                        principalTable: "tai_khoan_vaitro",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_tai_khoan_phancong_to_chuc_donvi_don_vi_pham_vi_id",
                        column: x => x.don_vi_pham_vi_id,
                        principalSchema: "dbo",
                        principalTable: "to_chuc_donvi",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "xet_huy_dotxethuy",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ten = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    nam_xet = table.Column<int>(type: "int", nullable: false),
                    chi_nhanh_id = table.Column<long>(type: "bigint", nullable: true),
                    phong_id = table.Column<long>(type: "bigint", nullable: true),
                    ten_phong_khoi = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    thuoc_doi_tuong_tham_dinh = table.Column<bool>(type: "bit", nullable: false),
                    tm_hinh_thanh = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    tm_tong_so_xac_dinh = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    tm_tong_so_chinh_ly = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    tm_thoi_gian = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    tm_nhom_het_han = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    tm_nhom_trung_lap = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    tm_nhom_khac = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    qd_hoi_dong_so = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    ngay_hop = table.Column<DateTime>(type: "datetime2(6)", nullable: true),
                    noi_hop = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    can_cu_hop = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    y_kien_hop = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    bieu_quyet = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    tong_hop_luc = table.Column<DateTime>(type: "datetime2(6)", nullable: true),
                    tham_dinh_so = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    qd_huy_so = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    qd_huy_ngay = table.Column<DateOnly>(type: "date", nullable: true),
                    qd_huy_nguoi_ky = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ban_giao_ngay = table.Column<DateOnly>(type: "date", nullable: true),
                    ban_giao_ben_giao = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ban_giao_ben_nhan = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    huy_ngay = table.Column<DateOnly>(type: "date", nullable: true),
                    huy_noi = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    huy_phuong_phap = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    huy_thanh_phan = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    trang_thai = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ly_do_dung = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    nguoi_lap_id = table.Column<long>(type: "bigint", nullable: false),
                    ngay_tao = table.Column<DateTime>(type: "datetime2(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_xet_huy_dotxethuy", x => x.id);
                    table.CheckConstraint("xet_huy_dotxethuy_nam_xet_khong_am", "[nam_xet] >= 0");
                    table.ForeignKey(
                        name: "FK_xet_huy_dotxethuy_ho_so_phong_phong_id",
                        column: x => x.phong_id,
                        principalSchema: "dbo",
                        principalTable: "ho_so_phong",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_xet_huy_dotxethuy_tai_khoan_nguoidung_nguoi_lap_id",
                        column: x => x.nguoi_lap_id,
                        principalSchema: "dbo",
                        principalTable: "tai_khoan_nguoidung",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_xet_huy_dotxethuy_to_chuc_donvi_chi_nhanh_id",
                        column: x => x.chi_nhanh_id,
                        principalSchema: "dbo",
                        principalTable: "to_chuc_donvi",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "danh_muc_nhomhoso",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    bang_id = table.Column<long>(type: "bigint", nullable: false),
                    ten = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    thu_tu = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_danh_muc_nhomhoso", x => x.id);
                    table.CheckConstraint("danh_muc_nhomhoso_thu_tu_khong_am", "[thu_tu] >= 0");
                    table.ForeignKey(
                        name: "FK_danh_muc_nhomhoso_danh_muc_bangdanhmuc_bang_id",
                        column: x => x.bang_id,
                        principalSchema: "dbo",
                        principalTable: "danh_muc_bangdanhmuc",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "khai_thac_giaonhan",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    phieu_id = table.Column<long>(type: "bigint", nullable: false),
                    nguoi_giao_id = table.Column<long>(type: "bigint", nullable: false),
                    thoi_gian_giao = table.Column<DateTime>(type: "datetime2(6)", nullable: false),
                    so_luong = table.Column<int>(type: "int", nullable: false),
                    nguoi_ky_ban_sao = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ghi_chu = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    nguoi_tra = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    chuc_vu_tra = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    thoi_gian_tra = table.Column<DateTime>(type: "datetime2(6)", nullable: true),
                    tinh_trang_tra = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    nguoi_nhan_lai_id = table.Column<long>(type: "bigint", nullable: true),
                    ban_quet = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_khai_thac_giaonhan", x => x.id);
                    table.CheckConstraint("khai_thac_giaonhan_so_luong_khong_am", "[so_luong] >= 0");
                    table.ForeignKey(
                        name: "FK_khai_thac_giaonhan_khai_thac_phieuyeucau_phieu_id",
                        column: x => x.phieu_id,
                        principalSchema: "dbo",
                        principalTable: "khai_thac_phieuyeucau",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_khai_thac_giaonhan_tai_khoan_nguoidung_nguoi_giao_id",
                        column: x => x.nguoi_giao_id,
                        principalSchema: "dbo",
                        principalTable: "tai_khoan_nguoidung",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_khai_thac_giaonhan_tai_khoan_nguoidung_nguoi_nhan_lai_id",
                        column: x => x.nguoi_nhan_lai_id,
                        principalSchema: "dbo",
                        principalTable: "tai_khoan_nguoidung",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "dieu_chuyen_dotdieuchuyen",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    loai = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    truong_hop = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    can_cu = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    tu_don_vi_id = table.Column<long>(type: "bigint", nullable: true),
                    den_don_vi_id = table.Column<long>(type: "bigint", nullable: true),
                    tu_hop_id = table.Column<long>(type: "bigint", nullable: true),
                    den_hop_id = table.Column<long>(type: "bigint", nullable: true),
                    noi_nhan = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    ghi_chu = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    trang_thai = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    nguoi_lap_id = table.Column<long>(type: "bigint", nullable: false),
                    ngay_tao = table.Column<DateTime>(type: "datetime2(6)", nullable: false),
                    nguoi_xac_nhan_id = table.Column<long>(type: "bigint", nullable: true),
                    thoi_diem_xac_nhan = table.Column<DateTime>(type: "datetime2(6)", nullable: true),
                    ly_do = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ban_quet = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_dieu_chuyen_dotdieuchuyen", x => x.id);
                    table.ForeignKey(
                        name: "FK_dieu_chuyen_dotdieuchuyen_kho_hop_den_hop_id",
                        column: x => x.den_hop_id,
                        principalSchema: "dbo",
                        principalTable: "kho_hop",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_dieu_chuyen_dotdieuchuyen_kho_hop_tu_hop_id",
                        column: x => x.tu_hop_id,
                        principalSchema: "dbo",
                        principalTable: "kho_hop",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_dieu_chuyen_dotdieuchuyen_tai_khoan_nguoidung_nguoi_lap_id",
                        column: x => x.nguoi_lap_id,
                        principalSchema: "dbo",
                        principalTable: "tai_khoan_nguoidung",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_dieu_chuyen_dotdieuchuyen_tai_khoan_nguoidung_nguoi_xac_nhan_id",
                        column: x => x.nguoi_xac_nhan_id,
                        principalSchema: "dbo",
                        principalTable: "tai_khoan_nguoidung",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_dieu_chuyen_dotdieuchuyen_to_chuc_donvi_den_don_vi_id",
                        column: x => x.den_don_vi_id,
                        principalSchema: "dbo",
                        principalTable: "to_chuc_donvi",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_dieu_chuyen_dotdieuchuyen_to_chuc_donvi_tu_don_vi_id",
                        column: x => x.tu_don_vi_id,
                        principalSchema: "dbo",
                        principalTable: "to_chuc_donvi",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "kho_dichuyenhop",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    hop_id = table.Column<long>(type: "bigint", nullable: false),
                    tu_vi_tri_id = table.Column<long>(type: "bigint", nullable: true),
                    den_vi_tri_id = table.Column<long>(type: "bigint", nullable: false),
                    ly_do = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    nguoi_thuc_hien_id = table.Column<long>(type: "bigint", nullable: false),
                    thoi_diem = table.Column<DateTime>(type: "datetime2(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_kho_dichuyenhop", x => x.id);
                    table.ForeignKey(
                        name: "FK_kho_dichuyenhop_kho_hop_hop_id",
                        column: x => x.hop_id,
                        principalSchema: "dbo",
                        principalTable: "kho_hop",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_kho_dichuyenhop_kho_vitri_den_vi_tri_id",
                        column: x => x.den_vi_tri_id,
                        principalSchema: "dbo",
                        principalTable: "kho_vitri",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_kho_dichuyenhop_kho_vitri_tu_vi_tri_id",
                        column: x => x.tu_vi_tri_id,
                        principalSchema: "dbo",
                        principalTable: "kho_vitri",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_kho_dichuyenhop_tai_khoan_nguoidung_nguoi_thuc_hien_id",
                        column: x => x.nguoi_thuc_hien_id,
                        principalSchema: "dbo",
                        principalTable: "tai_khoan_nguoidung",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "kiem_ke_hopkiemke",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    dot_id = table.Column<long>(type: "bigint", nullable: false),
                    hop_id = table.Column<long>(type: "bigint", nullable: true),
                    vi_tri_id = table.Column<long>(type: "bigint", nullable: false),
                    da_kiem = table.Column<bool>(type: "bit", nullable: false),
                    khong_tim_thay = table.Column<bool>(type: "bit", nullable: false),
                    sai_vi_tri = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    tinh_trang = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    nguoi_kiem_id = table.Column<long>(type: "bigint", nullable: true),
                    thoi_diem = table.Column<DateTime>(type: "datetime2(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_kiem_ke_hopkiemke", x => x.id);
                    table.ForeignKey(
                        name: "FK_kiem_ke_hopkiemke_kho_hop_hop_id",
                        column: x => x.hop_id,
                        principalSchema: "dbo",
                        principalTable: "kho_hop",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_kiem_ke_hopkiemke_kho_vitri_vi_tri_id",
                        column: x => x.vi_tri_id,
                        principalSchema: "dbo",
                        principalTable: "kho_vitri",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_kiem_ke_hopkiemke_kiem_ke_dotkiemke_dot_id",
                        column: x => x.dot_id,
                        principalSchema: "dbo",
                        principalTable: "kiem_ke_dotkiemke",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_kiem_ke_hopkiemke_tai_khoan_nguoidung_nguoi_kiem_id",
                        column: x => x.nguoi_kiem_id,
                        principalSchema: "dbo",
                        principalTable: "tai_khoan_nguoidung",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "xet_huy_tepdot",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    dot_id = table.Column<long>(type: "bigint", nullable: false),
                    loai = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    tep = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ten_goc = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    nguoi_tai_id = table.Column<long>(type: "bigint", nullable: false),
                    thoi_diem = table.Column<DateTime>(type: "datetime2(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_xet_huy_tepdot", x => x.id);
                    table.ForeignKey(
                        name: "FK_xet_huy_tepdot_tai_khoan_nguoidung_nguoi_tai_id",
                        column: x => x.nguoi_tai_id,
                        principalSchema: "dbo",
                        principalTable: "tai_khoan_nguoidung",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_xet_huy_tepdot_xet_huy_dotxethuy_dot_id",
                        column: x => x.dot_id,
                        principalSchema: "dbo",
                        principalTable: "xet_huy_dotxethuy",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "xet_huy_thanhvienhoidong",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    dot_id = table.Column<long>(type: "bigint", nullable: false),
                    ho_ten = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    chuc_vu = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    vai_tro = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    nguoi_dung_id = table.Column<long>(type: "bigint", nullable: true),
                    y_kien_chung = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    gui_luc = table.Column<DateTime>(type: "datetime2(6)", nullable: true),
                    nguoi_ghi_id = table.Column<long>(type: "bigint", nullable: true),
                    con_hieu_luc = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_xet_huy_thanhvienhoidong", x => x.id);
                    table.ForeignKey(
                        name: "FK_xet_huy_thanhvienhoidong_tai_khoan_nguoidung_nguoi_dung_id",
                        column: x => x.nguoi_dung_id,
                        principalSchema: "dbo",
                        principalTable: "tai_khoan_nguoidung",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_xet_huy_thanhvienhoidong_tai_khoan_nguoidung_nguoi_ghi_id",
                        column: x => x.nguoi_ghi_id,
                        principalSchema: "dbo",
                        principalTable: "tai_khoan_nguoidung",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_xet_huy_thanhvienhoidong_xet_huy_dotxethuy_dot_id",
                        column: x => x.dot_id,
                        principalSchema: "dbo",
                        principalTable: "xet_huy_dotxethuy",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "danh_muc_loaihoso",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    bang_id = table.Column<long>(type: "bigint", nullable: false),
                    nhom_id = table.Column<long>(type: "bigint", nullable: false),
                    stt = table.Column<int>(type: "int", nullable: false),
                    ma = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ten = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    loai_thoi_han = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    so_nam = table.Column<int>(type: "int", nullable: true),
                    thoi_han_nguyen_van = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    ghi_chu = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_danh_muc_loaihoso", x => x.id);
                    table.CheckConstraint("danh_muc_loaihoso_so_nam_khong_am", "[so_nam] >= 0");
                    table.CheckConstraint("danh_muc_loaihoso_stt_khong_am", "[stt] >= 0");
                    table.CheckConstraint("so_nam_khop_loai_thoi_han", "([loai_thoi_han] = 'SO_NAM' AND [so_nam] IS NOT NULL) OR ([loai_thoi_han] <> 'SO_NAM' AND [so_nam] IS NULL)");
                    table.ForeignKey(
                        name: "FK_danh_muc_loaihoso_danh_muc_bangdanhmuc_bang_id",
                        column: x => x.bang_id,
                        principalSchema: "dbo",
                        principalTable: "danh_muc_bangdanhmuc",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_danh_muc_loaihoso_danh_muc_nhomhoso_nhom_id",
                        column: x => x.nhom_id,
                        principalSchema: "dbo",
                        principalTable: "danh_muc_nhomhoso",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "khai_thac_bienbanhuhong",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    giao_nhan_id = table.Column<long>(type: "bigint", nullable: false),
                    loai = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    ho_ten = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    chuc_vu = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    dia_chi = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    don_vi_cong_tac = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    ngay = table.Column<DateOnly>(type: "date", nullable: false),
                    nguoi_lap_id = table.Column<long>(type: "bigint", nullable: false),
                    ngay_tao = table.Column<DateTime>(type: "datetime2(6)", nullable: false),
                    ban_quet = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_khai_thac_bienbanhuhong", x => x.id);
                    table.ForeignKey(
                        name: "FK_khai_thac_bienbanhuhong_khai_thac_giaonhan_giao_nhan_id",
                        column: x => x.giao_nhan_id,
                        principalSchema: "dbo",
                        principalTable: "khai_thac_giaonhan",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_khai_thac_bienbanhuhong_tai_khoan_nguoidung_nguoi_lap_id",
                        column: x => x.nguoi_lap_id,
                        principalSchema: "dbo",
                        principalTable: "tai_khoan_nguoidung",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ho_so_hoso",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    don_vi_id = table.Column<long>(type: "bigint", nullable: false),
                    ma = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    loai_ho_so_id = table.Column<long>(type: "bigint", nullable: true),
                    tieu_de = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ngay_mo = table.Column<DateOnly>(type: "date", nullable: true),
                    thoi_gian_bat_dau = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    thoi_gian_ket_thuc = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    nam_ket_thuc = table.Column<int>(type: "int", nullable: true),
                    hinh_thuc = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    so_to_trang = table.Column<int>(type: "int", nullable: true),
                    tap_so = table.Column<int>(type: "int", nullable: true),
                    tong_so_tap = table.Column<int>(type: "int", nullable: true),
                    ghi_chu = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    thoi_han_loai = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    thoi_han_so_nam = table.Column<int>(type: "int", nullable: true),
                    thoi_han_hien_thi = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    thoi_han_can_cu = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    phong_id = table.Column<long>(type: "bigint", nullable: true),
                    so_quan_ly = table.Column<int>(type: "int", nullable: true),
                    ho_so_so = table.Column<int>(type: "int", nullable: true),
                    trang_thai = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    nguon = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    dot_nop_luu_id = table.Column<long>(type: "bigint", nullable: true),
                    dot_nhap_kho_id = table.Column<long>(type: "bigint", nullable: true),
                    hop_id = table.Column<long>(type: "bigint", nullable: true),
                    vi_tri_id = table.Column<long>(type: "bigint", nullable: true),
                    so_cu_thoi_gian = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    so_cu_ngay_ket_thuc = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    so_cu_vi_tri = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    so_cu_ngay_nhap = table.Column<DateOnly>(type: "date", nullable: true),
                    so_cu_nguon = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    tim_kiem = table.Column<string>(type: "nvarchar(max)", nullable: false, collation: "Latin1_General_100_BIN2"),
                    tim_kiem_cong_khai = table.Column<string>(type: "nvarchar(max)", nullable: false, collation: "Latin1_General_100_BIN2"),
                    ngay_bat_dau_tim = table.Column<DateOnly>(type: "date", nullable: true),
                    ngay_ket_thuc_tim = table.Column<DateOnly>(type: "date", nullable: true),
                    can_ra_soat = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    nguoi_tao_id = table.Column<long>(type: "bigint", nullable: true),
                    ngay_tao = table.Column<DateTime>(type: "datetime2(6)", nullable: false),
                    ngay_cap_nhat = table.Column<DateTime>(type: "datetime2(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ho_so_hoso", x => x.id);
                    table.CheckConstraint("ho_so_hoso_ho_so_so_khong_am", "[ho_so_so] >= 0");
                    table.CheckConstraint("ho_so_hoso_nam_ket_thuc_khong_am", "[nam_ket_thuc] >= 0");
                    table.CheckConstraint("ho_so_hoso_so_quan_ly_khong_am", "[so_quan_ly] >= 0");
                    table.CheckConstraint("ho_so_hoso_so_to_trang_khong_am", "[so_to_trang] >= 0");
                    table.CheckConstraint("ho_so_hoso_tap_so_khong_am", "[tap_so] >= 0");
                    table.CheckConstraint("ho_so_hoso_thoi_han_so_nam_khong_am", "[thoi_han_so_nam] >= 0");
                    table.CheckConstraint("ho_so_hoso_tong_so_tap_khong_am", "[tong_so_tap] >= 0");
                    table.CheckConstraint("khong_vua_trong_hop_vua_de_roi", "[hop_id] IS NULL OR [vi_tri_id] IS NULL");
                    table.CheckConstraint("trong_kho_phai_co_noi_dat", "[trang_thai] <> 'TRONG_KHO' OR [hop_id] IS NOT NULL OR [vi_tri_id] IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_ho_so_hoso_danh_muc_loaihoso_loai_ho_so_id",
                        column: x => x.loai_ho_so_id,
                        principalSchema: "dbo",
                        principalTable: "danh_muc_loaihoso",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ho_so_hoso_ho_so_dotnhapkho_dot_nhap_kho_id",
                        column: x => x.dot_nhap_kho_id,
                        principalSchema: "dbo",
                        principalTable: "ho_so_dotnhapkho",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ho_so_hoso_ho_so_dotnopluu_dot_nop_luu_id",
                        column: x => x.dot_nop_luu_id,
                        principalSchema: "dbo",
                        principalTable: "ho_so_dotnopluu",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ho_so_hoso_ho_so_phong_phong_id",
                        column: x => x.phong_id,
                        principalSchema: "dbo",
                        principalTable: "ho_so_phong",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ho_so_hoso_kho_hop_hop_id",
                        column: x => x.hop_id,
                        principalSchema: "dbo",
                        principalTable: "kho_hop",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ho_so_hoso_kho_vitri_vi_tri_id",
                        column: x => x.vi_tri_id,
                        principalSchema: "dbo",
                        principalTable: "kho_vitri",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ho_so_hoso_tai_khoan_nguoidung_nguoi_tao_id",
                        column: x => x.nguoi_tao_id,
                        principalSchema: "dbo",
                        principalTable: "tai_khoan_nguoidung",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ho_so_hoso_to_chuc_donvi_don_vi_id",
                        column: x => x.don_vi_id,
                        principalSchema: "dbo",
                        principalTable: "to_chuc_donvi",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "khai_thac_dongbienban",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    bien_ban_id = table.Column<long>(type: "bigint", nullable: false),
                    so_ky_hieu = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    trich_yeu = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    so_trang = table.Column<int>(type: "int", nullable: true),
                    ghi_chu = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_khai_thac_dongbienban", x => x.id);
                    table.CheckConstraint("khai_thac_dongbienban_so_trang_khong_am", "[so_trang] >= 0");
                    table.ForeignKey(
                        name: "FK_khai_thac_dongbienban_khai_thac_bienbanhuhong_bien_ban_id",
                        column: x => x.bien_ban_id,
                        principalSchema: "dbo",
                        principalTable: "khai_thac_bienbanhuhong",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "dieu_chuyen_dongdieuchuyen",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    dot_id = table.Column<long>(type: "bigint", nullable: false),
                    ho_so_id = table.Column<long>(type: "bigint", nullable: false),
                    don_vi_cu_id = table.Column<long>(type: "bigint", nullable: false),
                    hop_cu_id = table.Column<long>(type: "bigint", nullable: true),
                    trang_thai_cu = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    con_trong_dot = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_dieu_chuyen_dongdieuchuyen", x => x.id);
                    table.ForeignKey(
                        name: "FK_dieu_chuyen_dongdieuchuyen_dieu_chuyen_dotdieuchuyen_dot_id",
                        column: x => x.dot_id,
                        principalSchema: "dbo",
                        principalTable: "dieu_chuyen_dotdieuchuyen",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_dieu_chuyen_dongdieuchuyen_ho_so_hoso_ho_so_id",
                        column: x => x.ho_so_id,
                        principalSchema: "dbo",
                        principalTable: "ho_so_hoso",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_dieu_chuyen_dongdieuchuyen_kho_hop_hop_cu_id",
                        column: x => x.hop_cu_id,
                        principalSchema: "dbo",
                        principalTable: "kho_hop",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_dieu_chuyen_dongdieuchuyen_to_chuc_donvi_don_vi_cu_id",
                        column: x => x.don_vi_cu_id,
                        principalSchema: "dbo",
                        principalTable: "to_chuc_donvi",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ho_so_chungtuketthuc",
                schema: "dbo",
                columns: table => new
                {
                    ho_so_id = table.Column<long>(type: "bigint", nullable: false),
                    ghi_muc_luc = table.Column<bool>(type: "bit", nullable: false),
                    tu_so = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    den_so = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    so_trung = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    so_khuyet = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    dac_diem = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ngay_lap = table.Column<DateOnly>(type: "date", nullable: false),
                    phan_bo_sung = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    nguoi_lap_id = table.Column<long>(type: "bigint", nullable: true),
                    thoi_diem_ghi = table.Column<DateTime>(type: "datetime2(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ho_so_chungtuketthuc", x => x.ho_so_id);
                    table.ForeignKey(
                        name: "FK_ho_so_chungtuketthuc_ho_so_hoso_ho_so_id",
                        column: x => x.ho_so_id,
                        principalSchema: "dbo",
                        principalTable: "ho_so_hoso",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ho_so_chungtuketthuc_tai_khoan_nguoidung_nguoi_lap_id",
                        column: x => x.nguoi_lap_id,
                        principalSchema: "dbo",
                        principalTable: "tai_khoan_nguoidung",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ho_so_dexuatxoa",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ho_so_id = table.Column<long>(type: "bigint", nullable: false),
                    ly_do = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    trang_thai = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    nguoi_de_xuat_id = table.Column<long>(type: "bigint", nullable: false),
                    thoi_diem_de_xuat = table.Column<DateTime>(type: "datetime2(6)", nullable: false),
                    trang_thai_hs_luc_de_xuat = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    nguoi_duyet_id = table.Column<long>(type: "bigint", nullable: true),
                    thoi_diem_duyet = table.Column<DateTime>(type: "datetime2(6)", nullable: true),
                    ly_do_tu_choi = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    noi_dat_cu = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ho_so_dexuatxoa", x => x.id);
                    table.ForeignKey(
                        name: "FK_ho_so_dexuatxoa_ho_so_hoso_ho_so_id",
                        column: x => x.ho_so_id,
                        principalSchema: "dbo",
                        principalTable: "ho_so_hoso",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ho_so_dexuatxoa_tai_khoan_nguoidung_nguoi_de_xuat_id",
                        column: x => x.nguoi_de_xuat_id,
                        principalSchema: "dbo",
                        principalTable: "tai_khoan_nguoidung",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ho_so_dexuatxoa_tai_khoan_nguoidung_nguoi_duyet_id",
                        column: x => x.nguoi_duyet_id,
                        principalSchema: "dbo",
                        principalTable: "tai_khoan_nguoidung",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ho_so_lapkhongdangnhap",
                schema: "dbo",
                columns: table => new
                {
                    ho_so_id = table.Column<long>(type: "bigint", nullable: false),
                    ho_ten = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    chuc_vu = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    so_dien_thoai = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ip_tao = table.Column<string>(type: "nvarchar(39)", maxLength: 39, nullable: true),
                    ma_sua_bam = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    thoi_diem = table.Column<DateTime>(type: "datetime2(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ho_so_lapkhongdangnhap", x => x.ho_so_id);
                    table.ForeignKey(
                        name: "FK_ho_so_lapkhongdangnhap_ho_so_hoso_ho_so_id",
                        column: x => x.ho_so_id,
                        principalSchema: "dbo",
                        principalTable: "ho_so_hoso",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ho_so_vanbanhoso",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ho_so_id = table.Column<long>(type: "bigint", nullable: false),
                    stt = table.Column<int>(type: "int", nullable: false),
                    so_ky_hieu = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ngay = table.Column<DateOnly>(type: "date", nullable: true),
                    trich_yeu = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    tac_gia = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    to_so = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ghi_chu = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    nguoi_ghi_id = table.Column<long>(type: "bigint", nullable: true),
                    thoi_diem_ghi = table.Column<DateTime>(type: "datetime2(6)", nullable: false),
                    tim_kiem = table.Column<string>(type: "nvarchar(max)", nullable: false, collation: "Latin1_General_100_BIN2")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ho_so_vanbanhoso", x => x.id);
                    table.CheckConstraint("ho_so_vanbanhoso_stt_khong_am", "[stt] >= 0");
                    table.ForeignKey(
                        name: "FK_ho_so_vanbanhoso_ho_so_hoso_ho_so_id",
                        column: x => x.ho_so_id,
                        principalSchema: "dbo",
                        principalTable: "ho_so_hoso",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ho_so_vanbanhoso_tai_khoan_nguoidung_nguoi_ghi_id",
                        column: x => x.nguoi_ghi_id,
                        principalSchema: "dbo",
                        principalTable: "tai_khoan_nguoidung",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "khai_thac_phieuyeucau_ho_so",
                schema: "dbo",
                columns: table => new
                {
                    phieuyeucau_id = table.Column<long>(type: "bigint", nullable: false),
                    hoso_id = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_khai_thac_phieuyeucau_ho_so", x => new { x.phieuyeucau_id, x.hoso_id });
                    table.ForeignKey(
                        name: "FK_khai_thac_phieuyeucau_ho_so_ho_so_hoso_hoso_id",
                        column: x => x.hoso_id,
                        principalSchema: "dbo",
                        principalTable: "ho_so_hoso",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_khai_thac_phieuyeucau_ho_so_khai_thac_phieuyeucau_phieuyeucau_id",
                        column: x => x.phieuyeucau_id,
                        principalSchema: "dbo",
                        principalTable: "khai_thac_phieuyeucau",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "kiem_ke_dongkiemke",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    hop_kiem_ke_id = table.Column<long>(type: "bigint", nullable: false),
                    ho_so_id = table.Column<long>(type: "bigint", nullable: true),
                    mo_ta = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    theo_he_thong = table.Column<bool>(type: "bit", nullable: false),
                    dang_muon = table.Column<bool>(type: "bit", nullable: false),
                    ket_qua = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    ghi_chu = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_kiem_ke_dongkiemke", x => x.id);
                    table.ForeignKey(
                        name: "FK_kiem_ke_dongkiemke_ho_so_hoso_ho_so_id",
                        column: x => x.ho_so_id,
                        principalSchema: "dbo",
                        principalTable: "ho_so_hoso",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_kiem_ke_dongkiemke_kiem_ke_hopkiemke_hop_kiem_ke_id",
                        column: x => x.hop_kiem_ke_id,
                        principalSchema: "dbo",
                        principalTable: "kiem_ke_hopkiemke",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "xet_huy_dongdanhmuc",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    dot_id = table.Column<long>(type: "bigint", nullable: false),
                    ho_so_id = table.Column<long>(type: "bigint", nullable: false),
                    ly_do = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    tu_dong = table.Column<bool>(type: "bit", nullable: false),
                    giai_trinh = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    giu_lai = table.Column<bool>(type: "bit", nullable: false),
                    y_kien_hoi_dong = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    da_huy = table.Column<bool>(type: "bit", nullable: false),
                    nguoi_them_id = table.Column<long>(type: "bigint", nullable: false),
                    ngay_them = table.Column<DateTime>(type: "datetime2(6)", nullable: false),
                    con_trong_danh_muc = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_xet_huy_dongdanhmuc", x => x.id);
                    table.ForeignKey(
                        name: "FK_xet_huy_dongdanhmuc_ho_so_hoso_ho_so_id",
                        column: x => x.ho_so_id,
                        principalSchema: "dbo",
                        principalTable: "ho_so_hoso",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_xet_huy_dongdanhmuc_tai_khoan_nguoidung_nguoi_them_id",
                        column: x => x.nguoi_them_id,
                        principalSchema: "dbo",
                        principalTable: "tai_khoan_nguoidung",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_xet_huy_dongdanhmuc_xet_huy_dotxethuy_dot_id",
                        column: x => x.dot_id,
                        principalSchema: "dbo",
                        principalTable: "xet_huy_dotxethuy",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "xet_huy_ykiengiulai",
                schema: "dbo",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    thanh_vien_id = table.Column<long>(type: "bigint", nullable: false),
                    dong_id = table.Column<long>(type: "bigint", nullable: false),
                    giu_lai = table.Column<bool>(type: "bit", nullable: false),
                    ly_do = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_xet_huy_ykiengiulai", x => x.id);
                    table.ForeignKey(
                        name: "FK_xet_huy_ykiengiulai_xet_huy_dongdanhmuc_dong_id",
                        column: x => x.dong_id,
                        principalSchema: "dbo",
                        principalTable: "xet_huy_dongdanhmuc",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_xet_huy_ykiengiulai_xet_huy_thanhvienhoidong_thanh_vien_id",
                        column: x => x.thanh_vien_id,
                        principalSchema: "dbo",
                        principalTable: "xet_huy_thanhvienhoidong",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_danh_muc_bangdanhmuc_nguoi_ghi_nhan_id",
                schema: "dbo",
                table: "danh_muc_bangdanhmuc",
                column: "nguoi_ghi_nhan_id");

            migrationBuilder.CreateIndex(
                name: "IX_danh_muc_bangdanhmuc_nguoi_nhap_cuoi_id",
                schema: "dbo",
                table: "danh_muc_bangdanhmuc",
                column: "nguoi_nhap_cuoi_id");

            migrationBuilder.CreateIndex(
                name: "IX_danh_muc_bangdanhmuc_nguoi_tao_id",
                schema: "dbo",
                table: "danh_muc_bangdanhmuc",
                column: "nguoi_tao_id");

            migrationBuilder.CreateIndex(
                name: "IX_danh_muc_bangdanhmuc_so_quyet_dinh",
                schema: "dbo",
                table: "danh_muc_bangdanhmuc",
                column: "so_quyet_dinh",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_danh_muc_bangdanhmuc_thay_the_id",
                schema: "dbo",
                table: "danh_muc_bangdanhmuc",
                column: "thay_the_id");

            migrationBuilder.CreateIndex(
                name: "IX_danh_muc_loaihoso_nhom_id",
                schema: "dbo",
                table: "danh_muc_loaihoso",
                column: "nhom_id");

            migrationBuilder.CreateIndex(
                name: "ma_loai_ho_so_duy_nhat_trong_bang",
                schema: "dbo",
                table: "danh_muc_loaihoso",
                columns: new[] { "bang_id", "ma" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "stt_duy_nhat_trong_bang",
                schema: "dbo",
                table: "danh_muc_loaihoso",
                columns: new[] { "bang_id", "stt" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "nhom_duy_nhat_trong_bang",
                schema: "dbo",
                table: "danh_muc_nhomhoso",
                columns: new[] { "bang_id", "ten" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_dieu_chuyen_dongdieuchuyen_don_vi_cu_id",
                schema: "dbo",
                table: "dieu_chuyen_dongdieuchuyen",
                column: "don_vi_cu_id");

            migrationBuilder.CreateIndex(
                name: "IX_dieu_chuyen_dongdieuchuyen_dot_id",
                schema: "dbo",
                table: "dieu_chuyen_dongdieuchuyen",
                column: "dot_id");

            migrationBuilder.CreateIndex(
                name: "IX_dieu_chuyen_dongdieuchuyen_ho_so_id",
                schema: "dbo",
                table: "dieu_chuyen_dongdieuchuyen",
                column: "ho_so_id");

            migrationBuilder.CreateIndex(
                name: "IX_dieu_chuyen_dongdieuchuyen_hop_cu_id",
                schema: "dbo",
                table: "dieu_chuyen_dongdieuchuyen",
                column: "hop_cu_id");

            migrationBuilder.CreateIndex(
                name: "IX_dieu_chuyen_dotdieuchuyen_den_don_vi_id",
                schema: "dbo",
                table: "dieu_chuyen_dotdieuchuyen",
                column: "den_don_vi_id");

            migrationBuilder.CreateIndex(
                name: "IX_dieu_chuyen_dotdieuchuyen_den_hop_id",
                schema: "dbo",
                table: "dieu_chuyen_dotdieuchuyen",
                column: "den_hop_id");

            migrationBuilder.CreateIndex(
                name: "IX_dieu_chuyen_dotdieuchuyen_nguoi_lap_id",
                schema: "dbo",
                table: "dieu_chuyen_dotdieuchuyen",
                column: "nguoi_lap_id");

            migrationBuilder.CreateIndex(
                name: "IX_dieu_chuyen_dotdieuchuyen_nguoi_xac_nhan_id",
                schema: "dbo",
                table: "dieu_chuyen_dotdieuchuyen",
                column: "nguoi_xac_nhan_id");

            migrationBuilder.CreateIndex(
                name: "IX_dieu_chuyen_dotdieuchuyen_tu_don_vi_id",
                schema: "dbo",
                table: "dieu_chuyen_dotdieuchuyen",
                column: "tu_don_vi_id");

            migrationBuilder.CreateIndex(
                name: "IX_dieu_chuyen_dotdieuchuyen_tu_hop_id",
                schema: "dbo",
                table: "dieu_chuyen_dotdieuchuyen",
                column: "tu_hop_id");

            migrationBuilder.CreateIndex(
                name: "IX_ho_so_chungtuketthuc_nguoi_lap_id",
                schema: "dbo",
                table: "ho_so_chungtuketthuc",
                column: "nguoi_lap_id");

            migrationBuilder.CreateIndex(
                name: "IX_ho_so_dexuatxoa_nguoi_de_xuat_id",
                schema: "dbo",
                table: "ho_so_dexuatxoa",
                column: "nguoi_de_xuat_id");

            migrationBuilder.CreateIndex(
                name: "IX_ho_so_dexuatxoa_nguoi_duyet_id",
                schema: "dbo",
                table: "ho_so_dexuatxoa",
                column: "nguoi_duyet_id");

            migrationBuilder.CreateIndex(
                name: "mot_de_xuat_xoa_cho_duyet_moi_ho_so",
                schema: "dbo",
                table: "ho_so_dexuatxoa",
                column: "ho_so_id",
                unique: true,
                filter: "[trang_thai] = 'CHO_DUYET'");

            migrationBuilder.CreateIndex(
                name: "IX_ho_so_dotnhapkho_nguoi_ban_giao_id",
                schema: "dbo",
                table: "ho_so_dotnhapkho",
                column: "nguoi_ban_giao_id");

            migrationBuilder.CreateIndex(
                name: "IX_ho_so_dotnhapkho_nguoi_nhan_id",
                schema: "dbo",
                table: "ho_so_dotnhapkho",
                column: "nguoi_nhan_id");

            migrationBuilder.CreateIndex(
                name: "IX_ho_so_dotnopluu_don_vi_id",
                schema: "dbo",
                table: "ho_so_dotnopluu",
                column: "don_vi_id");

            migrationBuilder.CreateIndex(
                name: "IX_ho_so_dotnopluu_nguoi_duyet_id",
                schema: "dbo",
                table: "ho_so_dotnopluu",
                column: "nguoi_duyet_id");

            migrationBuilder.CreateIndex(
                name: "IX_ho_so_dotnopluu_nguoi_gui_id",
                schema: "dbo",
                table: "ho_so_dotnopluu",
                column: "nguoi_gui_id");

            migrationBuilder.CreateIndex(
                name: "IX_ho_so_dotnopluu_nguoi_kiem_soat_id",
                schema: "dbo",
                table: "ho_so_dotnopluu",
                column: "nguoi_kiem_soat_id");

            migrationBuilder.CreateIndex(
                name: "IX_ho_so_dotnopluu_nguoi_lap_id",
                schema: "dbo",
                table: "ho_so_dotnopluu",
                column: "nguoi_lap_id");

            migrationBuilder.CreateIndex(
                name: "IX_ho_so_dotnopluu_nguoi_tiep_nhan_id",
                schema: "dbo",
                table: "ho_so_dotnopluu",
                column: "nguoi_tiep_nhan_id");

            migrationBuilder.CreateIndex(
                name: "ho_so_so_duy_nhat_trong_phong",
                schema: "dbo",
                table: "ho_so_hoso",
                columns: new[] { "phong_id", "ho_so_so" },
                unique: true,
                filter: "[ho_so_so] IS NOT NULL AND [phong_id] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ho_so_hoso_don_vi_id_ma",
                schema: "dbo",
                table: "ho_so_hoso",
                columns: new[] { "don_vi_id", "ma" });

            migrationBuilder.CreateIndex(
                name: "IX_ho_so_hoso_dot_nhap_kho_id",
                schema: "dbo",
                table: "ho_so_hoso",
                column: "dot_nhap_kho_id");

            migrationBuilder.CreateIndex(
                name: "IX_ho_so_hoso_dot_nop_luu_id",
                schema: "dbo",
                table: "ho_so_hoso",
                column: "dot_nop_luu_id");

            migrationBuilder.CreateIndex(
                name: "IX_ho_so_hoso_hop_id",
                schema: "dbo",
                table: "ho_so_hoso",
                column: "hop_id");

            migrationBuilder.CreateIndex(
                name: "IX_ho_so_hoso_loai_ho_so_id",
                schema: "dbo",
                table: "ho_so_hoso",
                column: "loai_ho_so_id");

            migrationBuilder.CreateIndex(
                name: "IX_ho_so_hoso_nguoi_tao_id",
                schema: "dbo",
                table: "ho_so_hoso",
                column: "nguoi_tao_id");

            migrationBuilder.CreateIndex(
                name: "IX_ho_so_hoso_vi_tri_id",
                schema: "dbo",
                table: "ho_so_hoso",
                column: "vi_tri_id");

            migrationBuilder.CreateIndex(
                name: "so_quan_ly_duy_nhat_trong_phong",
                schema: "dbo",
                table: "ho_so_hoso",
                columns: new[] { "phong_id", "so_quan_ly" },
                unique: true,
                filter: "[so_quan_ly] IS NOT NULL AND [phong_id] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ho_so_lapkhongdangnhap_ma_sua_bam",
                schema: "dbo",
                table: "ho_so_lapkhongdangnhap",
                column: "ma_sua_bam",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ho_so_phong_don_vi_id",
                schema: "dbo",
                table: "ho_so_phong",
                column: "don_vi_id",
                unique: true,
                filter: "[don_vi_id] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ho_so_phong_so",
                schema: "dbo",
                table: "ho_so_phong",
                column: "so",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ho_so_vanbanhoso_nguoi_ghi_id",
                schema: "dbo",
                table: "ho_so_vanbanhoso",
                column: "nguoi_ghi_id");

            migrationBuilder.CreateIndex(
                name: "stt_van_ban_duy_nhat",
                schema: "dbo",
                table: "ho_so_vanbanhoso",
                columns: new[] { "ho_so_id", "stt" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_khai_thac_bienbanhuhong_giao_nhan_id",
                schema: "dbo",
                table: "khai_thac_bienbanhuhong",
                column: "giao_nhan_id");

            migrationBuilder.CreateIndex(
                name: "IX_khai_thac_bienbanhuhong_nguoi_lap_id",
                schema: "dbo",
                table: "khai_thac_bienbanhuhong",
                column: "nguoi_lap_id");

            migrationBuilder.CreateIndex(
                name: "IX_khai_thac_dongbienban_bien_ban_id",
                schema: "dbo",
                table: "khai_thac_dongbienban",
                column: "bien_ban_id");

            migrationBuilder.CreateIndex(
                name: "IX_khai_thac_giaonhan_nguoi_giao_id",
                schema: "dbo",
                table: "khai_thac_giaonhan",
                column: "nguoi_giao_id");

            migrationBuilder.CreateIndex(
                name: "IX_khai_thac_giaonhan_nguoi_nhan_lai_id",
                schema: "dbo",
                table: "khai_thac_giaonhan",
                column: "nguoi_nhan_lai_id");

            migrationBuilder.CreateIndex(
                name: "IX_khai_thac_giaonhan_phieu_id",
                schema: "dbo",
                table: "khai_thac_giaonhan",
                column: "phieu_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_khai_thac_phieuyeucau_don_vi_id",
                schema: "dbo",
                table: "khai_thac_phieuyeucau",
                column: "don_vi_id");

            migrationBuilder.CreateIndex(
                name: "IX_khai_thac_phieuyeucau_nguoi_duyet_id",
                schema: "dbo",
                table: "khai_thac_phieuyeucau",
                column: "nguoi_duyet_id");

            migrationBuilder.CreateIndex(
                name: "IX_khai_thac_phieuyeucau_nguoi_kiem_tra_id",
                schema: "dbo",
                table: "khai_thac_phieuyeucau",
                column: "nguoi_kiem_tra_id");

            migrationBuilder.CreateIndex(
                name: "IX_khai_thac_phieuyeucau_nguoi_lap_id",
                schema: "dbo",
                table: "khai_thac_phieuyeucau",
                column: "nguoi_lap_id");

            migrationBuilder.CreateIndex(
                name: "IX_khai_thac_phieuyeucau_nguoi_su_dung_id",
                schema: "dbo",
                table: "khai_thac_phieuyeucau",
                column: "nguoi_su_dung_id");

            migrationBuilder.CreateIndex(
                name: "IX_khai_thac_phieuyeucau_ho_so_hoso_id",
                schema: "dbo",
                table: "khai_thac_phieuyeucau_ho_so",
                column: "hoso_id");

            migrationBuilder.CreateIndex(
                name: "IX_kho_dichuyenhop_den_vi_tri_id",
                schema: "dbo",
                table: "kho_dichuyenhop",
                column: "den_vi_tri_id");

            migrationBuilder.CreateIndex(
                name: "IX_kho_dichuyenhop_hop_id",
                schema: "dbo",
                table: "kho_dichuyenhop",
                column: "hop_id");

            migrationBuilder.CreateIndex(
                name: "IX_kho_dichuyenhop_nguoi_thuc_hien_id",
                schema: "dbo",
                table: "kho_dichuyenhop",
                column: "nguoi_thuc_hien_id");

            migrationBuilder.CreateIndex(
                name: "IX_kho_dichuyenhop_tu_vi_tri_id",
                schema: "dbo",
                table: "kho_dichuyenhop",
                column: "tu_vi_tri_id");

            migrationBuilder.CreateIndex(
                name: "IX_kho_hop_don_vi_id",
                schema: "dbo",
                table: "kho_hop",
                column: "don_vi_id");

            migrationBuilder.CreateIndex(
                name: "IX_kho_hop_ma",
                schema: "dbo",
                table: "kho_hop",
                column: "ma",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_kho_hop_nguoi_tao_id",
                schema: "dbo",
                table: "kho_hop",
                column: "nguoi_tao_id");

            migrationBuilder.CreateIndex(
                name: "IX_kho_hop_vi_tri_id",
                schema: "dbo",
                table: "kho_hop",
                column: "vi_tri_id");

            migrationBuilder.CreateIndex(
                name: "IX_kho_sobangiaochiakhoa_kho_id",
                schema: "dbo",
                table: "kho_sobangiaochiakhoa",
                column: "kho_id");

            migrationBuilder.CreateIndex(
                name: "IX_kho_sobangiaochiakhoa_ma_xac_minh",
                schema: "dbo",
                table: "kho_sobangiaochiakhoa",
                column: "ma_xac_minh",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_kho_sobangiaochiakhoa_nguoi_ghi_id",
                schema: "dbo",
                table: "kho_sobangiaochiakhoa",
                column: "nguoi_ghi_id");

            migrationBuilder.CreateIndex(
                name: "IX_kho_sobangiaochiakhoa_nguoi_nhan_id",
                schema: "dbo",
                table: "kho_sobangiaochiakhoa",
                column: "nguoi_nhan_id");

            migrationBuilder.CreateIndex(
                name: "IX_kho_soravaokho_kho_id",
                schema: "dbo",
                table: "kho_soravaokho",
                column: "kho_id");

            migrationBuilder.CreateIndex(
                name: "IX_kho_soravaokho_ma_xac_minh",
                schema: "dbo",
                table: "kho_soravaokho",
                column: "ma_xac_minh",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_kho_soravaokho_nguoi_duyet_id",
                schema: "dbo",
                table: "kho_soravaokho",
                column: "nguoi_duyet_id");

            migrationBuilder.CreateIndex(
                name: "IX_kho_soravaokho_nguoi_ghi_id",
                schema: "dbo",
                table: "kho_soravaokho",
                column: "nguoi_ghi_id");

            migrationBuilder.CreateIndex(
                name: "IX_kho_soravaokho_trang_thai",
                schema: "dbo",
                table: "kho_soravaokho",
                column: "trang_thai");

            migrationBuilder.CreateIndex(
                name: "IX_kho_vitri_don_vi_quan_ly_id",
                schema: "dbo",
                table: "kho_vitri",
                column: "don_vi_quan_ly_id");

            migrationBuilder.CreateIndex(
                name: "IX_kho_vitri_kho_id",
                schema: "dbo",
                table: "kho_vitri",
                column: "kho_id");

            migrationBuilder.CreateIndex(
                name: "IX_kho_vitri_ma",
                schema: "dbo",
                table: "kho_vitri",
                column: "ma",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_kho_vitri_vi_tri_cha_id",
                schema: "dbo",
                table: "kho_vitri",
                column: "vi_tri_cha_id");

            migrationBuilder.CreateIndex(
                name: "IX_kiem_ke_dongkiemke_ho_so_id",
                schema: "dbo",
                table: "kiem_ke_dongkiemke",
                column: "ho_so_id");

            migrationBuilder.CreateIndex(
                name: "IX_kiem_ke_dongkiemke_hop_kiem_ke_id",
                schema: "dbo",
                table: "kiem_ke_dongkiemke",
                column: "hop_kiem_ke_id");

            migrationBuilder.CreateIndex(
                name: "IX_kiem_ke_dotkiemke_nguoi_lap_id",
                schema: "dbo",
                table: "kiem_ke_dotkiemke",
                column: "nguoi_lap_id");

            migrationBuilder.CreateIndex(
                name: "IX_kiem_ke_dotkiemke_pham_vi_id",
                schema: "dbo",
                table: "kiem_ke_dotkiemke",
                column: "pham_vi_id");

            migrationBuilder.CreateIndex(
                name: "IX_kiem_ke_hopkiemke_hop_id",
                schema: "dbo",
                table: "kiem_ke_hopkiemke",
                column: "hop_id");

            migrationBuilder.CreateIndex(
                name: "IX_kiem_ke_hopkiemke_nguoi_kiem_id",
                schema: "dbo",
                table: "kiem_ke_hopkiemke",
                column: "nguoi_kiem_id");

            migrationBuilder.CreateIndex(
                name: "IX_kiem_ke_hopkiemke_vi_tri_id",
                schema: "dbo",
                table: "kiem_ke_hopkiemke",
                column: "vi_tri_id");

            migrationBuilder.CreateIndex(
                name: "mot_hop_mot_lan_moi_dot",
                schema: "dbo",
                table: "kiem_ke_hopkiemke",
                columns: new[] { "dot_id", "hop_id" },
                unique: true,
                filter: "[hop_id] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "mot_tang_de_roi_mot_lan_moi_dot",
                schema: "dbo",
                table: "kiem_ke_hopkiemke",
                columns: new[] { "dot_id", "vi_tri_id" },
                unique: true,
                filter: "[hop_id] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_nhat_ky_nhatkyhethong_doi_tuong",
                schema: "dbo",
                table: "nhat_ky_nhatkyhethong",
                column: "doi_tuong");

            migrationBuilder.CreateIndex(
                name: "IX_nhat_ky_nhatkyhethong_hanh_dong",
                schema: "dbo",
                table: "nhat_ky_nhatkyhethong",
                column: "hanh_dong");

            migrationBuilder.CreateIndex(
                name: "IX_nhat_ky_nhatkyhethong_hash",
                schema: "dbo",
                table: "nhat_ky_nhatkyhethong",
                column: "hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_nhat_ky_nhatkyhethong_nguoi_dung_id",
                schema: "dbo",
                table: "nhat_ky_nhatkyhethong",
                column: "nguoi_dung_id");

            migrationBuilder.CreateIndex(
                name: "IX_nhat_ky_nhatkyhethong_thoi_gian",
                schema: "dbo",
                table: "nhat_ky_nhatkyhethong",
                column: "thoi_gian");

            migrationBuilder.CreateIndex(
                name: "IX_phien_dang_nhap_het_han",
                schema: "dbo",
                table: "phien_dang_nhap",
                column: "het_han");

            migrationBuilder.CreateIndex(
                name: "IX_phien_dang_nhap_nguoi_dung_id",
                schema: "dbo",
                table: "phien_dang_nhap",
                column: "nguoi_dung_id");

            migrationBuilder.CreateIndex(
                name: "IX_tai_khoan_nguoidung_don_vi_id",
                schema: "dbo",
                table: "tai_khoan_nguoidung",
                column: "don_vi_id");

            migrationBuilder.CreateIndex(
                name: "IX_tai_khoan_nguoidung_username",
                schema: "dbo",
                table: "tai_khoan_nguoidung",
                column: "username",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_tai_khoan_phancong_don_vi_pham_vi_id",
                schema: "dbo",
                table: "tai_khoan_phancong",
                column: "don_vi_pham_vi_id");

            migrationBuilder.CreateIndex(
                name: "IX_tai_khoan_phancong_nguoi_dung_id",
                schema: "dbo",
                table: "tai_khoan_phancong",
                column: "nguoi_dung_id");

            migrationBuilder.CreateIndex(
                name: "IX_tai_khoan_phancong_nguoi_ket_thuc_id",
                schema: "dbo",
                table: "tai_khoan_phancong",
                column: "nguoi_ket_thuc_id");

            migrationBuilder.CreateIndex(
                name: "IX_tai_khoan_phancong_nguoi_tao_id",
                schema: "dbo",
                table: "tai_khoan_phancong",
                column: "nguoi_tao_id");

            migrationBuilder.CreateIndex(
                name: "IX_tai_khoan_phancong_vai_tro_id",
                schema: "dbo",
                table: "tai_khoan_phancong",
                column: "vai_tro_id");

            migrationBuilder.CreateIndex(
                name: "IX_tai_khoan_quyen_ma",
                schema: "dbo",
                table: "tai_khoan_quyen",
                column: "ma",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_tai_khoan_vaitro_ma",
                schema: "dbo",
                table: "tai_khoan_vaitro",
                column: "ma",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_tai_khoan_vaitro_quyen_quyen_id",
                schema: "dbo",
                table: "tai_khoan_vaitro_quyen",
                column: "quyen_id");

            migrationBuilder.CreateIndex(
                name: "IX_thuc_hanh_thuchanhphien_nguoi_dung_id",
                schema: "dbo",
                table: "thuc_hanh_thuchanhphien",
                column: "nguoi_dung_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_to_chuc_donvi_don_vi_cha_id",
                schema: "dbo",
                table: "to_chuc_donvi",
                column: "don_vi_cha_id");

            migrationBuilder.CreateIndex(
                name: "IX_to_chuc_donvi_ma",
                schema: "dbo",
                table: "to_chuc_donvi",
                column: "ma",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_xet_huy_dongdanhmuc_dot_id",
                schema: "dbo",
                table: "xet_huy_dongdanhmuc",
                column: "dot_id");

            migrationBuilder.CreateIndex(
                name: "IX_xet_huy_dongdanhmuc_ho_so_id",
                schema: "dbo",
                table: "xet_huy_dongdanhmuc",
                column: "ho_so_id");

            migrationBuilder.CreateIndex(
                name: "IX_xet_huy_dongdanhmuc_nguoi_them_id",
                schema: "dbo",
                table: "xet_huy_dongdanhmuc",
                column: "nguoi_them_id");

            migrationBuilder.CreateIndex(
                name: "IX_xet_huy_dotxethuy_chi_nhanh_id",
                schema: "dbo",
                table: "xet_huy_dotxethuy",
                column: "chi_nhanh_id");

            migrationBuilder.CreateIndex(
                name: "IX_xet_huy_dotxethuy_nguoi_lap_id",
                schema: "dbo",
                table: "xet_huy_dotxethuy",
                column: "nguoi_lap_id");

            migrationBuilder.CreateIndex(
                name: "IX_xet_huy_dotxethuy_phong_id",
                schema: "dbo",
                table: "xet_huy_dotxethuy",
                column: "phong_id");

            migrationBuilder.CreateIndex(
                name: "IX_xet_huy_tepdot_dot_id",
                schema: "dbo",
                table: "xet_huy_tepdot",
                column: "dot_id");

            migrationBuilder.CreateIndex(
                name: "IX_xet_huy_tepdot_nguoi_tai_id",
                schema: "dbo",
                table: "xet_huy_tepdot",
                column: "nguoi_tai_id");

            migrationBuilder.CreateIndex(
                name: "IX_xet_huy_thanhvienhoidong_nguoi_dung_id",
                schema: "dbo",
                table: "xet_huy_thanhvienhoidong",
                column: "nguoi_dung_id");

            migrationBuilder.CreateIndex(
                name: "IX_xet_huy_thanhvienhoidong_nguoi_ghi_id",
                schema: "dbo",
                table: "xet_huy_thanhvienhoidong",
                column: "nguoi_ghi_id");

            migrationBuilder.CreateIndex(
                name: "xet_huy_mot_tai_khoan_mot_thanh_vien",
                schema: "dbo",
                table: "xet_huy_thanhvienhoidong",
                columns: new[] { "dot_id", "nguoi_dung_id" },
                unique: true,
                filter: "[con_hieu_luc] = 1 AND [nguoi_dung_id] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_xet_huy_ykiengiulai_dong_id",
                schema: "dbo",
                table: "xet_huy_ykiengiulai",
                column: "dong_id");

            migrationBuilder.CreateIndex(
                name: "xet_huy_mot_y_kien_mot_dong",
                schema: "dbo",
                table: "xet_huy_ykiengiulai",
                columns: new[] { "thanh_vien_id", "dong_id" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "dieu_chuyen_dongdieuchuyen",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "ho_so_chungtuketthuc",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "ho_so_dexuatxoa",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "ho_so_lapkhongdangnhap",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "ho_so_vanbanhoso",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "khai_thac_dongbienban",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "khai_thac_phieuyeucau_ho_so",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "kho_dichuyenhop",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "kho_sobangiaochiakhoa",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "kho_soravaokho",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "kiem_ke_dongkiemke",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "nhat_ky_nhatkyhethong",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "phien_dang_nhap",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "tai_khoan_phancong",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "tai_khoan_vaitro_quyen",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "thuc_hanh_thuchanhphien",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "xet_huy_tepdot",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "xet_huy_ykiengiulai",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "dieu_chuyen_dotdieuchuyen",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "khai_thac_bienbanhuhong",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "kiem_ke_hopkiemke",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "tai_khoan_quyen",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "tai_khoan_vaitro",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "xet_huy_dongdanhmuc",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "xet_huy_thanhvienhoidong",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "khai_thac_giaonhan",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "kiem_ke_dotkiemke",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "ho_so_hoso",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "xet_huy_dotxethuy",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "khai_thac_phieuyeucau",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "danh_muc_loaihoso",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "ho_so_dotnhapkho",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "ho_so_dotnopluu",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "kho_hop",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "ho_so_phong",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "danh_muc_nhomhoso",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "kho_vitri",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "danh_muc_bangdanhmuc",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "tai_khoan_nguoidung",
                schema: "dbo");

            migrationBuilder.DropTable(
                name: "to_chuc_donvi",
                schema: "dbo");
        }
    }
}
