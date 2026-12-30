using System.Security.Cryptography;
using System.Text;

namespace KhoHstl.NghiepVu;

/// <summary>Mật khẩu theo định dạng của bản cũ: pbkdf2_sha256$số_vòng$muối$băm. Người dùng không phải đặt lại mật khẩu.</summary>
public static class MatKhau
{
    public const int SoVong = 1_000_000;
    private const string KyTu = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";

    public static string TaoBam(string matKhau, int soVong = SoVong)
    {
        var muoi = RandomNumberGenerator.GetString(KyTu, 22);
        return $"pbkdf2_sha256${soVong}${muoi}${Bam(matKhau, muoi, soVong)}";
    }

    public static bool Dung(string matKhau, string bam)
    {
        var p = bam.Split('$');
        if (p.Length != 4 || p[0] != "pbkdf2_sha256" || !int.TryParse(p[1], out var n) || n < 1) return false;
        return CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(Bam(matKhau, p[2], n)), Encoding.ASCII.GetBytes(p[3]));
    }

    private static string Bam(string mk, string muoi, int n) =>
        Convert.ToBase64String(Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(mk), Encoding.UTF8.GetBytes(muoi), n, HashAlgorithmName.SHA256, 32));
}
