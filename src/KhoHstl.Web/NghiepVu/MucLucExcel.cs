using System.Globalization;
using System.Text.RegularExpressions;
using KhoHstl.DuLieu;
using KhoHstl.GiaoDien;
using Microsoft.EntityFrameworkCore;
using HD = KhoHstl.DuLieu.NhatKyHeThong.CacHanhDong;
using TT = KhoHstl.DuLieu.HoSo.CacTrangThai;

namespace KhoHstl.NghiepVu;

/// <summary>
/// Nhập mục lục văn bản (QT 2719 mẫu M02) từ tệp Excel (17/12/2026). Mỗi dòng là một văn bản của một hồ sơ (nhận diện bằng cột "Mã hồ sơ"); một
/// tệp có thể chứa mục lục của nhiều hồ sơ. Nhập từ trang của một hồ sơ thì mọi dòng vào hồ sơ đó.
/// - Chỉ THÊM dòng mục lục, không sửa, không xóa dòng đã có. Có một lỗi thì không ghi dòng nào.
/// - Không ghi trùng Số TT, trùng nội dung (cùng số ký hiệu, ngày, trích yếu); một tệp chỉ nhập một lần.
/// - Hồ sơ phòng đang lập: người có quyền lập hồ sơ của đơn vị; đã nộp lưu hoặc trong kho: cán bộ lưu trữ trong phạm vi đơn vị.
/// </summary>
public static partial class MucLucExcel
{
    private static readonly string[] QUYEN = [QH.LAP, QH.DU_LIEU_CU, QH.TIEP_NHAN];
    private const int TOI_DA_DONG = 5000;
    /// <summary>Như giới hạn khi thêm tay trên trang lập hồ sơ.</summary>
    public const int TOI_DA_MOI_HO_SO = 500;

    /// <summary>Tên cột (không dấu, chữ thường, bỏ "(1)", "(2)"… và "- tự ghép") → khóa.</summary>
    private static readonly Dictionary<string, string> COT = new()
    {
        ["ma ho so"] = "ma", ["ma"] = "ma", ["ky hieu thong tin"] = "ma", ["ma ho so (hoac stt tam)"] = "ma",
        ["don vi"] = "don_vi", ["ma don vi"] = "don_vi", ["phong"] = "don_vi", ["so tt"] = "stt", ["stt"] = "stt", ["so thu tu"] = "stt",
        ["so va ky hieu van ban"] = "so_ky_hieu", ["so va ky hieu"] = "so_ky_hieu", ["so, ky hieu"] = "so_ky_hieu", ["so ky hieu"] = "so_ky_hieu",
        ["ngay van ban"] = "ngay", ["ngay thang nam van ban"] = "ngay", ["ngay"] = "ngay", ["ngay, thang, nam van ban"] = "ngay",
        ["ten loai va trich yeu noi dung van ban"] = "trich_yeu", ["ten loai va trich yeu noi dung"] = "trich_yeu", ["ten loai va trich yeu"] = "trich_yeu",
        ["trich yeu"] = "trich_yeu", ["trich yeu noi dung"] = "trich_yeu", ["ten loai van ban"] = "ten_loai", ["ten loai"] = "ten_loai",
        ["tac gia van ban"] = "tac_gia", ["tac gia"] = "tac_gia",
        ["to so"] = "to_so", ["to so/trang so"] = "to_so", ["trang so"] = "to_so", ["to so (van ban giay) / trang so"] = "to_so", ["ghi chu"] = "ghi_chu",
        ["ten khach hang"] = "ten_kh", ["ho ten khach hang"] = "ten_kh", ["khach hang"] = "ten_kh",
        ["ma khach hang cif"] = "cif", ["ma cif"] = "cif", ["cif"] = "cif", ["ma khach hang"] = "cif",
        ["so tai khoan/hop dong"] = "so_tk", ["so tai khoan"] = "so_tk", ["so hop dong"] = "so_tk", ["so tai khoan/so hop dong"] = "so_tk",
    };
    private static readonly (string Khoa, int ToiDa, string Ten)[] DO_DAI = [("so_ky_hieu", 100, "Số và ký hiệu"), ("tac_gia", 300, "Tác giả"), ("to_so", 20, "Tờ số"), ("ghi_chu", 300, "Ghi chú")];

