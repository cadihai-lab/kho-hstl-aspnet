using KhoHstl.DuLieu;
using KhoHstl.GiaoDien;
using KhoHstl.In;
using KhoHstl.NghiepVu;
using KhoHstl.Web;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HD = KhoHstl.DuLieu.NhatKyHeThong.CacHanhDong;
using L = KhoHstl.DuLieu.ViTri.CacLoai;
using QK = KhoHstl.NghiepVu.QuanLyKho;

namespace KhoHstl.Trang;

internal static class NhanViTri
{
    /// <summary>"VH-D01-K01 · Kho Vĩnh Hiệp › Dãy 1 › Kệ 1"</summary>
    public static string CoDuongDan(ViTri v) => $"{v.Ma} · {v.DuongDan}";
    public static string CoTen(ViTri v) => $"{v.Ma} · {v.Ten}";
}

public sealed class BieuViTri : BieuMoHinh<ViTri>
{
    public BieuViTri(KhoDb db, DuLieuGui? d, ViTri v, IQueryable<ViTri> choPhep, IQueryable<DonVi> donVi)
        : base(db, d, v, ["loai", "ma", "ten", "vi_tri_cha", "don_vi_quan_ly", "ten_phong", "suc_chua_hop", "con_su_dung", "ghi_chu"])
    {
        HashSet<long> bo = LaMoi ? [] : v.DsIdCaNhanh(db);
        O<OChon>("vi_tri_cha").Nguon(choPhep.Where(x => x.ConSuDung && !bo.Contains(x.Id)).OrderBy(x => x.Ma), NhanViTri.CoDuongDan);
        O<OChon>("don_vi_quan_ly").Nguon(donVi.Where(x => x.ConHieuLuc).ThuTuMacDinh());
        GanLop();
    }

    protected override void SachChung()
    {
        if (Chu("loai") == L.KHO && Lay<DonVi>("don_vi_quan_ly") is null) ThemLoi("don_vi_quan_ly", "Kho phải có đơn vị quản lý.");
    }

    public override ViTri Luu()
    {
        DoiTuong.Luu(Db);
        return DoiTuong;
    }
}

public sealed class BieuHop : BieuMoHinh<Hop>
{
    public BieuHop(KhoDb db, DuLieuGui? d, Hop h, IQueryable<ViTri>? choPhep = null)
        : base(db, d, h, ["loai", "ma", "vi_tri", "don_vi", "tu_ho_so", "den_ho_so", "ghi_chu", "con_su_dung"])
    {
        O<OChon>("vi_tri").Nguon((choPhep ?? db.ViTri).Where(x => x.ConSuDung).OrderBy(x => x.Ma), NhanViTri.CoDuongDan);
        O<OChon>("don_vi").Nguon(db.DonVi.Where(x => x.ConHieuLuc).ThuTuMacDinh());
        Bo(LaMoi ? "con_su_dung" : "vi_tri"); // đổi vị trí phải qua chức năng Di chuyển (có lý do, có lịch sử)
        GanLop();
    }
}

public sealed class BieuDiChuyen : Bieu
{
    public BieuDiChuyen(DuLieuGui? d, IQueryable<ViTri> choPhep) : base(d)
    {
        Them("den_vi_tri", OChon.TuBang("Chuyển đến vị trí", choPhep.Where(x => x.ConSuDung).OrderBy(x => x.Ma), NhanViTri.CoDuongDan));
        Them("ly_do", OChu.Tao("Lý do", 500));
        GanLop();
    }
}

public sealed class KhoTrang : TrangWeb
{
    private ContentResult? NgoaiPhamVi(string maQuyen, long viTriId) =>
        Db.ViTriTrongPhamVi(Nd, maQuyen).Any(v => v.Id == viTriId) ? null : TuChoi("Vị trí thuộc kho ngoài phạm vi được giao");

    private static string UrlViTri => Url_("vi_tri_chi_tiet", 0);

