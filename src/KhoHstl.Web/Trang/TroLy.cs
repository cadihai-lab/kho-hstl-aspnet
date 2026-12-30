using System.Text.Json;
using System.Text.RegularExpressions;
using KhoHstl.DuLieu;
using KhoHstl.GiaoDien;
using KhoHstl.NghiepVu;
using KhoHstl.TroLy;
using KhoHstl.Web;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using static KhoHstl.TroLy.KetQua;
using static KhoHstl.TroLy.NhanDang;
using HS = KhoHstl.DuLieu.HoSo.CacTrangThai;

namespace KhoHstl.Trang;

/// <summary>
/// Trợ lý lưu trữ: nhận câu hỏi, chọn nhóm câu hỏi, tra dữ liệu, dựng câu trả lời. Chỉ đọc, trừ khi người dùng bấm Xác nhận xếp hồ sơ. Mọi truy vấn
/// đi qua cùng bộ lọc phạm vi với các trang tương ứng, nên con số trùng với con số thấy khi bấm sang trang đó và không lộ dữ liệu ngoài quyền.
/// </summary>
public sealed partial class TroLyTrang(ILogger<TroLyTrang> log) : TrangTongQuanChung
{
    private const int DAI_TOI_DA = 300, TOI_DA_DONG = 5;
    private const string KHO_XEM = "kho.xem";

    // ---------------- Điểm vào ----------------

    private ContentResult Loi(string s, int ma) => Json_(new Tui { ["loi"] = s }, ma);
    private ContentResult HetPhien() => Loi("Phiên đăng nhập đã hết, vui lòng đăng nhập lại.", 401);

    /// <summary>Đọc một trường chữ trong JSON gửi lên; null khi dữ liệu hỏng.</summary>
    private string? DocTruong(string ten)
    {
        using var r = new StreamReader(Request.Body);
        var s = r.ReadToEnd();
        try
        {
            using var d = JsonDocument.Parse(s == "" ? "{}" : s);
            return d.RootElement.ValueKind != JsonValueKind.Object ? null : d.RootElement.TryGetProperty(ten, out var v) ? v.ToString() : "";
        }
        catch (JsonException) { return null; }
    }

    [Trang("tro_ly_hoi", Khach = true, ChiGui = true)]
    public IActionResult Hoi()
    {
        if (NdHoacKhach is null) return HetPhien();
        if (DocTruong("cau") is not { } cau) return Loi("Dữ liệu gửi lên không hợp lệ.", 400);
        if (cau.Length > DAI_TOI_DA) return Loi($"Câu hỏi dài tối đa {DAI_TOI_DA} ký tự.", 400);
        if (GioiHan.Qua(Nd.Id)) return Loi("Anh/chị hỏi nhanh quá, đợi một phút rồi hỏi tiếp nhé.", 429);
        var kq = cau.Trim() != "" ? TraLoi(cau) : Chao();
        // Chỉ ghi câu chưa hiểu (đã che mã) để bổ sung mẫu câu; không lưu nội dung các câu khác.
        if (kq["loai"] is "khong_hieu") log.LogWarning("tro_ly khong_hieu: {Cau}", MA().Replace(cau, "<ma>").ReplaceLineEndings(" "));
        return Json_(kq);
    }

    /// <summary>Nhận âm thanh (PCM s16le, mono, 16 kHz), trả về câu chữ nhận được. Không lưu âm thanh.</summary>
    [Trang("tro_ly_nghe", Khach = true, ChiGui = true)]
    public IActionResult Nghe()
    {
        if (NdHoacKhach is null) return HetPhien();
        if (!Giong.SanSang()) return Loi("Máy chủ chưa cài bộ nhận giọng nói.", 503);
        using var m = new MemoryStream();
        Request.Body.CopyTo(m);
        if (m.Length == 0 || m.Length > Giong.BYTE_TOI_DA || m.Length % 2 != 0) return Loi($"Đoạn ghi âm không hợp lệ hoặc dài quá {Giong.GIAY_TOI_DA} giây.", 400);
        if (GioiHan.Qua(Nd.Id)) return Loi("Anh/chị hỏi nhanh quá, đợi một phút rồi hỏi tiếp nhé.", 429);
        return Json_(new Tui { ["cau"] = Giong.NhanDang(m.ToArray()) });
    }

