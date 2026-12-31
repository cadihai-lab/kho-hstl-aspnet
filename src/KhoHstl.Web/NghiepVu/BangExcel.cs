using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using ExcelDataReader;
using KhoHstl.DuLieu;

namespace KhoHstl.NghiepVu;

/// <summary>Đọc bảng tính gửi lên và tạo tệp Excel mẫu, tệp Excel báo cáo.</summary>
public static class BangExcel
{
    public const string LOAI = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    public const string DAU_VI_DU = "(Ví dụ, xóa dòng này)";
    public static readonly XLColor NEN_TIEU_DE = XLColor.FromHtml("#F7E8EC");

    static BangExcel() => Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

    public static bool LaDongViDu(string? s) => (s ?? "").Trim().ToLowerInvariant().StartsWith("(ví dụ", StringComparison.Ordinal);

    public sealed record Trang(string Ten, List<List<object?>> Dong);

    /// <summary>Đọc các trang của tệp .xlsx hoặc .xls. Ô ngày là DateTime, ô giờ là TimeSpan, số là double, ô trống là null, ô lỗi công
    /// thức là chữ "#VALUE!"…</summary>
    public static List<Trang> DocTrang(byte[] nd, bool chiTrangDau = false, bool boTrangAn = false)
    {
        using var r = ExcelReaderFactory.CreateReader(new MemoryStream(nd));
        var ra = new List<Trang>();
        do
        {
            if (boTrangAn && r.ResultsCount > 1 && r.VisibleState != "visible") continue;
            var ds = new List<List<object?>>();
            while (r.Read()) ds.Add([.. Enumerable.Range(0, r.FieldCount).Select(i => r.GetCellError(i) is { } l ? LoiO_(l) : r.GetValue(i) is var v && v is DBNull ? null : v)]);
            ra.Add(new(r.Name, ds));
        }
        while (!chiTrangDau && r.NextResult());
        return ra;
    }

    private static string LoiO_(CellError l) => l switch
    {
        CellError.NULL => "#NULL!", CellError.DIV0 => "#DIV/0!", CellError.REF => "#REF!", CellError.NAME => "#NAME?", CellError.NUM => "#NUM!", CellError.NA => "#N/A", _ => "#VALUE!",
    };

    /// <summary>0 → A, 25 → Z, 26 → AA.</summary>
    public static string TenCot(int j) => XLHelper.GetColumnLetterFromNumber(j + 1);

    /// <summary>Ô Excel ra chữ: ngày dạng dd/mm/yyyy, số nguyên không kèm ".0".</summary>
    public static string OChu(object? v) => v switch
    {
        null => "",
        DateTime d => d.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
        double d when d == Math.Floor(d) && Math.Abs(d) < 1e15 => ((long)d).ToString(CultureInfo.InvariantCulture),
        double d => d.ToString("R", CultureInfo.InvariantCulture),
        bool b => b ? "True" : "False",
        TimeSpan t => t.ToString(@"hh\:mm\:ss", CultureInfo.InvariantCulture),
        _ => Convert.ToString(v, CultureInfo.InvariantCulture) ?? "",
    };

    public static byte[] Byte(this IFormFile f)
    {
        using var m = new MemoryStream();
        using var s = f.OpenReadStream();
        s.CopyTo(m);
        return m.ToArray();
    }

    /// <summary>Đọc tệp .csv (UTF-8) hoặc .xlsx thành từng dòng theo tên cột chuẩn; khóa "_dong" là số dòng trong tệp.
    /// cot: tên cột trong tệp (không dấu, chữ thường) → tên chuẩn.</summary>
    public static List<Dictionary<string, string>> DocTep(IFormFile tep, IReadOnlyDictionary<string, string> cot, string[] batBuoc)
    {
        var ten = tep.FileName.ToLowerInvariant();
        List<List<string>> dong;
        if (ten.EndsWith(".xlsx")) dong = [.. DocTrang(tep.Byte(), true)[0].Dong.Select(r => r.ConvertAll(OChu))];
        else if (ten.EndsWith(".csv"))
        {
            try { dong = DocCsv(new UTF8Encoding(false, true).GetString(tep.Byte()).TrimStart('\ufeff')); }
            catch (DecoderFallbackException) { throw new LoiNghiepVu("Tệp CSV phải lưu dạng UTF-8."); }
        }
        else throw new LoiNghiepVu("Chỉ nhận tệp .xlsx hoặc .csv.");
        if (dong.Count == 0) throw new LoiNghiepVu("Tệp trống.");
        var tieuDe = dong[0].ConvertAll(c => cot.GetValueOrDefault(ChuViet.KhongDau(c).Trim()));
        var thieu = batBuoc.Where(c => !tieuDe.Contains(c)).ToList();
        if (thieu.Count > 0) throw new LoiNghiepVu($"Thiếu cột: {string.Join(", ", thieu)}. Dòng đầu phải là tiêu đề cột.");
        var ra = new List<Dictionary<string, string>>();
        for (var i = 1; i < dong.Count; i++)
        {
            if (dong[i].All(string.IsNullOrWhiteSpace)) continue;
            var d = new Dictionary<string, string>();
            for (var j = 0; j < tieuDe.Count && j < dong[i].Count; j++) if (tieuDe[j] is { } k) d[k] = dong[i][j].Trim();
            d["_dong"] = (i + 1).ToString(CultureInfo.InvariantCulture);
            ra.Add(d);
        }
        return ra;
    }