    /// <summary>Mỗi kho: số liệu, sơ đồ mặt bằng (nếu đã vẽ) và cây vị trí thu gọn.</summary>
    [Trang("kho_ds"), Quyen(QK.XEM)]
    public IActionResult Ds()
    {
        var hopTrucTiep = Db.Hop.Where(h => h.ConSuDung).GroupBy(h => h.ViTriId).Select(g => new { g.Key, N = g.Count() }).ToDictionary(x => x.Key, x => x.N);
        var hsTrucTiep = QK.SoHoSoTheoViTri(Db);
        var ds = Db.ViTriTrongPhamVi(Nd, QK.XEM).OrderBy(v => v.Ma).ToList();
        var con = ds.ToLookup(v => v.ViTriChaId);
        var tatCa = ds.Select(v => v.Id).ToHashSet();
        Dictionary<long, int> tong = [], tongHs = [], tang = [], ke = [], soCon = [];
        void Dem(ViTri v)
        {
            foreach (var c in con[v.Id]) Dem(c);
            tong[v.Id] = hopTrucTiep.GetValueOrDefault(v.Id) + con[v.Id].Sum(c => tong[c.Id]);
            tongHs[v.Id] = hsTrucTiep.GetValueOrDefault(v.Id) + con[v.Id].Sum(c => tongHs[c.Id]);
            // Chỉ đếm tầng kệ, kệ đang sử dụng (vd. tầng 6 của kệ thực tế chỉ có 5 tầng thì không đếm).
            tang[v.Id] = (v.Loai == L.NGAN && v.ConSuDung ? 1 : 0) + con[v.Id].Sum(c => tang[c.Id]);
            ke[v.Id] = (v.Loai == L.KE && v.ConSuDung ? 1 : 0) + con[v.Id].Sum(c => ke[c.Id]);
            soCon[v.Id] = con[v.Id].Sum(c => 1 + soCon[c.Id]);
        }
        var goc = ds.Where(v => v.ViTriChaId is not { } cha || !tatCa.Contains(cha)).ToList();
        foreach (var g in goc) Dem(g);

        // Bảng dãy, kệ, tầng của một kho (vài trăm dòng) chỉ dựng khi người dùng mở mục đó (?cay=<id kho>), để trang nhẹ.
        var cayKho = Get.Lay("cay", "");
        if (cayKho != "")
        {
            var g = goc.Find(v => v.Id.ToString() == cayKho) ?? throw new KhongTimThay();
            var cay = new List<(ViTri, int, int, int)>();
            void Duyet(ViTri v, int sau)
            {
                cay.Add((v, Math.Min(sau, 4), tong[v.Id], tongHs[v.Id]));
                foreach (var c in con[v.Id]) Duyet(c, sau + 1);
            }
            foreach (var c in con[g.Id]) Duyet(c, 0);
            return Ve(Request.Headers["X-Cay-Kho"].Count > 0 ? "kho/_cay_kho.html" : "kho/cay_kho.html", new() { ["kho"] = g, ["cay"] = cay, ["url_vi_tri"] = UrlViTri[..^2] });
        }

        // Tìm một hồ sơ (trong phạm vi được xem) để tô vị trí của nó trên sơ đồ.
        var (tim, timLoi) = (LayGet("tim"), "");
        HoSo? thay = null;
        if (tim != "")
        {
            var ma = tim.ToUpperInvariant();
            thay = Db.HoSoTrongPhamVi(Nd).Include(h => h.Hop!.ViTri).Include(h => h.ViTri).ThuTuMacDinh().FirstOrDefault(h => h.Ma.ToUpper() == ma);
            timLoi = thay is null ? "Không thấy hồ sơ có mã này trong phạm vi anh/chị được xem." : thay.ViTriThuc is null ? "Hồ sơ này chưa được xếp vào vị trí nào trong kho." : "";
        }
        var vtTim = timLoi == "" ? thay?.ViTriThuc : null;
        var veDuoc = CoQuyen(QK.VI_TRI) ? Db.ViTriTrongPhamVi(Nd, QK.VI_TRI).Where(v => v.Loai == L.KHO && v.ConSuDung).Select(v => v.Id).ToHashSet() : [];
        var dsKho = goc.OrderBy(g => vtTim is not null && g.Id != vtTim.KhoGoc.Id).ThenBy(g => !(g.Loai == L.KHO && g.CoSoDo)).ThenBy(g => g.Ma, ThuTuPython.Chung).Select(g => new Tui
        {
            ["kho"] = g, ["so_hop"] = tong[g.Id], ["so_ho_so"] = tongHs[g.Id], ["so_tang"] = tang[g.Id], ["so_ke"] = ke[g.Id], ["so_vi_tri"] = soCon[g.Id],
            ["so_do"] = g.Loai == L.KHO && g.CoSoDo ? new Tui
            {
                ["ve"] = ChuanHoaJson.Doc(g.SoDo), ["o"] = QK.SoLieuSoDo(Db, g, vtTim?.KhoGoc.Id == g.Id ? vtTim : null), ["url"] = UrlViTri,
                ["url_tra_cuu"] = Url_("ho_so_ds"), ["url_nhan"] = Url_("vi_tri_nhan_qr", 0),
            } : null,
            ["id_du_lieu"] = $"so-do-{g.Id}", ["ve_duoc"] = veDuoc.Contains(g.Id),
        }).ToList();
        return Ve("kho/kho_ds.html", new() { ["ds_kho"] = dsKho, ["co_quyen_sua"] = CoQuyen(QK.VI_TRI), ["tim"] = tim, ["tim_thay"] = vtTim is null ? null : thay, ["vt_tim"] = vtTim, ["tim_loi"] = timLoi });
    }