    /// <summary>Người dùng bấm Xác nhận xếp hồ sơ: nhận mã xác nhận đã ký, lưu qua dịch vụ kho.</summary>
    [Trang("tro_ly_xep", Khach = true, ChiGui = true)]
    public IActionResult Xep()
    {
        if (NdHoacKhach is null) return HetPhien();
        if (DocTruong("ma") is not { } ma) return Loi("Dữ liệu gửi lên không hợp lệ.", 400);
        if (ma.Length is 0 or > 500) return Loi("Thiếu mã xác nhận.", 400);
        if (GioiHan.Qua(Nd.Id)) return Loi("Anh/chị thao tác nhanh quá, đợi một phút rồi thử lại.", 429);
        return Json_(XacNhan(ma));
    }

    // ---------------- Chào, gợi ý ----------------

    private List<string> GoiYMau()
    {
        List<string> mau = Db.CoTheXem(Nd) ? ["Có bao nhiêu hồ sơ đang quản lý?", "Hồ sơ năm 2013 hết hạn khi nào?", "Hồ sơ vĩnh viễn có bao nhiêu?"] : [];
        if (CoQuyen(KHO_XEM)) mau.Add("Kho Vĩnh Hiệp có bao nhiêu hồ sơ?");
        mau.AddRange(["Hôm nay tôi cần làm gì?", "Cách mượn hồ sơ?", "Theo QĐ 424 hủy tài liệu chậm nhất mấy ngày?"]);
        if (CoQuyen(QH.NHAP_KHO)) mau.Add("Xếp hồ sơ năm 2010 số 123 lên dãy 1 kệ 2 tầng 3");
        return [.. mau.Take(7)];
    }

    private Tui Chao() => Tao([$"Chào {(Nd.HoTen != "" ? Nd.HoTen : Nd.Username)}. Em là Trợ lý lưu trữ, trả lời bằng số liệu thật trong hệ thống, trong phạm vi anh/chị được xem.",
        "Anh/chị có thể hỏi: tìm hồ sơ theo mã, đếm hồ sơ theo đơn vị, năm, thời hạn; hồ sơ hết hạn; tình trạng kho; việc cần làm; cách làm một nghiệp vụ; nội dung QĐ 424 (trích nguyên văn). "
        + "Người có quyền nhập kho có thể nói \"xếp hồ sơ ... lên dãy ... kệ ... tầng ...\", trợ lý hỏi lại rồi mới lưu."], "chao", goiY: GoiYMau());

    private Tui KhongHieu() => Tao(["Em chưa hiểu câu này. Anh/chị thử hỏi theo một trong các mẫu dưới đây, hoặc gõ mã hồ sơ, mã vị trí kho, tên đơn vị, năm."], "khong_hieu", goiY: GoiYMau());

    // ---------------- Điều phối ----------------

