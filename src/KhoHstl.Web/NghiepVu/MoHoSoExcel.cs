using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using ClosedXML.Excel;
using KhoHstl.DuLieu;
using KhoHstl.GiaoDien;
using Microsoft.EntityFrameworkCore;
using HD = KhoHstl.DuLieu.NhatKyHeThong.CacHanhDong;
using TT = KhoHstl.DuLieu.HoSo.CacTrangThai;

namespace KhoHstl.NghiepVu;

/// <summary>
/// Mở nhiều hồ sơ (bìa M01, QT 2719 Điều 5 Bước 1) cùng lúc từ tệp Excel (17/12/2026). Kết quả giống hệt bấm "Mở hồ sơ mới" từng cái.
/// - Đọc được mọi định dạng bảng tính thường gặp (DocBang).
/// - Kiểm tra cả tệp trước; có một lỗi thì chưa ghi gì. Mỗi lỗi chỉ rõ dòng, cột (chữ cột như trong Excel), giá trị đang ghi, sai gì, sửa thế nào.
/// - Không mở trùng: hai dòng cùng đơn vị, loại, tiêu đề; hoặc đơn vị đã có hồ sơ đang lập cùng loại và tiêu đề. Một tệp chỉ nhập một lần.
/// </summary>
public static partial class MoHoSoExcel
{
    public const int TOI_DA_DONG = 1000;
    private const int TOI_DA_TIEU_DE = 2000;

    private static readonly Dictionary<string, string> COT = new()
    {
        ["don vi"] = "don_vi", ["ma don vi"] = "don_vi", ["ten don vi"] = "don_vi", ["phong"] = "don_vi", ["don vi hinh thanh ho so"] = "don_vi", ["phong ban"] = "don_vi",
        ["ma loai ho so"] = "loai", ["ma loai"] = "loai", ["loai ho so"] = "loai", ["loai ho so theo danh muc"] = "loai", ["so va ky hieu ho so"] = "loai", ["so ky hieu"] = "loai",
        ["so ky hieu danh muc"] = "loai", ["muc qd 1876"] = "loai", ["ma danh muc"] = "loai",
        ["tieu de ho so"] = "tieu_de", ["tieu de"] = "tieu_de", ["ten ho so"] = "tieu_de", ["tieu de ho so/don vi bao quan"] = "tieu_de",
        ["ngay mo"] = "ngay_mo", ["ngay mo ho so"] = "ngay_mo", ["hinh thuc"] = "hinh_thuc", ["ghi chu"] = "ghi_chu",
        // Có trong tệp thì bỏ qua (kèm lưu ý), không báo lỗi:
        ["ma ho so"] = "ma", ["ky hieu thong tin"] = "ma", ["stt"] = "stt", ["so tt"] = "stt", ["so thu tu"] = "stt",
    };
    private static readonly Dictionary<string, string> TEN_COT = new()
    {
        ["don_vi"] = "Đơn vị", ["loai"] = "Mã loại hồ sơ", ["tieu_de"] = "Tiêu đề hồ sơ", ["ngay_mo"] = "Ngày mở", ["hinh_thuc"] = "Hình thức", ["ghi_chu"] = "Ghi chú",
    };

    [GeneratedRegex(@"\s+")] private static partial Regex Trang();
    [GeneratedRegex(@"[ \t\xa0]+")] private static partial Regex Cach();
    [GeneratedRegex(@"\s*\([^)]*\)\s*")] private static partial Regex Ngoac();
    [GeneratedRegex(@"^\s*([0-9A-Za-z.\-/]+)\s*[-–:·.)]\s+\S")] private static partial Regex MaDau();
    [GeneratedRegex(@"^([0-9]{4})-([0-9]{1,2})-([0-9]{1,2})(?:[ T].*)?\z")] private static partial Regex MauIso();
    [GeneratedRegex(@"^(phong|to|bo phan)\s+")] private static partial Regex DauPhong();

    private static string? TenCot(object? v)
    {
        var t = Trang().Replace(ChuViet.KhongDau(BangExcel.OChu(v)), " ").Trim(' ', '*', ':', '.');
        return COT.GetValueOrDefault(t) ?? COT.GetValueOrDefault(Trang().Replace(Ngoac().Replace(t, " "), " ").Trim(' ', '*', ':', '.'));
    }

