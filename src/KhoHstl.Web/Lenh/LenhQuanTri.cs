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
                case "don-thuc-hanh":
                    Console.WriteLine($"Đã xóa {KhoThu.DonHetHan(db)} kho thử.");
                    return 0;
                case "kiem-tra-nhat-ky":
                    var (hopLe, n, loi) = NhatKy.KiemTraChuoi(db);
                    foreach (var l in loi) Console.WriteLine(l);
                    Console.WriteLine(hopLe ? $"Toàn vẹn: {n} dòng." : $"PHÁT HIỆN SAI LỆCH: {loi.Count} lỗi trong {n} dòng.");
                    return hopLe ? 0 : 1;
                default:
                    Console.Error.WriteLine($"Không có lệnh {args[0]}. Các lệnh: nang-cap-csdl, tao-quan-tri, kiem-tra-nhat-ky, don-thuc-hanh, chuyen-du-lieu");
                    return 2;
            }
        }
        catch (LoiNghiepVu e) { Console.Error.WriteLine("Lỗi: " + e.Message); return 1; }
    }

    /// <summary>Tạo tài khoản quản trị đầu tiên. Bộ cài đưa mật khẩu tạm qua biến môi trường KHO_HSTL_MAT_KHAU_QUAN_TRI (phải đổi ở
    /// lần đăng nhập đầu); chạy tay thì gõ vào. Mật khẩu không nằm trong dòng lệnh.</summary>
    private static int TaoQuanTri(KhoDb db, Dictionary<string, string> ts)
    {
        string Can(string t) => ts.GetValueOrDefault(t, "").Trim() is { Length: > 0 } v ? v : throw new LoiNghiepVu($"Thiếu --{t}");
        var (ten, maDv) = (Can("ten-dang-nhap").ToLowerInvariant(), Can("ma-don-vi").ToUpperInvariant());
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
}
