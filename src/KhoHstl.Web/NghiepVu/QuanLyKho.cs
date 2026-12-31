using System.Globalization;
using System.Text.RegularExpressions;
using KhoHstl.DuLieu;
using Microsoft.EntityFrameworkCore;
using HD = KhoHstl.DuLieu.NhatKyHeThong.CacHanhDong;
using L = KhoHstl.DuLieu.ViTri.CacLoai;
using TT = KhoHstl.DuLieu.HoSo.CacTrangThai;
using Json = System.Collections.Generic.Dictionary<string, object?>;

namespace KhoHstl.NghiepVu;

/// <summary>Hộp, vị trí, nơi đặt hồ sơ, sơ đồ mặt bằng kho.</summary>
public static partial class QuanLyKho
{
    public const string XEM = "kho.xem";
    public const string VI_TRI = "kho.quan_ly_vi_tri";
    public const string HOP = "kho.quan_ly_hop";
    private const string KHOA_SUC_CHUA = "suc_chua_kho";

    /// <summary>Vị trí thuộc các kho có đơn vị quản lý nằm trong phạm vi được giao. Kho chưa gán đơn vị chỉ hiện với phạm vi toàn chi nhánh.</summary>
    public static IQueryable<ViTri> ViTriTrongPhamVi(this KhoDb db, NguoiDung? nd, string maQuyen) => db.PhamVi(nd, maQuyen) is { } pv ? db.ViTri.ThuocDonVi(pv) : db.ViTri;

    public static IQueryable<ViTri> ThuocDonVi(this IQueryable<ViTri> q, HashSet<long> pv) => q.Where(v =>
        v.KhoId == null && v.DonViQuanLyId != null && pv.Contains(v.DonViQuanLyId.Value) || v.Kho!.DonViQuanLyId != null && pv.Contains(v.Kho.DonViQuanLyId.Value));

    /// <summary>Báo lỗi nếu đặt thêm một hộp vào vị trí làm vượt sức chứa ở đó hoặc cấp trên.</summary>
    public static void KiemTraSucChua(KhoDb db, ViTri viTri, HashSet<long>? boQua = null)
    {
        foreach (var nut in viTri.DsToTien().Prepend(viTri))
            if (nut.SucChuaHop is { } s && boQua?.Contains(nut.Id) != true && nut.SoHop(db) is var co && co + 1 > s)
                throw new LoiNghiepVu($"{nut} đã đủ sức chứa ({co}/{s} hộp).");
    }

    public static Hop TaoHop(KhoDb db, Hop hop, NguoiDung nd) => db.TronVen(() =>
    {
        db.Khoa(KHOA_SUC_CHUA);
        var vt = db.ViTri.Find(hop.ViTriId)!;
        if (!vt.ConSuDung) throw new LoiNghiepVu("Vị trí đã ngừng sử dụng.");
        KiemTraSucChua(db, vt);
        hop.NguoiTaoId = nd.Id;
        db.Add(hop);
        db.SaveChanges();
        db.Add(new DiChuyenHop { HopId = hop.Id, DenViTriId = vt.Id, LyDo = "Đặt hộp lần đầu", NguoiThucHienId = nd.Id });
        db.SaveChanges();
        return hop;
    });

    public static void DiChuyenHop(KhoDb db, long hopId, ViTri den, string lyDo, NguoiDung nd) => db.TronVen(() =>
    {
        db.Khoa(KHOA_SUC_CHUA);
        var hop = db.KhoaMot<Hop>(hopId)!;
        lyDo = lyDo.Trim();
        if (den.Id == hop.ViTriId) throw new LoiNghiepVu("Hộp đang ở vị trí này.");
        if (!den.ConSuDung) throw new LoiNghiepVu("Vị trí đến đã ngừng sử dụng.");
        if (lyDo == "") throw new LoiNghiepVu("Phải ghi lý do di chuyển.");
        var tu = db.ViTri.Find(hop.ViTriId)!;
        // Hộp đang ở trong nhánh của nơi đến (ví dụ chuyển từ ngăn lên kệ cha) không làm tăng số hộp của cấp trên chung.
        if (hop.ConSuDung) KiemTraSucChua(db, den, [.. tu.DsToTien().Prepend(tu).Select(v => v.Id)]);
        db.Add(new DiChuyenHop { HopId = hop.Id, TuViTriId = tu.Id, DenViTriId = den.Id, LyDo = lyDo, NguoiThucHienId = nd.Id });
        db.SaveChanges();
        db.Hop.Where(h => h.Id == hopId).ExecuteUpdate(s => s.SetProperty(h => h.ViTriId, den.Id));
        db.Entry(hop).Reload();
        db.Ghi(HD.DI_CHUYEN, nd, doiTuong: "kho.Hop", doiTuongId: hop.Id, moTa: $"{hop}: {tu.Ma} → {den.Ma}. Lý do: {lyDo}",
            truoc: new Json { ["vi_tri"] = tu.Ma }, sau: new Json { ["vi_tri"] = den.Ma });
    });

