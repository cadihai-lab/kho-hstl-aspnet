using KhoHstl.DuLieu;
using KhoHstl.GiaoDien;
using KhoHstl.NghiepVu;
using KhoHstl.Web;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HD = KhoHstl.DuLieu.NhatKyHeThong.CacHanhDong;
using HV = KhoHstl.NghiepVu.HoSoDichVu;
using TD = KhoHstl.DuLieu.DotNopLuu.CacTrangThai;
using TT = KhoHstl.DuLieu.HoSo.CacTrangThai;

namespace KhoHstl.Trang;

/// <summary>Số liệu tổng hợp in cuối các mẫu M04–M07.</summary>
internal static class ThongKeMau
{
    public static Tui Tinh(List<HoSo> ds)
    {
        var vv = ds.Count(h => h.ThoiHanLoai == "VINH_VIEN");
        return new() { ["tong"] = ds.Count, ["tong_chu"] = DocSo.Doc(ds.Count), ["vinh_vien"] = vv, ["co_thoi_han"] = ds.Count - vv, ["tong_to"] = ds.Sum(h => h.SoToTrang ?? 0) };
    }
}

/// <summary>Đợt nộp lưu: phòng lập, lưu trữ nhập, kiểm soát, lãnh đạo phê duyệt (quy trình 3 cấp của lưu trữ, người dùng 06/12/2026).</summary>
public sealed class NopLuuTrang : TrangHoSoChung
{
    private static readonly (string Ma, string Ten)[] BUOC =
    [
        (TD.NHAP, "Phòng lập, đầu mối giao nộp gửi"), (TD.CHO_TIEP_NHAN, "Lưu trữ nhập"), (TD.CHO_KIEM_SOAT, "Kiểm soát"), (TD.CHO_PHE_DUYET, "Lãnh đạo phê duyệt"), (TD.DA_TIEP_NHAN, "Nhập kho"),
    ];

    private DotNopLuu LayDot(long pk) => Lay(Db.DotTrongPhamVi(Nd).Include(d => d.DonVi).Where(d => d.Id == pk));
    private RedirectResult VeDot(long pk) => Chuyen("dot_nop_luu_chi_tiet", pk);
    /// <summary>Đợt trong phạm vi được lập của người dùng; ngược lại trang từ chối.</summary>
    private (DotNopLuu Dot, IActionResult? Ve) LayDotLap(long pk)
    {
        var dot = LayDot(pk);
        return (dot, CoQuyen(QH.LAP, dot.DonViId) ? null : TuChoi("Đợt thuộc đơn vị ngoài phạm vi"));
    }

    [Trang("dot_nop_luu_ds")]
    public IActionResult Ds()
    {
        if (KiemXem() is { } r) return r;
        var q = Db.DotTrongPhamVi(Nd).ConHoSo().Include(d => d.DonVi).AsQueryable();
        var tt = Get.Lay("trang_thai", "");
        if (TD.TatCa.Co(tt)) q = q.Where(d => d.TrangThai == tt);
        // Mở từ biểu đồ Thống kê: chỉ các đợt tiếp nhận trong kỳ (và của đơn vị đang xem, nếu có).
        var ky = ThamSo.KhoangNgay(Get.Lay("tu"), Get.Lay("den"));
        if (ky is { } k) { var (a, b) = ThamSo.ThoiDiem(k); q = q.Where(d => d.ThoiDiemTiepNhan >= a && d.ThoiDiemTiepNhan < b); }
        var dv = LocDonVi;
        if (dv is { } id) { var ids = DonVi.DsIdLocTheoId(Db, id); q = q.Where(d => ids.Contains(d.DonViId)); }
        var dem = Db.HoSo.Where(h => h.DotNopLuuId != null && h.TrangThai != TT.HUY_NHAP).GroupBy(h => h.DotNopLuuId!.Value).Select(g => new { g.Key, N = g.Count() }).ToDictionary(x => x.Key, x => x.N);
        var ds = q.ThuTuMacDinh().ToList();
        foreach (var d in ds)
        {
            d.SoHoSo = dem.GetValueOrDefault(d.Id);
            d.XoaDuoc = d.TrangThai == TD.NHAP && d.SoHoSo == 0 && CoQuyen(QH.LAP, d.DonViId); // nút Xóa chỉ cho đợt đang lập, trống
        }
        return Ve("ho_so/dot_nop_luu_ds.html", new() { ["ds"] = ds, ["tt"] = tt, ["ky"] = ky, ["loc_dv"] = dv, ["ds_trang_thai"] = TD.TatCa });
    }