    private Tui TraLoi(string cau)
    {
        var ch = Tach(cau);
        var t = ch.T;
        if (t.Trim() == "") return Chao();
        if (Co(t, "xin chao", "chao", "hello", "hi", "alo", "ban la ai", "lam duoc gi", "giup", "tro giup", "help") && CatTu(t).Length <= 6) return Chao();

        // Hỏi thẳng một văn bản: "QĐ 424 điều 9", "theo QĐ 424 ai quyết định hủy"
        if (VanBan.Nhac424(t) || VanBan.ChuaCoNhacToi(t) is not null) return VanBan.TraLoi(t, ch.Goc, true)!;

        var cd = HuongDanTroLy.ChuDe(t);
        if (cd is not null && (Co(t, HuongDanTroLy.TU_HOI_CACH) || CatTu(t).Length <= 3)) return HuongDan(cd);

        var xemHs = Db.CoTheXem(Nd);
        // Xếp hồ sơ lên kệ: "xếp hồ sơ ... lên dãy 1 kệ 2 tầng 3" (hỏi lại, bấm Xác nhận mới lưu)
        if (xemHs && TraLoiXep(ch) is { } xep) return xep;
        // Mã cụ thể: hồ sơ hoặc vị trí kho; hoặc nói "hồ sơ năm 2010 số 123 ở đâu"
        if (xemHs && ch.Ma.Count == 0 && TraHoSoNoi(ch) is { } noi) return noi;
        if (ch.Ma.Count > 0)
        {
            if (xemHs && TraMaHoSo(ch) is { } hs) return hs;
            if (TraMaViTri(ch) is { } vt) return vt;
        }
        if (Co(t, "can lam gi", "viec can lam", "can xu ly", "viec gi", "nhac viec", "cong viec", "qua han tra", "cho duyet", "cho kiem tra", "viec hom nay", "toi can lam")) return ViecCanLam();

        var pv = xemHs ? Db.PhamViXem(Nd) : [];
        ch.DonVi = TimDonVi(ch, pv is null ? Db.DonVi.ThuTuMacDinh() : Db.DonVi.Where(d => pv.Contains(d.Id)).ThuTuMacDinh());
        if (CoQuyen(KHO_XEM)) ch.Kho = TimKho(ch, Db.ViTriTrongPhamVi(Nd, KHO_XEM).Where(v => v.ViTriChaId == null).ThuTuMacDinh());

        // Câu hỏi về quy định (không nhắc tên văn bản): trích điều khớp trong QĐ 424 nếu đủ rõ
        if (Co(t, VanBan.HOI_QUY_DINH) && VanBan.TraLoi(t, ch.Goc) is { } qd) return qd;
        if (xemHs && Co(t, "het han", "den han", "xet huy", "huy nam", "duoc huy", "co the huy", "nam het han")) return HetHan(ch);
        if (ch.Kho is not null && !Co(t, "ho so", "chung tu")) return MotKho(ch.Kho);
        if (Co(t, "suc chua", "con trong", "het cho", "bao nhieu hop", "so hop", "cac kho", "nhung kho", "may kho")) return CacKho();
        if (xemHs && (ch.DonVi is not null || ch.Nam.Count > 0 || ch.KhoangNam is not null || ch.Thang is not null || ch.ThoiHan != "" || ch.TrangThai != "" || ch.Kho is not null
            || Co(t, "ho so", "bao nhieu", "tong so", "so luong", "dem", "tim", "danh sach", "liet ke", "chung tu"))) return DemHoSo(ch);
        return cd is not null ? HuongDan(cd) : VanBan.TraLoi(t, ch.Goc) ?? KhongHieu();
    }

    // ---------------- Hướng dẫn ----------------

    [GeneratedRegex(@"QĐ 424 Điều ([\d, đếnv]+)")] private static partial Regex DanDieu();

    private Tui HuongDan(HuongDanTroLy.Muc cd)
    {
        var ds = new List<Tui>();
        if (DanDieu().Match(cd.CanCu) is { Success: true } m)
        {
            var so = Regex.Matches(m.Groups[1].Value, @"\d+").Select(x => int.Parse(x.Value)).ToList();
            if (m.Groups[1].Value.Contains("đến") && so.Count == 2) so = [.. Enumerable.Range(so[0], so[1] - so[0] + 1)];
            ds.AddRange(so.Select(VanBan.LayDieu).OfType<VanBan.Dieu>().Select(x => Muc($"QĐ 424, Điều {x.So}. {x.Ten}", "Đọc nguyên văn", $"#hoi:QĐ 424 điều {x.So}")));
        }
        return Tao([$"**{cd.Ten}** (căn cứ: {cd.CanCu})", .. cd.Buoc.Select((b, i) => $"{i + 1}. {b}"), HuongDanTroLy.CHU_Y], "huong_dan", ds,
            cd.Nut.Where(n => n.Quyen is null || n.Quyen.Any(CoQuyen)).Select(n => Nut(n.Nhan, Url_(n.Trang))));
    }

    // ---------------- Hồ sơ theo mã ----------------