    /// <summary>Hồ sơ để rời (không bỏ vào hộp/cặp/bìa) chỉ được đặt ở vị trí cấp thấp nhất đang dùng, thường là tầng kệ.</summary>
    public static void KiemTraNoiDeRoi(KhoDb db, ViTri v)
    {
        if (v.Loai == L.KHO) throw new LoiNghiepVu($"Không để rời hồ sơ ở cấp kho ({v.Ma}): chọn tầng kệ cụ thể.");
        if (!v.ConSuDung) throw new LoiNghiepVu($"Vị trí {v.Ma} đã ngừng sử dụng.");
        if (db.ViTri.Any(c => c.ViTriChaId == v.Id && c.ConSuDung)) throw new LoiNghiepVu($"Vị trí {v.Ma} còn cấp dưới: chọn tầng kệ cụ thể để đặt hồ sơ để rời.");
    }

    /// <summary>Tìm nơi đặt theo mã gõ hoặc quét: số hộp/cặp/bìa, hoặc mã tầng kệ (để rời). null khi mã trống.</summary>
    public static IThucThe? TimNoiDat(string? ma, IQueryable<Hop> dsHop, IQueryable<ViTri> dsViTri)
    {
        ma = (ma ?? "").Trim().ToUpperInvariant();
        if (ma == "") return null;
        var hop = dsHop.FirstOrDefault(h => h.Ma.ToUpper() == ma);
        var vt = dsViTri.FirstOrDefault(v => v.Ma.ToUpper() == ma);
        if (hop is not null && vt is not null) throw new LoiNghiepVu($"Mã {ma} vừa là số hộp vừa là mã vị trí. Đổi số hộp cho khác mã vị trí.");
        return (IThucThe?)hop ?? vt ?? throw new LoiNghiepVu($"Không tìm thấy hộp/cặp/bìa hay tầng kệ mã {ma} trong kho bạn quản lý.");
    }

    /// <summary>Kiểm tra nơi đến rồi trả về (hộp, vị trí để rời): đúng một trong hai có giá trị. Hộp được khóa để không ai ngừng dùng giữa chừng.</summary>
    private static (Hop? Hop, ViTri? ViTri) NoiDen(KhoDb db, IThucThe noi)
    {
        if (noi is not Hop h)
        {
            KiemTraNoiDeRoi(db, (ViTri)noi);
            return (null, (ViTri)noi);
        }
        h = db.KhoaMot<Hop>(h.Id)!;
        return h.ConSuDung ? (h, null) : throw new LoiNghiepVu($"{h} đã ngừng sử dụng.");
    }

