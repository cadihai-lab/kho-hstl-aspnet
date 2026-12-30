using System.Text;
using KhoHstl.GiaoDien;
using Net.Codecrete.QrCodeGenerator;

namespace KhoHstl.NenTang;

/// <summary>Mã QR (loại thường, không phải Micro QR vì camera điện thoại phần lớn không đọc được Micro QR), mức sửa lỗi từ M trở lên.</summary>
public static class MaQr
{
    /// <summary>Hình SVG chèn thẳng vào trang, vien: số ô trắng quanh mã.</summary>
    public static AnToan Svg(string chu, int vien)
    {
        var qr = QrCode.EncodeText(chu, QrCode.Ecc.Medium);
        var s = new StringBuilder();
        int dong = 0, cot = 0;
        for (var y = 0; y < qr.Size; y++)
            for (var x = 0; x < qr.Size; x++)
            {
                if (!qr.GetModule(x, y)) continue;
                var dau = x;
                while (x < qr.Size && qr.GetModule(x, y)) x++;
                if (s.Length == 0) s.Append($"M{dau + vien} {y + vien}.5"); else s.Append($"m{dau - cot} {y - dong}");
                s.Append($"h{x - dau}");
                (dong, cot) = (y, x);
            }
        var canh = qr.Size + 2 * vien;
        return new($"<svg viewBox=\"0 0 {canh} {canh}\" class=\"segno\" data-ma=\"{System.Net.WebUtility.HtmlEncode(chu)}\"><path class=\"qrline\" stroke=\"#000\" d=\"{s}\"/></svg>");
    }

    /// <summary>Ảnh PNG để chèn vào tệp Word: mỗi ô 8 điểm ảnh, viền trắng 2 ô.</summary>
    public static byte[] Png(string chu) => QrCode.EncodeText(chu, QrCode.Ecc.Medium).ToPngBitmap(2, 8);
}
