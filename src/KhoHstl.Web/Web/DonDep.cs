using KhoHstl.DuLieu;

namespace KhoHstl.Web;

/// <summary>Việc dọn dẹp chạy nền mỗi giờ: phiên đăng nhập hết hạn, kho thử không còn dùng.</summary>
public sealed class DonDep(IServiceScopeFactory f, ILogger<DonDep> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken c)
    {
        while (!c.IsCancellationRequested)
        {
            try
            {
                using var s = f.CreateScope();
                var db = s.ServiceProvider.GetRequiredService<KhoDb>();
                Phien.DonHetHan(db);
                NghiepVu.KhoThu.DonHetHan(db);
            }
            catch (Exception e) { log.LogWarning(e, "Dọn phiên hết hạn chưa được, sẽ thử lại sau"); }
            await Task.Delay(TimeSpan.FromHours(1), c);
        }
    }
}
