using KhoHstl.DuLieu;
using KhoHstl.GiaoDien;
using KhoHstl.NghiepVu;
using KhoHstl.Web;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using KK = KhoHstl.NghiepVu.KiemKe;
using KQ = KhoHstl.DuLieu.DongKiemKe.CacKetQua;
using TH = KhoHstl.DuLieu.HoSo.CacTrangThai;
using TT = KhoHstl.DuLieu.DotKiemKe.CacTrangThai;

namespace KhoHstl.Trang;

public sealed class BieuDotKiemKe : BieuMoHinh<DotKiemKe>
{
    public BieuDotKiemKe(KhoDb db, DuLieuGui? d, DotKiemKe dot, NguoiDung nd) : base(db, d, dot, ["ten", "loai", "pham_vi", "can_cu", "thanh_phan"])
    {
        ThayDoan("thanh_phan", 3);
        O<OChon>("pham_vi").Nguon(db.ViTriTrongPhamVi(nd, KK.THUC_HIEN).Where(v => v.ConSuDung).OrderBy(v => v.Ma));
        GanLop();
    }
}

public sealed class KiemKeTrang : TrangHoSoChung
{
    private ContentResult? KiemXemDot() => CoQuyen(KK.XEM) || CoQuyen(KK.THUC_HIEN) ? null : TuChoi("Thiếu quyền xem kiểm kê");
    private ContentResult? KiemLam() => CoQuyen(KK.THUC_HIEN) ? null : TuChoi("Thiếu quyền thực hiện kiểm kê");
    private DotKiemKe LayDot(long pk) => Lay(Db.KiemKeTrongPhamVi(Nd).Include(d => d.PhamVi).Include(d => d.NguoiLap).Where(d => d.Id == pk));
    private RedirectResult VeDot(long pk) => Chuyen("kiem_ke_chi_tiet", pk);
    private IQueryable<HopKiemKe> Hop(long pk) => Db.HopKiemKe.Where(h => h.DotId == pk).Include(h => h.Hop!.ViTri).Include(h => h.ViTri).Include(h => h.NguoiKiem).ThuTuMacDinh();

    [Trang("kiem_ke_ds")]
    public IActionResult Ds() => KiemXemDot() ?? Ve("kiem_ke/dot_ds.html", new() { ["ds"] = Db.KiemKeTrongPhamVi(Nd).Include(d => d.PhamVi).ThuTuMacDinh().ToList(), ["thuc_hien"] = CoQuyen(KK.THUC_HIEN) });

    [Trang("kiem_ke_them")]
    public IActionResult Them()
    {
        if (KiemLam() is { } r) return r;
        var form = new BieuDotKiemKe(Db, Gui, new DotKiemKe { NguoiLapId = Nd.Id }, Nd);
        if (form.HopLe())
        {
            try
            {
                KK.TaoDot(Db, form.DoiTuong);
                BaoXong("Đã lập đợt kiểm kê, chụp lại danh sách hộp và hồ sơ theo hệ thống.");
                return VeDot(form.DoiTuong.Id);
            }
            catch (LoiNghiepVu e) { form.ThemLoi(null, e.Message); }
        }
        return Ve("kiem_ke/form.html", new() { ["form"] = form, ["tieu_de"] = "Lập đợt kiểm kê" });
    }

    [Trang("kiem_ke_chi_tiet")]
    public IActionResult ChiTiet([FromRoute] long pk)
    {
        if (KiemXemDot() is { } r) return r;
        var dot = LayDot(pk);
        var ma = LayGet("hop");
        if (ma != "")
        {
            var hoa = ma.ToUpperInvariant();
            var hk = Hop(pk).FirstOrDefault(h => h.Hop!.Ma.ToUpper() == hoa) ?? Hop(pk).FirstOrDefault(h => h.HopId == null && h.ViTri.Ma.ToUpper() == hoa);
            if (hk is not null) return Chuyen("kiem_ke_hop", pk, hk.Id);
            // Mã QR dán trên từng hồ sơ: mở hộp/tầng mà hệ thống ghi hồ sơ đó và đánh dấu sẵn trên màn hình.
            if (Db.DongKiemKe.Where(d => d.HopKiemKe.DotId == pk && d.TheoHeThong && d.HoSo!.Ma.ToUpper() == hoa).OrderBy(d => d.HopKiemKeId).Select(d => (long?)d.HopKiemKeId).FirstOrDefault() is { } id)
                return Den(Url_("kiem_ke_hop", pk, id) + "?" + ThamSo.Noi([("quet", ma)]));
            BaoLoi($"{ma} không phải hộp/cặp/bìa, tầng có hồ sơ để rời hay hồ sơ trong phạm vi đợt kiểm kê này. Nếu có thật, ghi vào nhận xét.");
        }
        return Ve("kiem_ke/dot_chi_tiet.html", new() { ["dot"] = dot, ["ds_hop"] = Hop(pk).ToList(), ["th"] = KK.TongHop(Db, pk), ["chenh_lech"] = KK.ChenhLech(Db, pk), ["thuc_hien"] = CoQuyen(KK.THUC_HIEN) });
    }

