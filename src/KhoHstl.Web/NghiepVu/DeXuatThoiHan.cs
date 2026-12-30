using System.Text.RegularExpressions;
using KhoHstl.DuLieu;
using KhoHstl.GiaoDien;

namespace KhoHstl.NghiepVu;

/// <summary>
/// Đề xuất thời hạn bảo quản cho hồ sơ chưa có thời hạn (yêu cầu 09/12/2026). Hệ thống KHÔNG tự ghi thời hạn: chỉ dò tên hồ sơ với bảng thời
/// hạn QĐ 1876/QĐ-NHNo.KH-TH (và hướng dẫn hồ sơ kế toán của Phòng KTNQ) rồi đưa ra đề xuất; cán bộ lưu trữ xem rồi bấm "Nhập" hoặc "Sửa".
/// Hai nguồn: quy tắc theo tên (mức "rõ" đã đối chiếu khớp, "cần xem" phải xác nhận); tên gần giống một mục (luôn "cần xem").
/// </summary>
public static partial class DeXuatThoiHan
{
    public const string SO_QD = "1876/QĐ-NHNo.KH-TH";
    private const string HUONG_DAN = "theo hướng dẫn thời hạn hồ sơ kế toán của Phòng KTNQ";
    /// <summary>Mã giả: sổ khác không nêu rõ trong QĐ 418, hướng dẫn KTNQ định thời hạn 5 năm.</summary>
    private const string SO_KHAC_5 = "SO5";
    /// <summary>Mã giả: hồ sơ phát hành thẻ. Mục 1113 tính 5 năm kể từ năm CHẤM DỨT sử dụng thẻ, còn năm kết thúc hồ sơ sổ cũ là năm phát
    /// hành; thẻ thường dùng thêm 5 năm. Nên hỏi năm chấm dứt và lưu 5 + (năm chấm dứt - năm kết thúc hồ sơ) năm.</summary>
    public const string THE = "1113T";
    private const int THE_DUNG_THEM = 5;
    public const string RO = "ro", CAN_XEM = "can_xem";

