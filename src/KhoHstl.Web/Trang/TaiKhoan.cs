using KhoHstl.DuLieu;
using KhoHstl.GiaoDien;
using KhoHstl.NghiepVu;
using KhoHstl.Web;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HD = KhoHstl.DuLieu.NhatKyHeThong.CacHanhDong;

namespace KhoHstl.Trang;

public sealed class TaiKhoan : TrangWeb
{
    private const string QLND = PhanQuyen.QUAN_LY_NGUOI_DUNG, QLVT = PhanQuyen.QUAN_LY_VAI_TRO;

    [Trang("dang_nhap", Khach = true)]
    public IActionResult DangNhap()
    {
        var tiep = Post.Lay("next") ?? Get.Lay("next", "");
        var den = tiep != "" && Url.IsLocalUrl(tiep) ? tiep : "";
        if (NdHoacKhach is not null) return Den(den == "" || den.StartsWith(Request.Path) ? Url_("trang_chu") : den);
        var form = new BieuDangNhap(Db, Gui);
        if (!form.HopLe()) return Ve("registration/dang_nhap.html", new() { ["form"] = form, ["next"] = den });
        var nd = form.NguoiDung!;
        var luc = Gio.BayGio();
        Db.NguoiDung.Where(x => x.Id == nd.Id).ExecuteUpdate(s => s.SetProperty(x => x.LastLogin, luc));
        Yc.Phien.DangNhap(nd.Id);
        Db.Ghi(HD.DANG_NHAP, nd);
        return Den(den == "" ? Url_("trang_chu") : den);
    }

    [Trang("dang_xuat", Khach = true, ChiGui = true)]
    public IActionResult DangXuat()
    {
        if (NdHoacKhach is { } nd)
        {
            Db.Ghi(HD.DANG_XUAT, nd); // đang thực hành thì dòng này nằm trong kho thử, như bản cũ
            Db.VaoKho(null);
            if (Db.ThucHanhPhien.Any(p => p.NguoiDungId == nd.Id)) KhoThu.XoaKho(Db, nd.Id);
        }
        Yc.Phien.DangXuat();
        return Chuyen("dang_nhap");
    }

    [Trang("doi_mat_khau")]
    public IActionResult DoiMatKhau()
    {
        var form = new BieuDoiMatKhau(Nd, Gui);
        if (!form.HopLe()) return Ve("tai_khoan/doi_mat_khau.html", new() { ["form"] = form });
        Nd.Password = MatKhau.TaoBam(form.Chu("new_password1"));
        Db.SaveChanges();
        Db.NguoiDung.Where(x => x.Id == Nd.Id).ExecuteUpdate(s => s.SetProperty(x => x.BatBuocDoiMatKhau, false)); // đã có dòng "Đổi mật khẩu"
        Phien.XoaPhienKhac(Db, Nd.Id, Yc.Phien);
        Ghi(HD.DOI_MAT_KHAU);
        BaoXong("Đã đổi mật khẩu.");
        return Chuyen("trang_chu");
    }

    // ---------- Người dùng ----------

    private ContentResult? NgoaiPhamVi(NguoiDung nd) =>
        CoQuyen(QLND, nd.DonViId) ? null : TuChoi("Người dùng này thuộc đơn vị ngoài phạm vi được giao");

    [Trang("nguoi_dung_ds"), Quyen(QLND)]
    public IActionResult NguoiDungDs()
    {
        var pv = Db.DonViTrongPhamVi(Nd, QLND);
        var q = Db.NguoiDung.Where(x => pv.Any(d => d.Id == x.DonViId)).Include(x => x.DonVi).AsQueryable();
        var tk = LayGet("q");
        if (tk != "") { var h = tk.ToUpperInvariant(); q = q.Where(x => x.Username.ToUpper().Contains(h) || x.HoTen.ToUpper().Contains(h)); }
        return Ve("tai_khoan/nguoi_dung_ds.html", new() { ["trang"] = new TrangDs<NguoiDung>(q.ThuTuMacDinh(), 50, Get.Lay("trang")), ["tu_khoa"] = tk });
    }

    [Trang("nguoi_dung_them"), Quyen(QLND)]
    public IActionResult NguoiDungThem()
    {
        var form = new BieuTaoNguoiDung(Db, Gui, Db.DonViTrongPhamVi(Nd, QLND));
        if (!form.HopLe()) return Ve("tai_khoan/nguoi_dung_form.html", new() { ["form"] = form, ["tieu_de"] = "Thêm người dùng" });
        form.DoiTuong.Password = MatKhau.TaoBam(KiemMatKhau.Tam(form.Chu("mat_khau")));
        form.DoiTuong.BatBuocDoiMatKhau = true;
        var nd = form.Luu();
        BaoXong($"Đã tạo tài khoản {nd.Username}.");
        return Chuyen("nguoi_dung_chi_tiet", nd.Id);
    }