    /// <summary>Xóa đợt trống còn đang lập. Cần quyền lập nộp lưu của đơn vị giao nộp.</summary>
    [Trang("dot_xoa", Khach = true, ChiGui = true)]
    public IActionResult Xoa([FromRoute] long pk)
    {
        if (KiemDangNhap() is { } r) return r;
        if (!CoQuyen(QH.LAP, LayDot(pk).DonViId)) return TuChoi("Thiếu quyền lập nộp lưu của đơn vị này");
        return Thu(() => HV.XoaDotTrong(Db, pk, Nd), $"Đã xóa đợt nộp lưu số {pk}.") ? Chuyen("dot_nop_luu_ds") : VeDot(pk);
    }

    [Trang("dot_nop_luu_them"), Quyen(QH.LAP)]
    public IActionResult Them()
    {
        var form = new BieuDotNopLuu(Db, Gui, new DotNopLuu(), Db.DonViTrongPhamVi(Nd, QH.LAP));
        if (!form.HopLe()) return Ve("ho_so/form.html", new() { ["form"] = form, ["tieu_de"] = "Lập đợt nộp lưu" });
        form.DoiTuong.NguoiLapId = Nd.Id;
        form.Luu();
        BaoXong("Đã tạo đợt nộp lưu. Thêm hồ sơ vào danh sách (mục lục M04).");
        return VeDot(form.DoiTuong.Id);
    }

    [Trang("dot_nop_luu_chi_tiet")]
    public IActionResult ChiTiet([FromRoute] long pk)
    {
        if (KiemXem() is { } r) return r;
        var dot = LayDot(pk);
        var ds = dot.HoSoHieuLuc(Db).Include(h => h.LoaiHoSo).Include(h => h.Phong).OrderBy(h => h.HoSoSo == null ? 1 : 0).ThenBy(h => h.HoSoSo).ThenBy(h => h.Id).ToList();
        var daKetThuc = Db.ChungTuKetThuc.Where(c => c.HoSo.DotNopLuuId == pk).Select(c => c.HoSoId).ToHashSet();
        foreach (var h in ds) h.DaKetThuc = daKetThuc.Contains(h.Id);
        var (u, tt) = (Nd.Id, dot.TrangThai);
        var buoc = Array.FindIndex(BUOC, b => b.Ma == tt);
        bool Khong(params long?[] nguoi) => !nguoi.Contains(u);
        return Ve("ho_so/dot_nop_luu_chi_tiet.html", new()
        {
            ["dot"] = dot, ["ds"] = ds, ["buoc"] = BUOC, ["so_buoc"] = Math.Max(buoc, 0),
            ["lap"] = dot.SuaDuoc && CoQuyen(QH.LAP, dot.DonViId),
            ["tiep_nhan"] = tt == TD.CHO_TIEP_NHAN && CoQuyen(QH.TIEP_NHAN),
            ["kiem_soat"] = tt == TD.CHO_KIEM_SOAT && CoQuyen(QH.KIEM_SOAT) && Khong(dot.NguoiTiepNhanId, dot.NguoiLapId, dot.NguoiGuiId),
            ["phe_duyet"] = tt == TD.CHO_PHE_DUYET && CoQuyen(QH.DUYET) && Khong(dot.NguoiTiepNhanId, dot.NguoiKiemSoatId, dot.NguoiLapId, dot.NguoiGuiId),
            ["xoa_dot"] = dot.SuaDuoc && ds.Count == 0 && CoQuyen(QH.LAP, dot.DonViId),
            ["huy_dong"] = HV.QUYEN_HUY_THEO_BUOC.TryGetValue(tt, out var qh) && CoQuyen(qh),
            ["tai_ban_quet"] = CoQuyen(QH.LAP, dot.DonViId) || CoQuyen(QH.TIEP_NHAN),
            ["form_ban_quet"] = new BieuBanQuet(null), ["in_nhan"] = DuocInNhan,
            ["cho_nhap_kho"] = CoQuyen(QH.TIEP_NHAN) && tt == TD.DA_TIEP_NHAN ? Db.HoSo.Count(h => h.DotNopLuuId == pk && h.TrangThai == TT.DA_NOP_LUU && h.DotNhapKhoId == null) : false,
        });
    }