    private static string So(int n) => n.ToString("#,0", SoViet);
    private static readonly System.Globalization.NumberFormatInfo SoViet = new() { NumberGroupSeparator = "." };
    private static string UrlHoSo(HoSo h) => Url_("ho_so_chi_tiet", h.Id);
    private static Tui NutMo(HoSo h) => Nut("Mở hồ sơ", UrlHoSo(h));
    private static string DsHoSo(params (string, object?)[] ts) => $"{Url_("ho_so_ds")}?{ThamSo.Noi(ts)}";
    private static Tui NutSoDo(HoSo h) => Nut("Xem trên sơ đồ kho", $"{Url_("kho_ds")}?{ThamSo.Noi([("tim", h.Ma)])}");
    private static string Cat(string s, int n) => s.Length > n ? s[..n] : s;
    private static string HoacChua(string s, string khong) => s != "" ? s : khong;

    private static Tui DongHoSo(HoSo h, string? phu = null) => Muc($"{HoacChua(h.Ma, "Không mã")}: {Cat(h.TieuDe, 90)}",
        phu ?? string.Join(" · ", new[] { h.DonVi.Ten, h.NamKetThuc?.ToString(), HoacChua(h.ThoiHanHienThi, "chưa có thời hạn"), h.TrangThaiHienThi }.Where(x => !string.IsNullOrEmpty(x))), UrlHoSo(h));

    private IQueryable<HoSo> HoSoXemDuoc => Db.HoSoTrongPhamVi(Nd).Include(h => h.DonVi).Include(h => h.Hop!.ViTri).Include(h => h.ViTri);
    private HoSo? TheoMa(string ma) => HoSoXemDuoc.Where(h => h.Ma.ToUpper() == ma).ThuTuMacDinh().FirstOrDefault();

    private Tui ChiTiet(HoSo h) => Tao(
        [
            $"**{h.Ma}**: {h.TieuDe}", $"Đơn vị: {h.DonVi.Ten}. Năm kết thúc: {h.NamKetThuc?.ToString() ?? "chưa rõ"}. Thời hạn: {HoacChua(h.ThoiHanHienThi, "chưa có")}.",
            $"Trạng thái: {h.TrangThaiHienThi}.", h.NoiDat != "" ? $"Nơi đặt: {h.NoiDat}." : "Chưa có nơi đặt trong kho.",
            h.NamHetHan is { } nam ? $"Hết thời hạn bảo quản ngày 31/12/{nam - 1}, đưa vào xét hủy từ năm {nam}." : h.ThoiHanLoai == "VINH_VIEN" ? "Hồ sơ vĩnh viễn, không xét hủy." : null,
            h.CanRaSoat != "" ? $"Cần rà soát: {h.CanRaSoat}." : null,
        ], "ho_so", nut: h.NoiDat != "" && CoQuyen(KHO_XEM) ? [NutMo(h), NutSoDo(h)] : [NutMo(h)]);

    private Tui? TraMaHoSo(CauHoi ch)
    {
        foreach (var ma in ch.Ma)
            if (TheoMa(ma) is { } h) return ChiTiet(h);
        // Không khớp đúng: tìm gần đúng. Ngoặc kép: tìm như chữ, không hiểu thành mã phòng, vị trí, hộp (mã vị trí do TraMaViTri trả lời).
        var q = Loc(("q", $"\"{ch.Ma[0]}\""));
        var n = q.Count();
        return n == 0 ? null : Tao([$"Không có hồ sơ mang đúng mã {ch.Ma[0]}, nhưng có {So(n)} hồ sơ chứa chuỗi này."], "ho_so",
            q.Include(h => h.DonVi).ThuTuMacDinh().Take(TOI_DA_DONG).ToList().Select(h => DongHoSo(h)), [Nut("Xem tất cả", DsHoSo(("q", $"\"{ch.Ma[0]}\"")))]);
    }

    /// <summary>Hồ sơ nói theo năm và số thứ tự (giọng nói không đọc được cả mã). Một hồ sơ: trả như tra mã; nhiều: liệt kê.</summary>
    private Tui? TraHoSoNoi(CauHoi ch)
    {
        var (ds, _) = TimHoSoNoi(ch);
        return ds.Count switch
        {
            0 => null,
            1 => ChiTiet(ds[0]),
            _ => Tao(["Có nhiều hồ sơ khớp năm và số này:"], "ho_so", ds.Take(TOI_DA_DONG).Select(h => DongHoSo(h, h.NoiDat != "" ? h.NoiDat : null))),
        };
    }