    public static List<List<string>> DocCsv(string s, char ngan = ',')
    {
        var ra = new List<List<string>>();
        var dong = new List<string>();
        var o = new StringBuilder();
        bool trongNhay = false, coGi = false;
        void HetDong() { if (coGi || o.Length > 0) dong.Add(o.ToString()); ra.Add(dong); (dong, coGi) = ([], false); o.Clear(); }
        for (var i = 0; i < s.Length; i++)
        {
            var c = s[i];
            if (trongNhay)
            {
                if (c != '"') o.Append(c);
                else if (i + 1 < s.Length && s[i + 1] == '"') { o.Append('"'); i++; }
                else trongNhay = false;
            }
            else if (c == '"' && o.Length == 0) (trongNhay, coGi) = (true, true);
            else if (c == ngan) { dong.Add(o.ToString()); o.Clear(); coGi = true; }
            else if (c is '\r' or '\n') { if (c == '\r' && i + 1 < s.Length && s[i + 1] == '\n') i++; HetDong(); }
            else { o.Append(c); coGi = true; }
        }
        if (coGi || o.Length > 0) HetDong();
        return ra;
    }

    public static string GhiCsv(IEnumerable<IEnumerable<object?>> ds)
    {
        var s = new StringBuilder("\ufeff");
        foreach (var d in ds)
            s.AppendJoin(',', d.Select(v => Convert.ToString(v, CultureInfo.InvariantCulture) ?? "").Select(t => t.AsSpan().ContainsAny("\",\r\n") ? $"\"{t.Replace("\"", "\"\"")}\"" : t)).Append("\r\n");
        return s.ToString();
    }

    // ---------------- Tạo tệp ----------------

    /// <summary>Ghi một giá trị vào ô, giữ đúng kiểu; chữ bắt đầu bằng "=" vẫn là chữ, không thành công thức.</summary>
    public static void Dat(IXLCell o, object? v)
    {
        switch (v)
        {
            case null or "": break;
            case string s: o.SetValue(s[0] == '\'' ? "'" + s : s); break;
            case bool b: o.SetValue(b); break;
            case DateOnly d: o.SetValue(d.ToDateTime(TimeOnly.MinValue)); o.Style.NumberFormat.Format = "dd/mm/yyyy"; break;
            case DateTime d: o.SetValue(d); break;
            default: o.SetValue(Convert.ToDouble(v, CultureInfo.InvariantCulture)); break;
        }
    }

    public static void ThemDong(IXLWorksheet t, IEnumerable<object?> ds, int dong)
    {
        var j = 1;
        foreach (var v in ds) Dat(t.Cell(dong, j++), v);
    }

    public static byte[] Luu(XLWorkbook wb)
    {
        using var m = new MemoryStream();
        wb.SaveAs(m);
        return m.ToArray();
    }

    private static void DongTieuDe(IXLWorksheet t, IReadOnlyList<string> ten, bool xuongDong = false)
    {
        ThemDong(t, ten, 1);
        var r = t.Range(1, 1, 1, ten.Count).Style;
        r.Font.Bold = true;
        r.Fill.BackgroundColor = NEN_TIEU_DE;
        if (xuongDong) { r.Alignment.WrapText = true; r.Alignment.Vertical = XLAlignmentVerticalValues.Top; }
    }

    /// <summary>Tệp mẫu đơn giản: trang dữ liệu và trang "Huong dan" chỉ gồm các dòng nêu ra.</summary>
    public static byte[] TaoMauGon(string tenTrang, string[] tieuDe, object?[][] viDu, (string Cot, string BatBuoc, string CachGhi)[] huongDan, double[] rong)
    {
        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet(tenTrang);
        DongTieuDe(ws, tieuDe);
        for (var i = 0; i < viDu.Length; i++) ThemDong(ws, viDu[i], i + 2);
        for (var j = 0; j < rong.Length; j++) ws.Column(j + 1).Width = rong[j];
        var hd = wb.AddWorksheet("Huong dan");
        ThemDong(hd, ["Cột", "Bắt buộc", "Cách ghi"], 1);
        hd.Row(1).Style.Font.Bold = true;
        for (var i = 0; i < huongDan.Length; i++) ThemDong(hd, [huongDan[i].Cot, huongDan[i].BatBuoc, huongDan[i].CachGhi], i + 2);
        (hd.Column(1).Width, hd.Column(2).Width, hd.Column(3).Width) = (28, 10, 90);
        return Luu(wb);
    }

    public sealed record TrangThem(string Ten, string[] TieuDe, List<object?[]> Dong, double[] Rong);

    /// <summary>Tệp mẫu để nhập Excel: trang dữ liệu có dòng ví dụ hư cấu và trang "Huong dan" giải thích từng cột.
    /// cotChu, cotNgay: số cột (từ 0) đặt sẵn kiểu Văn bản, kiểu ngày; oChon: cột → trang tra cứu làm danh sách chọn.</summary>
    public static byte[] TaoMau(string tenTrang, string[] tieuDe, object?[][] viDu, (string Cot, string BatBuoc, string CachGhi)[] huongDan,
        double[]? doRong = null, int[]? cotChu = null, int[]? cotNgay = null, string ghiChuCuoi = "", TrangThem[]? trangThem = null, Dictionary<int, string>? oChon = null)
    {
        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet(tenTrang);
        DongTieuDe(ws, tieuDe, true);
        for (var i = 0; i < viDu.Length; i++) ThemDong(ws, viDu[i], i + 2);
        ws.SheetView.FreezeRows(1);
        foreach (var j in cotChu ?? []) ws.Range(2, j + 1, 1000, j + 1).Style.NumberFormat.Format = "@";
        foreach (var j in cotNgay ?? []) ws.Range(2, j + 1, 1000, j + 1).Style.NumberFormat.Format = "dd/mm/yyyy";
        for (var j = 0; j < tieuDe.Length; j++) ws.Column(j + 1).Width = doRong?[j] ?? 18;

        var hd = wb.AddWorksheet("Huong dan");
        DongTieuDe(hd, ["Cột", "Bắt buộc", "Cách ghi"]);
        var d = 2;
        foreach (var (a, b, c) in huongDan) ThemDong(hd, [a, b, c], d++);
        d++;
        string[] chung =
        [
            "Dòng tiêu đề cột giữ nguyên, không đổi tên cột. Mỗi dòng bên dưới là một dòng dữ liệu.",
            $"Các dòng ghi '{DAU_VI_DU}' là VÍ DỤ HƯ CẤU: xóa trước khi nhập, nếu không hệ thống báo lỗi.",
            "Ngày ghi dd/mm/yyyy (ví dụ 05/03/2024). Số có số 0 ở đầu (CIF, số tài khoản) để ô dạng Văn bản (Text).",
            "Lưu tệp dạng Excel (.xlsx). Hệ thống kiểm tra hết tệp và cho xem trước; có lỗi thì chưa ghi gì.",
            "Một tệp chỉ nhập được một lần (tệp trùng nội dung bị chặn) để tránh ghi trùng.",
        ];
        foreach (var c in ghiChuCuoi == "" ? chung : [.. chung, ghiChuCuoi]) hd.Cell(d++, 3).SetValue(c);
        var cot3 = hd.Range(2, 3, d, 3).Style.Alignment;
        (cot3.WrapText, cot3.Vertical) = (true, XLAlignmentVerticalValues.Top);
        (hd.Column(1).Width, hd.Column(2).Width, hd.Column(3).Width) = (30, 10, 95);

        foreach (var x in trangThem ?? [])
        {
            var t = wb.AddWorksheet(x.Ten);
            DongTieuDe(t, x.TieuDe);
            for (var i = 0; i < x.Dong.Count; i++) ThemDong(t, x.Dong[i], i + 2);
            for (var j = 0; j < x.Rong.Length; j++) t.Column(j + 1).Width = x.Rong[j];
            if (x.Dong.Count > 0) t.Range(2, 1, x.Dong.Count + 1, 1).Style.NumberFormat.Format = "@";
            t.SheetView.FreezeRows(1);
        }
        foreach (var (j, ten) in oChon ?? [])
        {
            var so = trangThem!.Single(x => x.Ten == ten).Dong.Count;
            if (so == 0) continue;
            var dv = ws.Range(2, j + 1, 1000, j + 1).CreateDataValidation();
            dv.List($"'{ten}'!$A$2:$A${so + 1}", true);
            (dv.IgnoreBlanks, dv.ShowErrorMessage, dv.ErrorStyle) = (true, true, XLErrorStyle.Warning);
            (dv.ErrorTitle, dv.ErrorMessage) = ("Giá trị không có trong danh sách", "Giá trị này không có trong danh sách chọn. Vẫn giữ?");
        }
        return Luu(wb);
    }
}