    /// <summary>Bỏ hồ sơ vào hộp/cặp/bìa khác, hoặc lấy ra để rời trên tầng kệ, trong cùng một kho. Sang kho khác phải làm đợt điều chuyển.</summary>
    public static HoSo DoiNoiDat(KhoDb db, long hoSoId, IThucThe noiDen, string lyDo, NguoiDung nd) => db.TronVen(() =>
    {
        var h = db.KhoaMot<HoSo>(hoSoId)!;
        lyDo = lyDo.Trim();
        if (lyDo == "") throw new LoiNghiepVu("Phải ghi lý do đổi nơi đặt.");
        if (h.TrangThai is not (TT.TRONG_KHO or TT.CHO_HUY)) throw new LoiNghiepVu("Chỉ đổi nơi đặt hồ sơ đang ở trong kho.");
        var tu = h.ViTriThuc!;
        if (noiDen is Hop x && x.Id == h.HopId) throw new LoiNghiepVu("Hồ sơ đang ở trong hộp/cặp/bìa này.");
        if (noiDen is ViTri y && h.HopId is null && y.Id == h.ViTriId) throw new LoiNghiepVu("Hồ sơ đang để rời ở vị trí này.");
        var (hop, vt) = NoiDen(db, noiDen);
        if ((hop?.ViTri ?? vt!).KhoGoc.Id != tu.KhoGoc.Id) throw new LoiNghiepVu("Nơi đến thuộc kho khác. Chuyển sang kho khác phải lập đợt điều chuyển.");
        var mot = db.HoSo.Where(z => z.Id == hoSoId);
        if (mot.DangSuDung().Any()) throw new LoiNghiepVu("Hồ sơ đang cho mượn, phải nhận lại trước.");
        if (mot.DangDieuChuyen().Any()) throw new LoiNghiepVu("Hồ sơ đang trong một đợt điều chuyển chưa xong.");
        if (db.DongKiemKe.Any(d => d.HoSoId == hoSoId && d.HopKiemKe.Dot.TrangThai == DotKiemKe.CacTrangThai.DANG_KIEM)) throw new LoiNghiepVu("Hồ sơ đang trong một đợt kiểm kê chưa kết thúc.");
        var (truoc, hopCu) = (h.NoiDat, h.HopId);
        mot.ExecuteUpdate(s => s.SetProperty(z => z.HopId, hop == null ? null : hop.Id).SetProperty(z => z.ViTriId, vt == null ? null : vt.Id));
        db.Entry(h).Reload();
        foreach (var id in new[] { hopCu, hop?.Id }.OfType<long>().Distinct()) db.CapNhatTuDen(id);
        db.Ghi(HD.DI_CHUYEN, nd, doiTuong: "ho_so.HoSo", doiTuongId: h.Id, moTa: $"{h}: {truoc} → {h.NoiDat}. Lý do: {lyDo}",
            truoc: new Json { ["noi_dat"] = truoc }, sau: new Json { ["noi_dat"] = h.NoiDat });
        return h;
    });

    /// <summary>Ghi nơi đặt cho hồ sơ dữ liệu cũ (sổ, tệp Excel) đã nộp lưu nhưng chưa có vị trí, chuyển sang Trong kho. Hồ sơ nộp
    /// lưu trên hệ thống vẫn phải nhập kho qua đợt (biên bản giao nhận).</summary>
    public static HoSo XepHoSoDuLieuCu(KhoDb db, long hoSoId, IThucThe noiDen, string lyDo, NguoiDung nd) => db.TronVen(() =>
    {
        var h = db.KhoaMot<HoSo>(hoSoId)!;
        lyDo = lyDo.Trim();
        if (lyDo == "") throw new LoiNghiepVu("Phải ghi lý do.");
        if (h.TrangThai != TT.DA_NOP_LUU || h.Nguon != HoSo.CacNguon.DU_LIEU_CU) throw new LoiNghiepVu("Chỉ xếp trực tiếp hồ sơ dữ liệu cũ đã nộp lưu, chưa vào kho.");
        if (h.DotNhapKhoId is not null) throw new LoiNghiepVu($"Hồ sơ đang thuộc {h.DotNhapKho}: xếp chỗ khi xác nhận đợt đó.");
        var (hop, vt) = NoiDen(db, noiDen);
        (h.HopId, h.ViTriId, h.TrangThai) = (hop?.Id, vt?.Id, TT.TRONG_KHO);
        h.CanRaSoat = BoDongChuaCoViTri(h.CanRaSoat);
        db.SaveChanges();
        if (hop is not null) db.CapNhatTuDen(hop.Id);
        db.Ghi(HD.DI_CHUYEN, nd, doiTuong: "ho_so.HoSo", doiTuongId: h.Id, moTa: $"{h}: chưa có nơi đặt → {h.NoiDat}. Lý do: {lyDo}",
            truoc: new Json { ["noi_dat"] = "", ["trang_thai"] = TT.DA_NOP_LUU }, sau: new Json { ["noi_dat"] = h.NoiDat, ["trang_thai"] = TT.TRONG_KHO });
        return h;
    });

    public static string BoDongChuaCoViTri(string s) => string.Join('\n', s.ReplaceLineEndings("\n").Split('\n')
        .Where(d => !d.Trim().StartsWith("chưa có vị trí", StringComparison.InvariantCultureIgnoreCase))).Trim();

    // ---------------- Sơ đồ mặt bằng kho ----------------
    // Lưu ở ViTri.SoDo của cấp Kho, người quản lý kho tự vẽ ở trang "Vẽ sơ đồ" hoặc nạp từ tệp JSON bằng lệnh nap-so-do. Cấu trúc:
    //   {"khung": [x, y, rộng, cao],
    //    "net":  [{"d": "<đường SVG: chỉ lệnh M L H V A Z và số>", "day": <độ dày nét>, "mo": true|false}],
    //    "chu":  [{"x": .., "y": .., "noi_dung": "..", "co": <cỡ chữ>, "dam": true|false, "giua": true|false}],
    //    "o":    [{"ma": "<mã vị trí thuộc kho>", "x": .., "y": .., "w": .., "h": .., "nhan": "K01"}],
    //    "o_trong": [{"x": .., "y": .., "w": .., "h": ..}]}   chỗ có kệ nhưng chưa có trong dữ liệu

