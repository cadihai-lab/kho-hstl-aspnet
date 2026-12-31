using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using A = DocumentFormat.OpenXml.Drawing;
using DW = DocumentFormat.OpenXml.Drawing.Wordprocessing;
using P = DocumentFormat.OpenXml.Drawing.Pictures;

namespace KhoHstl.In;

/// <summary>Các mảnh dựng tệp Word dùng chung cho mẫu in và gáy.</summary>
internal sealed class TepWord
{
    private readonly MemoryStream _ra = new();
    private readonly WordprocessingDocument _w;
    private readonly MainDocumentPart _chinh;
    private uint _anh;
    public Body Than { get; } = new();

    public TepWord(string tieuDe)
    {
        _w = WordprocessingDocument.Create(_ra, WordprocessingDocumentType.Document);
        _w.PackageProperties.Title = tieuDe;
        _chinh = _w.AddMainDocumentPart();
        _chinh.Document = new(Than);
        _chinh.AddNewPart<StyleDefinitionsPart>().Styles = new(
            new DocDefaults(new RunPropertiesDefault(new RunPropertiesBaseStyle(Phong(), new FontSize { Val = "24" }, new FontSizeComplexScript { Val = "24" }, new Languages { Val = "vi-VN", EastAsia = "vi-VN" })),
                new ParagraphPropertiesDefault(new ParagraphPropertiesBaseStyle(new SpacingBetweenLines { Before = "0", After = "0", Line = "240", LineRule = LineSpacingRuleValues.Auto }))),
            new Style(new StyleName { Val = "Normal" }, new PrimaryStyle()) { Type = StyleValues.Paragraph, StyleId = "Normal", Default = true });
        _chinh.AddNewPart<DocumentSettingsPart>().Settings = new(new Compatibility(new CompatibilitySetting { Name = CompatSettingNameValues.CompatibilityMode, Uri = "http://schemas.microsoft.com/office/word", Val = "15" }));
    }

    public static RunFonts Phong() => new() { Ascii = "Times New Roman", HighAnsi = "Times New Roman", ComplexScript = "Times New Roman", EastAsia = "Times New Roman" };
    public static int Twip(double mm) => (int)Math.Round(mm / 25.4 * 1440);
    public static int TwipPt(double pt) => (int)Math.Round(pt * 20);

    public byte[] Xong(bool ngang, double leDoc, double leNgang)
    {
        var (r, c) = ngang ? (16838u, 11906u) : (11906u, 16838u);
        var kho = new PageSize { Width = r, Height = c };
        if (ngang) kho.Orient = PageOrientationValues.Landscape;
        var (d, n) = (Twip(leDoc), (uint)Twip(leNgang));
        Than.AppendChild(new SectionProperties(kho, new PageMargin { Top = d, Bottom = d, Left = n, Right = n, Header = 0, Footer = 0, Gutter = 0 }));
        _w.Dispose();
        return _ra.ToArray();
    }

    public static Run Chu(string s, double pt, bool dam = false, bool nghieng = false, bool gach = false, bool hoa = false)
    {
        var p = new RunProperties();
        if (dam) p.Append(new Bold());
        if (nghieng) p.Append(new Italic());
        if (hoa) p.Append(new Caps());
        var co = ((int)Math.Round(pt * 2)).ToString();
        p.Append(new FontSize { Val = co }, new FontSizeComplexScript { Val = co });
        if (gach) p.Append(new Underline { Val = UnderlineValues.Single });
        return new(p, new Text(s) { Space = SpaceProcessingModeValues.Preserve });
    }

    public static ParagraphProperties CachDoan(JustificationValues canh, double truocPt = 0, double sauPt = 0, bool giuDongDuoi = false)
    {
        var p = new ParagraphProperties();
        if (giuDongDuoi) p.Append(new KeepNext());
        p.Append(new SpacingBetweenLines { Before = TwipPt(truocPt).ToString(), After = TwipPt(sauPt).ToString() }, new Justification { Val = canh });
        return p;
    }

