using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using KhoHstl.DuLieu;
using KhoHstl.GiaoDien;
using Microsoft.EntityFrameworkCore;
using HD = KhoHstl.DuLieu.NhatKyHeThong.CacHanhDong;
using TT = KhoHstl.DuLieu.BangDanhMuc.CacTrangThai;
using K = KhoHstl.DuLieu.LoaiHoSo.CacLoaiThoiHan;

namespace KhoHstl.NghiepVu;

/// <summary>Danh mục hồ sơ và thời hạn bảo quản: nhập từ tệp, sửa đổi bằng tay ở bản nháp, ghi nhận ban hành.</summary>
public static partial class DanhMuc
{
    public const string XEM = "danh_muc.xem", QUAN_LY = "danh_muc.quan_ly", GHI_NHAN = "danh_muc.ghi_nhan_ban_hanh";
    /// <summary>Được ghi nhận cả bản do chính mình nhập.</summary>
    public const string TU_GHI_NHAN = "danh_muc.tu_ghi_nhan";

    private static readonly Dictionary<string, string> COT = new()
    {
        ["stt"] = "stt", ["ma"] = "ma", ["so va ky hieu ho so"] = "ma", ["so va ky hieu"] = "ma", ["nhom"] = "nhom",
        ["ten"] = "ten", ["ten loai ho so, tai lieu"] = "ten", ["ten loai ho so"] = "ten",
        ["thoi_han"] = "thoi_han", ["thoi han"] = "thoi_han", ["thoi han bao quan"] = "thoi_han", ["thoi_han_ghi_trong_qd"] = "thoi_han",
        ["ghi_chu"] = "ghi_chu", ["ghi chu"] = "ghi_chu",
    };
    private static readonly string[] BAT_BUOC = ["stt", "ma", "nhom", "ten", "thoi_han"];
    /// <summary>Dời tạm khi dồn STT, tránh đụng ràng buộc duy nhất.</summary>
    private const int CACH_XA = 1_000_000;

    [GeneratedRegex(@"^0*(\d+)\s*nam\z")] private static partial Regex MauNam();
    [GeneratedRegex(@"\s+")] private static partial Regex Trang();

    public static string GonTrang(string s) => Trang().Replace(s, " ").Trim();

    /// <summary>Chỉ nhận "Vĩnh viễn" và "N năm"; còn lại là KHAC, giữ nguyên văn.</summary>
    public static (string Loai, int? SoNam) PhanTichThoiHan(string? chu)
    {
        var t = ChuViet.KhongDau(chu).Trim().TrimEnd('.').Trim();
        if (t == "vinh vien") return (K.VINH_VIEN, null);
        return MauNam().Match(t) is { Success: true } m && int.TryParse(m.Groups[1].Value, out var n) ? (K.SO_NAM, n) : (K.KHAC, null);
    }

    public sealed record Dong(int Stt, string Ma, string Nhom, string Ten, string ThoiHan, string Loai, int? SoNam, string GhiChu);

    /// <summary>Đọc và kiểm tra cả tệp, không ghi gì.</summary>
    public static (List<Dong> Dong, List<string> Loi) DocTep(IFormFile tep)
    {
        var (loi, sach) = (new List<string>(), new List<Dong>());
        var (maCo, sttCo) = (new Dictionary<string, string>(), new Dictionary<int, string>());
        var (lo, hi) = (CauHinh.Chung.THOI_HAN_NAM_TOI_THIEU, CauHinh.Chung.THOI_HAN_NAM_TOI_DA);
        foreach (var d in BangExcel.DocTep(tep, COT, BAT_BUOC))
        {
            var n = d["_dong"];
            var thieu = BAT_BUOC.Where(k => d.GetValueOrDefault(k, "") == "").ToList();
            if (thieu.Count > 0) { loi.Add($"Dòng {n}: thiếu {string.Join(", ", thieu)}."); continue; }
            if (BangExcel.LaDongViDu(d["ten"])) { loi.Add($"Dòng {n}: dòng ví dụ của tệp mẫu, hãy xóa trước khi nhập."); continue; }
            if (!double.TryParse(d["stt"], NumberStyles.Float, CultureInfo.InvariantCulture, out var so) || Math.Abs(so) > int.MaxValue) { loi.Add($"Dòng {n}: STT '{d["stt"]}' không phải số."); continue; }
            var stt = (int)so;
            var ma = d["ma"].EndsWith(".0") ? d["ma"][..^2] : d["ma"];
            if (maCo.TryGetValue(ma, out var m1)) loi.Add($"Dòng {n}: số và ký hiệu {ma} trùng với dòng {m1}.");
            if (sttCo.TryGetValue(stt, out var m2)) loi.Add($"Dòng {n}: STT {stt} trùng với dòng {m2}.");
            maCo.TryAdd(ma, n);
            sttCo.TryAdd(stt, n);
            var (loai, nam) = PhanTichThoiHan(d["thoi_han"]);
            if (loai == K.SO_NAM && (nam < lo || nam > hi)) loi.Add($"Dòng {n}: thời hạn {nam} năm nằm ngoài khoảng {lo}–{hi} năm (QĐ 424 Điều 9).");
            sach.Add(new(stt, ma, d["nhom"], d["ten"], d["thoi_han"], loai, nam, d.GetValueOrDefault("ghi_chu", "")));
        }
        if (sach.Count == 0 && loi.Count == 0) loi.Add("Tệp không có dòng dữ liệu nào.");
        return (sach, loi);
    }

