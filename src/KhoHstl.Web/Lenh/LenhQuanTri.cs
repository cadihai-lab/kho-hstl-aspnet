using KhoHstl.DuLieu;
using KhoHstl.NghiepVu;
using Microsoft.EntityFrameworkCore;

namespace KhoHstl.Lenh;

/// <summary>Các lệnh chạy trên máy chủ: KhoHstl.exe &lt;lệnh&gt; [--tham-so giá-trị].</summary>
public static class LenhQuanTri
{
    public static readonly string ThuMucGoc = AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar);

    public static IConfigurationRoot DocTep() => new ConfigurationBuilder().SetBasePath(ThuMucGoc)
        .AddJsonFile("appsettings.json", true).AddJsonFile("cau_hinh.json", true).AddEnvironmentVariables().Build();

    /// <summary>cau_hinh.json do bộ cài ghi (chuỗi kết nối, thư mục tệp...), không bị ghi đè khi cập nhật.</summary>
    public static CauHinh DocCauHinh(IConfigurationManager? c = null)
    {
        c?.SetBasePath(ThuMucGoc).AddJsonFile("cau_hinh.json", true).AddEnvironmentVariables();
        var ch = new CauHinh();
        ((IConfiguration?)c ?? DocTep()).GetSection("KhoHstl").Bind(ch);
        return ch;
    }

    public static KhoDb MoDb(string? ketNoi = null)
    {
        var db = new KhoDb(KhoDbFactory.CauHinhKetNoi(ketNoi ?? CauHinh.Chung.KET_NOI).Options);
        db.Database.SetCommandTimeout(3600);
        return db;
    }

    public static int Chay(string[] args)
    {
        CauHinh.Chung = DocCauHinh();
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        var ts = new Dictionary<string, string>();
        for (var i = 1; i < args.Length; i++)
            if (args[i].StartsWith("--")) ts[args[i][2..]] = i + 1 < args.Length && !args[i + 1].StartsWith("--") ? args[++i] : "";
        try
        {
            using var db = MoDb(ts.GetValueOrDefault("ket-noi"));
            switch (args[0])
            {
                case "nang-cap-csdl":
                    CaiDatCsdl.NangCap(db);
                    Console.WriteLine("Đã tạo hoặc nâng cấp cơ sở dữ liệu.");
                    return 0;
                case "tao-quan-tri": return TaoQuanTri(db, ts);
                case "chuyen-du-lieu": return ChuyenDuLieu.Chay(db, ts);
                case "xuat-du-lieu-cu": return NguonGoi.Xuat(db, ts);
                case "sao-luu": return SaoLuu.Chay(db);
                case "phuc-hoi": return SaoLuu.PhucHoi(db, ts);
                case "cap-quyen":
                    CaiDatCsdl.CapQuyen(db, ts.GetValueOrDefault("tai-khoan") is { Length: > 0 } tk ? tk : throw new LoiNghiepVu("Thiếu --tai-khoan <tài khoản chạy web>."));
                    Console.WriteLine("Đã cấp quyền cho tài khoản chạy web.");
                    return 0;
                case "xuat-kiem-ke": return XuatKiemKe.Chay(db, ts);
                case "nap-so-do": return NapSoDo(db, args, ts);
                case "don-thuc-hanh":
                    Console.WriteLine($"Đã xóa {KhoThu.DonHetHan(db)} kho thử.");
                    return 0;
                case "kiem-tra-nhat-ky":
                    var (hopLe, n, loi) = NhatKy.KiemTraChuoi(db);
                    foreach (var l in loi) Console.WriteLine(l);
                    Console.WriteLine(hopLe ? $"Toàn vẹn: {n} dòng." : $"PHÁT HIỆN SAI LỆCH: {loi.Count} lỗi trong {n} dòng.");
                    return hopLe ? 0 : 1;
                default:
                    Console.Error.WriteLine($"Không có lệnh {args[0]}. Các lệnh: nang-cap-csdl, tao-quan-tri, kiem-tra-nhat-ky, don-thuc-hanh, cap-quyen, sao-luu, phuc-hoi, xuat-du-lieu-cu, chuyen-du-lieu, nap-so-do, xuat-kiem-ke");
                    return 2;
            }
        }
        catch (LoiNghiepVu e) { Console.Error.WriteLine("Lỗi: " + e.Message); return 1; }
        catch (InvalidDataException e) { Console.Error.WriteLine($"Lỗi: tệp dữ liệu hỏng hoặc chép thiếu ({e.Message}). Chép lại từ máy cũ."); return 1; }
        catch (System.Data.Common.DbException e) { Console.Error.WriteLine("Lỗi cơ sở dữ liệu: " + e.Message); return 1; }
    }

    /// <summary>Tạo tài khoản quản trị đầu tiên. Bộ cài đưa mật khẩu tạm qua biến môi trường KHO_HSTL_MAT_KHAU_QUAN_TRI (phải đổi ở
    /// lần đăng nhập đầu); chạy tay thì gõ vào. Mật khẩu không nằm trong dòng lệnh.</summary>
    private static int TaoQuanTri(KhoDb db, Dictionary<string, string> ts)
    {
        string Can(string t) => ts.GetValueOrDefault(t, "").Trim() is { Length: > 0 } v ? v : throw new LoiNghiepVu($"Thiếu --{t}");
        var (ten, maDv) = (Can("ten-dang-nhap").ToLowerInvariant(), Can("ma-don-vi").ToUpperInvariant());
        if (ts.ContainsKey("neu-chua-co") && db.NguoiDung.Any()) { Console.WriteLine("Đã có tài khoản, không tạo thêm."); return 0; } // bộ cài chạy lại sau lần dở dang
        var hoa = ten.ToUpperInvariant();
        if (db.NguoiDung.Any(x => x.Username.ToUpper() == hoa)) throw new LoiNghiepVu("Tên đăng nhập đã tồn tại.");
        var mk = Environment.GetEnvironmentVariable("KHO_HSTL_MAT_KHAU_QUAN_TRI") ?? "";
        var tam = mk != "";
        if (!tam) { Console.Write("Mật khẩu: "); mk = Console.ReadLine() ?? ""; }
        var nd = new NguoiDung { Username = ten, HoTen = Can("ho-ten"), BatBuocDoiMatKhau = tam };
        if ((tam ? KiemMatKhau.LoiTam(mk, nd) : KiemMatKhau.Loi(mk, nd)) is { Count: > 0 } loi) throw new LoiNghiepVu(string.Join(' ', loi));
        nd.Password = MatKhau.TaoBam(mk);
        db.TronVen(() =>
        {
            nd.DonVi = db.DonVi.FirstOrDefault(d => d.Ma == maDv) ?? new DonVi { Ma = maDv, Ten = Can("ten-don-vi"), Loai = DonVi.CacLoai.CHI_NHANH };
            db.Add(nd);
            db.SaveChanges();
            db.Add(new PhanCong { NguoiDungId = nd.Id, NguoiDung = nd, VaiTro = db.VaiTro.Single(v => v.Ma == "QUAN_TRI_HE_THONG"), VanBanPhanCong = "Khởi tạo hệ thống" });
            db.SaveChanges();
        });
        Console.WriteLine($"Đã tạo quản trị {ten}.");
        return 0;
    }

    /// <summary>nap-so-do &lt;mã kho&gt; &lt;tệp.json&gt; --nguoi &lt;tên đăng nhập&gt; [--kiem-tra]: nạp sơ đồ mặt bằng cho một kho.</summary>
    private static int NapSoDo(KhoDb db, string[] args, Dictionary<string, string> ts)
    {
        if (args.Length < 3 || args[1].StartsWith("--") || args[2].StartsWith("--")) throw new LoiNghiepVu("Cách dùng: nap-so-do <mã kho> <tệp.json> --nguoi <tên đăng nhập> [--kiem-tra]");
        var (ma, ten) = (args[1].ToUpperInvariant(), ts.GetValueOrDefault("nguoi", ""));
        var kho = db.ViTri.FirstOrDefault(v => v.Ma.ToUpper() == ma && v.Loai == ViTri.CacLoai.KHO) ?? throw new LoiNghiepVu($"Không có kho mã {args[1]}.");
        var nd = db.NguoiDung.FirstOrDefault(x => x.Username == ten && x.IsActive) ?? throw new LoiNghiepVu($"Không có người dùng {ten}.");
        object? duLieu;
        try { duLieu = ChuanHoaJson.Doc(File.ReadAllText(args[2])); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Text.Json.JsonException) { throw new LoiNghiepVu($"Không đọc được tệp: {e.Message}"); }
        if (ts.ContainsKey("kiem-tra")) { if (QuanLyKho.KiemTraSoDo(db, kho, duLieu) is { Count: > 0 } loi) throw new LoiNghiepVu(loi); }
        else QuanLyKho.LuuSoDo(db, kho.Id, duLieu, nd);
        Console.WriteLine(ts.ContainsKey("kiem-tra") ? "Sơ đồ hợp lệ." : $"Đã nạp sơ đồ kho {kho.Ma}.");
        return 0;
    }
}