    [GeneratedRegex(@"\s*-\s*tu ghep\s*$")] private static partial Regex TuGhep();
    [GeneratedRegex(@"\s*\([0-9]+\)\s*")] private static partial Regex SoCot();
    [GeneratedRegex(@"\s+")] private static partial Regex Trang();
    [GeneratedRegex(@"^([0-9]{1,2})\s*[/.-]\s*([0-9]{1,2})\s*[/.-]\s*([0-9]{4})\z")] internal static partial Regex MauNgay();

    private static string? TenCot(object? v) =>
        COT.GetValueOrDefault(Trang().Replace(SoCot().Replace(TuGhep().Replace(ChuViet.KhongDau(BangExcel.OChu(v)).Trim(' ', '*', ':'), ""), " "), " ").Trim());

    /// <summary>Một văn bản đã kiểm tra, chờ ghi.</summary>
    public sealed class Dong
    {
        public required int DongSo { get; init; }
        public required HoSo Hs { get; init; }
        public int? Stt { get; set; }
        public bool SttTuDong { get; set; }
        public DateOnly? Ngay { get; init; }
        public required string TrichYeu { get; init; }
        public required string SoKyHieu { get; init; }
        public required string TacGia { get; init; }
        public required string ToSo { get; init; }
        public required string GhiChu { get; init; }
        public required List<string> CanhBao { get; init; }
    }

    /// <summary>Tìm trang tính có dòng tiêu đề mục lục (cột trích yếu), giữ kiểu ô.</summary>
    public static (string Trang, List<SoCu.DongTep> Dong) DocTep(byte[] nd)
    {
        List<BangExcel.Trang> trang;
        try { trang = BangExcel.DocTrang(nd); }
        catch (Exception) { throw new LoiNghiepVu("Không đọc được tệp. Hãy lưu lại dạng Excel (.xlsx)."); }
        foreach (var t in trang)
        {
            var i = t.Dong.Take(10).ToList().FindIndex(r => r.ConvertAll(TenCot) is var c && (c.Contains("trich_yeu") || c.Contains("ten_loai")) && (c.Contains("stt") || c.Contains("ma")));
            if (i < 0) continue;
            var ten = t.Dong[i].ConvertAll(TenCot);
            var kq = new List<SoCu.DongTep>();
            for (var k = i + 1; k < t.Dong.Count; k++)
            {
                var r = t.Dong[k];
                if (r.All(c => SoCu.Chu(c) == "")) continue;
                var d = new SoCu.DongTep(k + 1);
                for (var j = 0; j < ten.Count && j < r.Count; j++) if (ten[j] is { } n) d.TryAdd(n, r[j]);
                kq.Add(d);
            }
            if (kq.Count == 0) throw new LoiNghiepVu($"Trang tính '{t.Ten}' không có dòng văn bản nào.");
            return kq.Count <= TOI_DA_DONG ? (t.Ten, kq) : throw new LoiNghiepVu($"Tệp có {kq.Count} dòng; mỗi lần nhập tối đa {TOI_DA_DONG} dòng, hãy chia tệp.");
        }
        throw new LoiNghiepVu("Không thấy dòng tiêu đề cột mục lục (cần cột 'Tên loại và trích yếu nội dung' và 'Mã hồ sơ' hoặc 'Số TT'). Hãy dùng tệp mẫu.");
    }

