using System.Net;
using System.Security.Cryptography;
using System.Text;
using KhoHstl.DuLieu;
using KhoHstl.GiaoDien;
using KhoHstl.NghiepVu;
using KhoHstl.Web;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using HD = KhoHstl.DuLieu.NhatKyHeThong.CacHanhDong;
using HV = KhoHstl.NghiepVu.HoSoDichVu;
using TT = KhoHstl.DuLieu.HoSo.CacTrangThai;

namespace KhoHstl.Trang;

/// <summary>
/// Phòng lập hồ sơ trên hệ thống (QT 2719 Điều 5) và in mẫu M01 bìa, M02 mục lục văn bản, M03 chứng từ kết thúc. Quyết định 05/12/2026: phòng mở
/// hồ sơ ngay khi bắt đầu công việc (Bước 1), nhập dần văn bản (M02), kết thúc hồ sơ (Bước 4), rồi đưa hồ sơ đã kết thúc vào đợt nộp lưu.
/// Lớp này giữ phần dùng chung cho người đăng nhập và đường dẫn không đăng nhập.
/// </summary>
public abstract class TrangLapHoSo : TrangHoSoChung
{
    private const int TOI_DA_VAN_BAN = 500;

    /// <summary>Nhật ký của việc lập hồ sơ; người không đăng nhập ghi "(không đăng nhập)".</summary>
    protected void GhiLap(string hanhDong, string bang, long id, string moTa, object? truoc = null, object? sau = null) =>
        Db.Ghi(hanhDong, NdHoacKhach, NdHoacKhach is null ? "(không đăng nhập)" : "", doiTuong: "ho_so." + bang, doiTuongId: id, moTa: moTa, truoc: truoc, sau: sau);

    protected static string Cat(string s, int n) => s.Length > n ? s[..n] : s;

    /// <summary>M01 ghi chú (1): tên đơn vị hình thành hồ sơ, ghi đầy đủ, kèm tên đơn vị chủ quản cấp trên (nếu có).</summary>
    protected static List<string> TenDonViTrenBia(DonVi goc)
    {
        var ds = new List<string>();
        for (var dv = goc; dv is not null && ds.Count < 10; dv = dv.DonViCha)
            // Hội sở không có tên riêng trên bìa: phòng của Hội sở ghi thẳng dưới Agribank CN Khánh Hòa như trước.
            if (dv.Loai != DonVi.CacLoai.HOI_SO || dv.Id == goc.Id) ds.Add(dv.Ten);
        ds.Reverse();
        return ds;
    }

    /// <summary>Mở một hồ sơ mới từ biểu mẫu đã hợp lệ; lỗi thì gắn vào biểu mẫu và trả false. them: việc làm cùng giao dịch, sau khi lưu.</summary>
    protected bool MoMoi(BieuMoHoSo form, long? nguoiTaoId, Action? truoc = null, Action<HoSo>? them = null)
    {
        var hs = form.DoiTuong;
        (hs.TrangThai, hs.NguoiTaoId) = (TT.NHAP, nguoiTaoId);
        try
        {
            Db.TronVen(() =>
            {
                truoc?.Invoke();
                HV.ChuanBiHoSoMoi(hs);
                if (hs.KiemTraDayDu(Db) is { Count: > 0 } sai)
                {
                    foreach (var (o, l) in sai) form.ThemLoi(o, l);
                    throw new LoiNghiepVu("");
                }
                Db.Add(hs);
                Db.SaveChanges();
                them?.Invoke(hs);
            });
            return true;
        }
        catch (LoiNghiepVu e)
        {
            if (e.Message != "") form.ThemLoi(null, [.. e.CacLoi]);
            return false;
        }
    }

