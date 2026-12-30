using KhoHstl.DuLieu;
using KhoHstl.GiaoDien;
using Microsoft.EntityFrameworkCore;
using KQ = KhoHstl.DuLieu.DongKiemKe.CacKetQua;
using TT = KhoHstl.DuLieu.DotKiemKe.CacTrangThai;

namespace KhoHstl.NghiepVu;

/// <summary>Kiểm kê kho (QĐ 424 Đ10). Biên bản theo mẫu tự do. Kiểm kê chỉ ghi nhận; không tự đổi trạng thái, vị trí hồ sơ.</summary>
public static class KiemKe
{
    public const string THUC_HIEN = "kiem_ke.thuc_hien", XEM = "kiem_ke.xem";

    public static void TaoDot(KhoDb db, DotKiemKe dot) => db.TronVen(() =>
    {
        db.Khoa("kiem_ke"); // hai người cùng lập đợt cho một phạm vi
        var ids = db.ViTri.Find(dot.PhamViId)!.DsIdCaNhanh(db);
        var hop = db.Hop.Where(h => ids.Contains(h.ViTriId) && h.ConSuDung).OrderBy(h => h.Ma).ToList();
        // Hồ sơ để rời: mỗi tầng kệ có hồ sơ để rời là một đơn vị kiểm
        var deRoi = db.HoSo.DangOTrongKho().Where(h => h.ViTriId != null && ids.Contains(h.ViTriId.Value)).Select(h => h.ViTriId!.Value).Distinct().ToList().Order().ToList();
        if (hop.Count == 0 && deRoi.Count == 0) throw new LoiNghiepVu("Phạm vi này không có hộp/cặp/bìa đang sử dụng hay hồ sơ để rời nào.");
        var idHop = hop.ConvertAll(h => h.Id);
        if (db.HopKiemKe.Include(x => x.Dot).Include(x => x.Hop).Include(x => x.ViTri).Where(x => x.Dot.TrangThai == TT.DANG_KIEM && (x.HopId != null ? idHop.Contains(x.HopId.Value) : deRoi.Contains(x.ViTriId)))
            .ThuTuMacDinh().FirstOrDefault() is { } t) throw new LoiNghiepVu($"{t} đang thuộc {t.Dot} chưa kết thúc.");
        (dot.Ten, dot.CanCu, dot.ThanhPhan) = (dot.Ten.Trim(), dot.CanCu.Trim(), dot.ThanhPhan.Trim());
        db.Add(dot);
        db.SaveChanges();
        var muon = db.HoSo.DangSuDung().Select(h => h.Id).ToHashSet();
        List<HopKiemKe> ds = [.. hop.Select(h => new HopKiemKe { DotId = dot.Id, HopId = h.Id, ViTriId = h.ViTriId }), .. deRoi.Select(v => new HopKiemKe { DotId = dot.Id, ViTriId = v })];
        db.AddRange(ds);
        db.SaveChanges();
        ILookup<long, long> Xep(IQueryable<HoSo> q, bool theoHop) => q.OrderBy(h => h.HoSoSo == null ? 1 : 0).ThenBy(h => h.HoSoSo).ThenBy(h => h.Id)
            .Select(h => new { h.Id, Noi = theoHop ? h.HopId!.Value : h.ViTriId!.Value }).ToList().ToLookup(x => x.Noi, x => x.Id);
        var trongHop = Xep(db.HoSo.DangOTrongKho().Where(h => h.HopId != null && idHop.Contains(h.HopId.Value)), true);
        var trenTang = Xep(db.HoSo.DangOTrongKho().Where(h => h.ViTriId != null && deRoi.Contains(h.ViTriId.Value)), false);
        db.ThemHangLoat(ds.SelectMany(k => (k.HopId is { } h ? trongHop[h] : trenTang[k.ViTriId]).Select(id => new DongKiemKe { HopKiemKeId = k.Id, HoSoId = id, DangMuon = muon.Contains(id) })).ToList());
    });

    private static HopKiemKe KhoaHop(KhoDb db, long id)
    {
        var hk = db.KhoaMot<HopKiemKe>(id)!;
        return hk.Dot.TrangThai == TT.DANG_KIEM ? hk : throw new LoiNghiepVu("Đợt kiểm kê đã kết thúc.");
    }

    private static string Gon(string s, int n) { s = s.Trim(); return s.Length > n ? s[..n] : s; }

    /// <summary>ketQua: mã kết quả, ghi chú của từng dòng hồ sơ hệ thống ghi trong hộp.</summary>
    public static void GhiHop(KhoDb db, long id, NguoiDung nd, Func<long, (string Ma, string GhiChu)> ketQua, bool khongTimThay, string saiViTri, string tinhTrang) => db.TronVen(() =>
    {
        var hk = KhoaHop(db, id);
        var loi = new List<string>();
        foreach (var d in db.DongKiemKe.Include(d => d.HoSo).Where(d => d.HopKiemKeId == id && d.TheoHeThong).OrderBy(d => d.HoSo!.HoSoSo == null ? 1 : 0).ThenBy(d => d.HoSo!.HoSoSo).ThenBy(d => d.Id).ToList())
        {
            if (khongTimThay)
            {
                (d.KetQua, d.GhiChu) = (KQ.THIEU, hk.HopId is not null ? "Không tìm thấy hộp" : "Không thấy trên tầng kệ");
                continue;
            }
            var (kq, ghiChu) = ketQua(d.Id);
            if (kq is not (KQ.CO or KQ.THIEU or KQ.HU_HONG)) loi.Add($"Chưa ghi kết quả: {d.HoSo}");
            else if (kq == KQ.HU_HONG && ghiChu.Trim() == "") loi.Add($"Ghi tình trạng hư hỏng: {d.HoSo}");
            else (d.KetQua, d.GhiChu) = (kq, Gon(ghiChu, 500));
        }
        if (loi.Count > 0) throw new LoiNghiepVu(loi.Take(10));
        db.ThemHangLoat<DongKiemKe>([]); // lưu các dòng, không ghi nhật ký từng dòng
        (hk.DaKiem, hk.KhongTimThay, hk.SaiViTri, hk.TinhTrang) = (true, khongTimThay, Gon(saiViTri, 255), Gon(tinhTrang, 500));
        (hk.NguoiKiemId, hk.ThoiDiem) = (nd.Id, Gio.BayGio());
        db.SaveChanges();
    });