    private static (DateOnly? Ngay, string Loi) DocNgay(object? v)
    {
        if (v is null or "") return (null, "");
        if (v is DateTime d) return (DateOnly.FromDateTime(d), "");
        var chu = SoCu.Chu(v);
        if (MauNgay().Match(chu) is { Success: true } m && DateOnly.TryParseExact($"{m.Groups[3]}-{m.Groups[2]}-{m.Groups[1]}", "yyyy-M-d", CultureInfo.InvariantCulture, DateTimeStyles.None, out var n)) return (n, "");
        return (null, $"ngày văn bản '{chu}' không đọc được (ghi đủ ngày dd/mm/yyyy, hoặc để trống)");
    }

    private static (int? Stt, string Loi) DocStt(object? v)
    {
        if (v is null or "") return (null, "");
        var chu = SoCu.Chu(v);
        return int.TryParse(chu, NumberStyles.None, CultureInfo.InvariantCulture, out var n) && n is > 0 and < 100000 ? (n, "") : (null, $"Số TT '{chu}' phải là số nguyên dương");
    }

    private static string ThemVao(string trichYeu, string nhan, string v) => trichYeu.TrimEnd(' ', '.') is { Length: > 0 } t ? $"{t}. {nhan}: {v}" : $"{nhan}: {v}";

    /// <summary>null nếu người dùng được thêm mục lục vào hồ sơ; ngược lại câu lý do.</summary>
    public static string? LyDoKhongThem(KhoDb db, NguoiDung nd, HoSo h) => h.TrangThai switch
    {
        TT.NHAP => HoSoDichVu.SuaDuocKhiLap(db, nd, h) ? null
            : !db.CoQuyen(nd, QH.LAP, h.DonViId) ? "không có quyền lập hồ sơ của đơn vị này" : "hồ sơ đã gửi nộp lưu, đang chờ lưu trữ xử lý",
        TT.DA_NOP_LUU or TT.TRONG_KHO => db.CoQuyen(nd, QH.DU_LIEU_CU, h.DonViId) || db.CoQuyen(nd, QH.TIEP_NHAN, h.DonViId) ? null : "hồ sơ đã nộp lưu: chỉ cán bộ lưu trữ được bổ sung mục lục",
        _ => $"hồ sơ ở trạng thái '{h.TrangThaiHienThi}', không bổ sung mục lục",
    };

    public static bool DuocVaoTrang(KhoDb db, NguoiDung nd) => QUYEN.Any(q => db.CoQuyen(nd, q));

    private static (string, DateOnly?, string) KhoaNoiDung(string soKyHieu, DateOnly? ngay, string trichYeu) =>
        (ChuViet.KhongDau(soKyHieu).Replace(" ", ""), ngay, Trang().Replace(ChuViet.KhongDau(trichYeu), " ").TrimEnd(' ', '.'));