    [GeneratedRegex(@"^[MLHVAZmlhvaz0-9 .,\-]{1,4000}$")] private static partial Regex DuongHopLe();
    private const int TOI_DA_PHAN_TU = 3000;

    private static double? S(object? v) => (v is long n ? n : v as double?) is { } x and >= -100000 and <= 100000 ? x : null;
    private static bool LaSo(Json d, string k, bool batBuoc = true) => d.TryGetValue(k, out var v) ? S(v) is not null : !batBuoc;
    private static bool LaCo(Json d, string k) => !d.TryGetValue(k, out var v) || v is bool;
    private static bool LaO(Json d) => LaSo(d, "x") && LaSo(d, "y") && S(d.GetValueOrDefault("w")) > 0 && S(d.GetValueOrDefault("h")) > 0;

    /// <summary>Danh sách lỗi (rỗng nếu hợp lệ). Không ghi gì.</summary>
    public static List<string> KiemTraSoDo(KhoDb db, ViTri kho, object? duLieu)
    {
        if (kho.Loai != L.KHO) return ["Sơ đồ chỉ gắn ở cấp Kho."];
        if (duLieu is not Json dl) return ["Tệp sơ đồ phải là một đối tượng JSON."];
        var loi = new List<string>();
        if (dl.Keys.Except(["khung", "net", "chu", "o", "o_trong"]).Order(ThuTuPython.Chung).ToList() is { Count: > 0 } thua) loi.Add("Khóa không hỗ trợ: " + string.Join(", ", thua));
        if (!(dl.GetValueOrDefault("khung") is List<object?> { Count: 4 } kh && kh.All(v => S(v) is not null) && S(kh[2]) > 0 && S(kh[3]) > 0))
            loi.Add("'khung' phải là [x, y, rộng, cao] với rộng, cao > 0.");
        List<object?> Ds(string k)
        {
            if (!dl.TryGetValue(k, out var v)) return [];
            if (v is List<object?> l) return l;
            loi.Add($"'{k}' phải là danh sách.");
            return [];
        }
        var (net, chu, o, trong) = (Ds("net"), Ds("chu"), Ds("o"), Ds("o_trong"));
        if (net.Count + chu.Count + o.Count + trong.Count > TOI_DA_PHAN_TU)
        {
            loi.Add($"Sơ đồ quá nhiều phần tử (tối đa {TOI_DA_PHAN_TU}).");
            return loi;
        }
        foreach (var (i, x) in net.Index())
            if (!(x is Json n && n.GetValueOrDefault("d") is string d && DuongHopLe().IsMatch(d) && !d.EndsWith('\n') && LaSo(n, "day", false) && LaCo(n, "mo")))
                loi.Add($"Nét {i + 1}: đường vẽ không hợp lệ.");
        foreach (var (i, x) in chu.Index())
            if (!(x is Json c && LaSo(c, "x") && LaSo(c, "y") && c.GetValueOrDefault("noi_dung") is string { Length: > 0 and <= 80 } && LaSo(c, "co", false) && LaCo(c, "dam") && LaCo(c, "giua")))
                loi.Add($"Chữ {i + 1}: thiếu tọa độ hoặc nội dung (tối đa 80 ký tự).");
        var maCuaKho = db.ViTri.Where(v => v.KhoId == kho.Id).Select(v => v.Ma).AsEnumerable().Select(m => m.ToUpperInvariant()).ToHashSet();
        var daGap = new HashSet<string>();
        foreach (var (i, x) in o.Index())
        {
            if (!(x is Json c && c.GetValueOrDefault("ma") is string maGoc && LaO(c) && c.GetValueOrDefault("nhan", "") is string { Length: <= 20 }))
            {
                loi.Add($"Ô {i + 1}: thiếu mã, tọa độ hoặc kích thước.");
                continue;
            }
            var ma = maGoc.Trim().ToUpperInvariant();
            if (!maCuaKho.Contains(ma)) loi.Add($"Ô {i + 1}: mã {maGoc} không phải vị trí của kho {kho.Ma}.");
            else if (daGap.Contains(ma)) loi.Add($"Ô {i + 1}: mã {ma} vẽ hai lần.");
            daGap.Add(ma);
        }
        foreach (var (i, x) in trong.Index()) if (!(x is Json c && LaO(c))) loi.Add($"Ô trống {i + 1}: thiếu tọa độ hoặc kích thước.");
        return loi;
    }