    [Trang("vi_tri_chi_tiet"), Quyen(QK.XEM)]
    public IActionResult ChiTiet([FromRoute] long pk)
    {
        var vt = Lay<ViTri>(pk);
        if (NgoaiPhamVi(QK.XEM, pk) is { } r) return r;
        var kho = vt.KhoGoc;
        var ids = vt.DsIdCaNhanh(Db);
        var o = Db.HoSo.DangOTrongKho().Where(h => ids.Contains(h.Hop!.ViTriId) || ids.Contains(h.ViTriId!.Value));
        return Ve("kho/vi_tri_chi_tiet.html", new()
        {
            ["so_do"] = kho.CoSoDo ? new Tui { ["ve"] = ChuanHoaJson.Doc(kho.SoDo), ["o"] = QK.SoLieuSoDo(Db, kho, vt), ["url"] = UrlViTri } : null, ["kho"] = kho,
            ["ds_ho_so"] = o.Include(h => h.Hop).Include(h => h.ViTri).Include(h => h.DonVi).OrderBy(h => h.Ma).ThenBy(h => h.Id).Take(200).ToList(),
            ["so_ho_so"] = o.Count(), ["so_de_roi"] = Db.HoSo.DangOTrongKho().Count(h => ids.Contains(h.ViTriId!.Value)),
            ["vt"] = vt, ["con"] = Db.ViTri.Where(v => v.ViTriChaId == pk).OrderBy(v => v.Ma).ToList(),
            ["hop"] = Db.Hop.Include(h => h.DonVi).Where(h => h.ViTriId == pk).OrderBy(h => h.Ma).ToList(),
            ["so_hop"] = vt.SoHop(Db), ["co_quyen_sua"] = CoQuyen(QK.VI_TRI), ["co_quyen_hop"] = CoQuyen(QK.HOP),
        });
    }

    [Trang("vi_tri_them"), Quyen(QK.VI_TRI)]
    public IActionResult ViTriThem()
    {
        var phamVi = Db.ViTriTrongPhamVi(Nd, QK.VI_TRI);
        var form = new BieuViTri(Db, Gui, new(), phamVi, Db.DonViTrongPhamVi(Nd, QK.VI_TRI));
        if (LayGet("cha") is { Length: > 0 } c)
        {
            if (long.TryParse(c, out var id) && phamVi.FirstOrDefault(v => v.Id == id) is { } cha)
            {
                var thuTu = L.TatCa.Select(x => x.Item1).ToList();
                form.DatKhoiTao("vi_tri_cha", cha.Id);
                form.DatKhoiTao("loai", thuTu[Math.Min(thuTu.IndexOf(cha.Loai) + 1, thuTu.Count - 1)]);
            }
        }
        else form.DatKhoiTao("loai", L.KHO);
        if (!form.HopLe()) return Ve("kho/form.html", new() { ["form"] = form, ["tieu_de"] = "Thêm vị trí kho" });
        var vt = form.Luu();
        BaoXong($"Đã thêm {vt}.");
        return Chuyen("vi_tri_chi_tiet", vt.Id);
    }