    // (mẫu tên hồ sơ đã bỏ ngày tháng, các mục, mức, lý do). Nhiều mục: đề xuất mục đầu, mục sau là lựa chọn.
    private static readonly (Regex Mau, string[] Ma, string Muc, string LyDo)[] QUY_TAC = [.. new (string Mau, string[] Ma, string Muc, string LyDo)[]
    {
        ("^Chứng từ (quỹ chính|sổ quỹ|thẻ|tiết kiệm|thanh toán quốc tế|kế toán|quỹ|tín dụng|kinh doanh ngoại hối)", ["1203"], RO, "Chứng từ kế toán"),
        ("^Tập chứng từ khác", ["1203"], CAN_XEM, "Tập chứng từ không rõ loại; gần nhất là chứng từ kế toán"),
        ("^Hóa đơn giá trị gia tăng", ["1203"], RO, "Hóa đơn là chứng từ kế toán"),
        ("^Chứng từ cho vay tổ", ["1203"], CAN_XEM, "Chứng từ cho vay, coi là chứng từ kế toán"),
        ("^(Phiếu xuất – nhập ấn chỉ quan trọng|Chứng từ xuất – nhập ấn chỉ quan trọng|Phiếu nhập – xuất ấn chỉ|Chứng từ xuất tài sản|Phiếu nhập – xuất kho|Phiếu xuất – nhập tài sản cầm cố|Phiếu nhập tài sản|Bảng kê tài sản nhập kho và xuất kho)", ["1303"], RO, "Xuất, nhập tiền, tài sản, ấn chỉ quan trọng"),
        ("(hết nợ,? bảo lãnh|gộp hồ sơ cho vay đã thu hết nợ)", ["414", "413"], CAN_XEM, "Gộp hồ sơ hết nợ (mục 414, 20 năm) và bảo lãnh (mục 413, 10 năm); đề xuất lấy mức dài hơn"),
        ("^(Hồ sơ hết nợ|Hết nợ HMTD)", ["414"], RO, "Hồ sơ cho vay sau khi thu hết nợ, được chấp thuận"),
        ("^(Báo cáo quyết toán|Bảng cân đối|Báo cáo bán niên|Cân đối toàn tỉnh|Quyết toán$|Báo cáo thu nhập chi phí|Bảng thu nhập chi phí chi tiết|Báo cáo chuyển đổi tạm thời)", ["1202"], RO, "Báo cáo tài chính, báo cáo quyết toán"),
        ("^Dự thu dự chi", ["1201"], CAN_XEM, "Gần với dự toán ngân sách"),
        ("^Báo cáo tồn quỹ tiền mặt", ["1218"], RO, $"Báo cáo tồn quỹ 10 năm, {HUONG_DAN}"),
        ("^(Sổ quỹ|Sổ nhật ký quỹ|Sổ kiểm quỹ cuối ngày)", ["1218"], RO, $"Sổ quỹ 10 năm, {HUONG_DAN}"),
        ("^Bảng kê thu", ["1318"], RO, $"Bảng kê thu chi 5 năm, {HUONG_DAN}"),
        ("^(Biên bản kiểm kê kho tiền|Kiểm kê ấn chỉ quan trọng|Biên bản kiểm kê ấn chỉ cuối ngày|Sổ bàn giao BQL kho|Hồ sơ bàn giao, ban quản lý kho)", ["1312"], RO, $"Kiểm kê kho quỹ; hồ sơ bàn giao BQL kho lưu cùng kiểm kê, {HUONG_DAN}"),
        ("^Biên bản kiểm tra công tác an toàn kho quỹ", ["1307"], RO, "Kiểm tra an toàn kho quỹ định kỳ"),
        ("^Sổ đăng ký vào ra kho tiền", ["1317"], RO, $"Sổ vào ra kho tiền 5 năm, {HUONG_DAN}"),
        ("^(Sổ theo dõi gửi, nhận bàn giao chìa khóa|HS giao nhận chìa khóa)", ["1320"], RO, "Giao nhận chìa khóa két sắt"),
        ("^HS giao nhận hộp chìa khóa dự phòng", ["1319"], RO, "Giao nhận hộp chìa khóa dự phòng kho tiền"),
        ("^(Sổ theo dõi nhập xuất kho ấn chỉ quan trọng|Cuốn séc)", ["1219"], RO, $"Sổ ấn chỉ, cuống séc 5 năm, {HUONG_DAN}"),
        ("^Sổ theo dõi nhập xuất TSTC", ["1303"], RO, $"Sổ nhập xuất tài sản 20 năm, {HUONG_DAN}"),
        ("^Sổ theo dõi điều chuyển hàng đặc biệt", ["1316"], RO, $"5 năm, {HUONG_DAN}"),
        ("^(Sổ theo dõi gửi hòm tủ niêm phong|Sổ giao, nhận hóa đơn, chứng từ)", [SO_KHAC_5], RO, $"Sổ khác không nêu rõ trong QĐ 418: 5 năm, {HUONG_DAN}"),
        ("^Sổ theo dõi mượn hồ sơ tài sản", [SO_KHAC_5], CAN_XEM, $"Sổ khác không nêu rõ trong QĐ 418: 5 năm, {HUONG_DAN}"),
        ("^(Hồ sơ phát hành lại thẻ|Hồ sơ phát hành thẻ|Hồ sơ thẻ phát hành lại)", [THE], RO, "Mục 1113: 5 năm kể từ năm thẻ chấm dứt sử dụng; cần ghi đúng năm chấm dứt"),
        ("^Hồ sơ ĐVCN thẻ", ["1114"], RO, "Quản lý đơn vị chấp nhận thẻ"),
        ("^(Hồ sơ ngân hàng điện tử|Hồ sơ Mobile Banking|Hồ sơ SMS Banking|Hồ sơ (dịch vụ )?Internet Banking|Hồ sơ đăng ký Agribank E-Banking|Hồ sơ đăng ký ví điện tử|Hồ sơ đăng ký Internet|Hồ sơ viễn thông|Hồ sơ điện lực|Hồ sơ nước|Hồ sơ thuế điện tử)", ["1112"], CAN_XEM, "Cung ứng phương tiện, dịch vụ thanh toán (kể từ năm kết thúc giao dịch)"),
        ("^(Hồ sơ khiếu nại sử dụng thẻ|Hồ sơ trả lời tra soát|Hồ sơ tra soát|Hồ sơ giấy đề nghị xử lý phát sinh)", ["1105"], CAN_XEM, "Xử lý vướng mắc, kiến nghị trong thanh toán"),
        ("^Hồ sơ đóng tài khoản", ["1111"], RO, "Đóng mở tài khoản thanh toán cho khách hàng"),
        ("^(Hồ sơ công văn Công đoàn|Giấy báo Công đoàn)", ["2314"], CAN_XEM, "Văn bản triển khai hoạt động công đoàn"),
    }.Select(x => (new Regex(x.Mau, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant), x.Ma, x.Muc, x.LyDo))];