    /// <summary>Kiểm tra rồi lưu; việc sửa vị trí được ghi nhật ký tự động.</summary>
    public static void LuuSoDo(KhoDb db, long khoId, object? duLieu, NguoiDung? nd, string viec = "Nạp sơ đồ mặt bằng", string hanhDong = HD.NHAP_DU_LIEU) => db.TronVen(() =>
    {
        var kho = db.KhoaMot<ViTri>(khoId)!;
        if (KiemTraSoDo(db, kho, duLieu) is { Count: > 0 } loi) throw new LoiNghiepVu(loi.Take(20));
        var dl = (Json)duLieu!;
        var o = dl.GetValueOrDefault("o") as List<object?> ?? [];
        foreach (var x in o.Cast<Json>()) x["ma"] = ((string)x["ma"]!).Trim().ToUpperInvariant();
        kho.SoDo = ChuanHoaJson.Ghi(dl);
        db.SaveChanges();
        db.Ghi(hanhDong, nd, doiTuong: "kho.ViTri", doiTuongId: kho.Id, moTa: $"{viec} kho {kho.Ma}: {o.Count} ô kệ");
    });

    /// <summary>Số hồ sơ đang ở trong kho theo từng vị trí (trong hộp đặt ở đó hoặc để rời ở đó).</summary>
    public static Dictionary<long, int> SoHoSoTheoViTri(KhoDb db, long? khoId = null)
    {
        var (trongHop, deRoi) = (db.HoSo.DangOTrongKho().Where(h => h.HopId != null), db.HoSo.DangOTrongKho().Where(h => h.ViTriId != null));
        if (khoId is { } k) (trongHop, deRoi) = (trongHop.Where(h => h.Hop!.ViTri.KhoId == k), deRoi.Where(h => h.ViTri!.KhoId == k));
        var ra = trongHop.GroupBy(h => h.Hop!.ViTriId).Select(g => new { g.Key, N = g.Count() }).ToDictionary(x => x.Key, x => x.N);
        foreach (var x in deRoi.GroupBy(h => h.ViTriId!.Value).Select(g => new { g.Key, N = g.Count() })) ra[x.Key] = ra.GetValueOrDefault(x.Key) + x.N;
        return ra;
    }

    /// <summary>Số hộp/cặp/bìa, hồ sơ trong kho (kể cả để rời), số tầng kệ của từng ô; ô nào chứa hoặc thuộc vị trí đang xem.</summary>
    public static Json SoLieuSoDo(KhoDb db, ViTri kho, ViTri? dangXem = null)
    {
        var ds = db.ViTri.Where(v => v.KhoId == kho.Id).OrderBy(v => v.Ma).Select(v => new { v.Id, v.Ma, v.Loai, v.ViTriChaId, v.ConSuDung }).ToList();
        var con = ds.ToLookup(v => v.ViTriChaId);
        var cha = ds.ToDictionary(v => v.Id, v => v.ViTriChaId);
        var hop = db.Hop.Where(h => h.ConSuDung && h.ViTri.KhoId == kho.Id).GroupBy(h => h.ViTriId).Select(g => new { g.Key, N = g.Count() }).ToDictionary(x => x.Key, x => x.N);
        var hs = SoHoSoTheoViTri(db, kho.Id);
        var theoMa = ds.ToDictionary(v => v.Ma.ToUpperInvariant());
        var thuTu = ds.Index().ToDictionary(x => x.Item.Id, x => x.Index);
        HashSet<long> ToTien(long id)
        {
            var kq = new HashSet<long>();
            for (long? n = id; n is { } i && kq.Add(i);) n = cha.GetValueOrDefault(i);
            return kq;
        }
        var chon = dangXem is null ? [] : ToTien(dangXem.Id);
        var ra = new Json();
        if (!kho.CoSoDo || ((Json)ChuanHoaJson.Doc(kho.SoDo)!).GetValueOrDefault("o") is not List<object?> cacO) return ra;
        foreach (var o in cacO.Cast<Json>())
        {
            if (!theoMa.TryGetValue((string)o["ma"]!, out var v)) continue;
            var cay = new[] { v }.ToList();
            for (var i = 0; i < cay.Count; i++) cay.AddRange(con[cay[i].Id]);
            // Tầng kệ đã ngừng sử dụng (vd. kệ thực tế ít tầng hơn) không vẽ, trừ khi vẫn còn hộp, hồ sơ trên đó.
            var tang = cay.Where(c => c.Loai == L.NGAN && (c.ConSuDung || hs.ContainsKey(c.Id) || hop.ContainsKey(c.Id))).OrderBy(c => thuTu[c.Id]).ToList();
            ra[(string)o["ma"]!] = new Json
            {
                ["pk"] = v.Id, ["ma"] = v.Ma,
                ["ds_tang"] = tang.Select(c => new Json { ["pk"] = c.Id, ["ma"] = c.Ma, ["ho_so"] = hs.GetValueOrDefault(c.Id), ["hop"] = hop.GetValueOrDefault(c.Id), ["chon"] = chon.Contains(c.Id) }).ToList(),
                ["hop"] = cay.Sum(c => hop.GetValueOrDefault(c.Id)), ["ho_so"] = cay.Sum(c => hs.GetValueOrDefault(c.Id)), ["tang"] = tang.Count,
                ["chon"] = dangXem is not null && dangXem.Id != kho.Id && (chon.Contains(v.Id) || ToTien(v.Id).Contains(dangXem.Id)),
            };
        }
        return ra;
    }