    [Trang("vi_tri_sua"), Quyen(QK.VI_TRI)]
    public IActionResult ViTriSua([FromRoute] long pk)
    {
        var vt = Lay<ViTri>(pk);
        if (NgoaiPhamVi(QK.VI_TRI, pk) is { } r) return r;
        var form = new BieuViTri(Db, Gui, vt, Db.ViTriTrongPhamVi(Nd, QK.VI_TRI), Db.DonViTrongPhamVi(Nd, QK.VI_TRI));
        if (form.HopLe())
        {
            if (!form.Co("con_su_dung") && vt.SoHop(Db) > 0) form.ThemLoi("con_su_dung", "Còn hộp trong vị trí này. Hãy chuyển hộp đi trước.");
            else
            {
                form.Luu();
                BaoXong("Đã lưu.");
                return Chuyen("vi_tri_chi_tiet", pk);
            }
        }
        return Ve("kho/form.html", new() { ["form"] = form, ["tieu_de"] = $"Sửa {vt}" });
    }

    [Trang("hop_ds"), Quyen(QK.XEM)]
    public IActionResult HopDs()
    {
        var vt = Db.ViTriTrongPhamVi(Nd, QK.XEM);
        var q = Db.Hop.Include(h => h.ViTri).Include(h => h.DonVi).Where(h => vt.Any(v => v.Id == h.ViTriId));
        var tk = LayGet("q");
        var hoa = tk.ToUpperInvariant();
        if (tk != "") q = q.Where(h => h.Ma.ToUpper().Contains(hoa) || h.GhiChu.ToUpper().Contains(hoa) || h.ViTri.Ma.ToUpper().Contains(hoa));
        if (Get.Lay("ngung") != "1") q = q.Where(h => h.ConSuDung);
        // Quét QR (chỉ chứa số hộp) rồi tìm đúng một kết quả thì mở luôn hộp đó.
        if (tk != "" && q.FirstOrDefault(h => h.Ma.ToUpper() == hoa) is { } dung) return Chuyen("hop_chi_tiet", dung.Id);
        return Ve("kho/hop_ds.html", new()
        {
            ["trang"] = new TrangDs<Hop>(q.ThuTuMacDinh(), 50, Get.Lay("trang")), ["tu_khoa"] = tk, ["tham_so"] = tk != "" ? $"q={tk}" : "", ["co_quyen_hop"] = CoQuyen(QK.HOP),
        });
    }

    [Trang("hop_chi_tiet"), Quyen(QK.XEM)]
    public IActionResult HopChiTiet([FromRoute] long pk)
    {
        var hop = Lay<Hop>(pk);
        if (NgoaiPhamVi(QK.XEM, hop.ViTriId) is { } r) return r;
        return Ve("kho/hop_chi_tiet.html", new()
        {
            ["hop"] = hop, ["lich_su"] = Db.DiChuyenHop.Include(d => d.TuViTri).Include(d => d.DenViTri).Include(d => d.NguoiThucHien).Where(d => d.HopId == pk).ThuTuMacDinh().ToList(),
            ["co_quyen_hop"] = CoQuyen(QK.HOP), ["form_di_chuyen"] = new BieuDiChuyen(null, Db.ViTriTrongPhamVi(Nd, QK.HOP)),
        });
    }

    [Trang("hop_them"), Quyen(QK.HOP)]
    public IActionResult HopThem()
    {
        var form = new BieuHop(Db, Gui, new(), Db.ViTriTrongPhamVi(Nd, QK.HOP));
        form.DatKhoiTao("vi_tri", Get.Lay("vi_tri"));
        if (form.HopLe())
        {
            try
            {
                var hop = QK.TaoHop(Db, form.DoiTuong, Nd);
                BaoXong($"Đã thêm {hop}.");
                return Chuyen("hop_chi_tiet", hop.Id);
            }
            catch (LoiNghiepVu e) { form.ThemLoi("vi_tri", e.Message); }
        }
        return Ve("kho/form.html", new() { ["form"] = form, ["tieu_de"] = "Thêm hộp/cặp/bìa" });
    }

