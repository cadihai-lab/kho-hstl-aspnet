using System.Text.RegularExpressions;
using KhoHstl.DuLieu;
using KhoHstl.GiaoDien;
using KhoHstl.NghiepVu;
using Microsoft.EntityFrameworkCore;
using HD = KhoHstl.DuLieu.NhatKyHeThong.CacHanhDong;

namespace KhoHstl.Trang;

/// <summary>Đăng nhập: sai SO_LAN_SAI_TOI_DA lần thì tạm khóa PHUT_KHOA_TAI_KHOAN phút; mọi lần sai đều ghi nhật ký.</summary>
public sealed class BieuDangNhap : Bieu
{
    private const string SAI = "Tên đăng nhập hoặc mật khẩu không đúng.";
    private static readonly Lazy<string> BamGia = new(() => MatKhau.TaoBam("khong-co-nguoi-nay"));
    private readonly KhoDb _db;
    public NguoiDung? NguoiDung { get; private set; }

    public BieuDangNhap(KhoDb db, DuLieuGui? d) : base(d)
    {
        _db = db;
        Them("username", new OChu { Label = "Tên đăng nhập", ToiDa = 150, Attrs = new ThuocTinh().Voi("autofocus", true).Voi("autocapitalize", "none").Voi("autocomplete", "username").Voi("maxlength", 150) });
        Them("password", new OChu { Label = "Mật khẩu", Kieu = "password", CatTrang = false, Attrs = new ThuocTinh().Voi("autocomplete", "current-password") });
        GanLop();
    }

    protected override void SachChung()
    {
        var ten = Chu("username").Trim();
        var mk = Chu("password");
        var tenHoa = ten.ToUpperInvariant();
        var nd = _db.NguoiDung.FirstOrDefault(x => x.Username.ToUpper() == tenHoa);
        if (nd is { DangBiTamKhoa: true })
        {
            var conLai = Math.Max(1, (int)Math.Floor((nd.KhoaDen!.Value - Gio.BayGio()).TotalSeconds / 60) + 1);
            _db.Ghi(HD.DANG_NHAP_SAI, nd, moTa: "Thử đăng nhập khi tài khoản đang tạm khóa");
            throw new LoiO($"Tài khoản đang tạm khóa do nhập sai mật khẩu nhiều lần. Thử lại sau {conLai} phút.");
        }
        if (ten != "" && mk != "")
        {
            // Tên đăng nhập phải gõ đúng chữ hoa, chữ thường; không có người này vẫn băm một lần để thời gian trả lời như nhau.
            var dung = nd is not null && nd.Username == ten ? MatKhau.Dung(mk, nd.Password) : MatKhau.Dung(mk, BamGia.Value) && false;
            if (!dung || !nd!.IsActive)
            {
                GhiNhanSai(ten, nd);
                throw new LoiO(SAI);
            }
        }
        if (nd is null || CoLoi("username") || CoLoi("password")) return;
        if (nd.SoLanDangNhapSai != 0 || nd.KhoaDen is not null)
            _db.NguoiDung.Where(x => x.Id == nd.Id).ExecuteUpdate(s => s.SetProperty(x => x.SoLanDangNhapSai, 0).SetProperty(x => x.KhoaDen, (DateTime?)null));
        NguoiDung = nd;
    }

    private void GhiNhanSai(string ten, NguoiDung? nd)
    {
        if (nd is null) { _db.Ghi(HD.DANG_NHAP_SAI, tenDangNhap: ten, moTa: "Tên đăng nhập không tồn tại"); return; }
        _db.NguoiDung.Where(x => x.Id == nd.Id).ExecuteUpdate(s => s.SetProperty(x => x.SoLanDangNhapSai, x => x.SoLanDangNhapSai + 1));
        _db.Entry(nd).Reload();
        _db.Ghi(HD.DANG_NHAP_SAI, nd, moTa: $"Sai mật khẩu lần {nd.SoLanDangNhapSai}");
        var ch = _db.CauHinhChung;
        if (nd.SoLanDangNhapSai < ch.SO_LAN_SAI_TOI_DA) return;
        var den = Gio.BayGio().AddMinutes(ch.PHUT_KHOA_TAI_KHOAN);
        _db.NguoiDung.Where(x => x.Id == nd.Id).ExecuteUpdate(s => s.SetProperty(x => x.KhoaDen, den).SetProperty(x => x.SoLanDangNhapSai, 0));
        _db.Ghi(HD.TAM_KHOA, nd, moTa: $"Tạm khóa {ch.PHUT_KHOA_TAI_KHOAN} phút");
    }
}