    [Trang("dot_ho_so_them"), Quyen(QH.LAP)]
    public IActionResult ThemHoSo([FromRoute] long pk)
    {
        var (dot, ve) = LayDotLap(pk);
        if (ve is not null) return ve;
        var form = new BieuHoSo(Db, Gui, new HoSo());
        if (form.HopLe())
        {
            try
            {
                HV.ThemVaoDot(Db, form.Gan(), pk, Nd);
                BaoXong("Đã thêm hồ sơ.");
                return Post.Co("them_tiep") ? Chuyen("dot_ho_so_them", pk) : VeDot(pk);
            }
            catch (LoiNghiepVu e)
            {
                if (e.TheoO.Count == 0) form.ThemLoi(null, [.. e.CacLoi]);
                foreach (var (o, l) in e.TheoO) form.ThemLoi(o, l);
            }
        }
        return Ve("ho_so/ho_so_form.html", new() { ["form"] = form, ["dot"] = dot });
    }

    [Trang("dot_nhap_tep"), Quyen(QH.LAP)]
    public IActionResult NhapTep([FromRoute] long pk)
    {
        var (dot, ve) = LayDotLap(pk);
        if (ve is not null) return ve;
        var form = new BieuTepHoSo(Gui);
        List<string> loi = [];
        if (form.HopLe())
            try
            {
                (var ds, loi) = HV.KiemTraDongHoSo(Db, HV.DocTepHoSo(form.Tep), dot.DonViId);
                if (loi.Count == 0)
                {
                    BaoXong($"Đã thêm {HV.LuuHoSoTuTep(Db, ds, Nd, pk, form.Tep.FileName)} hồ sơ vào đợt.");
                    return VeDot(pk);
                }
            }
            catch (LoiNghiepVu e) { loi = [.. e.CacLoi]; }
        return Ve("ho_so/nhap_tep.html", new() { ["form"] = form, ["loi"] = loi, ["dot"] = dot });
    }

    [Trang("dot_gui", ChiGui = true), Quyen(QH.LAP)]
    public IActionResult GuiDot([FromRoute] long pk)
    {
        if (LayDotLap(pk).Ve is { } ve) return ve;
        Thu(() => HV.GuiDot(Db, pk, Nd), "Đã gửi lưu trữ hiện hành. In M04, M05 để ký.");
        return VeDot(pk);
    }

    [Trang("dot_tra_lai", ChiGui = true), Quyen(QH.TIEP_NHAN)]
    public IActionResult TraLai([FromRoute] long pk)
    {
        LayDot(pk);
        Thu(() => HV.TraLaiDot(Db, pk, Nd, Post.Lay("ly_do", "")), "Đã trả lại đơn vị để hoàn chỉnh.");
        return VeDot(pk);
    }

    private RedirectResult XuLyBuoc(long pk, Action<KhoDb, long, NguoiDung, bool, string?> ham, string xong)
    {
        LayDot(pk);
        var dat = Post.Lay("ket_qua") == "dat";
        Thu(() => ham(Db, pk, Nd, dat, Post.Lay("ly_do", "")), dat ? xong : "Đã trả lại cấp dưới kèm lý do.");
        return VeDot(pk);
    }

    [Trang("dot_kiem_soat", ChiGui = true), Quyen(QH.KIEM_SOAT)]
    public IActionResult KiemSoat([FromRoute] long pk) => XuLyBuoc(pk, HV.KiemSoatDot, "Kiểm soát đạt, đã chuyển lãnh đạo phê duyệt.");

    [Trang("dot_phe_duyet", ChiGui = true), Quyen(QH.DUYET)]
    public IActionResult PheDuyet([FromRoute] long pk) => XuLyBuoc(pk, HV.PheDuyetDot, "Đã phê duyệt. Hồ sơ được lập đợt nhập kho.");

    /// <summary>Cấp lưu trữ đang giữ đợt hủy một hồ sơ chưa được phê duyệt (kèm lý do, giữ vết).</summary>
    [Trang("dot_huy_ho_so", Khach = true, ChiGui = true)]
    public IActionResult HuyHoSo([FromRoute] long pk, [FromRoute] long hs)
    {
        if (KiemDangNhap() is { } r) return r;
        LayDot(pk);
        Lay(Db.HoSo.Where(h => h.Id == hs && h.DotNopLuuId == pk));
        if (Thu(() => HV.HuyHoSoTrongDot(Db, hs, Nd, Post.Lay("ly_do", "")), "Đã hủy hồ sơ khỏi đợt (giữ vết trong nhật ký).") && !Db.DotNopLuu.Where(d => d.Id == pk).ConHoSo().Any())
        {
            BaoTin("Đợt không còn hồ sơ nào nên đã bỏ khỏi danh sách.");
            return Chuyen("dot_nop_luu_ds");
        }
        return VeDot(pk);
    }