    protected IActionResult TrangLap(HoSo hs, bool duocSua, Tui urls, bool congKhai = false)
    {
        var url = (string)urls["lap"]!;
        var vbs = Db.VanBanHoSo.Where(v => v.HoSoId == hs.Id);
        var form = new BieuVanBan(Db, Gui, new VanBanHoSo { HoSoId = hs.Id, NguoiGhiId = NdHoacKhach?.Id }, hs.Id);
        form.DatKhoiTao("stt", (vbs.Max(v => (int?)v.Stt) ?? 0) + 1);
        if (LaGui)
        {
            if (!duocSua) return TuChoi("Hồ sơ không còn ở bước phòng lập");
            if (vbs.Count() >= TOI_DA_VAN_BAN)
            {
                BaoLoi($"Một hồ sơ tối đa {TOI_DA_VAN_BAN} dòng văn bản.");
                return Den(url);
            }
            if (form.HopLe())
            {
                var vb = form.Luu();
                GhiLap(HD.TAO, "VanBanHoSo", vb.Id, $"Thêm văn bản số TT {vb.Stt} vào hồ sơ {hs.Id}: {Cat(vb.TrichYeu, 200)}");
                BaoXong($"Đã thêm văn bản số TT {vb.Stt}.");
                return Den(url);
            }
        }
        var tui = new Tui
        {
            ["hs"] = hs, ["ds"] = vbs.ThuTuMacDinh().ToList(), ["form"] = duocSua ? form : null, ["duoc_sua"] = duocSua, ["ct"] = Db.ChungTuKetThuc.Find(hs.Id), ["ten_dv"] = TenDonViTrenBia(hs.DonVi), ["urls"] = urls,
        };
        if (congKhai) tui["cong_khai"] = true;
        return Ve("ho_so/lap.html", tui);
    }

    /// <summary>Bỏ một dòng văn bản nhập nhầm khi hồ sơ còn đang lập (chưa gửi nộp lưu). Ghi nhật ký kèm nội dung dòng.</summary>
    protected IActionResult BoVanBan(HoSo hs, long vb, string url)
    {
        var o = Lay(Db.VanBanHoSo.Where(v => v.Id == vb && v.HoSoId == hs.Id));
        GhiLap(HD.SUA, "HoSo", hs.Id, $"Bỏ văn bản số TT {o.Stt} khỏi hồ sơ đang lập", truoc: new Tui
        {
            ["stt"] = o.Stt, ["so_ky_hieu"] = o.SoKyHieu, ["ngay"] = o.Ngay?.ToString("yyyy-MM-dd") ?? "", ["trich_yeu"] = o.TrichYeu, ["tac_gia"] = o.TacGia, ["to_so"] = o.ToSo, ["ghi_chu"] = o.GhiChu,
        });
        Db.Remove(o);
        Db.SaveChanges();
        BaoXong($"Đã bỏ văn bản số TT {o.Stt}.");
        return Den(url);
    }

    protected IActionResult TrangKetThuc(HoSo hs, string url)
    {
        var cu = Db.ChungTuKetThuc.Find(hs.Id);
        var ct = cu ?? new ChungTuKetThuc();
        if (cu is null)
        {
            var ngay = Db.VanBanHoSo.Where(v => v.HoSoId == hs.Id && v.Ngay != null).Select(v => v.Ngay!.Value).ToList();
            if (ngay.Count > 0 && hs.ThoiGianBatDau == "") hs.ThoiGianBatDau = ngay.Min().ToString("dd'/'MM'/'yyyy");
            if (ngay.Count > 0 && hs.ThoiGianKetThuc == "") hs.ThoiGianKetThuc = ngay.Max().ToString("dd'/'MM'/'yyyy");
        }
        var form = new BieuKetThuc(Db, Gui, ct, hs);
        if (cu is null)
        {
            form.DatKhoiTao("ngay_lap", Gio.HomNay());
            form.DatKhoiTao("tu_so", hs.SoToTrang is > 0 ? "1" : "");
            form.DatKhoiTao("den_so", hs.SoToTrang is > 0 ? hs.SoToTrang.ToString() : "");
            form.DatKhoiTao("ghi_muc_luc", hs.ThoiHanLoai == "VINH_VIEN");
        }
        if (!form.HopLe()) return Ve("ho_so/form.html", new() { ["form"] = form, ["tieu_de"] = $"Kết thúc hồ sơ (Bước 4): {Cat(hs.TieuDe, 80)}" });
        (ct.HoSoId, ct.NguoiLapId) = (hs.Id, NdHoacKhach?.Id);
        Db.TronVen(() => form.Luu());
        GhiLap(HD.SUA, "HoSo", hs.Id, $"{(cu is null ? "Kết thúc hồ sơ," : "Sửa")} chứng từ kết thúc (M03): {hs.Ma}, {hs.SoToTrang} tờ", sau: new Tui
        {
            ["ma"] = hs.Ma, ["so_to"] = hs.SoToTrang, ["tu_so"] = ct.TuSo, ["den_so"] = ct.DenSo, ["so_trung"] = ct.SoTrung, ["so_khuyet"] = ct.SoKhuyet, ["ghi_muc_luc"] = ct.GhiMucLuc,
        });
        BaoXong("Đã kết thúc hồ sơ. In bìa M01 và mục lục M02 hoặc chứng từ kết thúc M03, sau đó đưa hồ sơ vào đợt nộp lưu khi đến hạn.");
        return Den(url);
    }

