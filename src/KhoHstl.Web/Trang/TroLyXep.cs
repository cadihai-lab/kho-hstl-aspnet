using System.Text.Json;
using System.Text.RegularExpressions;
using KhoHstl.DuLieu;
using KhoHstl.GiaoDien;
using KhoHstl.NghiepVu;
using KhoHstl.TroLy;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using static KhoHstl.TroLy.KetQua;
using static KhoHstl.TroLy.NhanDang;
using HS = KhoHstl.DuLieu.HoSo.CacTrangThai;

namespace KhoHstl.Trang;

/// <summary>
/// Xếp hồ sơ lên kệ bằng câu nói hoặc câu gõ, ví dụ "xếp hồ sơ năm 2010 số 123 lên dãy 1 kệ 2 tầng 3". Hai bước (người dùng chọn 05/12/2026): trợ lý
/// hiểu câu, kiểm tra trước rồi nhắc lại mã hồ sơ và nơi đặt kèm nút Xác nhận; chỉ khi bấm mới lưu. Nút mang một mã đã mã hóa gắn với người dùng, hồ sơ và
/// nơi đến, hết hạn sau 5 phút. Việc lưu đi qua dịch vụ kho có sẵn nên có cùng điều kiện và cùng nhật ký với thao tác trên trang. Hồ sơ nộp lưu trên hệ
/// thống chưa vào kho vẫn phải nhập kho qua đợt (biên bản giao nhận).
/// </summary>
public sealed partial class TroLyTrang
{
    internal sealed record MaXep(long U, long H, string K, long N, DateTime Luc);

    private const string LY_DO = "Xếp qua Trợ lý lưu trữ (người dùng xác nhận)";
    private const int HAN_GIAY = 300, TOI_DA_CHON = 6;
    private static readonly string[] TU_XEP = ["xep", "dat", "de", "dua", "chuyen", "cat", "nhap vi tri", "ghi vi tri"];
    private static readonly Dictionary<string, int> MOT_CHU = new() { ["khong"] = 0, ["mot"] = 1, ["hai"] = 2, ["ba"] = 3, ["bon"] = 4, ["tu"] = 4, ["nam"] = 5, ["sau"] = 6, ["bay"] = 7, ["tam"] = 8, ["chin"] = 9, ["muoi"] = 10 };
    /// <summary>Loại hồ sơ nói kèm và đoạn mã tương ứng (quy tắc mã kho Vĩnh Hiệp: VH-KTNQ-CTKT-năm-STT, -NK-, -KHAC-).</summary>
    private static readonly (string Cum, string Doan)[] LOAI_MA = [("chung tu ke toan", "-CTKT-"), ("ke toan", "-CTKT-"), ("nha khach", "-NK-"), ("tap khac", "-KHAC-")];

    [GeneratedRegex(" (day|ke|tang|so|hop) (khong|mot|hai|ba|bon|tu|nam|sau|bay|tam|chin|muoi)(?= )")] private static partial Regex SauTu();
    [GeneratedRegex(@" day (\d{1,3}) ")] private static partial Regex Day();
    [GeneratedRegex(@" ke (\d{1,3}) ")] private static partial Regex Ke();
    [GeneratedRegex(@" tang (?:ke )?(\d{1,3}) ")] private static partial Regex Tang();
    [GeneratedRegex(@"(?:nam )?((?:19|20)\d\d) (?:so|stt|thu tu) (\d{1,5}) |(?:so|stt) (\d{1,5}) nam ((?:19|20)\d\d) ")] private static partial Regex NamSo();

    private sealed class ThuXong : Exception;

    private static Tui Xep_(string dong, IEnumerable<Tui>? ds = null, string loai = "xep") => Tao([dong], loai, ds);
    /// <summary>Số đọc một chữ đứng sau "dãy/kệ/tầng/số/hộp" (SoTuChu giữ nguyên số một chữ đứng riêng).</summary>
    private static string ChuanSo(string t) => SauTu().Replace(t, m => $" {m.Groups[1].Value} {MOT_CHU[m.Groups[2].Value]}");