    [Trang("kiem_ke_hop")]
    public IActionResult KiemHop([FromRoute] long pk, [FromRoute(Name = "hk")] long hkId)
    {
        if (KiemLam() is { } r) return r;
        LayDot(pk);
        var hk = Lay(Db.HopKiemKe.Include(h => h.Dot).Include(h => h.Hop!.ViTri).Include(h => h.ViTri).Where(h => h.Id == hkId && h.DotId == pk));
        if (LaGui && hk.Dot.TrangThai == TT.DANG_KIEM)
        {
            if (Post.Co("them_thua"))
            {
                if (Thu(() => KK.ThemThua(Db, hkId, TimHoSo(Post.Lay("tim", "").Trim()), Post.Lay("mo_ta", ""), Post.Lay("ghi_chu_thua", "")), "Đã ghi hồ sơ thừa.")) return Chuyen("kiem_ke_hop", pk, hkId);
            }
            else if (Thu(() => KK.GhiHop(Db, hkId, Nd, id => (Post.Lay($"kq_{id}", ""), Post.Lay($"gc_{id}", "")), Post.Lay("khong_tim_thay", "") != "", Post.Lay("sai_vi_tri", ""), Post.Lay("tinh_trang", "")),
                $"Đã ghi kết quả {hk}.")) return VeDot(pk);
        }
        return Ve("kiem_ke/hop.html", new()
        {
            ["hk"] = hk, ["dong"] = Db.DongKiemKe.AsNoTracking().Include(d => d.HoSo).Where(d => d.HopKiemKeId == hkId).ThuTuMacDinh().ToList(), ["dang_kiem"] = hk.Dot.TrangThai == TT.DANG_KIEM,
            ["post"] = Post.CacTen.ToDictionary(t => t, t => (object?)Post.Lay(t)), ["ds_kq"] = new List<(string, string)> { (KQ.CO, "Có"), (KQ.HU_HONG, "Hư hỏng"), (KQ.THIEU, "Thiếu") },
        });
    }

    private long? TimHoSo(string tim)
    {
        if (tim == "") return null;
        var hoa = tim.ToUpperInvariant();
        var ids = Db.HoSo.Where(h => h.TrangThai != TH.HUY_NHAP && h.Ma.ToUpper() == hoa).Select(h => h.Id).ToList();
        if (ids.Count == 0 && ThamSo.So(tim) is { } so) ids = Db.HoSo.Where(h => h.TrangThai != TH.HUY_NHAP && h.HoSoSo == so).Select(h => h.Id).ToList();
        return ids.Count == 1 ? ids[0] : throw new LoiNghiepVu($"Tìm thấy {ids.Count} hồ sơ với '{tim}'. Ghi mô tả thay vì tìm.");
    }

    private IActionResult Buoc(long pk, Action viec, string xong)
    {
        if (KiemLam() is { } r) return r;
        LayDot(pk);
        Thu(viec, xong);
        return VeDot(pk);
    }

    [Trang("kiem_ke_ket_thuc", ChiGui = true)]
    public IActionResult KetThuc([FromRoute] long pk) => Buoc(pk, () => KK.KetThuc(Db, pk, Post.Lay("thanh_phan", ""), Post.Lay("ket_luan", "")), "Đã kết thúc đợt kiểm kê. In biên bản để ký.");
    [Trang("kiem_ke_dung", ChiGui = true)]
    public IActionResult Dung([FromRoute] long pk) => Buoc(pk, () => KK.Dung(Db, pk, Post.Lay("ly_do", "")), "Đã dừng đợt kiểm kê.");

    [Trang("kiem_ke_bien_ban")]
    public IActionResult BienBan([FromRoute] long pk)
    {
        if (KiemXemDot() is { } r) return r;
        return Ve("kiem_ke/bien_ban.html", new()
        {
            ["dot"] = LayDot(pk), ["th"] = KK.TongHop(Db, pk), ["chenh_lech"] = KK.ChenhLech(Db, pk), ["hop_bat_thuong"] = Hop(pk).Where(h => h.KhongTimThay || h.SaiViTri != "").ToList(), ["ten_don_vi"] = Db.TenChiNhanh(),
        });
    }
}