    /// <summary>Nút trên trang lập hồ sơ: "nop" nộp lưu (vào đợt đang lập của đơn vị), "rut" rút khỏi đợt chưa gửi, "huy" hủy hồ sơ chưa vào đợt
    /// (giữ vết). Hồ sơ đã hủy không còn trang lập nên về urlSauHuy.</summary>
    protected IActionResult ThaoTac(HoSo hs, string viec, string url, string urlSauHuy)
    {
        var (id, donVi) = (hs.Id, hs.DonVi.Ten);
        var xong = viec switch
        {
            "nop" => Thu(() =>
            {
                var (dot, moi) = HV.NopLuuHoSoDaLap(Db, id, NdHoacKhach);
                GhiLap(HD.SUA, "HoSo", id, $"Nộp lưu hồ sơ đã lập vào đợt nộp lưu {dot.Id}" + (moi ? " (tạo đợt mới)" : ""));
                BaoXong($"Đã đưa hồ sơ vào đợt nộp lưu số {dot.Id} của {donVi}. Người có tài khoản của phòng kiểm tra đợt, in M04, M05 và bấm Gửi lưu trữ.");
            }),
            "rut" => Thu(() =>
            {
                var dot = hs.DotNopLuuId;
                HV.BoKhoiDotNopLuu(Db, id, NdHoacKhach);
                if (NdHoacKhach is null) GhiLap(HD.SUA, "HoSo", id, $"Rút hồ sơ khỏi đợt nộp lưu {dot}");
            }, "Đã rút hồ sơ khỏi đợt nộp lưu, hồ sơ trở về đang lập."),
            "huy" => Thu(() =>
            {
                HV.HuyHoSoDangLap(Db, id);
                GhiLap(HD.SUA, "HoSo", id, $"Hủy hồ sơ đang lập (giữ vết): {Cat(hs.TieuDe, 200)}", new Tui { ["trang_thai"] = TT.NHAP }, new Tui { ["trang_thai"] = TT.HUY_NHAP });
            }, "Đã hủy hồ sơ. Hồ sơ không còn trong danh sách đang lập; thông tin vẫn được giữ trên hệ thống."),
            _ => throw new KhongTimThay(),
        };
        return Den(xong && viec == "huy" ? urlSauHuy : url);
    }

    protected static AnToan? QrBia(string mau, string ma) => mau == "m01" && ma != "" ? MaQr.Svg(ma, 2) : null; // QR chỉ chứa mã hồ sơ, không chứa đường dẫn hay dữ liệu khác

    protected IActionResult TrangIn(HoSo hs, string mau)
    {
        if (mau is not ("m01" or "m02" or "m03")) throw new KhongTimThay();
        return Ve($"ho_so/in_{mau}.html", new()
        {
            ["hs"] = hs, ["ct"] = Db.ChungTuKetThuc.Find(hs.Id), ["ds"] = Db.VanBanHoSo.Where(v => v.HoSoId == hs.Id).ThuTuMacDinh().ToList(), ["qr"] = QrBia(mau, hs.Ma), ["ten_dv"] = TenDonViTrenBia(hs.DonVi),
            ["so_to_chu"] = hs.SoToTrang is > 0 ? DocSo.Doc(hs.SoToTrang) : "",
        });
    }
}

