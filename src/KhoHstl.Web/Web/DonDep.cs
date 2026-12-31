using KhoHstl.DuLieu;

namespace KhoHstl.Web;

/// <summary>Việc dọn dẹp chạy nền mỗi giờ: phiên đăng nhập hết hạn, kho thử không còn dùng.</summary>
public sealed class DonDep(IServiceScopeFactory f, ILogger<DonDep> log) : BackgroundService
{
    /// <summary>Tệp Excel xem trước rồi bỏ dở (đóng trình duyệt, hết phiên): không để danh sách khách hàng nằm lại trên máy chủ.</summary>
    public static void DonTepTam(string thuMuc)
    {
        if (!Directory.Exists(thuMuc)) return;
        foreach (var t in Directory.EnumerateFiles(thuMuc, "*.tam"))
            if (File.GetLastWriteTimeUtc(t) < DateTime.UtcNow.AddDays(-1)) File.Delete(t);
    }

    protected override async Task ExecuteAsync(CancellationToken c)
    {
        while (!c.IsCancellationRequested)
        {
            try
            {
                using var s = f.CreateScope();
                var db = s.ServiceProvider.GetRequiredService<KhoDb>();
                DonTepTam(Path.Combine(CauHinh.Chung.THU_MUC_TEP, "nhap_tam"));
                Phien.DonHetHan(db);
                NghiepVu.KhoThu.DonHetHan(db);
            }
            catch (Exception e) { log.LogWarning(e, "Dọn phiên hết hạn chưa được, sẽ thử lại sau"); }
            await Task.Delay(TimeSpan.FromHours(1), c);
        }
    }
}