    [GeneratedRegex(@"\s+(ngày|tháng|năm|quý|từ)\s+[0-9].*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)] private static partial Regex DuoiNgay();
    [GeneratedRegex("[a-z0-9]+")] private static partial Regex AmTiet();
    /// <summary>Từ quá chung, không giúp phân biệt mục.</summary>
    private static readonly HashSet<string> TuBo = [.. ("ho so tai lieu ve cac va cua cho trong theo tu den nam thang ngay so khac nhung lien quan "
        + "duoc viec cong tac nhan quan ly thuc hien bao cao").Split(' ')];

    private sealed record Muc(string Ten, string Loai, int? SoNam, string HienThi, HashSet<string> TuKhoa);
    private static readonly Lazy<Dictionary<string, Muc>> Bang = new(DocBangQd);

    /// <summary>Tên hồ sơ bỏ phần ngày tháng ở cuối ("Chứng từ kế toán ngày 01/02/2010" → "Chứng từ kế toán").</summary>
    public static string TenGoc(string? tieuDe) => DuoiNgay().Replace((tieuDe ?? "").Trim(), "");

    /// <summary>Cặp âm tiết liền nhau (tiếng Việt một âm tiết ít nghĩa).</summary>
    private static HashSet<string> TuKhoaCua(string s)
    {
        var am = AmTiet().Matches(ChuViet.KhongDau(s)).Select(m => m.Value).Where(t => !TuBo.Contains(t)).ToList();
        return [.. am.Zip(am.Skip(1), (a, b) => $"{a} {b}")];
    }

    /// <summary>Bản chép QĐ 1876 (đã đối chiếu khi nhập danh mục). Thời hạn ghi bằng lời (mục 101, 1513) thì không đề xuất tự động.</summary>
    private static Dictionary<string, Muc> DocBangQd()
    {
        using var r = new StreamReader(typeof(DeXuatThoiHan).Assembly.GetManifestResourceStream("KhoHstl.danh_muc_qd1876.csv")!);
        var ds = BangExcel.DocCsv(r.ReadToEnd());
        int C(string ten) => ds[0].FindIndex(x => x.TrimStart('\ufeff') == ten);
        var (ma, tenMuc, loai, nam) = (C("ma"), C("ten"), C("loai_thoi_han"), C("so_nam"));
        var ra = new Dictionary<string, Muc>();
        foreach (var d in ds.Skip(1).Where(d => d.Count > nam))
        {
            int? so = d[nam] == "" ? null : int.Parse(d[nam], System.Globalization.CultureInfo.InvariantCulture);
            var hienThi = d[loai] == "VINH_VIEN" ? "Vĩnh viễn" : d[loai] == "SO_NAM" && so is > 0 ? $"{so} năm" : null;
            if (hienThi is not null) ra[d[ma]] = new(d[tenMuc], d[loai], so, hienThi, TuKhoaCua(d[tenMuc]));
        }
        return ra;
    }

    private static Tui? LayMuc(string ma, string mucDo, string lyDo)
    {
        if (ma == SO_KHAC_5)
            return new()
            {
                ["ma"] = ma, ["ten_muc"] = "Sổ khác không nêu rõ trong QĐ 418/QĐ-HĐTV-VP", ["loai"] = "SO_NAM", ["so_nam"] = 5, ["hien_thi"] = "5 năm",
                ["muc_do"] = mucDo, ["ly_do"] = lyDo, ["can_cu"] = $"Sổ khác không nêu rõ trong QĐ 418/QĐ-HĐTV-VP: 5 năm, {HUONG_DAN}",
            };
        if (ma == THE)
        {
            var kq = LayMuc("1113", mucDo, lyDo);
            if (kq is not null) kq["the"] = true;
            return kq;
        }
        if (Bang.Value.GetValueOrDefault(ma) is not { } m) return null;
        var ten = m.Ten.TrimEnd();
        return new()
        {
            ["ma"] = ma, ["ten_muc"] = ten, ["loai"] = m.Loai, ["so_nam"] = m.SoNam, ["hien_thi"] = m.HienThi, ["muc_do"] = mucDo, ["ly_do"] = lyDo,
            ["can_cu"] = $"Mục {ma} QĐ {SO_QD} ({ten})",
        };
    }

    /// <summary>Chỉ đề xuất cho hồ sơ chưa có thời hạn (thời hạn ghi bằng lời là đã có).</summary>
    public static bool CanDeXuat(HoSo h) => h.ThoiHanLoai is not ("SO_NAM" or "VINH_VIEN") && h.ThoiHanHienThi.Trim() is "" or "Chưa xác định";

    /// <summary>Các đề xuất (tốt nhất trước); rỗng nếu không tìm được.</summary>
    public static List<Tui> DeXuat(HoSo h, int toiDa = 3)
    {
        if (!CanDeXuat(h)) return [];
        var goc = TenGoc(h.TieuDe);
        List<Tui> kq = [];
        foreach (var (mau, dsMa, muc, lyDo) in QUY_TAC)
            if (mau.IsMatch(goc) || mau.IsMatch(h.CanRaSoat))
            {
                kq = [.. dsMa.Select((ma, i) => LayMuc(ma, i == 0 ? muc : CAN_XEM, lyDo)).OfType<Tui>()];
                break;
            }
        if (kq.Count == 0)
        {
            var tk = TuKhoaCua(goc);
            kq = [.. Bang.Value.Select(x => (Ma: x.Key, Chung: tk.Count(x.Value.TuKhoa.Contains), Hop: tk.Union(x.Value.TuKhoa).Count()))
                .Where(x => x.Chung >= 2 && (double)x.Chung / Math.Max(tk.Count, 1) >= 0.4)
                .OrderByDescending(x => (double)x.Chung / x.Hop).ThenByDescending(x => x.Chung).ThenByDescending(x => x.Ma, StringComparer.Ordinal).Take(2)
                .Select(x => LayMuc(x.Ma, CAN_XEM, "Tên hồ sơ gần giống tên mục này; chưa chắc, cần xem kỹ")).OfType<Tui>()];
        }
        return [.. kq.Select(m => (string)m["ma"]! == "1113" && m.ContainsKey("the") ? ChoThe(h, m) : m).Take(toiDa)];
    }

    /// <summary>Số năm lưu (tính từ năm kết thúc hồ sơ) cho hồ sơ phát hành thẻ, từ năm thẻ chấm dứt sử dụng.</summary>
    public static int TheSoNam(HoSo h, int namChamDut) => 5 + namChamDut - h.NamKetThuc!.Value;

    public static string CanCuThe(HoSo h, int namChamDut) => $"Mục 1113 QĐ {SO_QD} (Hồ sơ khách hàng phát hành thẻ: 5 năm kể từ năm chấm dứt sử dụng thẻ); "
        + $"thẻ chấm dứt sử dụng năm {namChamDut}, hồ sơ kết thúc năm {h.NamKetThuc} nên lưu {TheSoNam(h, namChamDut)} năm";

    /// <summary>Hồ sơ phát hành thẻ: hỏi năm chấm dứt, mặc định năm kết thúc + 5. Không rõ năm kết thúc thì chỉ đề xuất 5 năm, người dùng xem lại.</summary>
    private static Tui ChoThe(HoSo h, Tui m)
    {
        if (h.NamKetThuc is null or 0) return new(m) { ["the"] = false, ["muc_do"] = CAN_XEM };
        var nam = h.NamKetThuc.Value + THE_DUNG_THEM;
        var soNam = TheSoNam(h, nam);
        return new(m)
        {
            ["ma"] = THE, ["so_nam"] = soNam, ["hien_thi"] = $"{soNam} năm", ["can_cu"] = CanCuThe(h, nam), ["the"] = true, ["nam_mac_dinh"] = nam, ["nam_ket_thuc"] = h.NamKetThuc,
        };
    }
}