    /// <summary>Đơn vị cấp trên cùng (chi nhánh) của một phòng: mỗi đơn vị như vậy là một phông.</summary>
    private static DonVi DonViGoc(DonVi dv)
    {
        for (var n = 0; dv.DonViCha is { } cha && n < 20; n++) dv = cha;
        return dv;
    }

    /// <summary>Phông đang dùng của đơn vị gần nhất (chính nó hoặc cấp trên) có phông.</summary>
    private Phong? PhongCuaDonVi(DonVi? dv)
    {
        for (var n = 0; dv is not null && n < 20; n++, dv = dv.DonViCha)
        {
            var id = dv.Id;
            if (Db.Phong.Where(p => p.DonViId == id && p.ConSuDung).ThuTuMacDinh().FirstOrDefault() is { } p) return p;
        }
        return null;
    }

    [Trang("dot_tiep_nhan"), Quyen(QH.TIEP_NHAN)]
    public IActionResult TiepNhan([FromRoute] long pk)
    {
        var dot = LayDot(pk);
        if (dot.TrangThai != TD.CHO_TIEP_NHAN)
        {
            BaoLoi("Đợt này không ở bước chờ lưu trữ nhập.");
            return VeDot(pk);
        }
        var ds = Db.HoSo.Where(h => h.DotNopLuuId == pk && h.TrangThai == TT.CHO_TIEP_NHAN).OrderBy(h => h.Id).ToList();
        var dsPhong = Db.Phong.Where(p => p.ConSuDung).ThuTuMacDinh().ToList();
        var phongDv = PhongCuaDonVi(dot.DonVi);
        var chon = ThamSo.So(LaGui && Post.Lay("phong", "") != "" ? Post.Lay("phong") : Get.Lay("phong"));
        var phong = dsPhong.Find(p => p.Id == chon) ?? phongDv ?? dsPhong.FirstOrDefault();
        var goc = DonViGoc(dot.DonVi);
        if (phong is null)
        {
            var fp = new BieuPhong(Db, null, new Phong());
            fp.DatKhoiTao("don_vi", goc.Id);
            fp.DatKhoiTao("ten", goc.Ten);
            return Ve("ho_so/tiep_nhan.html", new() { ["dot"] = dot, ["phong"] = null, ["don_vi_phong"] = goc, ["form_phong"] = fp });
        }
        var ids = ds.ConvertAll(h => h.Id);
        var ganDay = Db.HoSo.Where(h => h.DonViId == dot.DonViId && h.Ma != "" && !ids.Contains(h.Id) && h.TrangThai != TT.HUY_NHAP).OrderByDescending(h => h.Id).Select(h => h.Ma).Take(6).ToList();
        string O(string loai, HoSo h, object? macDinh = null) => Post.Lay($"{loai}_{h.Id}") ?? (macDinh is null ? "" : GiaTri.Chu(macDinh));
        if (LaGui)
        {
            var danhSo = new Dictionary<long, (int, int)>();
            var dung = true;
            foreach (var h in ds)
                if (int.TryParse(O("sql", h).Trim(), out var a) && int.TryParse(O("shs", h).Trim(), out var b)) danhSo[h.Id] = (a, b);
                else dung = false;
            if (!dung) BaoLoi("Số quản lý và hồ sơ số phải là số.");
            else if (Thu(() => HV.TiepNhanDot(Db, pk, Nd, phong, danhSo, ds.ToDictionary(h => h.Id, h => O("ma", h))),
                $"Đã nhập {ds.Count} hồ sơ vào phông {phong.So}. Đợt chuyển sang bước kiểm soát (một cán bộ lưu trữ khác).")) return VeDot(pk);
        }
        List<(HoSo, object?, object?, object?)> dong;
        if (ds.TrueForAll(h => h.PhongId == phong.Id && h.SoQuanLy is > 0 && h.HoSoSo is > 0)) dong = ds.ConvertAll(h => (h, (object?)h.SoQuanLy, (object?)h.HoSoSo, (object?)h.Ma)); // nhập lại sau khi bị trả
        else
        {
            var goi = HV.GoiYSo(Db, phong, ds.Count);
            dong = ds.Select((h, i) => (h, (object?)goi[i].QuanLy, (object?)goi[i].HoSo, (object?)h.Ma)).ToList();
        }
        if (LaGui) dong = dong.ConvertAll(x => (x.Item1, (object?)O("sql", x.Item1, x.Item2), (object?)O("shs", x.Item1, x.Item3), (object?)O("ma", x.Item1, x.Item4))); // giữ số, ký hiệu đã ghi
        return Ve("ho_so/tiep_nhan.html", new() { ["dot"] = dot, ["dong"] = dong, ["phong"] = phong, ["ds_phong"] = dsPhong, ["phong_dv"] = phongDv, ["don_vi_phong"] = goc, ["ky_hieu_gan_day"] = ganDay });
    }