/// <summary>Lập hồ sơ, người đăng nhập có quyền lập hồ sơ của đơn vị.</summary>
public sealed class LapHoSoTrang : TrangLapHoSo
{
    private static Tui Urls(long id)
    {
        var lap = Url_("ho_so_lap", id);
        return new()
        {
            ["ket_thuc"] = Url_("ho_so_ket_thuc", id), ["sua_bia"] = Url_("ho_so_sua", id), ["bo_goc"] = lap + "van-ban/", ["thao_tac"] = lap, ["chi_tiet"] = Url_("ho_so_chi_tiet", id), ["lap"] = lap,
            ["in"] = new Tui { ["m01"] = Url_("ho_so_in_lap", id, "m01"), ["m02"] = Url_("ho_so_in_lap", id, "m02"), ["m03"] = Url_("ho_so_in_lap", id, "m03") },
        };
    }

    private HoSo LayHs(long pk) => Lay(Db.HoSoTrongPhamVi(Nd).Include(h => h.DonVi).Include(h => h.LoaiHoSo).Include(h => h.Phong).Include(h => h.DotNopLuu).Where(h => h.Id == pk));

    /// <summary>Hồ sơ phòng đang lập, chưa vào đợt nộp lưu. Lọc theo đơn vị (mặc định: đơn vị của người xem), tình trạng và tiêu đề.</summary>
    [Trang("ho_so_dang_lap"), Quyen(QH.LAP)]
    public IActionResult Ds()
    {
        var pv = Db.DonViTrongPhamVi(Nd, QH.LAP);
        var q = Db.HoSo.DangLap().Where(h => pv.Any(d => d.Id == h.DonViId)).Include(h => h.DonVi).Include(h => h.ChungTuKetThuc).Include(h => h.NguoiTao).Include(h => h.LapKhongDangNhap).AsQueryable();
        var dsDonVi = pv.OrderBy(d => d.Ma).ToList();
        var dv = Get.Lay("don_vi") ?? (dsDonVi.Exists(d => d.Id == Nd.DonViId) ? Nd.DonViId.ToString()! : ""); // lần đầu mở trang: đơn vị của người xem
        if (ThamSo.So(dv) is { } id) { var ids = DonVi.DsIdLocTheoId(Db, id); q = q.Where(h => ids.Contains(h.DonViId)); }
        var tt = Get.Lay("tinh_trang", "");
        if (tt == "dang_lap") q = q.Where(h => h.ChungTuKetThuc == null);
        else if (tt == "da_ket_thuc") q = q.Where(h => h.ChungTuKetThuc != null);
        var tim = Cat(LayGet("q"), 100);
        if (tim != "" && TimKiem.ChuBatKy(ChuViet.KhongDau(tim)) is { Length: > 0 } chu) q = q.Where(h => h.TimKiem.Contains(chu));
        var trang = new TrangDs<HoSo>(q.OrderBy(h => h.NgayMo == null ? 0 : 1).ThenByDescending(h => h.NgayMo).ThenByDescending(h => h.Id), 50, Get.Lay("trang"));
        return Ve("ho_so/dang_lap_ds.html", new()
        {
            ["ds"] = trang, ["trang"] = trang, ["ds_don_vi"] = dsDonVi, ["dv"] = dv, ["tt"] = tt, ["q"] = tim, ["tham_so"] = ThamSo.Noi([("don_vi", dv), ("tinh_trang", tt), ("q", tim)]),
        });
    }

    [Trang("ho_so_mo"), Quyen(QH.LAP)]
    public IActionResult Mo()
    {
        var form = new BieuMoHoSo(Db, Gui, new HoSo(), Db.DonViTrongPhamVi(Nd, QH.LAP));
        form.DatKhoiTao("don_vi", Nd.DonViId);
        if (form.HopLe() && MoMoi(form, Nd.Id))
        {
            var hs = form.DoiTuong;
            GhiLap(HD.TAO, "HoSo", hs.Id, $"Mở hồ sơ (M01): {Cat(hs.TieuDe, 200)}");
            BaoXong("Đã mở hồ sơ. Nhập dần văn bản trong quá trình giải quyết công việc.");
            return Chuyen("ho_so_lap", hs.Id);
        }
        return Ve("ho_so/form.html", new() { ["form"] = form, ["tieu_de"] = "Mở hồ sơ (Bước 1, bìa M01)", ["chon_luu"] = true, ["mo_excel"] = true });
    }