    // ---------------- Trang tự vẽ sơ đồ ----------------
    // Kệ vẽ thêm mà chưa có trong danh sách vị trí thì được tạo luôn (dãy, kệ, tầng kệ) trong cùng một giao dịch: có một lỗi thì
    // không lưu gì. Bỏ kệ khỏi bản vẽ không xóa vị trí và không đụng tới hồ sơ.

    [GeneratedRegex(@"^[A-Z0-9][A-Z0-9._\-]{0,49}\z")] private static partial Regex MaHopLe();
    private const int TOI_DA_TANG = 15;
    private const int TOI_DA_THEM = 300; // số dãy và kệ tạo mới trong một lần lưu

    private static string PhienBan(ViTri kho) => ChuanHoaJson.IsoPython(kho.NgayCapNhat);
    private static ILookup<long?, ViTri> DsTangKe(KhoDb db, long khoId) => db.ViTri.Where(v => v.KhoId == khoId && v.Loai == L.NGAN).OrderBy(v => v.Ma).ToList().ToLookup(v => v.ViTriChaId);

    /// <summary>Bản vẽ hiện có và danh sách dãy, kệ của kho để trang vẽ biết kệ nào chưa có trên bản vẽ.</summary>
    public static Json DuLieuTrangVe(KhoDb db, ViTri kho, string urlViTri)
    {
        var hoSo = SoHoSoTheoViTri(db, kho.Id);
        var tang = DsTangKe(db, kho.Id);
        var ds = db.ViTri.Where(v => v.KhoId == kho.Id && v.Loai != L.NGAN).OrderBy(v => v.Ma).ToList();
        var coKe = ds.Where(v => v.Loai == L.KE).Select(v => v.ViTriChaId).ToHashSet();
        var ma = ds.ToDictionary(v => v.Id, v => v.Ma);
        List<Json> ke = [], day = [], phong = [];
        foreach (var v in ds)
        {
            var cha = v.ViTriChaId is { } c ? ma.GetValueOrDefault(c, "") : "";
            if (v.Loai == L.PHONG) phong.Add(new() { ["ma"] = v.Ma, ["ten"] = v.Ten });
            if (v.Loai == L.GIA && v.ConSuDung) day.Add(new() { ["ma"] = v.Ma, ["ten"] = v.Ten, ["cha"] = cha });
            // Giá không chia kệ thì vẽ cả giá như một ô.
            if (v.Loai != L.KE && (v.Loai != L.GIA || coKe.Contains(v.Id))) continue;
            var dung = tang[v.Id].Where(t => t.ConSuDung).ToList();
            ke.Add(new()
            {
                ["ma"] = v.Ma, ["ten"] = v.Ten, ["cha"] = v.Loai == L.KE ? cha : "", ["dung"] = v.ConSuDung, ["tang"] = dung.Count,
                // Tầng 1 trên cùng, đánh số từ trên xuống dưới
                ["ds_tang"] = dung.Select(t => new Json { ["pk"] = t.Id, ["ma"] = t.Ma, ["ho_so"] = hoSo.GetValueOrDefault(t.Id) }).ToList(),
                ["ho_so"] = hoSo.GetValueOrDefault(v.Id) + tang[v.Id].Sum(t => hoSo.GetValueOrDefault(t.Id)),
            });
        }
        return new()
        {
            ["ma_kho"] = kho.Ma, ["ten_kho"] = kho.Ten, ["phien_ban"] = PhienBan(kho), ["so_do"] = ChuanHoaJson.Doc(kho.SoDo),
            ["ke"] = ke, ["day"] = day, ["phong"] = phong, ["toi_da_tang"] = TOI_DA_TANG, ["url_vi_tri"] = urlViTri,
            // Mã đang có (kể cả đã ngừng dùng) để không gợi ý trùng
            ["ma_da_co"] = ma.Values.Order(ThuTuPython.Chung).ToList(),
        };
    }