    [Trang("nguoi_dung_chi_tiet"), Quyen(QLND)]
    public IActionResult NguoiDungChiTiet([FromRoute] long pk)
    {
        var nd = Lay<NguoiDung>(pk);
        if (NgoaiPhamVi(nd) is { } r) return r;
        return Ve("tai_khoan/nguoi_dung_chi_tiet.html", new()
        {
            ["nd"] = nd, ["hom_nay"] = Gio.HomNay(), ["form_mat_khau"] = new BieuMatKhauTam(nd),
            ["phan_cong"] = Db.PhanCong.Where(p => p.NguoiDungId == pk).Include(p => p.VaiTro).Include(p => p.DonViPhamVi).ThuTuMacDinh().ToList(),
        });
    }

    [Trang("nguoi_dung_sua"), Quyen(QLND)]
    public IActionResult NguoiDungSua([FromRoute] long pk)
    {
        var nd = Lay<NguoiDung>(pk);
        if (NgoaiPhamVi(nd) is { } r) return r;
        var tieuDe = $"Sửa {nd.Username}";
        var form = new BieuNguoiDung(Db, Gui, nd, Db.DonViTrongPhamVi(Nd, QLND));
        if (!form.HopLe()) return Ve("tai_khoan/nguoi_dung_form.html", new() { ["form"] = form, ["tieu_de"] = tieuDe });
        form.Luu();
        BaoXong("Đã lưu thay đổi.");
        return Chuyen("nguoi_dung_chi_tiet", pk);
    }

    [Trang("nguoi_dung_khoa", ChiGui = true), Quyen(QLND)]
    public IActionResult NguoiDungKhoa([FromRoute] long pk)
    {
        var nd = Lay<NguoiDung>(pk);
        if (NgoaiPhamVi(nd) is { } r) return r;
        if (nd.Id == Nd.Id) BaoLoi("Không thể tự khóa tài khoản của mình.");
        else
        {
            nd.IsActive = !nd.IsActive;
            Db.SaveChanges();
            BaoXong(nd.IsActive ? "Đã mở khóa tài khoản." : "Đã khóa tài khoản.");
        }
        return Chuyen("nguoi_dung_chi_tiet", pk);
    }

    [Trang("nguoi_dung_dat_lai_mat_khau", ChiGui = true), Quyen(QLND)]
    public IActionResult DatLaiMatKhau([FromRoute] long pk)
    {
        var nd = Lay<NguoiDung>(pk);
        if (NgoaiPhamVi(nd) is { } r) return r;
        var form = new BieuMatKhauTam(nd, Post);
        if (form.HopLe())
        {
            (nd.Password, nd.BatBuocDoiMatKhau, nd.SoLanDangNhapSai, nd.KhoaDen) = (MatKhau.TaoBam(form.MatKhauMoi), true, 0, null);
            Db.SaveChanges();
            Phien.XoaPhienKhac(Db, nd.Id, nd.Id == Nd.Id ? Yc.Phien : null);
            Ghi(HD.DAT_LAI_MAT_KHAU, "tai_khoan.NguoiDung", nd.Id, $"Đặt lại mật khẩu cho {nd.Username}");
            BaoXong("Đã đặt mật khẩu tạm. Người dùng phải đổi mật khẩu khi đăng nhập.");
        }
        else foreach (var l in form.Errors.Values) BaoLoi(string.Join(' ', l));
        return Chuyen("nguoi_dung_chi_tiet", pk);
    }

    // ---------- Vai trò ----------

    [Trang("phan_cong_them"), Quyen(QLVT)]
    public IActionResult PhanCongThem([FromRoute] long pk)
    {
        var nd = Lay<NguoiDung>(pk);
        if (nd.Id == Nd.Id) return TuChoi("Không được tự giao vai trò cho chính mình");
        var form = new BieuPhanCong(Db, Gui);
        if (!form.HopLe()) return Ve("tai_khoan/phan_cong_form.html", new() { ["form"] = form, ["nd"] = nd });
        (form.DoiTuong.NguoiDung, form.DoiTuong.NguoiTao) = (nd, Nd);
        form.Luu();
        BaoXong($"Đã giao vai trò {form.DoiTuong.VaiTro.Ten}.");
        return Chuyen("nguoi_dung_chi_tiet", pk);
    }

    [Trang("phan_cong_ket_thuc", ChiGui = true), Quyen(QLVT)]
    public IActionResult PhanCongKetThuc([FromRoute] long pk)
    {
        var pc = Lay<PhanCong>(pk);
        if (pc.NguoiDungId == Nd.Id) return TuChoi("Không được tự sửa phân công của chính mình");
        if (pc.ThoiDiemKetThuc is null)
        {
            (pc.ThoiDiemKetThuc, pc.NguoiKetThuc) = (Gio.BayGio(), Nd);
            Db.SaveChanges();
            BaoXong("Đã kết thúc phân công. Quyền của vai trò này mất hiệu lực ngay.");
        }
        return Chuyen("nguoi_dung_chi_tiet", pc.NguoiDungId);
    }

