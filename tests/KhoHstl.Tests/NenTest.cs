using System.Globalization;
using System.Text.Json;
using KhoHstl.GiaoDien;
using KhoHstl.NenTang;
using KhoHstl.NghiepVu;

namespace KhoHstl.Tests;

/// <summary>So với kết quả mẫu do bản cũ tạo ra (tests/doi_chieu/nen.json).</summary>
public class NenTest
{
    private static readonly JsonElement Goc = JsonDocument.Parse(File.ReadAllText(Path.Combine(ThuMuc(), "tests/doi_chieu/nen.json"))).RootElement;

    internal static string ThuMuc()
    {
        var d = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(d, "KhoHstl.slnx"))) d = Path.GetDirectoryName(d)!;
        return d;
    }

    internal static object? Doc(JsonElement e)
    {
        switch (e.ValueKind)
        {
            case JsonValueKind.Object:
                var p = e.EnumerateObject().ToList();
                if (p.Count == 1)
                {
                    var v = p[0].Value;
                    switch (p[0].Name)
                    {
                        case "$html": return new AnToan(v.GetString()!);
                        case "$gio": return DateTime.Parse(v.GetString()!, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal);
                        case "$ngay": return DateOnly.Parse(v.GetString()!, CultureInfo.InvariantCulture);
                        case "$luc": return TimeOnly.Parse(v.GetString()!, CultureInfo.InvariantCulture);
                        case "$bo": var x = v.EnumerateArray().Select(Doc).ToList(); return (x[0], x[1]);
                    }
                }
                return new Tui(p.ToDictionary(x => x.Name, x => Doc(x.Value)));
            case JsonValueKind.Array: return e.EnumerateArray().Select(Doc).ToList();
            case JsonValueKind.String: return e.GetString();
            case JsonValueKind.Number: return e.GetRawText().AsSpan().ContainsAny('.', 'e') ? (object)e.GetDouble() : e.GetInt64();
            case JsonValueKind.True: return true;
            case JsonValueKind.False: return false;
            default: return null;
        }
    }

    public static TheoryData<int> CacMau() => [.. Enumerable.Range(0, Goc.GetProperty("mau").GetArrayLength())];

    [Theory, MemberData(nameof(CacMau))]
    public void Mau_dung_trang_giong_ban_cu(int i)
    {
        var m = Goc.GetProperty("mau")[i];
        var bo = new BoDungTrang(Path.Combine(ThuMuc(), "src/KhoHstl.Web/Mau")) { TaoDuongDan = DuongDan.Tao };
        var ra = new System.Text.StringBuilder();
        bo.DocMau(m.GetProperty("mau").GetString()!).Ghi(new NguCanhMau(bo, (Tui)Doc(m.GetProperty("du_lieu"))!), ra);
        Assert.Equal(m.GetProperty("ket_qua").GetString(), ra.ToString());
    }

    [Fact]
    public void Bo_dau_giong_ban_cu()
    {
        foreach (var x in Goc.GetProperty("khong_dau").EnumerateArray()) Assert.Equal(x[1].GetString(), ChuViet.KhongDau(x[0].GetString()));
    }

    [Fact]
    public void Json_chuan_hoa_trung_tung_ky_tu()
    {
        foreach (var x in Goc.GetProperty("json").EnumerateArray())
        {
            Assert.Equal(x[1].GetString(), ChuanHoaJson.Ghi(Doc(x[0])));
            Assert.Equal(x[1].GetString(), ChuanHoaJson.Ghi(ChuanHoaJson.Doc(x[1].GetString())));
        }
    }

    [Fact]
    public void Ma_bam_nhat_ky_trung_ban_cu()
    {
        foreach (var x in Goc.GetProperty("nhat_ky").EnumerateArray())
        {
            var d = (Tui)Doc(x.GetProperty("dong"))!;
            string? S(string k) => (string?)d[k];
            Assert.Equal(x.GetProperty("hash").GetString(), NhatKy.TinhHash((DateTime)d["thoi_gian"]!, (long?)d["nguoi_dung_id"], S("ten_dang_nhap"),
                S("dia_chi_ip"), S("hanh_dong")!, S("doi_tuong"), S("doi_tuong_id"), S("mo_ta"), d["du_lieu_truoc"], d["du_lieu_sau"], NhatKy.HashGoc));
        }
    }

    [Fact]
    public void Mat_khau_dinh_dang_cu_dung_tiep_duoc()
    {
        foreach (var x in Goc.GetProperty("mat_khau").EnumerateArray())
        {
            Assert.True(MatKhau.Dung(x[0].GetString()!, x[1].GetString()!));
            Assert.False(MatKhau.Dung(x[0].GetString() + "x", x[1].GetString()!));
        }
        Assert.False(MatKhau.Dung("", "!khong-dung-duoc"));
        var moi = MatKhau.TaoBam("abc", 1000);
        Assert.StartsWith("pbkdf2_sha256$1000$", moi);
        Assert.True(MatKhau.Dung("abc", moi));
    }

    /// <summary>Sổ in, mẫu in khi chưa có dòng nào: các dòng trống dựng bằng {% for i in "12345678" %}.</summary>
    [Fact]
    public void Lap_qua_tung_chu_cua_chuoi_viet_trong_mau()
    {
        var thu = Directory.CreateTempSubdirectory().FullName;
        File.WriteAllText(Path.Combine(thu, "a.html"), "{% for i in \"123\" %}[{{ i }}]{% endfor %}");
        Assert.Equal("[1][2][3]", new BoDungTrang(thu).Dung("a.html", new Tui(), null));
        Directory.Delete(thu, true);
    }

    [Fact]
    public void Loi_chung_cua_bieu_viet_thang_ra_trang()
    {
        Assert.Equal("", GiaTri.Html(new DsLoi([])));
        Assert.Equal("<ul class=\"errorlist nonfield\"><li>a &lt; b</li></ul>", GiaTri.Html(new DsLoi(["a < b"])));
    }
}