    private Tui? TraMaViTri(CauHoi ch)
    {
        if (!CoQuyen(KHO_XEM)) return null;
        var pv = Db.ViTriTrongPhamVi(Nd, KHO_XEM);
        return ch.Ma.Select(ma => pv.FirstOrDefault(v => v.Ma.ToUpper() == ma)).FirstOrDefault(v => v is not null) is { } vt ? MotKho(vt) : null;
    }

    // ---------------- Đếm, tìm hồ sơ ----------------

    private IQueryable<HoSo> Loc(params (string, object?)[] ts) => LocHoSo.Ap(Db, Db.HoSoTrongPhamVi(Nd), ThamSo.Doc(ThamSo.Noi(ts)), Db.PhamViXem(Nd)).Q;

    private static (string, object?)[] ThamSoLoc(CauHoi ch)
    {
        var ts = new List<(string, object?)>();
        if (ch.TrangThai == "RA_SOAT") ts.AddRange([("ra_soat", "1"), ("trang_thai", LocHoSo.DANG_QUAN_LY)]);
        else ts.Add(("trang_thai", HoacChua(ch.TrangThai, LocHoSo.DANG_QUAN_LY)));
        if (ch.DonVi is { } dv) ts.Add(("don_vi", dv.Id));
        if (ch.ThoiHan != "") ts.Add(("thoi_han", ch.ThoiHan));
        if (ch.KhoangNam is { } k) ts.AddRange([("nam_tu", k.Tu), ("nam_den", k.Den)]);
        else if (ch.Thang is { } t) ts.Add(("q", $"{t.Thang:00}/{t.Nam}"));
        else if (ch.Nam.Count > 0) ts.AddRange([("nam_tu", ch.Nam[0]), ("nam_den", ch.Nam[0])]);
        if (ch.Kho is { } kho) ts.Add(("hop", kho.Ma));
        return [.. ts];
    }

    private static string MoTa(CauHoi ch) => string.Join(' ', new[]
    {
        "hồ sơ", ch.TrangThai switch { "RA_SOAT" => "cần rà soát", HS.DA_NOP_LUU => "đã nộp lưu, chưa vào kho", HS.TRONG_KHO => "đang trong kho", HS.CHO_HUY => "chờ tiêu hủy", HS.DA_HUY => "đã tiêu hủy", _ => "đang quản lý" },
        ch.ThoiHan switch { "VINH_VIEN" => "vĩnh viễn", "SO_NAM" => "có thời hạn", "KHAC" => "chưa có hoặc thời hạn khác", _ => null },
        ch.DonVi is { } dv ? $"của {dv.Ten}" : null, ch.Kho is { } kho ? $"tại {kho.Ten}" : null,
        ch.KhoangNam is { } k ? $"năm kết thúc từ {k.Tu} đến {k.Den}" : ch.Thang is { } t ? $"có ngày trong tháng {t.Thang:00}/{t.Nam}" : ch.Nam.Count > 0 ? $"năm kết thúc {ch.Nam[0]}" : null,
    }.OfType<string>());

