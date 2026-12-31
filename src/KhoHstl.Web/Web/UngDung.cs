using System.Security.Cryptography;
using KhoHstl.DuLieu;
using KhoHstl.GiaoDien;
using KhoHstl.Lenh;
using KhoHstl.NghiepVu;
using KhoHstl.Web;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc.ModelBinding.Binders;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.StaticFiles;

namespace KhoHstl.Web;

/// <summary>Dựng ứng dụng web: dịch vụ, bảo mật, tệp tĩnh, các trang.</summary>
public static class UngDung
{
    public static WebApplication Tao(string[] args, Action<WebApplicationBuilder>? them = null)
    {
        ThreadPool.SetMinThreads(200, 200); // truy vấn CSDL chạy đồng bộ: có sẵn luồng cho lúc đông người

        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { Args = args, ContentRootPath = LenhQuanTri.ThuMucGoc });
        CauHinh.Chung = LenhQuanTri.DocCauHinh(builder.Configuration);
        var ch = CauHinh.Chung;
        var thanToiDa = ch.TepToiDaByte * 5;

        builder.WebHost.ConfigureKestrel(k => { k.Limits.MaxRequestBodySize = thanToiDa; k.AddServerHeader = false; });
        builder.Services.Configure<FormOptions>(o => { o.ValueCountLimit = 20000; o.MultipartBodyLengthLimit = thanToiDa; o.ValueLengthLimit = 32 * 1024 * 1024; o.KeyLengthLimit = 8192; });

        builder.Services.AddDbContext<KhoDb>(o => KhoDbFactory.CauHinhKetNoi(ch.KET_NOI, (Microsoft.EntityFrameworkCore.DbContextOptionsBuilder<KhoDb>)o), optionsLifetime: ServiceLifetime.Singleton);
        builder.Services.AddScoped<NguCanh>();
        var khoa = builder.Services.AddDataProtection().SetApplicationName("KhoHstl").PersistKeysToFileSystem(new(Path.GetFullPath(ch.THU_MUC_KHOA, LenhQuanTri.ThuMucGoc)));
        if (OperatingSystem.IsWindows()) khoa.ProtectKeysWithDpapi(protectToLocalMachine: true);
        builder.Services.AddAntiforgery(o =>
        {
            o.FormFieldName = "csrfmiddlewaretoken";
            o.HeaderName = "X-CSRFToken";
            o.Cookie.Name = "csrftoken";
            o.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
            o.Cookie.SameSite = SameSiteMode.Lax;
            o.SuppressXFrameOptionsHeader = true;
        });
        builder.Logging.AddFilter("Microsoft.EntityFrameworkCore", LogLevel.Error); // cảnh báo của EF lặp ở mọi lượt mở trang, làm đầy Event Log
        builder.Services.AddControllers(o =>
        {
            o.Filters.Add<BoLocYeuCau>();
            // Tham số của trang chỉ lấy từ đường dẫn; dữ liệu biểu mẫu đọc qua lớp Bieu.
            o.ValueProviderFactories.Clear();
            o.ValueProviderFactories.Add(new RouteValueProviderFactory());
            o.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
        }).AddApplicationPart(typeof(UngDung).Assembly);

        var tepTinh = Path.Combine(LenhQuanTri.ThuMucGoc, "wwwroot", "static");
        var maTep = new System.Collections.Concurrent.ConcurrentDictionary<string, string>();
        builder.Services.AddSingleton(_ =>
        {
            var bo = TheRieng.DangKy(new BoDungTrang(Path.Combine(LenhQuanTri.ThuMucGoc, "Mau")));
            bo.TepTinh = t => maTep.GetOrAdd(t, x =>
            {
                var tep = Path.Combine(tepTinh, x);
                return "/static/" + x + (File.Exists(tep) ? "?v=" + Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(tep)))[..12] : "");
            });
            return bo;
        });
        builder.Services.AddHostedService<DonDep>();
        them?.Invoke(builder);

        var app = builder.Build();
        app.UseExceptionHandler(x => x.Run(async c =>
        {
            var e = c.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>()?.Error;
            c.Response.StatusCode = (e as BadHttpRequestException)?.StatusCode ?? 500;
            c.Response.ContentType = "text/html; charset=utf-8";
            await c.Response.WriteAsync(LoiChung.Html(c.Response.StatusCode));
        }));
        app.Use(async (c, tiep) =>
        {
            // Trên IIS giới hạn của Kestrel không có tác dụng nên đặt cho từng yêu cầu.
            if (c.Features.Get<IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } gh) gh.MaxRequestBodySize = thanToiDa;
            var h = c.Response.Headers;
            h.XFrameOptions = "DENY";
            h.XContentTypeOptions = "nosniff";
            h["Referrer-Policy"] = "same-origin";
            h["Cross-Origin-Opener-Policy"] = "same-origin";
            if (c.Request.IsHttps) h.StrictTransportSecurity = "max-age=31536000";
            await tiep();
            if (c.Response is { StatusCode: 404, HasStarted: false, ContentLength: null, ContentType: null })
            {
                c.Response.ContentType = "text/html; charset=utf-8";
                await c.Response.WriteAsync(LoiChung.Html(404));
            }
        });
        var kieu = new FileExtensionContentTypeProvider();
        kieu.Mappings[".webmanifest"] = "application/manifest+json";
        app.UseStaticFiles(new StaticFileOptions
        {
            ContentTypeProvider = kieu,
            OnPrepareResponse = c => c.Context.Response.Headers.CacheControl = c.Context.Request.Query.ContainsKey("v") ? "public, max-age=31536000, immutable" : "no-cache",
        });
        app.MapControllers();
        return app;
    }
}