    [Trang("hop_sua"), Quyen(QK.HOP)]
    public IActionResult HopSua([FromRoute] long pk)
    {
        var hop = Lay<Hop>(pk);
        if (NgoaiPhamVi(QK.HOP, hop.ViTriId) is { } r) return r;
        var dangDung = hop.ConSuDung;
        var form = new BieuHop(Db, Gui, hop);
        if (form.HopLe())
        {
            try
            {
                if (form.Co("con_su_dung") && !dangDung) QK.KiemTraSucChua(Db, hop.ViTri);
                form.Luu();
                BaoXong("Đã lưu.");
                return Chuyen("hop_chi_tiet", pk);
            }
            catch (LoiNghiepVu e) { form.ThemLoi("con_su_dung", e.Message); }
        }
        return Ve("kho/form.html", new() { ["form"] = form, ["tieu_de"] = $"Sửa {hop}" });
    }

    [Trang("hop_di_chuyen", ChiGui = true), Quyen(QK.HOP)]
    public IActionResult HopDiChuyen([FromRoute] long pk)
    {
        var hop = Lay<Hop>(pk);
        if (NgoaiPhamVi(QK.HOP, hop.ViTriId) is { } r) return r;
        var form = new BieuDiChuyen(Gui, Db.ViTriTrongPhamVi(Nd, QK.HOP));
        if (form.HopLe())
            try
            {
                QK.DiChuyenHop(Db, pk, form.Lay<ViTri>("den_vi_tri")!, form.Chu("ly_do"), Nd);
                BaoXong("Đã di chuyển hộp.");
            }
            catch (LoiNghiepVu e) { BaoLoi(e.Message); }
        else foreach (var l in form.Errors.Values) BaoLoi(string.Join(" ", l));
        return Chuyen("hop_chi_tiet", pk);
    }

    /// <summary>Nhãn QR cho tầng kệ: dán ở mép tầng để quét khi kiểm kê, giao nhận hồ sơ để rời. Nhãn nội bộ, không phải mẫu M08.</summary>
    [Trang("vi_tri_nhan_qr"), Quyen(QK.HOP)]
    public IActionResult ViTriNhanQr([FromRoute] long pk)
    {
        var vt = Lay<ViTri>(pk);
        if (NgoaiPhamVi(QK.HOP, pk) is { } r) return r;
        var ids = vt.DsIdCaNhanh(Db);
        var ds = Db.ViTri.Where(v => ids.Contains(v.Id) && v.Loai == L.NGAN && v.ConSuDung).OrderBy(v => v.Ma).Take(600).ToList();
        if (ds.Count > 0) Ghi(HD.IN_NHAN, "kho.ViTri", pk, $"In nhãn QR cho {ds.Count} tầng kệ thuộc {vt.Ma}");
        return Ve("kho/nhan_tang_qr.html", new() { ["nhan"] = ds.Select(n => new Tui { ["vt"] = n, ["qr"] = MaQr.Svg(n.Ma, 4) }).ToList(), ["kho"] = vt.KhoGoc, ["vt"] = vt });
    }

    /// <summary>Id gửi trong đường dẫn (?id=1&amp;id=2), bỏ giá trị không phải số.</summary>
    internal static List<long> DsId(DuLieuGui d, int toiDa, string ten = "id") =>
        [.. d.LayHet(ten).Where(i => i.Length is > 0 and < 19 && i.All(char.IsAsciiDigit)).Take(toiDa).Select(long.Parse)];