    private static string Chuoi(object? d, string khoa, int toiDa = 200)
    {
        var v = (d as Json)?.GetValueOrDefault(khoa) is string s ? s.Trim() : "";
        return v == "" || v.Length > toiDa ? throw new LoiNghiepVu($"Dữ liệu vẽ thiếu hoặc sai mục “{khoa}”.") : v;
    }

    private static int SoTang(object? v, object? ma) => v is long and >= 1 and <= TOI_DA_TANG ? (int)(long)v : throw new LoiNghiepVu($"Kệ {ma}: số tầng phải từ 1 đến {TOI_DA_TANG}.");

    private static List<object?> DanhSach(Json goi, string khoa) => goi.GetValueOrDefault(khoa) switch
    {
        null or "" or false or 0L => [],
        List<object?> l => l,
        _ => throw new LoiNghiepVu($"Dữ liệu vẽ sai mục “{khoa}”."),
    };

    private static ViTri Tao(KhoDb db, ViTri kho, string ma, string ten, string loai, ViTri cha)
    {
        ma = ma.ToUpperInvariant();
        if (!MaHopLe().IsMatch(ma) || !ma.StartsWith(kho.Ma.ToUpperInvariant() + "-", StringComparison.Ordinal))
            throw new LoiNghiepVu($"Mã {ma} không hợp lệ: phải bắt đầu bằng {kho.Ma}-, chỉ gồm chữ không dấu, số, dấu gạch.");
        var vt = new ViTri { Ma = ma, Ten = ten, Loai = loai, ViTriChaId = cha.Id };
        try { vt.KiemTra(db); }
        catch (LoiNghiepVu e) { throw new LoiNghiepVu(e.CacLoi.Select(m => $"{ma}: {m}")); }
        vt.Luu(db);
        return vt;
    }

    /// <summary>Tạo tầng kệ thứ `so`; tên theo cách đặt đang dùng ở các kho: "Tầng 01 - K01 - D01".</summary>
    private static ViTri TaoTang(KhoDb db, ViTri kho, ViTri ke, int so)
    {
        var duoi = ke.Ma.StartsWith(kho.Ma + "-", StringComparison.Ordinal) ? ke.Ma[(kho.Ma.Length + 1)..].Split('-') : [ke.Ma];
        var ten = string.Join(" - ", duoi.AsEnumerable().Reverse().Prepend($"Tầng {so:00}"));
        return Tao(db, kho, $"{ke.Ma}-T{so:00}", ten.Length > 200 ? ten[..200] : ten, L.NGAN, ke);
    }

    /// <summary>Thêm hoặc bớt tầng kệ. Tầng 1 trên cùng nên bớt từ tầng dưới cùng (số lớn nhất) lên, chỉ ngừng dùng tầng không còn hồ sơ, hộp.</summary>
    private static void DoiSoTang(KhoDb db, ViTri kho, ViTri ke, int soTang, List<ViTri> cacTang)
    {
        var dangDung = cacTang.Where(t => t.ConSuDung).ToList();
        var ngung = new Queue<ViTri>(cacTang.Where(t => !t.ConSuDung));
        for (; dangDung.Count > soTang; dangDung.RemoveAt(dangDung.Count - 1))
        {
            var t = dangDung[^1];
            if (db.Hop.Any(h => h.ViTriId == t.Id && h.ConSuDung) || db.HoSo.Any(h => h.ViTriId == t.Id && h.TrangThai != TT.DA_HUY))
                throw new LoiNghiepVu($"Không bớt được tầng {t.Ma}: trên tầng còn hồ sơ hoặc hộp. Hãy chuyển đi trước.");
            t.ConSuDung = false;
            t.Luu(db);
        }
        var daCo = cacTang.Select(t => t.Ma).ToHashSet();
        for (var so = 1; dangDung.Count < soTang;)
        {
            if (ngung.TryDequeue(out var t))
            {
                t.ConSuDung = true;
                t.Luu(db);
            }
            else
            {
                while (daCo.Contains($"{ke.Ma}-T{so:00}")) so++;
                t = TaoTang(db, kho, ke, so);
                daCo.Add(t.Ma);
            }
            dangDung.Add(t);
        }
    }