    [Trang("dot_ban_quet", Khach = true, ChiGui = true)]
    public IActionResult BanQuet([FromRoute] long pk)
    {
        if (KiemDangNhap() is { } r) return r;
        var dot = LayDot(pk);
        if (!CoQuyen(QH.LAP, dot.DonViId) && !CoQuyen(QH.TIEP_NHAN)) return TuChoi("Không có quyền tải bản quét");
        var form = new BieuBanQuet(Post);
        if (form.HopLe())
        {
            dot.BanQuet = TepLuu.Luu(form.Tep, "DotNopLuu.BanQuet");
            Db.SaveChanges();
            BaoXong("Đã lưu bản quét.");
        }
        else BaoLoi(string.Join(' ', form.MoiLoi));
        return VeDot(pk);
    }

    [Trang("dot_ban_quet_xem")]
    public IActionResult BanQuetXem([FromRoute] long pk) => KiemXem() ?? XemPdf(LayDot(pk).BanQuet, $"nop_luu_{pk}.pdf");

    [Trang("dot_in")]
    public IActionResult In([FromRoute] long pk, [FromRoute] string mau)
    {
        if (KiemXem() is { } r) return r;
        var dot = LayDot(pk);
        if (mau is not ("m04" or "m05")) throw new KhongTimThay();
        var ds = dot.HoSoHieuLuc(Db).OrderBy(h => h.HoSoSo == null ? 1 : 0).ThenBy(h => h.HoSoSo).ThenBy(h => h.Id).ToList();
        return Ve($"ho_so/in_{mau}.html", new() { ["dot"] = dot, ["ds"] = ds, ["tk"] = ThongKeMau.Tinh(ds) });
    }

    /// <summary>Đưa hồ sơ phòng đã lập và đã kết thúc vào đợt nộp lưu (đợt chưa gửi, cùng đơn vị).</summary>
    [Trang("dot_ho_so_da_lap"), Quyen(QH.LAP)]
    public IActionResult HoSoDaLap([FromRoute] long pk)
    {
        var dot = Lay(Db.DotNopLuu.Include(d => d.DonVi).Where(d => d.Id == pk && d.TrangThai != TD.DA_XOA));
        if (!CoQuyen(QH.LAP, dot.DonViId)) return TuChoi("Đợt thuộc đơn vị ngoài phạm vi");
        var q = Db.HoSo.DangLap().Where(h => h.DonViId == dot.DonViId && h.ChungTuKetThuc != null).OrderBy(h => h.NgayMo == null ? 1 : 0).ThenBy(h => h.NgayMo).ThenBy(h => h.Id);
        if (!LaGui) return Ve("ho_so/dot_ho_so_da_lap.html", new() { ["dot"] = dot, ["ds"] = q.Include(h => h.LoaiHoSo).Include(h => h.ChungTuKetThuc).ToList() });
        var ids = KhoTrang.DsId(Post, int.MaxValue);
        Db.TronVen(() =>
        {
            if (!Db.KhoaMot<DotNopLuu>(pk)!.SuaDuoc) { BaoLoi("Đợt nộp lưu đã gửi, không thêm được hồ sơ."); return; }
            var chon = q.Where(h => ids.Contains(h.Id)).Select(h => h.Id).ToList();
            var ds = Db.KhoaDong<HoSo>(chon).Where(h => h.TrangThai == TT.NHAP && h.DotNopLuuId is null).OrderBy(h => chon.IndexOf(h.Id)).ToList();
            foreach (var h in ds)
            {
                h.DotNopLuuId = pk;
                Db.SaveChanges();
                Ghi(HD.SUA, "ho_so.HoSo", h.Id, $"Đưa hồ sơ đã lập {h.Ma} vào đợt nộp lưu {pk}");
            }
            BaoXong($"Đã đưa {ds.Count} hồ sơ vào đợt.");
        });
        return VeDot(pk);
    }
}
