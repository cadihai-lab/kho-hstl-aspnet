using KhoHstl.DuLieu;
using KhoHstl.GiaoDien;
using KhoHstl.NghiepVu;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;

namespace KhoHstl.Web;

/// <summary>Chạy trước và sau mọi trang: nạp phiên, bắt đổi mật khẩu tạm, chống giả mạo biểu mẫu, đăng nhập, quyền, và gói cả trang
/// trong một giao dịch CSDL (lỗi thì không gì được ghi).</summary>
public sealed class BoLocYeuCau(KhoDb db, BoDungTrang bo, IAntiforgery chongGiaMao, ILogger<BoLocYeuCau> log) : IAsyncActionFilter
{
    private static readonly string[] ChoPhepKhiMatKhauTam = ["doi_mat_khau", "dang_xuat"];

    public async Task OnActionExecutionAsync(ActionExecutingContext c, ActionExecutionDelegate tiep)
    {
        var http = c.HttpContext;
        var pt = ((ControllerActionDescriptor)c.ActionDescriptor).MethodInfo;
        var trang = pt.GetCustomAttributes(typeof(TrangAttribute), false).OfType<TrangAttribute>().Single();
        var gui = HttpMethods.IsPost(http.Request.Method);
        IFormCollection? form = null;
        if (gui && http.Request.HasFormContentType) form = await http.Request.ReadFormAsync();
        else if (gui && !await DocThan(http)) { c.Result = LoiChung.Trang(413); return; }

        db.NguCanh.Ip = http.Connection.RemoteIpAddress is { } ip ? (ip.IsIPv4MappedToIPv6 ? ip.MapToIPv4() : ip).ToString() : null;
        var yc = new YeuCau
        {
            Http = http, Db = db, Phien = new Phien(db, http), Bo = bo, Trang = trang,
            DuLieu = form is null ? DuLieuGui.Rong : new(form), ThamSo = new(http.Request.Query.ToDictionary(x => x.Key, x => x.Value)),
        };
        http.Items[typeof(YeuCau)] = yc;
        if (yc.Phien.NguoiDungId is { } id && db.NguoiDung.Include(x => x.DonVi).FirstOrDefault(x => x.Id == id && x.IsActive) is { } nd) yc.DatNguoiDung(nd);

        ActionExecutedContext? kq = null;
        var hong = false;
        using (var gd = db.Database.BeginTransaction())
        {
            try
            {
                c.Result = await TruocKhiVao(yc, trang, pt, gui);
                if (c.Result is null)
                {
                    kq = await tiep();
                    if (kq.Exception is not null)
                    {
                        kq.ExceptionHandled = true;
                        gd.Rollback();
                        db.ChangeTracker.Clear();
                        kq.Result = TrangLoi(yc, kq.Exception);
                        hong = kq.Result is ContentResult { StatusCode: 500 };
                    }
                    else
                    {
                        gd.Commit();
                        if (yc.LaMauIn && yc.ThamSo.Lay("word") == "1" && kq.Result is ContentResult { StatusCode: 200, Content: { } noiDung })
                            kq.Result = new FileContentResult(In.InWord.Doi(noiDung), TrangWeb.KIEU_WORD) { FileDownloadName = In.InWord.TieuDe(noiDung).Replace('/', '-').Replace("·", "-") + ".docx" };
                    }
                }
                else gd.Commit();
            }
            catch (Exception e) when (!http.RequestAborted.IsCancellationRequested)
            {
                db.ChangeTracker.Clear();
                hong = true;
                // Trang đã chạy xong thì chỉ kq.Result còn tác dụng: hỏng lúc ghi mà trả trang cũ là báo "Đã lưu" sai.
                if (kq is null) c.Result = TrangLoi(yc, e); else kq.Result = TrangLoi(yc, e);
            }
        }
        db.VaoKho(null);
        if (!hong) yc.Phien.Luu(); // lỗi thì bỏ cả thông báo "đã lưu" đang chờ hiện
    }

    private const int THAN_TOI_DA = 10 * 1024 * 1024;

    /// <summary>Thân JSON hoặc âm thanh: đọc trước vào bộ nhớ, vì các trang đọc đồng bộ mà IIS và Kestrel chỉ cho đọc bất đồng bộ. False nếu quá dài.</summary>
    private static async Task<bool> DocThan(HttpContext http)
    {
        var (nho, khuc, n) = (new MemoryStream(), new byte[81920], 0);
        while ((n = await http.Request.Body.ReadAsync(khuc, http.RequestAborted)) > 0)
        {
            if (nho.Length + n > THAN_TOI_DA) return false;
            nho.Write(khuc, 0, n);
        }
        nho.Position = 0;
        http.Request.Body = nho;
        return true;
    }