public sealed class BieuDoiMatKhau : Bieu
{
    private const string GOI_Y = "<ul><li>Mật khẩu của bạn không được quá giống với thông tin cá nhân khác.</li><li>Mật khẩu của bạn phải chứa ít nhất 10 ký tự.</li><li>Mật khẩu của bạn không được là mật khẩu được dùng phổ biến.</li><li>Mật khẩu của bạn không được hoàn toàn bằng số.</li></ul>";
    private readonly NguoiDung _nd;

    public BieuDoiMatKhau(NguoiDung nd, DuLieuGui? d) : base(d)
    {
        _nd = nd;
        Them("old_password", new OChu { Label = "Mật khẩu cũ", Kieu = "password", CatTrang = false, Attrs = new ThuocTinh().Voi("autocomplete", "current-password").Voi("autofocus", true) });
        Them("new_password1", new OChu { Label = "Mật khẩu mới", Kieu = "password", CatTrang = false, HelpText = new AnToan(GOI_Y), Attrs = new ThuocTinh().Voi("autocomplete", "new-password") });
        Them("new_password2", new OChu { Label = "Xác nhận mật khẩu mới", Kieu = "password", CatTrang = false, HelpText = "Nhập lại mật khẩu để xác nhận.", Attrs = new ThuocTinh().Voi("autocomplete", "new-password") });
        GanLop();
    }

    protected override object? SachO(string ten, object? v) =>
        ten == "old_password" && !MatKhau.Dung((string)v!, _nd.Password) ? throw new LoiO("Mật khẩu cũ không chính xác. Hãy nhập lại lần nữa") : v;

    protected override void SachChung()
    {
        if (Chu("new_password1") is not { Length: > 0 } a || Chu("new_password2") is not { Length: > 0 } b) return;
        if (a != b) ThemLoi("new_password2", "Hai trường mật khẩu không giống nhau.");
        else if (KiemMatKhau.Loi(b, _nd) is { Count: > 0 } loi) ThemLoi("new_password2", [.. loi]);
    }
}

public class BieuNguoiDung : BieuMoHinh<NguoiDung>
{
    public BieuNguoiDung(KhoDb db, DuLieuGui? d, NguoiDung nd, IQueryable<DonVi> dv) : base(db, d, nd, ["username", "ho_ten", "chuc_vu", "don_vi", "email"])
    {
        this["username"].Label = "Tên đăng nhập";
        this["username"].KiemTra.Add(v =>
        {
            if (!Regex.IsMatch((string)v, @"^[\w.@+-]+\z")) throw new LoiO("Điền tên đăng nhập hợp lệ. Giá trị này chỉ có thể chứa các chữ cái, số, và các ký tự @/./+/-/_");
        });
        this["email"].Label = "Thư điện tử";
        O<OChon>("don_vi").Nguon(dv.Where(x => x.ConHieuLuc).ThuTuMacDinh());
        this["don_vi"].Required = true;
        this["ho_ten"].Required = true;
        GanLop();
    }

    protected override object? SachO(string ten, object? v)
    {
        if (ten != "username") return v;
        var t = ((string)v!).Trim().ToLowerInvariant();
        var hoa = t.ToUpperInvariant();
        var id = DoiTuong.Id;
        return Db.NguoiDung.Any(x => x.Username.ToUpper() == hoa && x.Id != id) ? throw new LoiO("Tên đăng nhập đã tồn tại.") : t;
    }

    protected override string? LoiTrung(string ten) => ten == "username" ? "Tên đăng nhập đã được sử dụng" : null;
}

public sealed class BieuTaoNguoiDung : BieuNguoiDung
{
    public BieuTaoNguoiDung(KhoDb db, DuLieuGui? d, IQueryable<DonVi> dv) : base(db, d, new NguoiDung(), dv)
    {
        Them("mat_khau", new OChu { Label = "Mật khẩu tạm", Kieu = "password", CatTrang = false, Required = !BieuMatKhauTam.CoSan, HelpText = BieuMatKhauTam.GoiY + "Người dùng phải đổi mật khẩu ở lần đăng nhập đầu tiên." });
        GanLop();
    }

    protected override object? SachO(string ten, object? v)
    {
        if (ten != "mat_khau") return base.SachO(ten, v);
        return KiemMatKhau.LoiTam((string)v!, new NguoiDung { Username = Chu("username"), HoTen = Chu("ho_ten") }) is { Count: > 0 } loi ? throw new LoiO([.. loi]) : v;
    }
}

public sealed class BieuMatKhauTam : Bieu
{
    internal static bool CoSan => CauHinh.Chung.MAT_KHAU_TAM != "";
    internal static string GoiY => CoSan ? $"Bỏ trống thì mật khẩu tạm là {CauHinh.Chung.MAT_KHAU_TAM}. " : "";
    private readonly NguoiDung _nd;
    public string MatKhauMoi => KiemMatKhau.Tam(Chu("mat_khau"));

