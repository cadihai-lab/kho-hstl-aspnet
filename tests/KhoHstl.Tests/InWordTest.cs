using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
using DocumentFormat.OpenXml.Wordprocessing;
using KhoHstl.DuLieu;
using KhoHstl.NenTang;
using KhoHstl.In;

namespace KhoHstl.Tests;

public class InWordTest
{
    private const string DAU = "<!doctype html><html lang=\"vi\"><head><meta charset=\"utf-8\"><title>M04 Mục lục, thử</title><style>\n@page { size: A4 landscape; margin: 15mm 12mm; }\n.x > b { color: red }</style></head><body><div class=\"huong-dan\">Chỉ dẫn không in</div>";

    internal static T Mo<T>(byte[] tep, Func<MainDocumentPart, T> xem)
    {
        using var w = WordprocessingDocument.Open(new MemoryStream(tep), false);
        var loi = new OpenXmlValidator(FileFormatVersions.Office2019).Validate(w).Select(e => e.Description + " @ " + e.Path?.XPath).Take(5).ToList();
        Assert.True(loi.Count == 0, string.Join("\n", loi));
        return xem(w.MainDocumentPart!);
    }

    private static List<string> Doan(OpenXmlElement e) => [.. e.Descendants<Paragraph>().Select(p => p.InnerText).Where(t => t != "")];

    [Fact]
    public void Doi_mau_in_giu_noi_dung_bo_phan_chi_dan()
    {
        var tep = InWord.Doi(DAU + "<h1>Mục lục</h1><p>Gồm:&nbsp;<b>2</b> hồ sơ &amp; tài liệu.<br>\nBằng chữ: hai</p></body></html>");
        Mo(tep, m =>
        {
            Assert.Equal(["Mục lục", "Gồm:\u00a02 hồ sơ & tài liệu.Bằng chữ: hai"], Doan(m.Document!.Body!));
            Assert.Equal("2", Assert.Single(m.Document.Body!.Descendants<Run>(), r => r.RunProperties?.Bold is not null && r.InnerText == "2").InnerText);
            var kho = m.Document.Body!.Descendants<PageSize>().Single();
            Assert.Equal((16838u, 11906u), (kho.Width!.Value, kho.Height!.Value));
            return 0;
        });
        Assert.Equal("M04 Mục lục, thử", InWord.TieuDe(DAU));
    }

    [Fact]
    public void Bang_co_o_gop_va_dong_dau_lap_lai_moi_trang()
    {
        var tep = InWord.Doi(DAU + "<table class=\"in\"><thead><tr><th rowspan=\"2\">STT</th><th colspan=\"2\">Giờ</th></tr><tr><th>Vào</th><th>Ra</th></tr></thead><tbody><tr><td class=\"giua\">1</td><td>8:00</td><td></td></tr></tbody></table>");
        Mo(tep, m =>
        {
            var b = m.Document!.Body!.Descendants<Table>().Single();
            Assert.Equal(3, b.GetFirstChild<TableGrid>()!.Count());
            var dong = b.Elements<TableRow>().ToList();
            Assert.Equal([true, true, false], dong.Select(d => d.TableRowProperties?.GetFirstChild<TableHeader>() is not null));
            Assert.Equal([2, 3, 3], dong.Select(d => d.Elements<TableCell>().Count()));
            Assert.Equal(2, dong[0].Elements<TableCell>().Last().TableCellProperties!.GridSpan!.Val!.Value);
            Assert.Equal(2, b.Descendants<VerticalMerge>().Count());
            return 0;
        });
    }

    [Fact]
    public void Chu_ky_xep_canh_nhau_va_ma_qr_thanh_anh()
    {
        var tep = InWord.Doi(DAU + $"<div class=\"bia\"><div class=\"hs\">HỒ SƠ</div><div class=\"duoi\"><div>Số</div><div class=\"qr\">{MaQr.Svg("VH-1&2", 2)}<div>VH-1</div></div></div></div><div class=\"ky\"><div><b>NGƯỜI LẬP</b><i>(Ký)</i></div><div><b>GIÁM ĐỐC</b><i>(Ký)</i></div></div>");
        Mo(tep, m =>
        {
            Assert.Single(m.ImageParts);
            var ky = m.Document!.Body!.Elements<Table>().Last();
            Assert.Equal(["NGƯỜI LẬP(Ký)", "GIÁM ĐỐC(Ký)"], ky.Descendants<TableCell>().Select(c => c.InnerText));
            return 0;
        });
    }