    /// <summary>Tạo dãy, kệ, tầng mới (nếu có), đổi số tầng, rồi lưu bản vẽ. Trả về số vị trí đã tạo.</summary>
    public static Json LuuBanVe(KhoDb db, long khoId, object? duLieu, NguoiDung nd) => db.TronVen(() =>
    {
        if (duLieu is not Json goi) throw new LoiNghiepVu("Dữ liệu vẽ không hợp lệ.");
        var kho = db.KhoaMot<ViTri>(khoId)!;
        if (kho.Loai != L.KHO) throw new LoiNghiepVu("Sơ đồ chỉ gắn ở cấp Kho.");
        if (goi.GetValueOrDefault("phien_ban") as string != PhienBan(kho))
            throw new LoiNghiepVu("Sơ đồ kho này vừa được người khác sửa. Tải lại trang để lấy bản mới nhất rồi vẽ tiếp.") { Ma = "cu" };
        var (themPhong, themDay, themKe) = (DanhSach(goi, "them_phong"), DanhSach(goi, "them_day"), DanhSach(goi, "them_ke"));
        if (themPhong.Count + themDay.Count + themKe.Count > TOI_DA_THEM) throw new LoiNghiepVu($"Mỗi lần lưu chỉ thêm tối đa {TOI_DA_THEM} dãy và kệ.");
        var theoMa = db.ViTri.Where(v => v.KhoId == khoId && v.Loai != L.NGAN).ToList().ToDictionary(v => v.Ma.ToUpperInvariant());
        var (day, soKe, soTang) = (0, 0, 0);

        ViTri ChaCua(object? d, params string[] choPhep)
        {
            var ma = Convert.ToString((d as Json)?.GetValueOrDefault("cha"), CultureInfo.InvariantCulture) ?? "";
            if (ma == "") return kho;
            return theoMa.TryGetValue(ma.ToUpperInvariant(), out var cha) && choPhep.Contains(cha.Loai) ? cha
                : throw new LoiNghiepVu($"{(d as Json)?.GetValueOrDefault("ma")}: không tìm thấy vị trí cấp trên {ma} trong kho {kho.Ma}.");
        }

        foreach (var d in themPhong) { var v = Tao(db, kho, Chuoi(d, "ma", 50), Chuoi(d, "ten"), L.PHONG, kho); theoMa[v.Ma] = v; }
        foreach (var d in themDay) { var v = Tao(db, kho, Chuoi(d, "ma", 50), Chuoi(d, "ten"), L.GIA, ChaCua(d, L.PHONG)); theoMa[v.Ma] = v; day++; }
        foreach (var d in themKe)
        {
            var n = SoTang((d as Json)?.GetValueOrDefault("tang"), (d as Json)?.GetValueOrDefault("ma"));
            var v = Tao(db, kho, Chuoi(d, "ma", 50), Chuoi(d, "ten"), L.KE, ChaCua(d, L.PHONG, L.GIA));
            theoMa[v.Ma] = v;
            soKe++;
            for (var so = 1; so <= n; so++, soTang++) TaoTang(db, kho, v, so);
        }
        if (goi.GetValueOrDefault("doi_tang") is { } dt and not (List<object?> { Count: 0 } or "" or false or 0L))
        {
            if (dt is not Json doiTang) throw new LoiNghiepVu("Dữ liệu vẽ sai mục “doi_tang”.");
            var cacTang = DsTangKe(db, khoId);
            foreach (var (ma, so) in doiTang)
            {
                if (!theoMa.TryGetValue(ma.ToUpperInvariant(), out var ke) || ke.Loai is not (L.KE or L.GIA)) throw new LoiNghiepVu($"Không tìm thấy kệ {ma} trong kho {kho.Ma}.");
                DoiSoTang(db, kho, ke, SoTang(so, ma), [.. cacTang[ke.Id]]);
            }
        }
        var viec = "Vẽ sơ đồ mặt bằng" + (soKe > 0 ? $" (thêm {day} dãy, {soKe} kệ, {soTang} tầng kệ)" : "");
        LuuSoDo(db, khoId, goi.GetValueOrDefault("so_do"), nd, viec, HD.SUA);
        return new Json { ["day"] = day, ["ke"] = soKe, ["tang"] = soTang };
    });
}