    private Tui DemHoSo(CauHoi ch)
    {
        var ts = ThamSoLoc(ch);
        var q = Loc(ts);
        var n = q.Count();
        var dong = new List<string> { $"Có **{So(n)}** {MoTa(ch)}." };
        List<Tui> ds = [];
        if (n > 0 && (n <= TOI_DA_DONG || Co(ch.T, "tim", "danh sach", "liet ke", "nhung ho so", "o dau")))
            ds = [.. q.Include(h => h.DonVi).OrderBy(h => h.NamKetThuc == null ? 1 : 0).ThenBy(h => h.NamKetThuc).ThenBy(h => h.Ma).Take(TOI_DA_DONG).ToList().Select(h => DongHoSo(h))];
        if (n > TOI_DA_DONG && ch.ThoiHan == "")
        {
            var d = q.GroupBy(h => 1).Select(g => new { Vv = g.Count(h => h.ThoiHanLoai == "VINH_VIEN"), Sn = g.Count(h => h.ThoiHanLoai == "SO_NAM") }).First();
            dong.Add($"Trong đó vĩnh viễn {So(d.Vv)}, có thời hạn {So(d.Sn)}, chưa có hoặc khác {So(n - d.Vv - d.Sn)}.");
        }
        if (n > TOI_DA_DONG && ch.DonVi is null && ch.Kho is null && ch.Nam.Count == 0 && ch.KhoangNam is null && ch.Thang is null)
        {
            var top = q.GroupBy(h => h.DonVi.Ten).Select(g => new { Ten = g.Key, So = g.Count() }).OrderByDescending(x => x.So).ThenBy(x => x.Ten).Take(3).ToList();
            if (top.Count > 1) dong.Add($"Nhiều nhất: {string.Join(", ", top.Select(x => $"{x.Ten} {So(x.So)}"))}.");
        }
        return Tao(dong, "dem", ds, n > 0 ? [Nut(ds.Count > 0 && n > ds.Count ? "Xem tất cả" : "Mở danh sách", DsHoSo(ts))] : []);
    }

    // ---------------- Hết hạn, xét hủy ----------------

    private Tui HetHan(CauHoi ch)
    {
        List<string> dong;
        if (ch.Nam.Count > 0 && Co(ch.T, "khi nao", "bao gio", "nam nao", "luc nao", "ngay nao", "den khi")) // "Hồ sơ năm 2013 hết hạn khi nào?": năm là năm kết thúc
        {
            var ts = ThamSoLoc(ch);
            var q = Loc(ts);
            var nhom = q.Where(h => h.ThoiHanLoai == "SO_NAM" && h.CanRaSoat == "" && h.ThoiHanSoNam != null).GroupBy(h => h.ThoiHanSoNam!.Value).Select(g => new { SoNam = g.Key, So = g.Count() }).OrderBy(x => x.SoNam).ToList();
            var (vv, tong) = (q.Count(h => h.ThoiHanLoai == "VINH_VIEN"), q.Count());
            dong = [$"Có {So(tong)} {MoTa(ch)}."];
            foreach (var x in nhom)
            {
                var hh = ch.Nam[0] + x.SoNam + Db.CauHinhChung.HO_SO_HET_HAN_CONG_THEM_NAM;
                dong.Add($"{So(x.So)} hồ sơ thời hạn {x.SoNam} năm: hết hạn ngày 31/12/{hh - 1}, đưa vào xét hủy từ năm {hh}.");
            }
            if (vv > 0) dong.Add($"{So(vv)} hồ sơ vĩnh viễn: không xét hủy.");
            if (tong - vv - nhom.Sum(x => x.So) is not 0 and var con) dong.Add($"{So(con)} hồ sơ chưa có thời hạn hoặc cần rà soát: chưa tính được năm hết hạn.");
            dong.Add("Cách tính: đủ trọn N năm kể từ 01/01 năm sau năm kết thúc (QĐ 424 Điều 9 khoản 3).");
            return Tao(dong, "het_han", nut: [Nut("Mở danh sách", DsHoSo(ts))]);
        }
        // "Năm 2027 có bao nhiêu hồ sơ đến hạn hủy?", "hồ sơ hết hạn": năm là năm xét
        var nam = ch.Nam.Count > 0 ? ch.Nam[0] : Gio.HomNay().Year;
        var trong = Db.HoSoTrongPhamVi(Nd);
        var dangXet = Db.HoSo.DangXetHuy();
        var hetHan = XetHuy.HetHan(Db, nam).Where(h => trong.Any(x => x.Id == h.Id) && !dangXet.Any(x => x.Id == h.Id));
        if (ch.DonVi is { } dv) { var ids = dv.DsIdLoc(Db); hetHan = hetHan.Where(h => ids.Contains(h.DonViId)); }
        var n = hetHan.Count();
        dong = [$"Tính đến năm {nam}, có **{So(n)}** hồ sơ đã hết thời hạn bảo quản và chưa đưa vào đợt xét hủy{(ch.DonVi is { } d ? $" (của {d.Ten})" : "")}."];
        if (trong.DangXetHuy().Count() is > 0 and var dx) dong.Add($"{So(dx)} hồ sơ khác đang nằm trong đợt xét hủy chưa kết thúc.");
        if (n > 0)
        {
            var top = hetHan.GroupBy(h => h.NamKetThuc).Select(g => new { Nam = g.Key, So = g.Count() }).OrderBy(x => x.Nam).Take(6).ToList();
            dong.Add($"Theo năm kết thúc: {string.Join(", ", top.Select(x => $"{x.Nam}: {So(x.So)}"))}{(top.Count == 6 ? ", ..." : "")}.");
        }
        dong.Add("Hồ sơ vĩnh viễn, chưa có thời hạn hoặc cần rà soát không nằm trong số này.");
        List<Tui> nut = [Nut("Cách xét hủy", "#hoi:Cách xét hủy hồ sơ?")];
        if (new[] { QX.LAP, QX.THUC_HIEN, QX.XEM }.Any(CoQuyen))
            nut.Insert(0, Nut("Danh sách hồ sơ hết hạn", $"{Url_("het_han")}?{ThamSo.Noi(ch.DonVi is { } x ? [("nam", nam), ("don_vi", x.Id)] : [("nam", nam)])}"));
        return Tao(dong, "het_han", nut: nut);
    }