    /// <summary>Kiểm tra toàn bộ, không ghi gì. hoSo: nhập cho đúng một hồ sơ.</summary>
    public static (List<Dong> Dong, List<string> Loi) KiemTra(KhoDb db, List<SoCu.DongTep> ds, NguoiDung nd, HoSo? hoSo = null)
    {
        var (loi, kq) = (new List<string>(), new List<Dong>());
        var theoMa = new Dictionary<string, List<HoSo>>();
        if (hoSo is null)
            foreach (var lo in ds.Select(d => d.Chu("ma").ToUpperInvariant()).Where(m => m != "").Distinct().Chunk(1000))
                foreach (var h in db.HoSoTrongPhamVi(nd).Include(h => h.DonVi).Include(h => h.DotNopLuu).Where(h => lo.Contains(h.Ma.ToUpper())).ToList())
                    (theoMa.TryGetValue(h.Ma.ToUpperInvariant(), out var l) ? l : theoMa[h.Ma.ToUpperInvariant()] = []).Add(h);
        var lyDo = new Dictionary<long, string?>();
        foreach (var d in ds)
        {
            var n = d.So;
            var (ma, dvChu, tenLoai) = (d.Chu("ma"), d.Chu("don_vi"), d.Chu("ten_loai"));
            var trichYeu = d.Chu("trich_yeu") is { Length: > 0 } t ? t : tenLoai;
            if (BangExcel.LaDongViDu(trichYeu) || BangExcel.LaDongViDu(tenLoai)) { loi.Add($"Dòng {n}: dòng ví dụ của tệp mẫu, hãy xóa trước khi nhập."); continue; }
            if (trichYeu == "") { loi.Add($"Dòng {n}: thiếu Tên loại và trích yếu nội dung."); continue; }
            HoSo h;
            if (hoSo is not null)
            {
                if (ma != "" && ma.ToUpperInvariant() != hoSo.Ma.ToUpperInvariant())
                {
                    loi.Add($"Dòng {n}: mã hồ sơ '{ma}' khác hồ sơ đang nhập ({(hoSo.Ma != "" ? hoSo.Ma : "chưa có mã")}). Để trống cột Mã hồ sơ hoặc ghi đúng mã.");
                    continue;
                }
                h = hoSo;
            }
            else
            {
                if (ma == "") { loi.Add($"Dòng {n}: thiếu Mã hồ sơ."); continue; }
                var ung = theoMa.GetValueOrDefault(ma.ToUpperInvariant()) ?? [];
                if (dvChu != "") ung = ung.FindAll(x => dvChu.ToUpperInvariant() == x.DonVi.Ma.ToUpperInvariant() || ChuViet.KhongDau(dvChu) == ChuViet.KhongDau(x.DonVi.Ten));
                if (ung.Count == 0) { loi.Add($"Dòng {n}: không tìm thấy hồ sơ mã '{ma}'" + (dvChu != "" ? $" của đơn vị '{dvChu}'" : "") + " trong phạm vi bạn được xem."); continue; }
                if (ung.Count > 1)
                {
                    loi.Add($"Dòng {n}: mã '{ma}' có ở nhiều đơn vị ({string.Join(", ", ung.Select(x => x.DonVi.Ma).Order(ThuTuPython.Chung))}): ghi thêm cột Đơn vị.");
                    continue;
                }
                h = ung[0];
            }
            if (!lyDo.TryGetValue(h.Id, out var ly)) lyDo[h.Id] = ly = LyDoKhongThem(db, nd, h);
            if (ly is not null) { loi.Add($"Dòng {n}: hồ sơ {(h.Ma != "" ? h.Ma : h.Id)}: {ly}."); continue; }

            var (canhBao, loiDong) = (new List<string>(), new List<string>());
            var (stt, e1) = DocStt(d.O("stt"));
            var (ngay, e2) = DocNgay(d.O("ngay"));
            loiDong.AddRange(new[] { e1, e2 }.Where(e => e != ""));
            var gt = DO_DAI.ToDictionary(x => x.Khoa, x => d.Chu(x.Khoa));
            var (tenKh, cif, soTk) = (d.Chu("ten_kh"), d.Chu("cif"), d.Chu("so_tk"));
            foreach (var (k, o) in new[] { ("cif", "Mã CIF"), ("so_tk", "Số tài khoản/hợp đồng") })
                if (d.O(k) is double) canhBao.Add($"Ô {o} đang là dạng số: nếu số có 0 ở đầu thì đã mất, nên để ô dạng Văn bản.");
            // Quy ước tìm theo khách hàng (báo cáo 14/12/2026): ghép vào trích yếu "… KH: <họ tên>. CIF: <mã>".
            if (tenKh != "" && !ChuViet.KhongDau(trichYeu).Contains(ChuViet.KhongDau(tenKh), StringComparison.Ordinal)) trichYeu = ThemVao(trichYeu, "KH", tenKh);
            if (cif != "" && !trichYeu.Contains(cif, StringComparison.Ordinal)) trichYeu = ThemVao(trichYeu, "CIF", cif);
            if (soTk != "")
            {
                if (gt["so_ky_hieu"] == "") gt["so_ky_hieu"] = soTk;
                else if (!gt["so_ky_hieu"].Contains(soTk, StringComparison.Ordinal) && !trichYeu.Contains(soTk, StringComparison.Ordinal)) trichYeu = ThemVao(trichYeu, "Số TK/HĐ", soTk);
            }
            loiDong.AddRange(DO_DAI.Where(x => gt[x.Khoa].Length > x.ToiDa).Select(x => $"{x.Ten} dài quá {x.ToiDa} ký tự"));
            if (loiDong.Count > 0) { loi.Add($"Dòng {n}: {string.Join("; ", loiDong)}."); continue; }
            kq.Add(new() { DongSo = n, Hs = h, Stt = stt, Ngay = ngay, TrichYeu = trichYeu, SoKyHieu = gt["so_ky_hieu"], TacGia = gt["tac_gia"], ToSo = gt["to_so"], GhiChu = gt["ghi_chu"], CanhBao = canhBao });
        }
        if (kq.Count == 0) return (kq, loi);

        // Số TT, trùng nội dung, giới hạn dòng: so với mục lục đã có của từng hồ sơ
        var (daCoStt, daCoNd, tong) = (new HashSet<(long, int)>(), new Dictionary<(long, (string, DateOnly?, string)), int>(), new Dictionary<long, int>());
        var sttLon = new Dictionary<long, int>(); // số lớn nhất đã có hoặc đã giữ chỗ
        foreach (var lo in kq.Select(k => k.Hs.Id).Distinct().Chunk(1000))
            foreach (var v in db.VanBanHoSo.Where(v => lo.Contains(v.HoSoId)).Select(v => new { v.HoSoId, v.Stt, v.SoKyHieu, v.Ngay, v.TrichYeu }).ToList())
            {
                daCoStt.Add((v.HoSoId, v.Stt));
                daCoNd[(v.HoSoId, KhoaNoiDung(v.SoKyHieu, v.Ngay, v.TrichYeu))] = v.Stt;
                tong[v.HoSoId] = tong.GetValueOrDefault(v.HoSoId) + 1;
                sttLon[v.HoSoId] = Math.Max(sttLon.GetValueOrDefault(v.HoSoId), v.Stt);
            }
        var (sttTep, ndTep) = (new Dictionary<(long, int), int>(), new Dictionary<(long, (string, DateOnly?, string)), int>());
        foreach (var k in kq) // Số TT ghi sẵn trước, để Số TT tự đánh không đè lên
            if (k.Stt is { } s)
            {
                sttTep.TryAdd((k.Hs.Id, s), k.DongSo);
                sttLon[k.Hs.Id] = Math.Max(sttLon.GetValueOrDefault(k.Hs.Id), s);
            }
        var sach = new List<Dong>();
        foreach (var k in kq)
        {
            var (h, n) = (k.Hs.Id, k.DongSo);
            var tenHs = k.Hs.Ma != "" ? k.Hs.Ma : $"số {h}";
            if (k.Stt is null) (k.Stt, k.SttTuDong) = (sttLon[h] = sttLon.GetValueOrDefault(h) + 1, true);
            else if (sttTep[(h, k.Stt.Value)] is var truoc && truoc != n) { loi.Add($"Dòng {n}: Số TT {k.Stt} trùng với dòng {truoc} (cùng hồ sơ {tenHs})."); continue; }
            if (daCoStt.Contains((h, k.Stt.Value))) { loi.Add($"Dòng {n}: Số TT {k.Stt} đã có trong mục lục hồ sơ {tenHs}."); continue; }
            var khoa = (h, KhoaNoiDung(k.SoKyHieu, k.Ngay, k.TrichYeu));
            if (daCoNd.TryGetValue(khoa, out var co)) { loi.Add($"Dòng {n}: văn bản này đã có trong mục lục hồ sơ {tenHs} (Số TT {co})."); continue; }
            if (!ndTep.TryAdd(khoa, n)) { loi.Add($"Dòng {n}: trùng nội dung với dòng {ndTep[khoa]} của tệp."); continue; }
            tong[h] = tong.GetValueOrDefault(h) + 1;
            sach.Add(k);
        }
        foreach (var (h, so) in tong)
            if (so > TOI_DA_MOI_HO_SO)
                loi.Add($"Hồ sơ {(kq.Find(k => k.Hs.Id == h)!.Hs.Ma is { Length: > 0 } m ? m : h)}: sau khi nhập sẽ có {so} dòng mục lục, quá {TOI_DA_MOI_HO_SO} dòng cho một hồ sơ.");
        return (sach, loi);
    }