    [Trang("ho_so_lap")]
    public IActionResult Lap([FromRoute] long pk)
    {
        if (KiemXem() is { } r) return r;
        // Đường dẫn cũ của hồ sơ đã hủy (đánh dấu trang, nút Quay lại): báo rõ rồi về danh sách thay vì trang 404.
        if (Db.HoSo.Where(h => h.Id == pk && h.TrangThai == TT.HUY_NHAP).Select(h => (long?)h.DonViId).FirstOrDefault() is { } dv && (CoQuyen(QH.LAP, dv) || CoQuyen(QH.XEM_TAT_CA)))
        {
            BaoTin("Hồ sơ này đã hủy nên không còn trang lập. Thông tin vẫn được giữ trên hệ thống.");
            return Chuyen("ho_so_dang_lap");
        }
        var hs = LayHs(pk);
        return TrangLap(hs, HV.SuaDuocKhiLap(Db, Nd, hs), Urls(pk));
    }

    [Trang("van_ban_xoa", ChiGui = true), Quyen(QH.LAP)]
    public IActionResult VanBanXoa([FromRoute] long pk, [FromRoute] long vb)
    {
        var hs = LayHs(pk);
        return HV.SuaDuocKhiLap(Db, Nd, hs) ? BoVanBan(hs, vb, Url_("ho_so_lap", pk)) : TuChoi("Hồ sơ không còn ở bước phòng lập");
    }

    [Trang("ho_so_ket_thuc"), Quyen(QH.LAP)]
    public IActionResult KetThuc([FromRoute] long pk)
    {
        var hs = LayHs(pk);
        return HV.SuaDuocKhiLap(Db, Nd, hs) ? TrangKetThuc(hs, Url_("ho_so_lap", pk)) : TuChoi("Hồ sơ không còn ở bước phòng lập");
    }

    [Trang("ho_so_thao_tac_lap", ChiGui = true), Quyen(QH.LAP)]
    public IActionResult ThaoTacLap([FromRoute] long pk, [FromRoute] string viec)
    {
        var hs = LayHs(pk);
        return CoQuyen(QH.LAP, hs.DonViId) ? ThaoTac(hs, viec, Url_("ho_so_lap", pk), Url_("ho_so_dang_lap")) : TuChoi("Hồ sơ thuộc đơn vị ngoài phạm vi");
    }

    [Trang("ho_so_in_lap")]
    public IActionResult In([FromRoute] long pk, [FromRoute] string mau) => KiemXem() ?? TrangIn(LayHs(pk), mau);
}

/// <summary>Kiểm tra máy đang dùng có thuộc mạng nội bộ của chi nhánh không.</summary>
public static class MangNoiBo
{
    public static bool Co(string? ip) => IPAddress.TryParse(ip, out var d) && CauHinh.Chung.MANG_NOI_BO.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Any(m => Thuoc(d, m));

    private static bool Thuoc(IPAddress ip, string mang)
    {
        var p = mang.Split('/');
        if (!IPAddress.TryParse(p[0], out var goc) || goc.AddressFamily != ip.AddressFamily) return false;
        var (a, b) = (goc.GetAddressBytes(), ip.GetAddressBytes());
        var bit = a.Length * 8;
        if (p.Length > 1 && !(int.TryParse(p[1], out bit) && bit >= 0 && bit <= a.Length * 8)) return false;
        for (var i = 0; i < bit; i++) if (((a[i / 8] ^ b[i / 8]) >> (7 - i % 8) & 1) != 0) return false;
        return true;
    }
}

/// <summary>
/// Lập hồ sơ KHÔNG cần tài khoản, chỉ mạng nội bộ (người dùng chọn 05/12/2026).
/// 1. /mau-ho-so/: điền và in nhanh, KHÔNG lưu gì.
/// 2. /lap-ho-so/: mở hồ sơ và LƯU. Người mở tự khai họ tên, SĐT; hệ thống ghi IP, giới hạn số hồ sơ mỗi máy mỗi giờ. Sửa tiếp qua đường dẫn bí mật
///    (chỉ lưu mã băm). Đưa hồ sơ vào đợt nộp lưu vẫn cần người có tài khoản gửi.
/// </summary>
public sealed class LapCongKhaiTrang : TrangLapHoSo
{
    private const int TOI_DA_VAN_BAN = 300;