    // ---------------- Kho ----------------

    private (int HoSo, int Hop) DemTai(ViTri v)
    {
        var ids = v.DsIdCaNhanh(Db);
        return (Db.HoSo.DangOTrongKho().Count(h => ids.Contains(h.Hop!.ViTriId) || h.ViTriId != null && ids.Contains(h.ViTriId.Value)), Db.Hop.Count(h => h.ConSuDung && ids.Contains(h.ViTriId)));
    }

    private Tui MotKho(ViTri v)
    {
        var (hs, hop) = DemTai(v);
        var con = Db.ViTri.Count(c => c.ViTriChaId == v.Id);
        return Tao([$"**{v.Ma}** ({v.LoaiHienThi}{(v.Ten != "" && v.Ten != v.Ma ? ", " + v.Ten : "")}): {So(hs)} hồ sơ trong kho, {So(hop)} hộp/cặp/bìa đang dùng.",
            v.SucChuaHop is > 0 and var suc ? $"Sức chứa {So(suc)} hộp, đã dùng {Math.Round(hop * 100.0 / suc)}%." : null, con > 0 ? $"Gồm {con} vị trí cấp dưới." : null], "kho",
            nut: [Nut("Mở vị trí", Url_("vi_tri_chi_tiet", v.Id)), Nut("Hồ sơ tại đây", DsHoSo(("hop", v.Ma)))]);
    }

    private Tui CacKho()
    {
        if (!CoQuyen(KHO_XEM)) return Tao(["Anh/chị chưa có quyền xem kho nên em không trả lời được câu này."], "khong_quyen");
        var ds = Db.ViTriTrongPhamVi(Nd, KHO_XEM).Where(v => v.ViTriChaId == null).OrderBy(v => v.Ma).ToList().ConvertAll(k =>
        {
            var (hs, hop) = DemTai(k);
            return Muc($"{k.Ma}: {k.Ten}", $"{So(hs)} hồ sơ, {So(hop)} hộp{(k.SucChuaHop is > 0 and var suc ? $", sức chứa {So(suc)} hộp" : "")}", Url_("vi_tri_chi_tiet", k.Id));
        });
        return Tao(["Các kho anh/chị được xem:"], "kho", ds, [Nut("Mở sơ đồ kho", Url_("kho_ds"))]);
    }

    // ---------------- Việc cần làm ----------------

    private Tui ViecCanLam()
    {
        var viec = ChiSo().Viec;
        if (viec.Count == 0) return Tao(["Vai trò của anh/chị hiện không có việc nào cần xử lý trên hệ thống."], "viec");
        var co = viec.FindAll(v => v.So > 0);
        return co.Count == 0 ? Tao(["Hiện không có việc nào đang chờ anh/chị xử lý."], "viec")
            : Tao([$"Anh/chị có {co.Count} nhóm việc cần xử lý:"], "viec", co.Select(v => Muc(v.Ten, $"{So(v.So)} mục", v.Url)));
    }
}