    /// <summary>Kiểm tra lại (khóa các hồ sơ liên quan) rồi ghi tất cả hoặc không ghi gì.</summary>
    public static (int SoDong, int SoHoSo) Nhap(KhoDb db, List<SoCu.DongTep> ds, NguoiDung nd, string tenTep, string sha256, HoSo? hoSo = null) => db.TronVen(() =>
    {
        if (HoSoDichVu.DaNhapTep(db, sha256)) throw new LoiNghiepVu("Tệp này đã được nhập trước đây (trùng nội dung). Không nhập lại để tránh trùng.");
        var (kq, loi) = KiemTra(db, ds, nd, hoSo);
        if (loi.Count > 0) throw new LoiNghiepVu(loi.Take(20));
        if (kq.Count == 0) throw new LoiNghiepVu("Tệp không có dòng văn bản nào để nhập.");
        db.KhoaDong<HoSo>(kq.Select(k => k.Hs.Id));
        // Kiểm tra lại sau khi khóa: trạng thái, Số TT có thể vừa đổi bởi người khác.
        (kq, loi) = KiemTra(db, ds, nd, hoSo);
        if (loi.Count > 0) throw new LoiNghiepVu(loi.Take(20));
        db.ThemHangLoat(kq.Select(k => new VanBanHoSo
        {
            HoSoId = k.Hs.Id, Stt = k.Stt!.Value, SoKyHieu = k.SoKyHieu, Ngay = k.Ngay, TrichYeu = k.TrichYeu, TacGia = k.TacGia, ToSo = k.ToSo, GhiChu = k.GhiChu, NguoiGhiId = nd.Id,
        }).ToList());
        var tenNgan = tenTep.Length > 150 ? tenTep[..150] : tenTep;
        var theoHs = kq.GroupBy(k => k.Hs.Id).ToList();
        foreach (var g in theoHs)
        {
            var stt = g.Select(k => k.Stt!.Value).Order().ToList();
            db.Ghi(HD.TAO, nd, doiTuong: "ho_so.HoSo", doiTuongId: g.Key, moTa: $"Nhập {stt.Count} văn bản mục lục (M02) từ tệp Excel {tenNgan}: Số TT {stt[0]}–{stt[^1]}",
                sau: new Tui { ["so_van_ban"] = stt.Count, ["stt"] = stt, ["tep"] = tenTep, ["sha256"] = sha256 });
        }
        db.Ghi(HD.NHAP_DU_LIEU, nd, doiTuong: "tai_khoan.NguoiDung", doiTuongId: nd.Id, moTa: $"Nhập {kq.Count} văn bản mục lục (M02) vào {theoHs.Count} hồ sơ từ tệp Excel {tenNgan}",
            sau: new Tui
            {
                ["so_van_ban"] = kq.Count, ["so_ho_so"] = theoHs.Count, ["ho_so"] = theoHs.Select(g => g.Key).Order().ToList(), ["tep"] = tenTep, ["sha256"] = sha256, ["kieu"] = "muc_luc_excel",
            });
        return (kq.Count, theoHs.Count);
    });