    [Fact]
    public void Nut_tai_word_chi_gan_vao_mau_in()
    {
        Assert.True(InWord.LaMauIn("ho_so/in_m04.html") && InWord.LaMauIn("kho/nhan_m08.html") && InWord.LaMauIn("kho/so_m09_in.html") && InWord.LaMauIn("kiem_ke/bien_ban.html"));
        Assert.False(InWord.LaMauIn("ho_so/ho_so_ds.html") || InWord.LaMauIn("khai_thac/bien_ban_form.html") || InWord.LaMauIn("ho_so/tiep_nhan.html"));
        Assert.Contains("href=\"/a/?id=1&amp;id=2&amp;word=1\"", InWord.ThemNut(DAU, "/a/?id=1&id=2"));
    }
}

public class GayTest
{
    private static readonly Gay.Nhan MOT = new("VH-KTNQ-2010-0001", "Chi nhánh Khánh Hòa", "Phòng Kế toán", "", "Chứng từ kế toán tháng 01/2010", "2010", "10 năm");

    [Theory]
    [InlineData(5.1), InlineData(0.9)]
    public void Gay_ho_so_ngoai_kho_cho_phep_thi_tu_choi(double rong) => Assert.Throws<LoiNghiepVu>(() => Gay.Tao([MOT], Gay.HO_SO, rong, 25));

    [Theory]
    [InlineData(10.1), InlineData(1.9)]
    public void Gay_hop_ngoai_kho_cho_phep_thi_tu_choi(double rong) => Assert.Throws<LoiNghiepVu>(() => Gay.Tao([MOT], Gay.HOP, rong, 25));

    [Theory]
    [InlineData(1.5, 13), InlineData(3, 6), InlineData(4, 5), InlineData(5, 4)]
    public void Gay_dung_be_rong_va_xep_du_mot_hang(double rong, int motHang)
    {
        var tep = Gay.Tao([.. Enumerable.Range(1, motHang + 1).Select(i => MOT with { Ma = "M" + i })], Gay.HO_SO, rong, 25);
        InWordTest.Mo(tep, m =>
        {
            var bang = m.Document!.Body!.Elements<Table>().ToList();
            Assert.Equal(2, bang.Count); // hàng thứ hai sang trang sau
            var o = bang[0].Elements<TableRow>().First().Elements<TableCell>().ToList();
            Assert.Equal(motHang, o.Count(x => x.TableCellProperties!.TableCellBorders is not null)); // không tính khoảng trống để cắt
            Assert.Equal(((int)Math.Round(rong / 2.54 * 1440)).ToString(), o[0].TableCellProperties!.TableCellWidth!.Width!.Value);
            Assert.Equal(motHang + 1, m.ImageParts.Count());
            return 0;
        });
    }

    /// <summary>Thứ tự người dùng yêu cầu 31/12/2026: tên đơn vị, mã QR, tên hồ sơ, năm, thời hạn bảo quản; tên hồ sơ là chữ lớn nhất.</summary>
    [Theory]
    [InlineData(1.5, 25), InlineData(3, 25), InlineData(5, 25), InlineData(5, 10)]
    public void Du_noi_dung_dung_thu_tu_va_ten_ho_so_noi_nhat(double rong, double cao) => InWordTest.Mo(Gay.Tao([MOT], Gay.HO_SO, rong, cao), m =>
    {
        var hang = m.Document!.Body!.Elements<Table>().Single().Elements<TableRow>().ToList();
        Assert.Equal(5, hang.Count);
        Assert.Contains("Phòng Kế toán", hang[0].InnerText);
        Assert.NotEmpty(hang[1].Descendants<Drawing>());
        Assert.Contains(MOT.Ma, hang[1].InnerText);
        Assert.Equal(MOT.TieuDe, hang[2].InnerText);
        Assert.Contains("2010", hang[3].InnerText);
        Assert.Contains("10\u00A0năm", hang[4].InnerText);
        Assert.Equal((int)Math.Round(cao / 2.54 * 1440), hang.Sum(h => (int)h.TableRowProperties!.GetFirstChild<TableRowHeight>()!.Val!.Value), 5.0);
        static int Co(TableRow h) => h.Descendants<FontSize>().Max(x => int.Parse(x.Val!));
        Assert.True(Co(hang[2]) > Co(hang[0]) && Co(hang[2]) >= Co(hang[4]), $"{Co(hang[0])} {Co(hang[2])} {Co(hang[4])}");
        return 0;
    });