    private ContentResult? KiemMang() => MangNoiBo.Co(Db.NguCanh.Ip) ? null : Ve("khai_thac/cong_khai_ngoai_mang.html", ma: 403);
    private static string Bam(string ma) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(ma)));
    private HoSo LayTheoMa(string ma) { var b = Bam(ma); return Lay(Db.HoSo.Where(h => h.LapKhongDangNhap!.MaSuaBam == b).Include(h => h.DonVi).Include(h => h.DotNopLuu).Include(h => h.LoaiHoSo)); }

    private static Tui Urls(string ma)
    {
        var goc = Url_("lap_cong_khai", ma);
        return new()
        {
            ["lap"] = goc, ["ket_thuc"] = goc + "ket-thuc/", ["bo_goc"] = goc + "van-ban/", ["thao_tac"] = goc + "viec/",
            ["in"] = new Tui { ["m01"] = goc + "in/m01/", ["m02"] = goc + "in/m02/", ["m03"] = goc + "in/m03/" },
        };
    }

    [Trang("mau_ho_so_cong_khai", Khach = true)]
    public IActionResult MauHoSo()
    {
        if (KiemMang() is { } r) return r;
        var dsDonVi = Db.DonVi.Where(d => d.ConHieuLuc).OrderBy(d => d.ThuTu).ThenBy(d => d.Ten).ToList();
        if (!LaGui) return Ve("ho_so/cong_khai_mau.html", new() { ["ds_don_vi"] = dsDonVi });
        var mau = Post.Lay("mau");
        if (mau is not ("m01" or "m02" or "m03")) throw new KhongTimThay();
        string Chu(string ten, int dai = 300) => Cat(Post.Lay(ten, "").Trim(), dai);
        static int? So(string? s) => (s ?? "").Trim() is { Length: > 0 and <= 7 } g && g.All(char.IsAsciiDigit) ? int.Parse(g) : null;
        static DateOnly? Ngay(string? s) => ThamSo.NgayIso(Cat((s ?? "").Trim(), 10));
        var dv = dsDonVi.Find(d => d.Id == So(Post.Lay("don_vi")));
        var (ma, soTo) = (Chu("ma", 60), So(Post.Lay("so_to")));
        var hs = new Tui
        {
            ["ma"] = ma, ["tieu_de"] = Chu("tieu_de", 2000), ["ngay_mo"] = Ngay(Post.Lay("ngay_mo")), ["thoi_gian_bat_dau"] = Chu("thoi_gian_bat_dau", 10), ["thoi_gian_ket_thuc"] = Chu("thoi_gian_ket_thuc", 10),
            ["so_to_trang"] = soTo, ["thoi_han_hien_thi"] = Chu("thoi_han"), ["so_tap_hien_thi"] = "", ["phong"] = null, ["so_quan_ly"] = null, ["ho_so_so"] = null,
        };
        var ct = new Tui
        {
            ["tu_so"] = Chu("tu_so", 20), ["den_so"] = Chu("den_so", 20), ["so_trung"] = Chu("so_trung", 500), ["so_khuyet"] = Chu("so_khuyet", 500), ["dac_diem"] = Chu("dac_diem", 2000),
            ["phan_bo_sung"] = Chu("phan_bo_sung", 2000), ["ngay_lap"] = Ngay(Post.Lay("ngay_lap")),
        };
        string[] cot = ["stt", "so_ky_hieu", "ngay", "trich_yeu", "tac_gia", "to_so", "ghi_chu"];
        var o = cot.Select(c => Post.LayHet("vb_" + c)).ToList();
        var ds = new List<Tui>();
        for (var i = 0; i < Math.Min(TOI_DA_VAN_BAN, o.Min(x => x.Count)); i++)
        {
            var d = new Tui(cot.Select((c, j) => (c, v: Cat(o[j][i].Trim(), 1000))).ToDictionary(x => x.c, x => (object?)x.v));
            if (d.Values.All(v => (string)v! == "")) continue;
            d["ngay"] = Ngay((string)d["ngay"]!);
            ds.Add(d);
        }
        var tenDv = dv is not null ? TenDonViTrenBia(dv) : Chu("ten_don_vi") is { Length: > 0 } t ? [t] : [];
        return Ve($"ho_so/in_{mau}.html", new()
        {
            ["hs"] = hs, ["ct"] = ct, ["ds"] = ds, ["qr"] = QrBia(mau, ma), ["ten_dv"] = tenDv, ["cong_khai"] = true, ["so_to_chu"] = soTo is > 0 ? DocSo.Doc(soTo) : "",
        });
    }

    [Trang("mo_cong_khai", Khach = true)]
    public IActionResult Mo()
    {
        if (KiemMang() is { } r) return r;
        var form = new BieuMoHoSo(Db, Gui, new HoSo(), congKhai: true);
        var (ip, ma) = (Db.NguCanh.Ip, WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(24)));
        if (form.HopLe() && MoMoi(form, null, () =>
            {
                Db.Khoa("lap_khong_dang_nhap");
                var tu = Gio.BayGio().AddHours(-1);
                var daMo = Db.LapKhongDangNhap.Count(l => l.IpTao == ip && l.ThoiDiem >= tu);
                if (daMo >= CauHinh.Chung.LAP_HO_SO_KHONG_DANG_NHAP_MOI_GIO) throw new LoiNghiepVu($"Máy này đã mở {daMo} hồ sơ trong 1 giờ qua. Vui lòng thử lại sau.");
            },
            h =>
            {
                Db.Add(new LapKhongDangNhap { HoSoId = h.Id, HoTen = form.Chu("ho_ten").Trim(), ChucVu = form.Chu("chuc_vu").Trim(), SoDienThoai = form.Chu("so_dien_thoai").Trim(), IpTao = ip, MaSuaBam = Bam(ma) });
                Db.SaveChanges();
            }))
        {
            var hs = form.DoiTuong;
            GhiLap(HD.TAO, "HoSo", hs.Id, $"Mở hồ sơ không đăng nhập (M01): {Cat(hs.TieuDe, 200)}; người mở {form.Chu("ho_ten")}, SĐT {form.Chu("so_dien_thoai")}");
            BaoXong("Đã mở hồ sơ. Lưu lại đường dẫn trang này để nhập tiếp.");
            return Chuyen("lap_cong_khai", ma);
        }
        return Ve("ho_so/cong_khai_mo.html", new() { ["form"] = form });
    }

    [Trang("lap_cong_khai", Khach = true)]
    public IActionResult Lap([FromRoute] string ma)
    {
        if (KiemMang() is { } r) return r;
        var hs = LayTheoMa(ma);
        return TrangLap(hs, HV.ConLap(hs), Urls(ma), true);
    }

    [Trang("thao_tac_cong_khai", Khach = true, ChiGui = true)]
    public IActionResult ThaoTacCongKhai([FromRoute] string ma, [FromRoute] string viec) => KiemMang() ?? ThaoTac(LayTheoMa(ma), viec, Url_("lap_cong_khai", ma), Url_("trang_chu"));

    private HoSo LayDeSua(string ma) => LayTheoMa(ma) is var hs && HV.ConLap(hs) ? hs : throw new KhongTimThay();

    [Trang("bo_van_ban_cong_khai", Khach = true, ChiGui = true)]
    public IActionResult BoVanBanCongKhai([FromRoute] string ma, [FromRoute] long vb) => KiemMang() ?? BoVanBan(LayDeSua(ma), vb, Url_("lap_cong_khai", ma));

    [Trang("ket_thuc_cong_khai", Khach = true)]
    public IActionResult KetThuc([FromRoute] string ma) => KiemMang() ?? TrangKetThuc(LayDeSua(ma), Url_("lap_cong_khai", ma));

    [Trang("in_cong_khai", Khach = true)]
    public IActionResult In([FromRoute] string ma, [FromRoute] string mau) => KiemMang() ?? TrangIn(LayTheoMa(ma), mau);
}