    /// <summary>Tệp mẫu: dữ liệu ví dụ hư cấu (không có khách hàng thật).</summary>
    public static byte[] TepMau()
    {
        const string vd = BangExcel.DAU_VI_DU + " ";
        return BangExcel.TaoMau("Muc luc",
            ["Mã hồ sơ", "Số TT", "Số và ký hiệu văn bản", "Ngày văn bản", "Tên loại và trích yếu nội dung", "Tác giả", "Tờ số", "Ghi chú", "Tên khách hàng", "Mã CIF", "Số tài khoản/hợp đồng", "Đơn vị"],
            [["VD-KTNQ-PHT-2024-0001", 1, "VD0000000001", "04/12/2024", vd + "Giấy đề nghị phát hành thẻ ghi nợ nội địa", "Nguyễn Văn Ví Dụ - PGĐ", 1, "Bản gốc", "Trần Thị Mẫu", "0000000001", "", ""],
             ["VD-KTNQ-PHT-2024-0001", 2, "", "05/12/2024", vd + "Hợp đồng sử dụng thẻ", "Nguyễn Văn Ví Dụ - PGĐ", 3, "Bản gốc", "Công ty TNHH Ví Dụ", "0000000002", "VD0000000002", ""],
             ["VD-TH-HCCV-2024-0001", "", "01/QĐ-VD", "02/01/2024", vd + "Quyết định về việc thử nghiệm", "Giám đốc Chi nhánh Ví Dụ", 1, "Bản chính", "", "", "", "TH"]],
            [("Mã hồ sơ", "Có", "Mã hồ sơ (ký hiệu thông tin) đã có trên hệ thống, ví dụ HR-KTNQ-HSDV-2024-0009. Một tệp có thể gồm mục lục của nhiều hồ sơ. Nhập từ trang của một hồ sơ thì để trống cũng được."),
             ("Số TT", "Không", "Cột (1) mẫu M02. Để trống thì hệ thống đánh tiếp theo số lớn nhất đã có của hồ sơ. Không được trùng Số TT đã có."),
             ("Số và ký hiệu văn bản", "Không", "Cột (2). Ví dụ 125/QĐ-NHNo-KH. Văn bản khách hàng: số tài khoản, số hợp đồng."),
             ("Ngày văn bản", "Không", "Cột (3). Đủ ngày dd/mm/yyyy."),
             ("Tên loại và trích yếu nội dung", "Có", "Cột (4). Tên loại văn bản và trích yếu nội dung."),
             ("Tác giả", "Không", "Cột (5). Văn bản Agribank: họ tên, chức vụ người ký; văn bản ngoài: tên đơn vị ban hành."),
             ("Tờ số", "Không", "Cột (6). Số tờ bắt đầu của văn bản trong hồ sơ."),
             ("Ghi chú", "Không", "Cột (7). Bản gốc, bản sao, có ảnh, quyển…"),
             ("Tên khách hàng", "Không", "Có thì được ghép vào trích yếu dạng '… KH: <họ tên>' để tìm theo tên khách hàng. Họ tên đầy đủ, có dấu. Không ghi số căn cước, điện thoại, địa chỉ."),
             ("Mã CIF", "Không", "Có thì ghép vào trích yếu dạng '… CIF: <mã>'. Ô dạng Văn bản để giữ số 0 đầu."),
             ("Số tài khoản/hợp đồng", "Không", "Nếu cột Số và ký hiệu trống thì điền vào đó; nếu khác thì ghép vào trích yếu."),
             ("Đơn vị", "Không", "Mã đơn vị (ví dụ KTNQ). Chỉ cần khi cùng một mã hồ sơ có ở nhiều đơn vị.")],
            doRong: [24, 8, 18, 13, 55, 26, 7, 12, 22, 15, 18, 8], cotChu: [2, 3, 9, 10],
            ghiChuCuoi: "Chỉ THÊM dòng mục lục; không sửa, không xóa dòng đã có. Hồ sơ đang lập: người lập hồ sơ của phòng nhập. Hồ sơ đã nộp lưu, trong kho: cán bộ lưu trữ nhập.");
    }
}
