using System.Text.Json;
using KhoHstl.DuLieu;
using KhoHstl.NenTang;
using KhoHstl.NghiepVu;

namespace KhoHstl.Lenh;

/// <summary>xuat-kiem-ke --ra &lt;thư mục&gt;: lấy dữ liệu kho cho chương trình kiểm kê bằng điện thoại (để riêng), cùng định dạng tệp với bản cũ. Chỉ đọc.
/// Mỗi kho một tệp. Tiêu đề có thể có tên khách hàng: dùng xong thì xóa tệp.</summary>
public static class XuatKiemKe
{
    private sealed record Hs(long Id, string Ma, string TieuDe, int? So, string DonVi, string BatDau, string KetThuc, string SoCu, string ThoiHan, int? SoTo, long? HopId, string? HopMa, long? HopViTri, long? ViTriId);
    private sealed class Noi { public string Ma = ""; public long ViTri; public bool DeRoi; public List<object> HoSo = []; }

    public static int Chay(KhoDb db, Dictionary<string, string> ts)
    {
        var ra = Path.GetFullPath(ts.GetValueOrDefault("ra") is { Length: > 0 } r ? r : throw new LoiNghiepVu("Thiếu --ra <thư mục lưu tệp>."));
        Directory.CreateDirectory(ra);
        var viTri = db.ViTri.Select(v => new { v.Id, v.Ma, v.Ten, v.Loai, v.ViTriChaId, v.KhoId, v.ConSuDung }).ToDictionary(v => v.Id);
        var muon = db.HoSo.DangSuDung().Select(h => h.Id).ToHashSet();
        var hopDung = db.Hop.Where(h => h.ConSuDung).Select(h => new { h.Id, h.Ma, h.ViTriId }).ToList();
        var hoSo = db.HoSo.DangOTrongKho().Select(h => new Hs(h.Id, h.Ma, h.TieuDe, h.HoSoSo, h.DonVi.Ten, h.ThoiGianBatDau, h.ThoiGianKetThuc, h.SoCuThoiGian, h.ThoiHanHienThi, h.SoToTrang,
            h.HopId, h.Hop!.Ma, h.Hop.ViTriId, h.ViTriId)).ToList();
        string NoiDat(long id)
        {
            var ten = new List<string>();
            for (long? i = id; i is { } x && viTri.TryGetValue(x, out var v); i = v.ViTriChaId)
                ten.Insert(0, v.Ten.Split(" - ")[0].Trim() is { Length: > 0 } t ? t : v.Ten);
            return $"{viTri[id].Ma} · {string.Join(" › ", ten)}";
        }
        var (luc, daCo) = (new DateTimeOffset(DateTime.SpecifyKind(Gio.DiaPhuong(Gio.BayGio()), DateTimeKind.Unspecified), TimeSpan.FromHours(7)), new HashSet<string>());
        foreach (var kho in viTri.Values.Where(v => v.Loai == ViTri.CacLoai.KHO && v.ConSuDung).OrderBy(v => v.Ma, StringComparer.Ordinal))
        {
            bool Trong(long? id) => id == kho.Id || id is { } i && viTri[i].KhoId == kho.Id;
            var noi = hopDung.Where(h => Trong(h.ViTriId)).ToDictionary(h => (DeRoi: false, h.Id), h => new Noi { Ma = h.Ma, ViTri = h.ViTriId });
            var soHoSo = 0;
            foreach (var h in hoSo.Where(h => Trong(h.HopViTri) || Trong(h.ViTriId)).OrderBy(h => h.So ?? int.MaxValue).ThenBy(h => h.Ma, StringComparer.Ordinal).ThenBy(h => h.Id))
            {
                var khoa = h.HopId is { } hop ? (DeRoi: false, hop) : (DeRoi: true, h.ViTriId!.Value);
                if (!noi.TryGetValue(khoa, out var n))
                    noi[khoa] = n = khoa.DeRoi ? new() { Ma = viTri[h.ViTriId!.Value].Ma, ViTri = h.ViTriId.Value, DeRoi = true } : new() { Ma = h.HopMa!, ViTri = h.HopViTri!.Value };
                n.HoSo.Add(new
                {
                    id = h.Id, ma = h.Ma, tieu_de = h.TieuDe, so = h.So, don_vi = h.DonVi,
                    thoi_gian = h.BatDau != "" || h.KetThuc != "" ? string.Join(" - ", new[] { h.BatDau, h.KetThuc }.Where(x => x != "")) : h.SoCu,
                    thoi_han = h.ThoiHan, so_to = h.SoTo, dang_muon = muon.Contains(h.Id),
                });
                soHoSo++;
            }
            if (noi.Count == 0) continue;
            var ten = string.Concat(kho.Ma.Select(c => char.IsLetterOrDigit(c) || c is '-' or '_' ? c : '_'));
            if (!daCo.Add(ten)) daCo.Add(ten = $"{ten}_{kho.Id}"); // mã "A/1" và "A_1" ra cùng tên tệp
            var tep = Path.Combine(ra, $"kiem-ke-{ten}-{luc:yyyyMMdd-HHmmss}.json");
            File.WriteAllText(tep, JsonSerializer.Serialize(new
            {
                dinh_dang = "kiem-ke/du-lieu-kho", phien_ban = 1, kho = new { ma = kho.Ma, ten = kho.Ten, lay_luc = luc.ToString("yyyy-MM-dd'T'HH:mm:sszzz") },
                hop = noi.Values.OrderBy(n => viTri[n.ViTri].Ma, StringComparer.Ordinal).ThenBy(n => n.DeRoi).ThenBy(n => n.Ma, StringComparer.Ordinal)
                    .Select((n, i) => new { id = i + 1, ma = n.Ma, vi_tri = NoiDat(n.ViTri), de_roi = n.DeRoi, ho_so = n.HoSo }),
            }, new JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }));
            Console.WriteLine($"{tep}: {noi.Count} hộp/tầng kệ, {soHoSo} hồ sơ");
        }
        if (daCo.Count == 0) Console.WriteLine("Không có kho nào có hồ sơ.");
        return 0;
    }
}