    /// <summary>Hồ sơ có trong hộp (hoặc trên tầng kệ) nhưng hệ thống không ghi ở đó.</summary>
    public static void ThemThua(KhoDb db, long id, long? hoSoId, string moTa, string ghiChu) => db.TronVen(() =>
    {
        KhoaHop(db, id);
        if (hoSoId is null && moTa.Trim() == "") throw new LoiNghiepVu("Chọn hồ sơ trong hệ thống hoặc ghi mô tả hồ sơ thừa.");
        if (hoSoId is not null && db.DongKiemKe.Any(d => d.HopKiemKeId == id && d.HoSoId == hoSoId)) throw new LoiNghiepVu("Hồ sơ này đã có trong danh sách.");
        db.Add(new DongKiemKe { HopKiemKeId = id, HoSoId = hoSoId, MoTa = Gon(moTa, 500), TheoHeThong = false, KetQua = KQ.THUA, GhiChu = Gon(ghiChu, 500) });
        db.SaveChanges();
    });

    private static DotKiemKe KhoaDot(KhoDb db, long id)
    {
        var d = db.KhoaMot<DotKiemKe>(id)!;
        return d.TrangThai == TT.DANG_KIEM ? d : throw new LoiNghiepVu("Đợt không ở trạng thái đang kiểm kê.");
    }

    public static void KetThuc(KhoDb db, long id, string thanhPhan, string ketLuan) => db.TronVen(() =>
    {
        var dot = KhoaDot(db, id);
        if (db.HopKiemKe.Count(h => h.DotId == id && !h.DaKiem) is > 0 and var con) throw new LoiNghiepVu($"Còn {con} hộp/cặp/bìa hoặc tầng để rời chưa kiểm.");
        if (thanhPhan.Trim() == "") throw new LoiNghiepVu("Ghi thành phần tham gia kiểm kê.");
        (dot.ThanhPhan, dot.KetLuan, dot.TrangThai, dot.NgayKetThuc) = (thanhPhan.Trim(), ketLuan.Trim(), TT.HOAN_TAT, Gio.BayGio());
        db.SaveChanges();
    });

    public static void Dung(KhoDb db, long id, string lyDo) => db.TronVen(() =>
    {
        var dot = KhoaDot(db, id);
        if (lyDo.Trim() == "") throw new LoiNghiepVu("Ghi lý do dừng.");
        (dot.TrangThai, dot.LyDoDung, dot.NgayKetThuc) = (TT.DUNG, lyDo.Trim(), Gio.BayGio());
        db.SaveChanges();
    });

    public static Tui TongHop(KhoDb db, long dotId)
    {
        var hop = db.HopKiemKe.Where(h => h.DotId == dotId);
        var dem = db.DongKiemKe.Where(d => d.HopKiemKe.DotId == dotId).GroupBy(d => new { d.TheoHeThong, d.KetQua, d.DangMuon }).Select(g => new { g.Key, N = g.Count() }).ToList();
        int Dem(string kq, bool? muon = null) => dem.Where(x => x.Key.TheoHeThong && x.Key.KetQua == kq && (muon is null || x.Key.DangMuon == muon)).Sum(x => x.N);
        return new()
        {
            ["so_hop"] = hop.Count(), ["hop_da_kiem"] = hop.Count(h => h.DaKiem), ["hop_khong_thay"] = hop.Count(h => h.KhongTimThay), ["hop_sai_vi_tri"] = hop.Count(h => h.SaiViTri != ""),
            ["theo_so"] = dem.Where(x => x.Key.TheoHeThong).Sum(x => x.N), ["co"] = Dem(KQ.CO), ["hu_hong"] = Dem(KQ.HU_HONG), ["thieu"] = Dem(KQ.THIEU, false), ["thieu_dang_muon"] = Dem(KQ.THIEU, true),
            ["thua"] = dem.Where(x => !x.Key.TheoHeThong).Sum(x => x.N), ["chua_kiem"] = Dem(KQ.CHUA_KIEM),
        };
    }

    /// <summary>Các dòng cần xử lý: thiếu (không kể đang mượn), hư hỏng, thừa.</summary>
    public static List<DongKiemKe> ChenhLech(KhoDb db, long dotId) => [.. db.DongKiemKe.Where(d => d.HopKiemKe.DotId == dotId && (d.KetQua == KQ.THIEU && !d.DangMuon || d.KetQua == KQ.HU_HONG || d.KetQua == KQ.THUA))
        .Include(d => d.HopKiemKe.Hop).Include(d => d.HopKiemKe.ViTri).Include(d => d.HoSo!.Hop!.ViTri).Include(d => d.HoSo!.ViTri).Include(d => d.HoSo!.Phong)
        .OrderBy(d => d.KetQua).ThenBy(d => d.HopKiemKe.HopId == null ? 1 : 0).ThenBy(d => d.HopKiemKe.Hop!.Ma).ThenBy(d => d.HopKiemKe.ViTri.Ma).ThenBy(d => d.Id)];
}