    /// <summary>Đoạn gần như không có chiều cao: Word bắt buộc có một đoạn giữa hai bảng và ở cuối ô chứa bảng.</summary>
    public static Paragraph DoanMong(bool sangTrang = false)
    {
        var p = new ParagraphProperties();
        if (sangTrang) p.Append(new PageBreakBefore());
        p.Append(new SpacingBetweenLines { Before = "0", After = "0", Line = "20", LineRule = LineSpacingRuleValues.Exact }, new ParagraphMarkRunProperties(new FontSize { Val = "2" }));
        return new(p);
    }

    public static Table Bang(IEnumerable<int> cot, bool ke, int leO = 60)
    {
        var ds = cot.ToList();
        EnumValue<BorderValues> k = ke ? BorderValues.Single : BorderValues.None;
        var tt = new TableProperties(new TableWidth { Width = ds.Sum().ToString(), Type = TableWidthUnitValues.Dxa },
            new TableBorders(new TopBorder { Val = k, Size = 4 }, new LeftBorder { Val = k, Size = 4 }, new BottomBorder { Val = k, Size = 4 }, new RightBorder { Val = k, Size = 4 },
                new InsideHorizontalBorder { Val = k, Size = 4 }, new InsideVerticalBorder { Val = k, Size = 4 }),
            new TableLayout { Type = TableLayoutValues.Fixed },
            new TableCellMarginDefault(new TableCellLeftMargin { Width = (short)leO, Type = TableWidthValues.Dxa }, new TableCellRightMargin { Width = (short)leO, Type = TableWidthValues.Dxa }));
        return new(tt, new TableGrid(ds.Select(c => new GridColumn { Width = c.ToString() })));
    }

    public static TableRow Dong(bool lapLai = false, double? caoMm = null, bool dungCao = false)
    {
        var p = new TableRowProperties(new CantSplit());
        if (caoMm is { } c) p.Append(new TableRowHeight { Val = (uint)Twip(c), HeightType = dungCao ? HeightRuleValues.Exact : HeightRuleValues.AtLeast });
        if (lapLai) p.Append(new TableHeader());
        return new(p);
    }

    public static TableCell O(int rong, int gop = 1, MergedCellValues? gopDoc = null, TableCellBorders? vien = null, TextDirectionValues? huong = null, TableVerticalAlignmentValues? doc = null)
    {
        var p = new TableCellProperties(new TableCellWidth { Width = rong.ToString(), Type = TableWidthUnitValues.Dxa });
        if (gop > 1) p.Append(new GridSpan { Val = gop });
        if (gopDoc is { } g) p.Append(new VerticalMerge { Val = g });
        if (vien is not null) p.Append(vien);
        if (huong is { } h) p.Append(new TextDirection { Val = h });
        if (doc is { } d) p.Append(new TableCellVerticalAlignment { Val = d });
        return new(p);
    }

    public Run Qr(string chu, double canhMm)
    {
        var anh = _chinh.AddImagePart(ImagePartType.Png);
        anh.FeedData(new MemoryStream(MaQr.Png(chu)));
        var (id, emu, so) = (_chinh.GetIdOfPart(anh), (long)(canhMm * 36000), ++_anh);
        return new(new Drawing(new DW.Inline(new DW.Extent { Cx = emu, Cy = emu }, new DW.EffectExtent { LeftEdge = 0, TopEdge = 0, RightEdge = 0, BottomEdge = 0 }, new DW.DocProperties { Id = so, Name = $"QR {so}", Description = $"Mã QR: {chu}" },
            new A.Graphic(new A.GraphicData(new P.Picture(new P.NonVisualPictureProperties(new P.NonVisualDrawingProperties { Id = so, Name = $"qr{so}.png" }, new P.NonVisualPictureDrawingProperties()),
                new P.BlipFill(new A.Blip { Embed = id }, new A.Stretch(new A.FillRectangle())),
                new P.ShapeProperties(new A.Transform2D(new A.Offset { X = 0, Y = 0 }, new A.Extents { Cx = emu, Cy = emu }), new A.PresetGeometry(new A.AdjustValueList()) { Preset = A.ShapeTypeValues.Rectangle })))
            { Uri = "http://schemas.openxmlformats.org/drawingml/2006/picture" })) { DistanceFromTop = 0, DistanceFromBottom = 0, DistanceFromLeft = 0, DistanceFromRight = 0 }));
    }
}