    [Trang("vai_tro_ds"), Quyen(QLVT)]
    public IActionResult VaiTroDs() => Ve("tai_khoan/vai_tro_ds.html", new() { ["vai_tro"] = Db.VaiTro.AsNoTracking().Include(v => v.DsQuyen.OrderBy(q => q.Nhom).ThenBy(q => q.Ma)).ThuTuMacDinh().ToList() });

    [Trang("vai_tro_sua"), Quyen(QLVT)]
    public IActionResult VaiTroSua([FromRoute] long pk)
    {
        var vt = Lay<VaiTro>(pk);
        var form = new BieuVaiTro(Db, Gui, vt);
        if (!form.HopLe()) return Ve("tai_khoan/vai_tro_form.html", new() { ["form"] = form, ["vt"] = vt });
        form.Luu();
        BaoXong("Đã lưu vai trò.");
        return Chuyen("vai_tro_ds");
    }

    // ---------- Đơn vị ----------

    [Trang("don_vi_ds"), Quyen(PhanQuyen.QUAN_LY_DON_VI)]
    public IActionResult DonViDs()
    {
        var theoCha = Db.DonVi.ThuTuMacDinh().ToList().ToLookup(d => d.DonViChaId);
        var ra = new List<(DonVi, int)>();
        void Duyet(long? cha, int sau) { foreach (var d in theoCha[cha]) { ra.Add((d, sau)); Duyet(d.Id, sau + 1); } }
        Duyet(null, 0);
        return Ve("to_chuc/don_vi_ds.html", new() { ["cay"] = ra });
    }

    [Trang("don_vi_them"), Quyen(PhanQuyen.QUAN_LY_DON_VI)]
    public IActionResult DonViThem() => DonViLuu(new DonVi(), "Thêm đơn vị", "Đã thêm đơn vị.");

    [Trang("don_vi_sua"), Quyen(PhanQuyen.QUAN_LY_DON_VI)]
    public IActionResult DonViSua([FromRoute] long pk)
    {
        var dv = Lay<DonVi>(pk);
        return DonViLuu(dv, $"Sửa đơn vị {dv.Ma}", "Đã lưu đơn vị.");
    }

    private IActionResult DonViLuu(DonVi dv, string tieuDe, string xong)
    {
        var form = new BieuDonVi(Db, Gui, dv);
        if (!form.HopLe()) return Ve("to_chuc/don_vi_form.html", new() { ["form"] = form, ["tieu_de"] = tieuDe });
        form.Luu();
        BaoXong(xong);
        return Chuyen("don_vi_ds");
    }

    // ---------- Nhật ký ----------

    [Trang("nhat_ky_ds"), Quyen(PhanQuyen.XEM_NHAT_KY)]
    public IActionResult NhatKyDs()
    {
        IQueryable<NhatKyHeThong> q = Db.NhatKyHeThong.AsNoTracking();
        if (ThamSo.Ngay(Get.Lay("tu")) is { } tu) { var a = Gio.SangUtc(tu.ToDateTime(TimeOnly.MinValue)); q = q.Where(x => x.ThoiGian >= a); }
        if (ThamSo.Ngay(Get.Lay("den")) is { } den) { var b = Gio.SangUtc(den.AddDays(1).ToDateTime(TimeOnly.MinValue)); q = q.Where(x => x.ThoiGian < b); }
        if (Get.Lay("hanh_dong", "") is { Length: > 0 } hd) q = q.Where(x => x.HanhDong == hd);
        if (LayGet("ten_dang_nhap") is { Length: > 0 } tk) { var h = tk.ToUpperInvariant(); q = q.Where(x => x.TenDangNhap.ToUpper().Contains(h)); }
        return Ve("nhat_ky/nhat_ky_ds.html", new()
        {
            ["trang"] = new TrangDs<NhatKyHeThong>(q.ThuTuMacDinh(), 50, Get.Lay("trang")),
            ["hanh_dong"] = HD.TatCa, ["loc"] = ThamSo.Loc(Get), ["tham_so"] = ThamSo.Ghi(Get, "trang"),
        });
    }

    [Trang("nhat_ky_kiem_tra"), Quyen(PhanQuyen.XEM_NHAT_KY)]
    public IActionResult NhatKyKiemTra()
    {
        var (hopLe, soDong, loi) = NhatKy.KiemTraChuoi(Db);
        Ghi(HD.KIEM_TRA_NHAT_KY, moTa: $"{(hopLe ? "Hợp lệ" : "PHÁT HIỆN SAI LỆCH")}: {soDong} dòng, {loi.Count} lỗi");
        return Ve("nhat_ky/kiem_tra.html", new() { ["hop_le"] = hopLe, ["so_dong"] = soDong, ["loi"] = loi.Take(200).ToList() });
    }
}