    public BieuMatKhauTam(NguoiDung nd, DuLieuGui? d = null) : base(d)
    {
        _nd = nd;
        Them("mat_khau", new OChu { Label = "Mật khẩu tạm", Kieu = "password", CatTrang = false, Required = !CoSan, HelpText = GoiY.Trim() });
        Them("nhap_lai", new OChu { Label = "Nhập lại mật khẩu tạm", Kieu = "password", CatTrang = false, Required = !CoSan });
        GanLop();
    }

    protected override void SachChung()
    {
        if (Lay<string>("mat_khau") != Lay<string>("nhap_lai")) throw new LoiO("Hai lần nhập mật khẩu không khớp.");
        if (!CoLoi("mat_khau") && KiemMatKhau.LoiTam(Chu("mat_khau"), _nd) is { Count: > 0 } loi) throw new LoiO([.. loi]);
    }
}

public sealed class BieuPhanCong : BieuMoHinh<PhanCong>
{
    public BieuPhanCong(KhoDb db, DuLieuGui? d) : base(db, d, new PhanCong(), ["vai_tro", "don_vi_pham_vi", "bao_gom_don_vi_con", "tu_ngay", "den_ngay", "van_ban_phan_cong"])
    {
        ThayNgay("tu_ngay", "den_ngay");
        O<OChon>("don_vi_pham_vi").Nguon(db.DonVi.Where(x => x.ConHieuLuc).ThuTuMacDinh());
        O<OChon>("don_vi_pham_vi").NhanTrong = "Toàn chi nhánh";
        GanLop();
    }
}

/// <summary>Tên, mô tả và các quyền của một vai trò.</summary>
public sealed class BieuVaiTro : BieuMoHinh<VaiTro>
{
    public BieuVaiTro(KhoDb db, DuLieuGui? d, VaiTro vt) : base(db, d, vt, ["ten", "mo_ta"])
    {
        ThayDoan("mo_ta", 3);
        var o = new OChon { Label = "Quyền", Kieu = "checkbox", TheoBang = true, NhanTrong = null, Required = false };
        o.Nguon(db.Quyen.ThuTuMacDinh());
        Them("quyen", o);
        DatKhoiTao("quyen", vt.DsQuyen.Select(q => (object?)q.Id).ToList());
        foreach (var t in new[] { "ten", "mo_ta" }) this[t].Attrs["class"] = "form-control";
    }

    public override VaiTro Luu()
    {
        base.Luu();
        var truoc = DoiTuong.DsQuyen.Select(q => q.Ma).Order(ThuTuPython.Chung).ToList();
        var moi = Lay<List<object?>>("quyen")!.Cast<Quyen>().ToList();
        var sau = moi.Select(q => q.Ma).Order(ThuTuPython.Chung).ToList();
        if (truoc.SequenceEqual(sau)) return DoiTuong;
        foreach (var q in DoiTuong.DsQuyen.Where(q => !moi.Contains(q)).ToList()) DoiTuong.DsQuyen.Remove(q);
        foreach (var q in moi.Where(q => !DoiTuong.DsQuyen.Contains(q))) DoiTuong.DsQuyen.Add(q);
        Db.SaveChanges();
        Db.NguCanh.XoaBoNhoQuyen();
        Db.Ghi(HD.SUA, Db.NguCanh.NguoiDung, doiTuong: "tai_khoan.VaiTro", doiTuongId: DoiTuong.Id, moTa: $"Đổi quyền của vai trò {DoiTuong.Ten}",
            truoc: new Dictionary<string, object?> { ["quyen"] = truoc }, sau: new Dictionary<string, object?> { ["quyen"] = sau });
        return DoiTuong;
    }
}

public sealed class BieuDonVi : BieuMoHinh<DonVi>
{
    public BieuDonVi(KhoDb db, DuLieuGui? d, DonVi dv) : base(db, d, dv, ["ma", "ten", "loai", "don_vi_cha", "thu_tu", "con_hieu_luc"])
    {
        var id = dv.Id;
        O<OChon>("don_vi_cha").Nguon(db.DonVi.Where(x => x.Id != id).ThuTuMacDinh());
        GanLop();
    }

    protected override object? SachO(string ten, object? v)
    {
        if (ten != "ma") return v;
        var ma = ((string)v!).Trim().ToUpperInvariant();
        var id = DoiTuong.Id;
        return Db.DonVi.Any(x => x.Ma.ToUpper() == ma && x.Id != id) ? throw new LoiO("Mã đơn vị đã tồn tại.") : ma;
    }
}
