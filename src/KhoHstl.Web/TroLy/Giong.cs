using System.Text.Json;

namespace KhoHstl.TroLy;

/// <summary>
/// Nhận giọng nói tiếng Việt bằng Vosk, chạy ngay trên máy chủ (không gửi âm thanh ra ngoài). Trình duyệt ghi âm, đổi sang PCM 16 bit, mono, 16 kHz.
/// Mô hình nạp một lần khi có người dùng micro lần đầu (vài giây) và giữ trong bộ nhớ. Âm thanh không được lưu.
/// </summary>
public static class Giong
{
    public const int TAN_SO = 16000, GIAY_TOI_DA = 15, BYTE_TOI_DA = TAN_SO * 2 * GIAY_TOI_DA;

    /// <summary>Không có thư mục mô hình thì khung chat ẩn nút micro, các chức năng khác vẫn chạy.</summary>
    public static Func<bool> SanSang { get; internal set; } = () => Directory.Exists(ThuMuc);
    public static Func<byte[], string> NhanDang { get; internal set; } = Nghe;

    private static string ThuMuc => Path.GetFullPath(CauHinh.Chung.THU_MUC_GIONG, AppContext.BaseDirectory);
    private static readonly Lazy<Vosk.Model> _moHinh = new(() => { Vosk.Vosk.SetLogLevel(-1); return new(ThuMuc); });

    private static string Nghe(byte[] pcm)
    {
        using var r = new Vosk.VoskRecognizer(_moHinh.Value, TAN_SO);
        r.AcceptWaveform(pcm, pcm.Length);
        using var d = JsonDocument.Parse(r.FinalResult());
        return d.RootElement.TryGetProperty("text", out var t) ? t.GetString()!.Trim() : "";
    }
}

/// <summary>Mỗi người hỏi tối đa 30 lần trong một phút (tính từ câu đầu của phút đó).</summary>
public static class GioiHan
{
    private const int MOI_PHUT = 30;
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<long, (DateTime Tu, int So)> _dem = new();
    public static bool Qua(long nguoiDungId)
    {
        var gio = Gio.BayGio();
        return _dem.AddOrUpdate(nguoiDungId, _ => (gio, 1), (_, c) => gio - c.Tu is { TotalSeconds: >= 0 and < 60 } ? (c.Tu, c.So + 1) : (gio, 1)).So > MOI_PHUT;
    }
    internal static void Xoa() => _dem.Clear();
}