    /// <summary>Nhớ người vừa nhập, sửa bản nháp (gọi khi đang khóa dòng của bảng).</summary>
    public static void GhiNguoiSua(KhoDb db, BangDanhMuc bang, NguoiDung nd)
    {
        var cu = db.BangDanhMuc.Where(b => b.Id == bang.Id).Select(b => b.NguoiDaSua).Single();
        var moi = JsonSerializerDs([.. ((List<object?>)ChuanHoaJson.Doc(cu)!).Select(x => (long)x!), nd.Id]);
        db.BangDanhMuc.Where(b => b.Id == bang.Id).ExecuteUpdate(s => s.SetProperty(b => b.NguoiNhapCuoiId, nd.Id).SetProperty(b => b.NguoiDaSua, moi));
        DocLai(db, bang);
    }

    private static string JsonSerializerDs(IEnumerable<long> ds) => ChuanHoaJson.Ghi(ds.Distinct().Order().ToList());
    private static void DocLai(KhoDb db, BangDanhMuc b) { if (db.Entry(b).State != EntityState.Detached) db.Entry(b).Reload(); }

    /// <summary>Mã băm toàn bộ nội dung bản nháp: người ghi nhận chỉ được ghi nhận đúng bản họ đã xem.</summary>
    public static string DauVan(KhoDb db, BangDanhMuc b)
    {
        static string Ds(IEnumerable<object?> v) => "[" + string.Join(", ", v.Select(ChuanHoaJson.Ghi)) + "]";
        List<string> nd = [Ds([b.SoQuyetDinh, b.NgayQuyetDinh, b.NguoiKy, b.HieuLucTu, b.TrichYeu, b.ThayTheId?.ToString() ?? "None", b.TepQuyetDinh])];
        nd.AddRange(db.LoaiHoSo.Where(r => r.BangId == b.Id).OrderBy(r => r.Stt)
            .Select(r => new { r.Stt, r.Ma, Nhom = r.Nhom.Ten, r.Ten, r.LoaiThoiHan, r.SoNam, r.ThoiHanNguyenVan, r.GhiChu }).ToList()
            .Select(r => Ds([r.Stt, r.Ma, r.Nhom, r.Ten, r.LoaiThoiHan, r.SoNam, r.ThoiHanNguyenVan, r.GhiChu])));
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes("[" + string.Join(", ", nd) + "]")));
    }

    private static BangDanhMuc KhoaBanNhap(KhoDb db, long id, string loi = "Danh mục đã ban hành, không sửa được. Hãy lập bản sửa đổi, bổ sung.")
    {
        var b = db.KhoaMot<BangDanhMuc>(id)!;
        return b.SuaDuoc ? b : throw new LoiNghiepVu(loi);
    }

    /// <summary>Thay toàn bộ nội dung bản nháp bằng các dòng đã kiểm tra. Ghi một dòng nhật ký tóm tắt.</summary>
    public static int NhapVaoBang(KhoDb db, BangDanhMuc bang, List<Dong> ds, NguoiDung nd, string tenTep) => db.TronVen(() =>
    {
        bang = KhoaBanNhap(db, bang.Id, "Danh mục đã ban hành, không nhập lại được.");
        var soCu = db.LoaiHoSo.Count(r => r.BangId == bang.Id);
        db.LoaiHoSo.Where(r => r.BangId == bang.Id).ExecuteDelete();
        db.NhomHoSo.Where(r => r.BangId == bang.Id).ExecuteDelete();
        var nhom = new Dictionary<string, NhomHoSo>();
        foreach (var d in ds) if (!nhom.ContainsKey(d.Nhom)) nhom[d.Nhom] = new() { BangId = bang.Id, Ten = d.Nhom, ThuTu = nhom.Count + 1 };
        foreach (var n in nhom.Values) { db.Add(n); db.SaveChanges(); }
        db.ThemHangLoat(ds.Select(d => new LoaiHoSo
        {
            BangId = bang.Id, NhomId = nhom[d.Nhom].Id, Stt = d.Stt, Ma = d.Ma, Ten = d.Ten, LoaiThoiHan = d.Loai, SoNam = d.SoNam, ThoiHanNguyenVan = d.ThoiHan, GhiChu = d.GhiChu,
        }));
        GhiNguoiSua(db, bang, nd);
        db.Ghi(HD.NHAP_DU_LIEU, nd, doiTuong: "danh_muc.BangDanhMuc", doiTuongId: bang.Id,
            moTa: $"Nhập {ds.Count} dòng vào {bang} từ tệp {tenTep} (thay {soCu} dòng cũ)",
            sau: new Tui { ["so_dong"] = ds.Count, ["so_nhom"] = nhom.Count, ["tep"] = tenTep });
        return ds.Count;
    });

    public static bool LaNguoiNhap(BangDanhMuc b, NguoiDung nd) => nd.Id == b.NguoiTaoId || nd.Id == b.NguoiNhapCuoiId || b.DsNguoiDaSua.Contains(nd.Id);

    public static void GhiNhanBanHanh(KhoDb db, BangDanhMuc bang, NguoiDung nd, string? dauVanDaXem) => db.TronVen(() =>
    {
        bang = db.KhoaMot<BangDanhMuc>(bang.Id)!;
        if (bang.TrangThai != TT.NHAP) throw new LoiNghiepVu("Danh mục này không ở trạng thái nháp.");
        var soDong = db.LoaiHoSo.Count(r => r.BangId == bang.Id);
        if (soDong == 0) throw new LoiNghiepVu("Danh mục chưa có dòng nào.");
        if (dauVanDaXem is not null && dauVanDaXem != DauVan(db, bang)) throw new LoiNghiepVu("Bản nháp vừa được sửa sau khi bạn mở trang. Hãy xem lại nội dung mới rồi ghi nhận.");
        var tu = LaNguoiNhap(bang, nd);
        if (tu && !db.CoQuyen(nd, TU_GHI_NHAN)) throw new LoiNghiepVu("Người nhập liệu không được tự ghi nhận ban hành. Cần người khác đối chiếu.");
        var dangHieuLuc = db.KhoaDong<BangDanhMuc>(db.BangDanhMuc.Where(b => b.TrangThai == TT.HIEU_LUC).Select(b => b.Id).ToList());
        if (dangHieuLuc.Count > 0 && !dangHieuLuc.Exists(b => b.Id == bang.ThayTheId)) throw new LoiNghiepVu("Đang có danh mục hiệu lực. Hãy chọn danh mục bị thay thế (theo Điều 2 của quyết định).");
        foreach (var cu in dangHieuLuc.Where(b => b.Id == bang.ThayTheId))
        {
            db.BangDanhMuc.Where(b => b.Id == cu.Id).ExecuteUpdate(s => s.SetProperty(b => b.TrangThai, TT.HET_HIEU_LUC));
            DocLai(db, cu);
        }
        var luc = Gio.BayGio();
        db.BangDanhMuc.Where(b => b.Id == bang.Id).ExecuteUpdate(s => s.SetProperty(b => b.TrangThai, TT.HIEU_LUC).SetProperty(b => b.NguoiGhiNhanId, nd.Id).SetProperty(b => b.ThoiDiemGhiNhan, luc));
        DocLai(db, bang);
        db.Ghi(HD.GHI_NHAN_BAN_HANH, nd, doiTuong: "danh_muc.BangDanhMuc", doiTuongId: bang.Id,
            moTa: $"Ghi nhận ban hành {bang}" + (bang.ThayTheId is null ? "" : $", thay thế QĐ {bang.ThayThe!.SoQuyetDinh}") + (tu ? " (người nhập tự ghi nhận, không có người thứ hai đối chiếu)" : ""),
            sau: new Tui { ["so_dong"] = soDong, ["thay_the"] = bang.ThayTheId, ["tu_ghi_nhan"] = tu });
    });

    /// <summary>Các loại hồ sơ của danh mục đang hiệu lực.</summary>
    public static IQueryable<LoaiHoSo> LoaiHieuLuc(this KhoDb db) => db.LoaiHoSo.Where(r => r.Bang.TrangThai == TT.HIEU_LUC);

    public static byte[] TepMau() => BangExcel.TaoMau("Danh muc",
        ["STT", "Số và ký hiệu", "Nhóm", "Tên loại hồ sơ, tài liệu", "Thời hạn bảo quản", "Ghi chú"],
        [[1, "VD.01", "Nhóm ví dụ: Văn bản chung", $"{BangExcel.DAU_VI_DU} Hồ sơ ví dụ thứ nhất", "Vĩnh viễn", ""],
         [2, "VD.02", "Nhóm ví dụ: Văn bản chung", $"{BangExcel.DAU_VI_DU} Hồ sơ ví dụ thứ hai", "10 năm", ""]],
        [("STT", "Có", "Số thứ tự trong quyết định ban hành danh mục. Không trùng."),
         ("Số và ký hiệu", "Có", "Số, ký hiệu của loại hồ sơ trong danh mục (ví dụ 1203). Không trùng."),
         ("Nhóm", "Có", "Tên nhóm hồ sơ; các dòng cùng nhóm ghi giống hệt nhau."),
         ("Tên loại hồ sơ, tài liệu", "Có", "Ghi đúng như quyết định."),
         ("Thời hạn bảo quản", "Có", "'Vĩnh viễn' hoặc 'N năm' (từ 2 đến 70 năm, QĐ 424 Điều 9). Ghi khác thì giữ nguyên văn và đánh dấu xem xét riêng."),
         ("Ghi chú", "Không", "")],
        doRong: [6, 14, 36, 60, 18, 30], cotChu: [1],
        ghiChuCuoi: "Nội dung tệp THAY TOÀN BỘ các dòng của bản nháp danh mục. Chỉ ghi đúng nội dung quyết định đã ban hành; không tự đặt thời hạn.");

    // ---------------- Bản sửa đổi, bổ sung nhập bằng tay ----------------

    private static void BoNhomRong(KhoDb db, long bangId) => db.NhomHoSo.Where(n => n.BangId == bangId && !n.DsLoaiHoSo.Any()).ExecuteDelete();

    /// <summary>Lưu bản mới (đã có số quyết định, ngày...) thành bản nháp chép đủ nhóm và dòng của danh mục đang hiệu lực.</summary>
    public static BangDanhMuc LapBanSuaDoi(KhoDb db, BangDanhMuc goc, BangDanhMuc bang, NguoiDung nd) => db.TronVen(() =>
    {
        goc = db.KhoaMot<BangDanhMuc>(goc.Id)!;
        if (goc.TrangThai != TT.HIEU_LUC) throw new LoiNghiepVu("Chỉ lập bản sửa đổi từ danh mục đang hiệu lực.");
        (bang.ThayTheId, bang.NguoiTaoId, bang.NguoiNhapCuoiId, bang.DsNguoiDaSua) = (goc.Id, nd.Id, nd.Id, [nd.Id]);
        db.Add(bang);
        db.SaveChanges();
        var nhom = new Dictionary<long, long>();
        foreach (var n in db.NhomHoSo.Where(n => n.BangId == goc.Id).OrderBy(n => n.ThuTu).ToList())
        {
            var m = new NhomHoSo { BangId = bang.Id, Ten = n.Ten, ThuTu = n.ThuTu };
            db.Add(m);
            db.SaveChanges();
            nhom[n.Id] = m.Id;
        }
        db.ThemHangLoat(db.LoaiHoSo.AsNoTracking().Where(r => r.BangId == goc.Id).OrderBy(r => r.Stt).ToList().Select(r => new LoaiHoSo
        {
            BangId = bang.Id, NhomId = nhom[r.NhomId], Stt = r.Stt, Ma = r.Ma, Ten = r.Ten, LoaiThoiHan = r.LoaiThoiHan, SoNam = r.SoNam, ThoiHanNguyenVan = r.ThoiHanNguyenVan, GhiChu = r.GhiChu,
        }));
        return bang;
    });

    /// <summary>Thêm hoặc sửa một dòng của bản nháp. stt trống: xếp cuối nhóm; trùng STT có sẵn: các dòng từ đó dồn xuống.</summary>
    public static LoaiHoSo LuuDong(KhoDb db, LoaiHoSo loai, int? stt, NguoiDung nd, string tenNhomMoi) => db.TronVen(() =>
    {
        var bang = KhoaBanNhap(db, loai.BangId);
        var khac = db.LoaiHoSo.AsNoTracking().Where(r => r.BangId == bang.Id && r.Id != loai.Id);
        if (khac.Any(r => r.Ma == loai.Ma)) throw new LoiNghiepVu($"Số và ký hiệu {loai.Ma} đã có trong danh mục.") { TheoO = { ["ma"] = $"Số và ký hiệu {loai.Ma} đã có trong danh mục." } };
        var ten = GonTrang(tenNhomMoi);
        if (ten != "")
        {
            var hoa = ten.ToUpperInvariant();
            var n = db.NhomHoSo.Where(x => x.BangId == bang.Id && x.Ten.ToUpper() == hoa).OrderBy(x => x.ThuTu).FirstOrDefault();
            if (n is null)
            {
                n = new() { BangId = bang.Id, Ten = ten, ThuTu = (db.NhomHoSo.Where(x => x.BangId == bang.Id).Max(x => (int?)x.ThuTu) ?? 0) + 1 };
                db.Set<NhomHoSo>().Add(n);
                LuuRieng(db, n);
            }
            (loai.Nhom, loai.NhomId) = (n, n.Id);
        }
        var nhomId = loai.NhomId;
        var lonNhat = khac.Max(r => (int?)r.Stt) ?? 0;
        var cuoiNhom = khac.Where(r => r.NhomId == nhomId).Max(r => (int?)r.Stt) is { } c and not 0 ? c : lonNhat;
        var cu = db.LoaiHoSo.AsNoTracking().Where(r => r.Id == loai.Id).Select(r => (int?)r.Stt).FirstOrDefault();
        var dich = khac;
        var buoc = 1;
        int moi;
        if (cu is not { } sttCu)
        {
            moi = Math.Min(stt is null or 0 ? cuoiNhom + 1 : stt.Value, lonNhat + 1);
            var m = moi;
            dich = khac.Any(r => r.Stt == m) ? khac.Where(r => r.Stt >= m) : khac.Where(r => false);
        }
        else // chuyển chỗ: chỉ dồn những dòng nằm giữa chỗ cũ và chỗ mới
        {
            moi = Math.Min(stt ?? (cuoiNhom > sttCu ? cuoiNhom : cuoiNhom + 1), Math.Max(lonNhat, sttCu));
            var m = moi;
            dich = m < sttCu ? khac.Where(r => r.Stt >= m && r.Stt < sttCu) : khac.Where(r => r.Stt > sttCu && r.Stt <= m);
            buoc = m < sttCu ? 1 : -1;
        }
        loai.Stt = moi;
        dich.ExecuteUpdate(s => s.SetProperty(r => r.Stt, r => r.Stt + CACH_XA));
        loai.KiemTra(db);
        if (db.Entry(loai).State == EntityState.Detached) db.Add(loai);
        db.SaveChanges();
        khac.Where(r => r.Stt >= CACH_XA).ExecuteUpdate(s => s.SetProperty(r => r.Stt, r => r.Stt - CACH_XA + buoc));
        BoNhomRong(db, bang.Id);
        GhiNguoiSua(db, bang, nd);
        return loai;
    });

    /// <summary>Lưu riêng một dòng mới khi trong bộ nhớ còn dòng khác đang sửa dở.</summary>
    private static void LuuRieng(KhoDb db, NhomHoSo n)
    {
        var dang = db.ChangeTracker.Entries().Where(e => e.State == EntityState.Modified && !ReferenceEquals(e.Entity, n)).ToList();
        var giu = dang.Select(e => (E: e, V: e.CurrentValues.Clone(), G: e.OriginalValues.Clone())).ToList();
        foreach (var e in dang) e.State = EntityState.Unchanged;
        db.SaveChanges();
        foreach (var (e, v, g) in giu) { e.OriginalValues.SetValues(g); e.CurrentValues.SetValues(v); }
    }

    public static void BoDong(KhoDb db, LoaiHoSo loai, NguoiDung nd) => db.TronVen(() =>
    {
        var bang = KhoaBanNhap(db, loai.BangId);
        db.Entry(loai).Reload();
        var truoc = new Tui { ["stt"] = loai.Stt, ["ma"] = loai.Ma, ["nhom"] = loai.Nhom.Ten, ["ten"] = loai.Ten, ["thoi_han"] = loai.ThoiHanNguyenVan, ["ghi_chu"] = loai.GhiChu };
        var (id, stt) = (loai.Id, loai.Stt);
        db.LoaiHoSo.Where(r => r.Id == id).ExecuteDelete();
        db.Entry(loai).State = EntityState.Detached;
        db.LoaiHoSo.Where(r => r.BangId == bang.Id && r.Stt > stt).ExecuteUpdate(s => s.SetProperty(r => r.Stt, r => r.Stt + CACH_XA));
        db.LoaiHoSo.Where(r => r.BangId == bang.Id && r.Stt >= CACH_XA).ExecuteUpdate(s => s.SetProperty(r => r.Stt, r => r.Stt - CACH_XA - 1));
        BoNhomRong(db, bang.Id);
        GhiNguoiSua(db, bang, nd);
        db.Ghi(HD.XOA, nd, doiTuong: "danh_muc.LoaiHoSo", doiTuongId: id, moTa: $"Bỏ dòng {loai.Ma} khỏi bản nháp {bang}", truoc: truoc);
    });

    public static void DoiTenNhom(KhoDb db, long nhomId, string ten, NguoiDung nd) => db.TronVen(() =>
    {
        var nhom = db.NhomHoSo.Find(nhomId)!;
        db.Entry(nhom).Reload();
        var bang = KhoaBanNhap(db, nhom.BangId);
        var cu = nhom.Ten;
        ten = GonTrang(ten);
        var hoa = ten.ToUpperInvariant();
        if (db.NhomHoSo.Any(n => n.BangId == bang.Id && n.Id != nhomId && n.Ten.ToUpper() == hoa)) throw new LoiNghiepVu("Đã có nhóm tên này trong danh mục.");
        nhom.Ten = ten;
        db.SaveChanges();
        GhiNguoiSua(db, bang, nd);
        db.Ghi(HD.SUA, nd, doiTuong: "danh_muc.NhomHoSo", doiTuongId: nhomId, moTa: $"Đổi tên nhóm trong bản nháp {bang}", truoc: new Tui { ["ten"] = cu }, sau: new Tui { ["ten"] = ten });
    });

    /// <summary>Dòng thêm, sửa, bỏ so với danh mục bị thay thế, đối chiếu theo số ký hiệu (không so STT). null nếu không thay thế danh mục nào.</summary>
    public static Tui? SoSanh(KhoDb db, BangDanhMuc b)
    {
        if (b.ThayTheId is not { } cuId) return null;
        var cu = db.LoaiHoSo.AsNoTracking().Include(r => r.Nhom).Where(r => r.BangId == cuId).OrderBy(r => r.Stt).ToList().ToDictionary(r => r.Ma);
        var (them, sua, giu) = (new List<LoaiHoSo>(), new List<(LoaiHoSo, List<(string, string, string)>)>(), new HashSet<string>());
        foreach (var r in db.LoaiHoSo.AsNoTracking().Include(r => r.Nhom).Where(r => r.BangId == b.Id).OrderBy(r => r.Stt).ToList())
        {
            if (!cu.TryGetValue(r.Ma, out var t)) { them.Add(r); continue; }
            giu.Add(r.Ma);
            List<(string, string, string)> doi = [.. new[] { ("Nhóm", t.Nhom.Ten, r.Nhom.Ten), ("Tên loại", t.Ten, r.Ten), ("Thời hạn", t.ThoiHanNguyenVan, r.ThoiHanNguyenVan), ("Ghi chú", t.GhiChu, r.GhiChu) }.Where(x => x.Item2 != x.Item3)];
            if (doi.Count > 0) sua.Add((r, doi));
        }
        return new() { ["them"] = them, ["sua"] = sua, ["bo"] = cu.Values.Where(r => !giu.Contains(r.Ma)).ToList() };
    }
}