    private async Task<IActionResult?> TruocKhiVao(YeuCau yc, TrangAttribute trang, System.Reflection.MethodInfo pt, bool gui)
    {
        if (yc.NguoiDung is { BatBuocDoiMatKhau: true } && !ChoPhepKhiMatKhauTam.Contains(trang.Ten)) return new RedirectResult(DuongDan.Tao("doi_mat_khau"));
        if (ThucHanh(yc) is { } th) return th;
        if (gui && !await chongGiaMao.IsRequestValidAsync(yc.Http)) return yc.Ve("403_csrf.html", null, 403);
        if (trang.DangNhapTruoc && yc.NguoiDung is null) return yc.VeDangNhap();
        if (trang.ChiGui && !gui)
        {
            yc.Http.Response.Headers.Allow = "POST";
            return yc.Ve("405.html", new() { ["trang_cha"] = DuongDan.TrangCha(yc.Http.Request.Path.Value ?? "/") }, 405);
        }
        if (trang.Khach) return null;
        if (yc.NguoiDung is null) return yc.VeDangNhap();
        foreach (var q in pt.GetCustomAttributes(typeof(QuyenAttribute), false).Cast<QuyenAttribute>())
            if (!db.CoQuyen(yc.NguoiDung, q.Ma)) return yc.TuChoi($"Thiếu quyền {q.Ma}");
        return null;
    }

    public const string KHOA_THUC_HANH = "thuc_hanh";

    /// <summary>Đang thực hành thì chuyển sang kho thử của đúng người đó. Trang bắt đầu, kết thúc thực hành ở lại kho thật.</summary>
    private IActionResult? ThucHanh(YeuCau yc)
    {
        if (yc.Phien.Doc<Dictionary<string, string>>(KHOA_THUC_HANH) is not { } tt || yc.Http.Request.Path.StartsWithSegments("/thuc-hanh")) return null;
        var ten = tt.GetValueOrDefault("schema", "");
        if (yc.NguoiDung is not { } nd || ten != KhoThu.Ten(nd.Id))
        {
            yc.Phien.Xoa(KHOA_THUC_HANH);
            return null;
        }
        var luc = Gio.BayGio();
        if (db.ThucHanhPhien.AsNoTracking().FirstOrDefault(p => p.NguoiDungId == nd.Id) is not { } phien || luc - phien.CapNhat > KhoThu.HET_HAN || !KhoThu.DsKho(db).Contains(nd.Id))
        {
            KhoThu.XoaKho(db, nd.Id);
            yc.Phien.Xoa(KHOA_THUC_HANH);
            yc.Phien.ThemThongBao("info", "Phiên thực hành đã kết thúc, dữ liệu thử đã được xóa.");
            return new RedirectResult(DuongDan.Tao("trang_chu"));
        }
        if (yc.DuLieu.CoTep) return new ContentResult { StatusCode = 400, ContentType = "text/plain; charset=utf-8", Content = "Chế độ thực hành không cho tải tệp lên. Bấm Kết thúc thực hành để làm việc thật." };
        if (luc - phien.CapNhat > TimeSpan.FromMinutes(1)) db.ThucHanhPhien.Where(p => p.Id == phien.Id).ExecuteUpdate(s => s.SetProperty(p => p.CapNhat, luc));
        yc.VaoKhoThu(ten);
        return null;
    }

    private ContentResult TrangLoi(YeuCau yc, Exception e)
    {
        while (e is System.Reflection.TargetInvocationException or LoiMau && e.InnerException is not null) e = e.InnerException;
        if (e is KhongTimThay) return LoiChung.Trang(404);
        log.LogError(e, "Lỗi khi xử lý {PhuongThuc} {DuongDan}", yc.Http.Request.Method, yc.Http.Request.Path);
        return LoiChung.Trang(500);
    }
}

/// <summary>Trang báo lỗi đơn giản, không cần CSDL.</summary>
public static class LoiChung
{
    public static ContentResult Trang(int ma) => new() { StatusCode = ma, ContentType = "text/html; charset=utf-8", Content = Html(ma) };

    public static string Html(int ma)
    {
        var (tieuDe, nd) = ma switch
        {
            404 => ("Không tìm thấy trang", "Địa chỉ này không có, hoặc dữ liệu đã bị xóa."),
            413 => ("Tệp quá lớn", "Dữ liệu gửi lên vượt quá dung lượng cho phép."),
            _ => ("Hệ thống gặp lỗi", "Thao tác vừa rồi chưa được lưu. Hãy thử lại; nếu vẫn lỗi, báo quản trị hệ thống kèm thời điểm gặp lỗi."),
        };
        return $"<!doctype html><html lang=\"vi\"><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width, initial-scale=1\"><title>{tieuDe}</title>"
            + "<link rel=\"stylesheet\" href=\"/static/vendor/bootstrap/bootstrap.min.css\"></head><body class=\"container py-5\">"
            + $"<h1 class=\"h4\">{tieuDe}</h1><p>{nd}</p><p><a class=\"btn btn-outline-secondary\" href=\"/\">Về trang Tổng quan</a></p></body></html>";
    }
}