    [Fact]
    public void Thieu_nam_hay_thoi_han_thi_de_cho_trong_ghi_tay() => InWordTest.Mo(Gay.Tao([MOT with { Nam = "", ThoiHan = "" }], Gay.HO_SO, 3, 25), m => { Assert.Equal(2, m.Document!.Body!.InnerText.Split("…………").Length - 1); return 0; });

    [Fact]
    public void Ten_rat_dai_thi_thu_nho_roi_cat() => InWordTest.Mo(Gay.Tao([MOT with { TieuDe = string.Concat(Enumerable.Repeat("Hồ sơ rất dài ", 80)) }], Gay.HO_SO, 1.5, 10), m => { Assert.EndsWith("…", m.Document!.Body!.Descendants<TableRow>().ElementAt(2).InnerText); return 0; });

    /// <summary>Ngày trong tên không bị bẻ giữa số: cả "02/01/2023" (4,556 lần cỡ chữ) phải nằm trong lòng ô 28 mm.</summary>
    [Fact]
    public void Ngay_trong_ten_khong_bi_be() => InWordTest.Mo(Gay.Tao([MOT with { TieuDe = "Chứng từ kế toán ngày 02/01/2023" }], Gay.HO_SO, 3, 25), m =>
    {
        var co = m.Document!.Body!.Descendants<TableRow>().ElementAt(2).Descendants<FontSize>().Max(x => int.Parse(x.Val!)) / 2.0;
        Assert.InRange(co * 4.556, 60, 28 / 25.4 * 72);
        return 0;
    });

    /// <summary>"20 năm" (3,17 lần cỡ chữ) phải nằm trọn một dòng trong lòng ô 13 mm của gáy hẹp nhất.</summary>
    [Fact]
    public void Thoi_han_tren_gay_hep_khong_bi_be() => InWordTest.Mo(Gay.Tao([MOT with { ThoiHan = "20 năm" }], Gay.HO_SO, 1.5, 25), m =>
    {
        var co = m.Document!.Body!.Descendants<TableRow>().ElementAt(4).Descendants<FontSize>().Max(x => int.Parse(x.Val!)) / 2.0;
        Assert.InRange(co * 3.17, 25, 13 / 25.4 * 72);
        return 0;
    });

    /// <summary>Người dùng yêu cầu 31/12/2026: gáy hồ sơ 5 cm, gáy hộp 10 cm. Hai gáy hộp 10 cm vừa một tờ A4.</summary>
    [Fact]
    public void Co_san_la_5_cm_va_10_cm()
    {
        Assert.Equal((5.0, 10.0), (Gay.HO_SO.RongMacDinh, Gay.HOP.RongMacDinh));
        InWordTest.Mo(Gay.Tao([MOT, MOT], Gay.HOP, 10, 25), m => { Assert.Single(m.Document!.Body!.Elements<Table>()); return 0; });
    }

    [Fact]
    public void Gay_hep_thi_chu_xoay_doc() => InWordTest.Mo(Gay.Tao([MOT], Gay.HO_SO, 2, 25), m => { Assert.Equal(2, m.Document!.Body!.Descendants<TextDirection>().Count()); return 0; });

    [Fact]
    public void Ten_tren_gay_hop_gom_theo_loai_viec()
    {
        Assert.Equal("Chứng từ kế toán", Gay.TenGop(["Chứng từ kế toán ngày 01/02/2010", "Chứng từ kế toán ngày 02/02/2010"]));
        Assert.Equal("Chứng từ kế toán; Sổ quỹ", Gay.TenGop(["Sổ quỹ năm 2010", "Chứng từ kế toán ngày 01/02/2010", "Chứng từ kế toán ngày 02/02/2010"]));
        Assert.Equal("Hồ sơ tín dụng (9 hồ sơ)", Gay.TenGop([.. Enumerable.Range(0, 9).Select(i => $"Hồ sơ tín dụng {(char)('A' + i)}")]));
        Assert.Equal("Một; Hai; Ba; Bốn và 2 hồ sơ khác", Gay.TenGop(["Một", "Hai", "Ba", "Bốn", "Năm", "Sáu"]));
        Assert.Equal("20 năm 2010", Gay.TenGop(["20 năm 2010"])); // cắt hết thì giữ nguyên
        Assert.Equal("", Gay.TenGop([]));
    }

    [Fact]
    public void Khoang_nam() => Assert.Equal(("2010", "2010 – 2012", ""), (Gay.KhoangNam(2010, 2010), Gay.KhoangNam(2010, 2012), Gay.KhoangNam(null, null)));
}