    /// <summary>Trang in nhãn M08 (QT 2719): 120 x 90 mm, thêm mã QR chứa số hộp.</summary>
    [Trang("hop_nhan"), Quyen(QK.HOP)]
    public IActionResult HopNhan()
    {
        var ids = DsId(Get, 200);
        var phamVi = Db.ViTriTrongPhamVi(Nd, QK.HOP);
        var ds = Db.Hop.Include(h => h.ViTri.Kho).Include(h => h.DonVi).Where(h => ids.Contains(h.Id) && phamVi.Any(v => v.Id == h.ViTriId)).ThuTuMacDinh().ToList();
        if (ds.Count > 0)
        {
            var moTa = $"In nhãn M08 cho {ds.Count} hộp: " + string.Join(", ", ds.Select(h => h.Ma));
            Ghi(HD.IN_NHAN, "kho.Hop", moTa: moTa.Length > 500 ? moTa[..500] : moTa);
        }
        return Ve("kho/nhan_m08.html", new() { ["nhan"] = ds.Select(h => new Tui { ["hop"] = h, ["kho"] = h.ViTri.KhoGoc, ["qr"] = MaQr.Svg(h.Ma, 4) }).ToList() });
    }

    /// <summary>Gáy dán hộp có mã QR, tải về tệp Word (người dùng yêu cầu 30/12/2026).</summary>
    [Trang("hop_gay"), Quyen(QK.HOP)]
    public IActionResult HopGay()
    {
        var ids = DsId(Get, 200);
        var phamVi = Db.ViTriTrongPhamVi(Nd, QK.HOP);
        var ds = Db.Hop.Include(h => h.ViTri).Include(h => h.DonVi).Where(h => ids.Contains(h.Id) && phamVi.Any(v => v.Id == h.ViTriId)).ThuTuMacDinh().ToList();
        var chon = ds.Select(h => h.Id).ToList();
        var trong = Db.HoSo.DangOTrongKho().Where(h => h.HopId != null && chon.Contains(h.HopId.Value)).OrderBy(h => h.Ma).ThenBy(h => h.Id)
            .Select(h => new { Hop = h.HopId!.Value, h.TieuDe, h.NgayBatDauTim, h.NamKetThuc, h.ThoiHanHienThi, h.ThoiHanSoNam, h.CanRaSoat }).ToLookup(h => h.Hop);
        return TrangGay(Gay.HOP, ds.ConvertAll(h =>
        {
            var hs = trong[h.Id].ToList();
            // Chỉ ghi thời hạn khi mọi hồ sơ trong hộp đã có; hộp nhiều thời hạn thì ghi đủ, không tự chọn một.
            var han = hs.Any(x => x.ThoiHanHienThi == "" || x.CanRaSoat != "") ? "" : string.Join(", ", hs.OrderBy(x => x.ThoiHanSoNam ?? int.MaxValue).Select(x => x.ThoiHanHienThi).Distinct());
            return new Gay.Nhan(h.Ma, TenChiNhanh(h.DonVi), h.DonVi.Ten, h.LoaiHienThi + " số", Gay.TenGop([.. hs.Select(x => x.TieuDe)]),
                Gay.KhoangNam(hs.Min(x => x.NgayBatDauTim?.Year ?? x.NamKetThuc), hs.Max(x => x.NamKetThuc)), han);
        }), chon, null, "kho.Hop");
    }

    [Trang("ve_so_do"), Quyen(QK.VI_TRI)]
    public async Task<IActionResult> VeSoDo([FromRoute] long pk)
    {
        var kho = Lay(Db.ViTri.Where(v => v.Id == pk && v.Loai == L.KHO));
        if (NgoaiPhamVi(QK.VI_TRI, pk) is { } r) return r;
        if (!LaGui) return Ve("kho/ve_so_do.html", new() { ["kho"] = kho, ["du_lieu"] = QK.DuLieuTrangVe(Db, kho, UrlViTri) });
        object? goi;
        try
        {
            using var doc = new StreamReader(Request.Body);
            goi = ChuanHoaJson.Doc(await doc.ReadToEndAsync());
        }
        catch (System.Text.Json.JsonException) { return Json_(new Tui { ["loi"] = new[] { "Dữ liệu vẽ không đọc được." } }, 400); }
        try { return Json_(new Tui { ["ok"] = true, ["them"] = QK.LuuBanVe(Db, pk, goi, Nd), ["url"] = $"{Url_("kho_ds")}#kho-{pk}" }); }
        catch (LoiNghiepVu e)
        {
            var cu = e.Ma == "cu";
            return Json_(new Tui { ["loi"] = e.CacLoi.Take(20).ToList(), ["cu"] = cu }, cu ? 409 : 400);
        }
    }
}