    /// <summary>NFC: chữ gõ kiểu "Unicode tổ hợp" gộp về dựng sẵn để so khớp, tìm kiếm đúng.</summary>
    private static string Chu(object? v) => Cach().Replace(BangExcel.OChu(v).Normalize(NormalizationForm.FormC), " ").Trim();
    private static string Dau(string s, int n) => s.Length > n ? s[..n] : s;

    /// <summary>Một lỗi trong tệp: chỉ rõ chỗ sai để người dùng sửa.</summary>
    public sealed class LoiO(int? dong, string cot, string tenCot, object? giaTri, string loi, string cachSua = "")
    {
        public int? Dong => dong;
        public string Cot => cot;
        public string TenCot => tenCot;
        public string Loi => loi;
        public string CachSua => cachSua;
        public string GiaTri { get; } = Dau(giaTri is DateTime d ? d.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) : BangExcel.OChu(giaTri), 120);
        public string O => cot != "" && dong is > 0 ? $"{cot}{dong}" : "";
        public override string ToString() => (dong is > 0 ? $"Dòng {dong}" : "Tệp") + (cot != "" ? $", cột {cot} ({tenCot})" : "") + $": {loi}"
            + (GiaTri != "" ? $" (đang ghi: '{GiaTri}')" : "") + (cachSua != "" ? $". Cách sửa: {cachSua}" : "");
    }

    public sealed record DongGoc(int So, List<object?> Goc);
    /// <summary>Nội dung tệp: cot: khóa → chỉ số cột; BoQua: tên cột có trong tệp nhưng không dùng.</summary>
    public sealed record DuLieuTep(string TenTrang, Dictionary<string, int> Cot, List<object?> TieuDeGoc, int DongTieuDe, List<DongGoc> Ds, List<string> BoQua)
    {
        public object? O(DongGoc d, string khoa) => Cot.TryGetValue(khoa, out var j) && j < d.Goc.Count ? d.Goc[j] : null;
        public bool CoChu(DongGoc d) => d.Goc.Any(c => Chu(c) != "");
    }

    /// <summary>Trang tính đầu tiên có dòng tiêu đề (trong 15 dòng đầu) gồm cột Tiêu đề hồ sơ và cột Mã loại hoặc Đơn vị.</summary>
    public static DuLieuTep DocTep(byte[] nd, string tenTep)
    {
        var trang = DocBang.Doc(nd, tenTep);
        foreach (var t in trang)
        {
            var i = t.Dong.Take(15).ToList().FindIndex(r => r.O.ConvertAll(TenCot) is var k && k.Contains("tieu_de") && (k.Contains("loai") || k.Contains("don_vi")));
            if (i < 0) continue;
            var (so, r) = t.Dong[i];
            var cot = new Dictionary<string, int>();
            for (var j = 0; j < r.Count; j++) if (TenCot(r[j]) is { } k) cot.TryAdd(k, j);
            if (!cot.ContainsKey("loai"))
                throw new LoiNghiepVu($"Trang tính '{t.Ten}', dòng tiêu đề {so}: thiếu cột 'Mã loại hồ sơ (danh mục)'. Tệp đang có các cột: "
                    + string.Join(", ", r.Select((c, j) => (C: Chu(c), J: j)).Where(x => x.C != "").Select(x => $"{BangExcel.TenCot(x.J)} '{x.C}'")) + ". Hãy thêm cột này hoặc dùng tệp mẫu.");
            var ds = t.Dong.Where(d => d.So > so && d.O.Any(c => Chu(c) != "")).Select(d => new DongGoc(d.So, d.O)).ToList();
            if (ds.Count == 0) throw new LoiNghiepVu($"Trang tính '{t.Ten}' có dòng tiêu đề (dòng {so}) nhưng không có dòng hồ sơ nào bên dưới.");
            if (ds.Count > TOI_DA_DONG) throw new LoiNghiepVu($"Tệp có {ds.Count} dòng hồ sơ; mỗi lần mở tối đa {TOI_DA_DONG} hồ sơ, hãy chia tệp.");
            return new(t.Ten, cot, r, so, ds, [.. new[] { ("ma", "Mã hồ sơ"), ("stt", "STT") }.Where(x => cot.ContainsKey(x.Item1)).Select(x => x.Item2)]);
        }
        throw new LoiNghiepVu("Không thấy dòng tiêu đề cột trong tệp (trang tính: " + string.Join(", ", trang.Select(t => $"'{t.Ten}'")) + "). Cần có cột 'Tiêu đề hồ sơ' và cột "
            + "'Mã loại hồ sơ (danh mục)' ở một trong 15 dòng đầu. Hãy tải file Excel mẫu và điền theo mẫu.");
    }

    // ---------------- Kiểm tra ----------------

    public static List<LoaiHoSo> DanhMucHieuLuc(KhoDb db) => [.. db.LoaiHieuLuc().Include(l => l.Bang).OrderBy(l => l.Stt)];

    private static (LoaiHoSo? Loai, string LuuY, string Loi) TimLoai(string chu, Dictionary<string, LoaiHoSo> theoMa, List<LoaiHoSo> ds)
    {
        if (theoMa.TryGetValue(Trang().Replace(chu, "").ToUpperInvariant(), out var a)) return (a, "", "");
        if (MaDau().Match(chu) is { Success: true } m && theoMa.TryGetValue(m.Groups[1].Value.ToUpperInvariant(), out var b)) return (b, "", ""); // "101 - Tên loại…"
        var t = ChuViet.KhongDau(chu);
        if (t.Length >= 6)
        {
            var khop = ds.FindAll(l => ChuViet.KhongDau(l.Ten).StartsWith(t, StringComparison.Ordinal));
            if (khop.Count == 1) return (khop[0], $"Ghi tên loại; đã hiểu là mã {khop[0].Ma}.", "");
            if (khop.Count > 1) return (null, "", "tên loại này khớp nhiều mã trong danh mục: " + string.Join(", ", khop.Take(5).Select(l => l.Ma)) + (khop.Count > 5 ? "…" : ""));
        }
        return (null, "", "không có mã loại này trong danh mục hồ sơ đang hiệu lực");
    }

    private static (DateOnly? Ngay, string Loi) DocNgay(object? v)
    {
        if (v is DateTime d) return (DateOnly.FromDateTime(d), "");
        if (v is double n and > 20000 and < 80000) return (DateOnly.FromDateTime(DateTime.FromOADate(Math.Floor(n))), "");
        static (DateOnly?, string) Tao(Group nam, Group thang, Group ngay) =>
            DateOnly.TryParseExact($"{nam}-{thang}-{ngay}", "yyyy-M-d", CultureInfo.InvariantCulture, DateTimeStyles.None, out var x) ? (x, "") : (null, "ngày không có thật");
        var chu = Chu(v);
        if (MucLucExcel.MauNgay().Match(chu) is { Success: true } a) return Tao(a.Groups[3], a.Groups[2], a.Groups[1]);
        return MauIso().Match(chu) is { Success: true } b ? Tao(b.Groups[1], b.Groups[2], b.Groups[3]) : (null, "không đọc được ngày");
    }

    /// <summary>Một hồ sơ sẽ mở.</summary>
    public sealed record Dong(int DongSo, DonVi DonVi, LoaiHoSo Loai, string TieuDe, DateOnly NgayMo, string HinhThuc, string GhiChu, List<string> LuuY);

    private static List<DonVi> PhamViLap(KhoDb db, NguoiDung nd) => [.. db.DonViTrongPhamVi(nd, QH.LAP).Where(d => d.ConHieuLuc).ThuTuMacDinh()];

    /// <summary>Kiểm tra cả tệp, không ghi gì.</summary>
    public static (List<Dong> Dong, List<LoiO> Loi) KiemTra(KhoDb db, DuLieuTep tep, NguoiDung nd)
    {
        var homNay = Gio.HomNay();
        var (loi, kq) = (new List<LoiO>(), new List<Dong>());
        var dsLoai = DanhMucHieuLuc(db);
        if (dsLoai.Count == 0)
            return ([], [new(null, "", "", null, "Chưa có danh mục hồ sơ đang hiệu lực nên chưa mở hồ sơ được.", "Cán bộ lưu trữ ghi nhận ban hành danh mục hồ sơ trước (trang Danh mục hồ sơ).")]);
        var theoMa = new Dictionary<string, LoaiHoSo>();
        foreach (var l in dsLoai) theoMa[Trang().Replace(l.Ma, "").ToUpperInvariant()] = l;
        var phamVi = PhamViLap(db, nd);
        var macDinh = phamVi.Count == 1 ? phamVi[0] : phamVi.Find(d => d.Id == nd.DonViId);
        var (dvMa, dvTen) = (new Dictionary<string, DonVi>(), new Dictionary<string, DonVi>());
        foreach (var d in phamVi)
        {
            dvMa[d.Ma.ToUpperInvariant()] = d;
            var t = ChuViet.KhongDau(d.Ten);
            dvTen.TryAdd(t, d);
            dvTen.TryAdd(DauPhong().Replace(t, ""), d);
        }
        string DsMa(int n) => string.Join(", ", dvMa.Keys.Order(ThuTuPython.Chung).Take(n));
        void Sai(int n, string k, object? v, string s, string sua = "") => loi.Add(new(n, tep.Cot.TryGetValue(k, out var j) ? BangExcel.TenCot(j) : "", TEN_COT.GetValueOrDefault(k, ""), v, s, sua));

        foreach (var d in tep.Ds)
        {
            var (n, soLoi, luuY) = (d.So, loi.Count, new List<string>());
            var tieuDe = Trang().Replace(Chu(tep.O(d, "tieu_de")), " ");
            var ghiChu = Chu(tep.O(d, "ghi_chu"));
            if (BangExcel.LaDongViDu(tieuDe) || BangExcel.LaDongViDu(ghiChu)) { Sai(n, "tieu_de", tieuDe, "dòng ví dụ của tệp mẫu", "Xóa dòng này khỏi tệp."); continue; }
            if (tieuDe == "") Sai(n, "tieu_de", null, "thiếu tiêu đề hồ sơ", "Ghi tiêu đề hồ sơ (bắt buộc).");
            else if (tieuDe.Length > TOI_DA_TIEU_DE) Sai(n, "tieu_de", tieuDe[..60] + "…", $"tiêu đề dài {tieuDe.Length} ký tự, quá {TOI_DA_TIEU_DE}", "Rút gọn tiêu đề.");

            var dvChu = Chu(tep.O(d, "don_vi"));
            DonVi? dv = null;
            if (dvChu == "")
            {
                if (macDinh is null) Sai(n, "don_vi", null, "thiếu đơn vị (bạn được lập hồ sơ cho nhiều đơn vị)", "Ghi mã đơn vị, ví dụ " + DsMa(4) + ".");
                else
                {
                    dv = macDinh;
                    if (tep.Cot.ContainsKey("don_vi")) luuY.Add($"Để trống đơn vị: lấy {dv.Ma}.");
                }
            }
            else
            {
                var t = ChuViet.KhongDau(dvChu);
                dv = dvMa.GetValueOrDefault(dvChu.ToUpperInvariant()) ?? dvTen.GetValueOrDefault(t) ?? dvTen.GetValueOrDefault(DauPhong().Replace(t, ""));
                if (dv is null)
                {
                    var hoa = dvChu.ToUpperInvariant();
                    var that = db.DonVi.Where(x => x.Ma.ToUpper() == hoa).ThuTuMacDinh().FirstOrDefault();
                    if (that is { ConHieuLuc: false }) Sai(n, "don_vi", dvChu, "đơn vị này đã thôi hoạt động (sáp nhập)", "Ghi mã đơn vị hiện nay.");
                    else if (that is not null) Sai(n, "don_vi", dvChu, "bạn không có quyền lập hồ sơ cho đơn vị này", "Chỉ ghi đơn vị của bạn: " + DsMa(6) + ".");
                    else Sai(n, "don_vi", dvChu, "không có đơn vị này", "Ghi đúng mã đơn vị: " + DsMa(6) + ".");
                }
            }

            var loaiChu = Chu(tep.O(d, "loai"));
            LoaiHoSo? loai = null;
            if (loaiChu == "") Sai(n, "loai", null, "thiếu mã loại hồ sơ", $"Chọn mã ở trang 'Danh muc loai' trong tệp mẫu (ví dụ {dsLoai[0].Ma}).");
            else
            {
                (loai, var lu, var e) = TimLoai(loaiChu, theoMa, dsLoai);
                if (e != "") Sai(n, "loai", loaiChu, e, "Chép đúng mã ở trang 'Danh muc loai' của tệp mẫu.");
                else if (lu != "") luuY.Add(lu);
            }

            var v = tep.O(d, "ngay_mo");
            var ngay = homNay;
            if (Chu(v) == "") luuY.Add("Để trống ngày mở: lấy hôm nay.");
            else
            {
                var (x, e) = DocNgay(v);
                ngay = x ?? homNay;
                if (e != "") Sai(n, "ngay_mo", v, e, "Ghi ngày dạng dd/mm/yyyy, ví dụ 05/01/2026.");
                else if (ngay > homNay) Sai(n, "ngay_mo", v, "ngày mở sau hôm nay", "Ghi ngày đã bắt đầu công việc, không ghi ngày tới.");
                else if (ngay.Year < 1945) Sai(n, "ngay_mo", v, "năm quá xa", "Kiểm tra lại năm (4 chữ số).");
            }

            var ht = ChuViet.KhongDau(Chu(tep.O(d, "hinh_thuc")));
            var hinhThuc = ht is "dien tu" or "dt" or "e" or "so" or "ban dien tu" or "file" ? HoSo.CacHinhThuc.DIEN_TU : HoSo.CacHinhThuc.GIAY;
            if (hinhThuc == HoSo.CacHinhThuc.GIAY && ht is not ("" or "giay" or "g" or "ban giay" or "paper"))
                Sai(n, "hinh_thuc", tep.O(d, "hinh_thuc"), "hình thức không hợp lệ", "Ghi 'Giấy' hoặc 'Điện tử' (để trống là Giấy).");
            if (ghiChu.Length > 2000) Sai(n, "ghi_chu", ghiChu[..60] + "…", "ghi chú quá 2.000 ký tự", "Rút gọn ghi chú.");
            if (loi.Count == soLoi) kq.Add(new(n, dv!, loai!, tieuDe, ngay, hinhThuc, ghiChu, luuY));
        }

        // Trùng trong tệp và trùng với hồ sơ đang lập
        static (long, long?, string) Khoa(long dv, long? loai, string td) => (dv, loai, Trang().Replace(ChuViet.KhongDau(td), " ").Trim(' ', '.'));
        var dsDv = kq.Select(k => k.DonVi.Id).Distinct().ToList();
        var daCo = new Dictionary<(long, long?, string), DateOnly?>();
        if (kq.Count > 0)
            foreach (var h in db.HoSo.Where(h => h.TrangThai == TT.NHAP && dsDv.Contains(h.DonViId)).OrderByDescending(h => h.Id).Select(h => new { h.DonViId, h.LoaiHoSoId, h.TieuDe, h.NgayMo }).ToList())
                daCo.TryAdd(Khoa(h.DonViId, h.LoaiHoSoId, h.TieuDe), h.NgayMo);
        var (trongTep, sach) = (new Dictionary<(long, long?, string), int>(), new List<Dong>());
        foreach (var k in kq)
        {
            var kh = Khoa(k.DonVi.Id, k.Loai.Id, k.TieuDe);
            if (!trongTep.TryAdd(kh, k.DongSo))
                Sai(k.DongSo, "tieu_de", Dau(k.TieuDe, 80), $"trùng với dòng {trongTep[kh]} (cùng đơn vị, loại và tiêu đề)", "Xóa một trong hai dòng, hoặc ghi tiêu đề khác nhau.");
            else if (daCo.TryGetValue(kh, out var mo))
                Sai(k.DongSo, "tieu_de", Dau(k.TieuDe, 80), "đơn vị đã có hồ sơ đang lập cùng loại và tiêu đề" + (mo is { } x ? $" (mở ngày {x.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)})" : ""),
                    "Không mở lại; nếu là hồ sơ khác thì ghi tiêu đề khác (ví dụ thêm năm).");
            else sach.Add(k);
        }
        return (sach, [.. loi.OrderBy(x => x.Dong ?? 0).ThenBy(x => x.Cot, StringComparer.Ordinal)]);
    }

    /// <summary>Kiểm tra lại rồi mở tất cả hồ sơ hoặc không mở hồ sơ nào.</summary>
    public static List<HoSo> Nhap(KhoDb db, DuLieuTep tep, NguoiDung nd, string tenTep, string sha256) => db.TronVen(() =>
    {
        db.Khoa("so_ho_so"); // hai lần nhập cùng lúc (cùng tệp hoặc cùng tiêu đề) chạy lần lượt
        if (HoSoDichVu.DaNhapTep(db, sha256)) throw new LoiNghiepVu("Tệp này đã được nhập trước đây (trùng nội dung). Không nhập lại để tránh mở trùng.");
        var (kq, loi) = KiemTra(db, tep, nd);
        if (loi.Count > 0) throw new LoiNghiepVu(loi.Take(20).Select(x => x.ToString()));
        if (kq.Count == 0) throw new LoiNghiepVu("Tệp không có dòng hồ sơ nào để mở.");
        var moi = new List<HoSo>();
        foreach (var k in kq)
        {
            var h = new HoSo { DonViId = k.DonVi.Id, LoaiHoSo = k.Loai, TieuDe = k.TieuDe, NgayMo = k.NgayMo, HinhThuc = k.HinhThuc, GhiChu = k.GhiChu, TrangThai = TT.NHAP, NguoiTaoId = nd.Id };
            HoSoDichVu.ChuanBiHoSoMoi(h);
            if (h.KiemTraDayDu(db) is { Count: > 0 } sai) throw new LoiNghiepVu($"Dòng {k.DongSo}: " + string.Join(' ', sai.Select(x => x.Loi)));
            db.Add(h);
            db.SaveChanges();
            db.Ghi(HD.TAO, nd, doiTuong: "ho_so.HoSo", doiTuongId: h.Id, moTa: $"Mở hồ sơ (M01) từ tệp Excel {Dau(tenTep, 120)}, dòng {k.DongSo}: {Dau(h.TieuDe, 200)}");
            moi.Add(h);
        }
        db.Ghi(HD.NHAP_DU_LIEU, nd, doiTuong: "tai_khoan.NguoiDung", doiTuongId: nd.Id, moTa: $"Mở {moi.Count} hồ sơ (M01) từ tệp Excel {Dau(tenTep, 150)}",
            sau: new Tui { ["so_ho_so"] = moi.Count, ["ho_so"] = moi.Take(1000).Select(h => h.Id).ToList(), ["tep"] = tenTep, ["sha256"] = sha256, ["kieu"] = "mo_ho_so_excel" });
        return moi;
    });

    // ---------------- Tệp mẫu, tệp đánh dấu lỗi ----------------

    /// <summary>Tệp mẫu: trang nhập (có ô chọn đơn vị, mã loại), trang danh mục loại đang hiệu lực, trang đơn vị.</summary>
    public static byte[] TepMau(KhoDb db, NguoiDung nd)
    {
        var dsLoai = DanhMucHieuLuc(db);
        var phamVi = PhamViLap(db, nd).OrderBy(d => d.Ma, ThuTuPython.Chung).ToList();
        var dv = (phamVi.Find(d => d.Id == nd.DonViId) ?? phamVi.FirstOrDefault())?.Ma ?? "TH";
        var l1 = dsLoai.FirstOrDefault()?.Ma ?? "101";
        var l2 = dsLoai.ElementAtOrDefault(1)?.Ma ?? l1;
        const string vd = BangExcel.DAU_VI_DU + " ";
        var nam = Gio.HomNay().Year;
        return BangExcel.TaoMau("Mo ho so", ["Đơn vị", "Mã loại hồ sơ (danh mục)", "Tiêu đề hồ sơ", "Ngày mở", "Hình thức", "Ghi chú"],
            [[dv, l1, vd + $"Hồ sơ hội nghị tổng kết năm {nam} của Chi nhánh Ví Dụ", new DateOnly(nam, 1, 5), "Giấy", ""],
             [dv, l2, vd + $"Tập công văn đi năm {nam}", new DateOnly(nam, 1, 2), "Giấy", "Ví dụ ghi chú"]],
            [("Đơn vị", "Không", "Mã đơn vị (phòng) lập hồ sơ, chọn trong danh sách ở ô hoặc xem trang 'Don vi'. Để trống thì lấy đơn vị của bạn."),
             ("Mã loại hồ sơ (danh mục)", "Có", "Số và ký hiệu hồ sơ trong danh mục đang hiệu lực, chọn trong danh sách ở ô hoặc chép từ trang 'Danh muc loai'. Thời hạn bảo quản tự lấy theo danh mục."),
             ("Tiêu đề hồ sơ", "Có", "Tiêu đề hồ sơ như ghi trên bìa M01."),
             ("Ngày mở", "Không", "Ngày bắt đầu công việc, dd/mm/yyyy. Để trống thì lấy ngày nhập. Không ghi ngày tới."),
             ("Hình thức", "Không", "Giấy hoặc Điện tử. Để trống là Giấy."),
             ("Ghi chú", "Không", "Ghi chú thêm (nếu có).")],
            doRong: [12, 22, 70, 13, 11, 30], cotChu: [0, 1], cotNgay: [3],
            trangThem: [new("Danh muc loai", ["Mã loại", "Tên loại hồ sơ", "Thời hạn bảo quản"], [.. dsLoai.Select(l => new object?[] { l.Ma, l.Ten, l.ThoiHanHienThi })], [14, 90, 25]),
                        new("Don vi", ["Mã đơn vị", "Tên đơn vị"], [.. phamVi.Select(d => new object?[] { d.Ma, d.Ten })], [14, 60])],
            oChon: new() { [1] = "Danh muc loai", [0] = "Don vi" },
            ghiChuCuoi: "Mỗi dòng mở một hồ sơ đang lập (như bấm 'Mở hồ sơ mới'). Mã hồ sơ (ký hiệu thông tin) do cán bộ lưu trữ ghi khi tiếp nhận, không ghi ở đây. Không mở trùng hồ sơ đang lập "
                + "cùng đơn vị, loại và tiêu đề. Đọc được tệp .xlsx, .xls, .ods, .csv.");
    }

    /// <summary>
    /// Chép lại trang tính (ĐÚNG số dòng, đúng cột như tệp gốc), tô đỏ ô sai kèm chú thích, thêm cột "Lỗi cần sửa" ở cuối. Người dùng sửa ngay
    /// trên tệp này rồi tải lên lại.
    /// </summary>
    public static byte[] TepDanhDauLoi(DuLieuTep tep, List<LoiO> loi)
    {
        var (doNhat, vang) = (XLColor.FromHtml("#F8D7DA"), XLColor.FromHtml("#FFF3CD"));
        var goc = tep.TieuDeGoc;
        var soCot = tep.Ds.Select(d => d.Goc.Count).Append(goc.Count).Max();
        while (soCot > 0 && tep.Ds.All(d => d.Goc.Count < soCot || Chu(d.Goc[soCot - 1]) == "") && (soCot > goc.Count || Chu(goc[soCot - 1]) == "")) soCot--;
        var cotLoi = soCot + 1;
        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet(Dau(tep.TenTrang == "" ? "Mo ho so" : tep.TenTrang, 31));
        for (var j = 0; j < Math.Min(soCot, goc.Count); j++) { BangExcel.Dat(ws.Cell(tep.DongTieuDe, j + 1), goc[j]); ws.Cell(tep.DongTieuDe, j + 1).Style.Font.Bold = true; }
        var o = ws.Cell(tep.DongTieuDe, cotLoi).SetValue("Lỗi cần sửa (cột này được bỏ qua khi tải lên lại)");
        (o.Style.Font.Bold, o.Style.Font.FontColor, o.Style.Fill.BackgroundColor) = (true, XLColor.FromHtml("#9C0006"), vang);
        var theoDong = loi.ToLookup(x => x.Dong);
        foreach (var d in tep.Ds)
        {
            for (var j = 0; j < Math.Min(soCot, d.Goc.Count); j++)
            {
                BangExcel.Dat(ws.Cell(d.So, j + 1), d.Goc[j]);
                if (d.Goc[j] is DateTime) ws.Cell(d.So, j + 1).Style.NumberFormat.Format = "dd/mm/yyyy";
            }
            var ds = theoDong[d.So].ToList();
            if (ds.Count == 0) continue;
            foreach (var x in ds.Where(x => x.Cot != ""))
            {
                var c = ws.Cell(d.So, XLHelper.GetColumnNumberFromLetter(x.Cot));
                c.Style.Fill.BackgroundColor = doNhat;
                var ghi = c.HasComment ? c.GetComment() : c.CreateComment();
                ghi.ClearText();
                ghi.SetAuthor("Kho HSTL").AddText($"{x.Loi}. {x.CachSua}".Trim());
            }
            o = ws.Cell(d.So, cotLoi).SetValue(string.Join("; ", ds.Select(x => (x.Cot != "" ? $"Cột {x.Cot} ({x.TenCot}): " : "") + $"{x.Loi}. {x.CachSua}".Trim())));
            (o.Style.Fill.BackgroundColor, o.Style.Alignment.WrapText, o.Style.Alignment.Vertical) = (vang, true, XLAlignmentVerticalValues.Top);
        }
        for (var j = 1; j <= soCot; j++) ws.Column(j).Width = tep.Cot.GetValueOrDefault("tieu_de", -1) == j - 1 ? 40 : 16;
        ws.Column(cotLoi).Width = 70;
        ws.SheetView.FreezeRows(tep.DongTieuDe);
        return BangExcel.Luu(wb);
    }
}
