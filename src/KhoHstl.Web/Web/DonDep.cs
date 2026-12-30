using KhoHstl.DuLieu;

namespace KhoHstl.Web;

/// <summary>Việc dọn dẹp chạy nền mỗi giờ: phiên đăng nhập hết hạn.</summary>
public sealed class DonDep(IServiceScopeFactory f, ILogger<DonDep> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken c)
    {
        while (!c.IsCancellationRequested)
        {
            try
            {
                using var s = f.CreateScope();
                Phien.DonHetHan(s.ServiceProvider.GetRequiredService<KhoDb>());
            }
            catch (Exception e) { log.LogWarning(e, "Dọn phiên hết hạn chưa được, sẽ thử lại sau"); }
            await Task.Delay(TimeSpan.FromHours(1), c);
        }
    }
}