    /// <summary>Hồ sơ người dùng nhắc tới: theo mã gõ đủ, hoặc "năm 2010 số 123" (đuôi mã). Trả về danh sách và mã đã dùng.</summary>
    private (List<HoSo> Ds, string? Ma) TimHoSoNoi(CauHoi ch)
    {
        foreach (var ma in ch.Ma)
            if (TheoMa(ma) is { } h) return ([h], ma);
        var t = ChuanSo(ch.T);
        if (NamSo().Match(t) is not { Success: true } m) return ([], null);
        var (nam, so) = m.Groups[1].Success ? (m.Groups[1].Value, m.Groups[2].Value) : (m.Groups[4].Value, m.Groups[3].Value);
        so = long.Parse(so).ToString();
        var q = Db.HoSoTrongPhamVi(Nd).Where(h => h.Ma.Contains("-" + nam + "-") && (h.Ma.EndsWith(so) || h.Ma.EndsWith(so + "B") || h.Ma.EndsWith(so + "b")));
        if (LOAI_MA.FirstOrDefault(x => Co(t, x.Cum)).Doan is { } doan) q = q.Where(h => h.Ma.ToUpper().Contains(doan));
        var mau = new Regex($"-{nam}-0*{so}B?$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        var ids = q.OrderBy(h => h.Ma).Select(h => new { h.Id, h.Ma }).ToList().Where(h => mau.IsMatch(h.Ma)).Take(TOI_DA_CHON + 1).Select(h => h.Id).ToList();
        return (HoSoXemDuoc.Where(h => ids.Contains(h.Id)).OrderBy(h => h.Ma).ToList(), null);
    }

    /// <summary>Nơi đến khớp với câu (hộp hoặc tầng kệ trong kho được nhập), hoặc câu báo lỗi.</summary>
    private (List<IThucThe> Ds, string Loi) TimNoiDen(CauHoi ch, string? boMa)
    {
        var (dsHop, dsTang) = NoiDatChoPhep(Db, Nd);
        foreach (var ma in ch.Ma.Where(x => x != boMa))
        {
            try { if (QuanLyKho.TimNoiDat(ma, dsHop, dsTang) is { } noi) return ([noi], ""); }
            catch (LoiNghiepVu) { } // không phải mã nơi đặt: thử mã khác
        }
        var t = ChuanSo(ch.T);
        var (d, k, g) = (Day().Match(t), Ke().Match(t), Tang().Match(t));
        if (!g.Success) return ([], "");
        if (!d.Success || !k.Success) return ([], "Anh/chị nói đủ dãy, kệ và tầng giúp, ví dụ \"dãy 1 kệ 2 tầng 3\".");
        var mau = new Regex($"-D0*{int.Parse(d.Groups[1].Value)}-K0*{int.Parse(k.Groups[1].Value)}-T0*{int.Parse(g.Groups[1].Value)}$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        var kho = TimKho(ch, Db.ViTriTrongPhamVi(Nd, QH.NHAP_KHO).Where(v => v.ViTriChaId == null).ThuTuMacDinh());
        var ids = dsTang.OrderBy(v => v.Ma).Select(v => new { v.Id, v.Ma }).ToList()
            .Where(v => mau.IsMatch(v.Ma) && (kho is null || v.Ma.StartsWith(kho.Ma + "-", StringComparison.OrdinalIgnoreCase))).Take(TOI_DA_CHON).Select(v => v.Id).ToList();
        return ids.Count == 0 ? ([], $"Không thấy tầng kệ dãy {d.Groups[1].Value} kệ {k.Groups[1].Value} tầng {g.Groups[1].Value}{(kho is null ? "" : $" ở {kho.Ten}")} trong kho anh/chị được nhập.")
            : ([.. Db.ViTri.Where(v => ids.Contains(v.Id)).OrderBy(v => v.Ma)], "");
    }

    private static string TenNoi(IThucThe noi) => noi is Hop h ? $"{h.LoaiHienThi} số {h.Ma} · {h.ViTri.Ma}" : noi is ViTri v ? $"Để rời · {v.Ma}{(v.Ten != "" ? $" ({v.Ten})" : "")}" : "";
    private static string MaNoi(IThucThe noi) => noi is Hop h ? h.Ma : ((ViTri)noi).Ma;

    /// <summary>Lưu thật, trong giao dịch của nơi gọi; không được thì báo lỗi nghiệp vụ.</summary>
    private HoSo ThucHienXep(HoSo h, IThucThe noi)
    {
        if (!CoQuyen(QH.NHAP_KHO)) throw new LoiNghiepVu("Anh/chị chưa có quyền nhập kho nên chưa xếp hồ sơ được.");
        var (dsHop, dsTang) = NoiDatChoPhep(Db, Nd);
        if (noi is Hop { Id: var idHop } && !dsHop.Any(x => x.Id == idHop)) throw new LoiNghiepVu("Hộp/cặp/bìa này không thuộc kho anh/chị được nhập.");
        if (noi is ViTri { Id: var idTang } && !dsTang.Any(x => x.Id == idTang)) throw new LoiNghiepVu("Tầng kệ này không thuộc kho anh/chị được nhập.");
        if (h.TrangThai is HS.TRONG_KHO or HS.CHO_HUY)
            return h.ViTriThuc is { Id: var tai } && Db.ViTriTrongPhamVi(Nd, QH.NHAP_KHO).Any(v => v.Id == tai) ? QuanLyKho.DoiNoiDat(Db, h.Id, noi, LY_DO, Nd)
                : throw new LoiNghiepVu("Hồ sơ không nằm trong kho anh/chị quản lý.");
        if (h.TrangThai != HS.DA_NOP_LUU) throw new LoiNghiepVu($"Hồ sơ đang ở trạng thái \"{h.TrangThaiHienThi}\", không xếp lên kệ được.");
        if (h.Nguon != HoSo.CacNguon.DU_LIEU_CU) throw new LoiNghiepVu("Hồ sơ này nộp lưu trên hệ thống, phải nhập kho qua đợt nhập kho (biên bản giao nhận), không xếp trực tiếp được.");
        return CoQuyen("ho_so.nhap_du_lieu_cu") ? QuanLyKho.XepHoSoDuLieuCu(Db, h.Id, noi, LY_DO, Nd) : throw new LoiNghiepVu("Xếp hồ sơ dữ liệu cũ chưa vào kho cần thêm quyền nhập dữ liệu cũ.");
    }

    /// <summary>Chạy thử rồi hoàn lại, để báo lỗi ngay trước khi hỏi xác nhận.</summary>
    private string ThuXep(HoSo h, IThucThe noi)
    {
        try { Db.TronVen(() => { ThucHienXep(h, noi); throw new ThuXong(); }); return ""; }
        catch (ThuXong) { return ""; }
        catch (LoiNghiepVu e) { return string.Join(' ', e.CacLoi); }
    }

    /// <summary>Hiểu câu xếp hồ sơ; null nếu không phải câu xếp (để trợ lý xử lý tiếp).</summary>
    private Tui? TraLoiXep(CauHoi ch)
    {
        var t = ChuanSo(ch.T);
        if (!Co(t, TU_XEP) || !(Tang().IsMatch(t) || Co(t, "len", "vao", "o", "toi", "sang", "tai"))) return null;
        var (dsHs, maHs) = TimHoSoNoi(ch);
        var (dsNoi, loiNoi) = TimNoiDen(ch, maHs);
        if (dsNoi.Count == 0 && loiNoi == "") return null; // không có nơi đến: có thể là câu hỏi "hồ sơ X để ở đâu"
        if (!CoQuyen(QH.NHAP_KHO)) return Xep_("Anh/chị chưa có quyền nhập kho nên trợ lý chưa xếp hồ sơ giúp được.");
        if (loiNoi != "") return Xep_(loiNoi);
        if (dsHs.Count == 0)
            return Co(ch.T, "xep", "chuyen", "dua", "cat") ? Xep_("Trợ lý chưa nghe ra hồ sơ nào. Anh/chị nói mã hồ sơ, hoặc năm và số thứ tự, ví dụ \"xếp chứng từ kế toán năm 2010 số 123 lên dãy 1 kệ 2 tầng 3\".")
                : null; // "hồ sơ đặt ở tầng X có bao nhiêu": câu hỏi, không phải lệnh xếp
        if (dsHs.Count > 1)
            return Xep_("Có nhiều hồ sơ khớp. Anh/chị chọn đúng hồ sơ:", dsHs.Take(TOI_DA_CHON).Select(x => Muc($"{x.Ma}: {Cat(x.TieuDe, 80)}", HoacChua(x.NoiDat, x.TrangThaiHienThi), $"#hoi:xếp hồ sơ {x.Ma} lên {MaNoi(dsNoi[0])}")));
        var h = dsHs[0];
        if (dsNoi.Count > 1) return Xep_("Có tầng kệ trùng số ở nhiều kho. Anh/chị chọn đúng nơi:", dsNoi.Select(n => Muc(TenNoi(n), "", $"#hoi:xếp hồ sơ {h.Ma} lên {MaNoi(n)}")));
        var (noi, dangO) = (dsNoi[0], HoacChua(h.NoiDat, "chưa có nơi đặt"));
        if (ThuXep(h, noi) is { Length: > 0 } loi) return Tao([$"Chưa xếp được hồ sơ **{h.Ma}**: {loi}"], "xep", nut: [NutMo(h)]);
        var ma = TaoMa(HttpContext.RequestServices, new(Nd.Id, h.Id, noi is Hop ? "hop" : "vt", noi is Hop hop ? hop.Id : ((ViTri)noi).Id, Gio.BayGio()));
        return Tao([$"Xếp hồ sơ **{h.Ma}**: {Cat(h.TieuDe, 90)}", $"Đang ở: {dangO}.", $"Xếp lên: **{TenNoi(noi)}**.", "Anh/chị kiểm tra đúng chưa rồi bấm Xác nhận. Nghe sai thì nói lại."], "xac_nhan",
            nut: [new() { ["nhan"] = "Xác nhận", ["xac_nhan"] = ma }, NutMo(h)]);
    }

    private static IDataProtector Khoa(IServiceProvider dv) => dv.GetRequiredService<IDataProtectionProvider>().CreateProtector("tro_ly.xep");
    internal static string TaoMa(IServiceProvider dv, MaXep m) => Khoa(dv).Protect(JsonSerializer.Serialize(m));

    /// <summary>Lưu sau khi người dùng bấm Xác nhận.</summary>
    private Tui XacNhan(string ma)
    {
        MaXep d;
        try { d = JsonSerializer.Deserialize<MaXep>(Khoa(HttpContext.RequestServices).Unprotect(ma))!; }
        catch (System.Security.Cryptography.CryptographicException) { return Xep_("Mã xác nhận không hợp lệ.", loai: "loi"); }
        if ((Gio.BayGio() - d.Luc).TotalSeconds > HAN_GIAY) return Xep_("Yêu cầu xác nhận đã quá 5 phút. Anh/chị nói lại câu xếp hồ sơ.", loai: "loi");
        if (d.U != Nd.Id) return Xep_("Mã xác nhận không phải của anh/chị.", loai: "loi");
        var h = HoSoXemDuoc.FirstOrDefault(x => x.Id == d.H);
        var noi = d.K == "hop" ? (IThucThe?)Db.Hop.Find(d.N) : Db.ViTri.Find(d.N);
        if (h is null || noi is null) return Xep_("Không tìm thấy hồ sơ hoặc nơi đặt nữa.", loai: "loi");
        try { h = Db.TronVen(() => ThucHienXep(h, noi)); }
        catch (LoiNghiepVu e) { return Xep_($"Chưa lưu: {string.Join(' ', e.CacLoi)}", loai: "loi"); }
        return Tao([$"Đã xếp hồ sơ **{h.Ma}**. Nơi đặt mới: {h.NoiDat}.", "Đã ghi nhật ký hệ thống."], "da_xep", nut: CoQuyen(KHO_XEM) ? [NutMo(h), NutSoDo(h)] : [NutMo(h)]);
    }
}
