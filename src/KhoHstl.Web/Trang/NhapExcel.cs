using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;
using KhoHstl.DuLieu;
using KhoHstl.GiaoDien;
using KhoHstl.NghiepVu;
using KhoHstl.Web;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HV = KhoHstl.NghiepVu.HoSoDichVu;
using TT = KhoHstl.DuLieu.HoSo.CacTrangThai;

namespace KhoHstl.Trang;

/// <summary>Các trang nhập từ Excel: tải tệp (giữ tạm trên máy chủ), xem trước, bấm nhập. Có một lỗi thì không ghi dòng nào.</summary>
public sealed class NhapExcelTrang : TrangHoSoChung
{
    /// <summary>Tệp đang xem trước, ghi trong phiên của người dùng.</summary>
    public sealed record TepTam([property: JsonPropertyName("tep_tam")] string Tep, [property: JsonPropertyName("ten")] string Ten,
        [property: JsonPropertyName("sha")] string Sha, [property: JsonPropertyName("ho_so")] long? HoSo = null);

    private static string DuongDanTam(string tep)
    {
        var thu = Path.Combine(CauHinh.Chung.THU_MUC_TEP, "nhap_tam");
        Directory.CreateDirectory(thu);
        return Path.Combine(thu, Path.GetFileName(tep));
    }

    private void BoTam(string khoa)
    {
        if (Yc.Phien.Doc<TepTam>(khoa) is { } p) System.IO.File.Delete(DuongDanTam(p.Tep));
        Yc.Phien.Xoa(khoa);
    }

    private void GiuTam(string khoa, byte[] nd, string ten, string sha, long? hoSo = null)
    {
        BoTam(khoa);
        var tep = $"{Guid.NewGuid():N}.tam";
        System.IO.File.WriteAllBytes(DuongDanTam(tep), nd);
        Yc.Phien.Dat(khoa, new TepTam(tep, ten.Length > 150 ? ten[..150] : ten, sha, hoSo));
    }

    /// <summary>Tệp đang xem trước; mất tệp thì bỏ khỏi phiên.</summary>
    private (TepTam Tep, byte[] Nd)? DangXem(string khoa)
    {
        if (Yc.Phien.Doc<TepTam>(khoa) is { } p && System.IO.File.Exists(DuongDanTam(p.Tep))) return (p, System.IO.File.ReadAllBytes(DuongDanTam(p.Tep)));
        Yc.Phien.Xoa(khoa);
        return null;
    }

    private static string BamTep(byte[] nd) => Convert.ToHexStringLower(SHA256.HashData(nd));

    /// <summary>Hai việc đầu của các trang nhập: nhận tệp .xlsx mới, hoặc bỏ tệp đang xem.</summary>
    private RedirectResult? NhanHoacBo(string khoa, string trang, string saiDuoi, long? hoSo = null)
    {
        if (LaGui && Post.Tep("tep") is not null && new BieuTepHoSo(Post) is var form && form.HopLe())
        {
            var tep = form.Tep;
            if (!tep.FileName.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase)) { BaoLoi(saiDuoi); return Den(trang); }
            var nd = tep.Byte();
            var sha = BamTep(nd);
            if (HV.DaNhapTep(Db, sha)) BaoLoi("Tệp này đã được nhập trước đây (trùng nội dung).");
            else GiuTam(khoa, nd, tep.FileName, sha, hoSo);
            return Den(trang);
        }
        if (Get.Lay("huy", "") == "" || !Yc.Phien.Co(khoa)) return null;
        BoTam(khoa);
        return Den(trang);
    }

    private FileContentResult Excel(byte[] nd, string ten) => TaiVe(nd, BangExcel.LOAI, ten);

    // ---------------- Tệp mẫu ----------------

    [Trang("dot_tep_mau", Khach = true)]
    public IActionResult MauDot() => KiemDangNhap() ?? Excel(HV.TepMauDot(), "mau_danh_sach_ho_so_nop_luu_M04.xlsx");

    [Trang("so_cu_tep_mau", Khach = true)]
    public IActionResult MauSoCu() => KiemDangNhap() ?? (CoQuyen(QH.DU_LIEU_CU) ? Excel(HV.TepMauSoCu(), "mau_so_quan_ly_ho_so_cu.xlsx") : TuChoi("Thiếu quyền nhập dữ liệu cũ"));

    private bool DuocNhapKho => CoQuyen(QH.DU_LIEU_CU) && CoQuyen(QH.NHAP_KHO);

    [Trang("nhap_kho_tep_mau", Khach = true)]
    public IActionResult MauNhapKho() => KiemDangNhap() ?? (DuocNhapKho ? Excel(NhapKhoExcel.TepMau(), "mau_nhap_ho_so_vao_kho.xlsx") : TuChoi("Thiếu quyền nhập hồ sơ vào kho từ tệp"));

    [Trang("muc_luc_tep_mau", Khach = true)]
    public IActionResult MauMucLuc() => KiemDangNhap() ?? Excel(MucLucExcel.TepMau(), "mau_nhap_muc_luc_M02.xlsx");

    [Trang("ho_so_mo_tep_mau"), Quyen(QH.LAP)]
    public IActionResult MauMoHoSo() => Excel(MoHoSoExcel.TepMau(Db, Nd), "mau_mo_ho_so_M01.xlsx");

    // ---------------- Sổ quản lý hồ sơ cũ ----------------

    /// <summary>Bước 1: tải sổ Excel. Bước 2: xem trước, chọn trang tính và đơn vị. Bước 3: nhập.</summary>
    [Trang("du_lieu_cu"), Quyen(QH.DU_LIEU_CU)]
    public IActionResult SoQuanLyCu()
    {
        const string KHOA = "so_cu";
        var url = Url_("du_lieu_cu");
        if (NhanHoacBo(KHOA, url, "Sổ cũ phải là tệp .xlsx.") is { } r) return r;
        if (DangXem(KHOA) is not var (phien, nd)) return Ve("ho_so/so_cu.html", new() { ["form"] = new BieuTepHoSo(null) });
        Dictionary<string, SoCu.TrangSo> trang;
        try { trang = SoCu.DocTep(nd); }
        catch (LoiNghiepVu e) { BoTam(KHOA); BaoLoi(e.Message); return Den(url); }
        var tomTat = HV.TomTatSoCu(trang);
        var dsMuc = Db.LoaiHieuLuc().OrderBy(l => l.Stt).ToList();
        var mucTheoId = dsMuc.ToDictionary(m => m.Id.ToString());
        var mucChon = trang.Keys.ToDictionary(t => t, t => LaGui ? Post.Lay($"muc_{t}", "") : "");
        var dsDonVi = Db.DonVi.Where(d => d.ConHieuLuc).OrderBy(d => d.Ma).ToList();
        var theoId = dsDonVi.ToDictionary(d => d.Id.ToString());
        var dongDv = ((List<object>)tomTat["don_vi"]!).Cast<(string Ten, int So)>()
            .Select((x, i) => (I: i, x.Ten, x.So, Chon: LaGui ? Post.Lay($"dv_{i}") : HV.GoiYDonVi(dsDonVi, x.Ten)?.Id.ToString() ?? "")).ToList();
        var chonTrang = LaGui ? trang.Keys.Where(t => Post.Lay($"trang_{t}", "") != "").ToList() : [.. trang.Keys];
        if (LaGui && Post.Co("nhap"))
        {
            var thieu = dongDv.FindAll(d => d.Chon != "bo_qua" && !theoId.ContainsKey(d.Chon ?? ""));
            var (n, raSoat, boQua) = (0, 0, 0);
            if (chonTrang.Count == 0) BaoLoi("Chọn ít nhất một trang tính.");
            else if (thieu.Count > 0) BaoLoi("Chọn đơn vị (hoặc 'Bỏ qua') cho: " + string.Join(", ", thieu.Select(d => d.Ten)));
            else if (Thu(() => (n, raSoat, boQua) = HV.NhapSoCu(Db, trang, chonTrang, dongDv.ToDictionary(d => d.Ten, d => d.Chon == "bo_qua" ? null : theoId[d.Chon!]), Nd, phien.Ten, phien.Sha,
                chonTrang.Where(t => mucTheoId.ContainsKey(mucChon[t])).ToDictionary(t => t, t => mucTheoId[mucChon[t]]))))
            {
                BoTam(KHOA);
                BaoXong($"Đã nhập {n} hồ sơ từ sổ cũ; {raSoat} hồ sơ cần rà soát" + (boQua > 0 ? $"; bỏ qua {boQua} dòng theo lựa chọn." : "."));
                return Den(Url_("ho_so_ds") + (raSoat > 0 ? "?ra_soat=1" : ""));
            }
        }
        return Ve("ho_so/so_cu_xem_truoc.html", new()
        {
            ["phien"] = phien, ["tt"] = tomTat, ["dong_dv"] = dongDv.ConvertAll(d => (d.I, d.Ten, d.So, d.Chon)), ["ds_don_vi"] = dsDonVi, ["ds_muc"] = dsMuc,
            ["dong_muc"] = trang.Keys.Select(t => (t, mucChon[t])).ToList(), ["chon_trang"] = chonTrang,
        });
    }

    // ---------------- Hồ sơ đang nằm sẵn trên kệ ----------------

    [Trang("nhap_kho_tu_tep", Khach = true)]
    public IActionResult NhapKho()
    {
        if (KiemDangNhap() is { } dn) return dn;
        if (!DuocNhapKho) return TuChoi("Thiếu quyền nhập hồ sơ vào kho từ tệp (cần quyền nhập dữ liệu cũ và nhập kho)");
        const string KHOA = "nhap_kho_excel";
        var url = Url_("nhap_kho_tu_tep");
        if (NhanHoacBo(KHOA, url, "Chỉ nhận tệp Excel .xlsx.") is { } r) return r;
        if (DangXem(KHOA) is not var (phien, nd)) return Ve("ho_so/nhap_kho_tu_tep.html", new() { ["form"] = new BieuTepHoSo(null) });
        List<SoCu.DongTep> ds;
        try { ds = NhapKhoExcel.DocTep(nd); }
        catch (LoiNghiepVu e) { BoTam(KHOA); BaoLoi(e.Message); return Den(url); }
        var (hop, tang) = NoiDatChoPhep(Db, Nd);
        if (LaGui && Post.Co("nhap"))
        {
            var (n, raSoat) = (0, 0);
            if (Thu(() => (n, raSoat) = NhapKhoExcel.Nhap(Db, ds, hop, tang, Nd, phien.Ten, phien.Sha)))
            {
                BoTam(KHOA);
                BaoXong($"Đã nhập {n} hồ sơ vào kho; {raSoat} hồ sơ cần rà soát.");
                return Den(Url_("ho_so_ds") + (raSoat > 0 ? "?ra_soat=1" : ""));
            }
        }
        var (kq, loi) = NhapKhoExcel.KiemTra(Db, ds, hop, tang);
        return Ve("ho_so/nhap_kho_tu_tep_xem.html", new()
        {
            ["phien"] = phien, ["loi"] = loi, ["so_dong"] = ds.Count, ["so_ra_soat"] = kq.Count(k => k.RaSoat.Count > 0),
            ["ket_qua"] = kq.ConvertAll(k => new Tui
            {
                ["dong"] = k.So, ["ma"] = k.HoSo.Ma, ["tieu_de"] = k.HoSo.TieuDe, ["don_vi"] = k.DonVi, ["bat_dau"] = k.HoSo.ThoiGianBatDau, ["ket_thuc"] = k.HoSo.ThoiGianKetThuc,
                ["thoi_han_hien_thi"] = k.HoSo.ThoiHanHienThi, ["so_to"] = k.HoSo.SoToTrang, ["noi"] = k.Noi, ["ra_soat"] = k.RaSoat,
            }),
        });
    }

    // ---------------- Mục lục văn bản (M02) ----------------

    [Trang("muc_luc_nhap_excel", Khach = true)]
    public IActionResult MucLuc() => NhapMucLuc(null);
    [Trang("ho_so_muc_luc_excel", Khach = true)]
    public IActionResult MucLucHoSo([FromRoute] long pk) => NhapMucLuc(pk);

    /// <summary>pk: nhập cho một hồ sơ (từ trang hồ sơ); không có: mỗi dòng ghi Mã hồ sơ, một tệp nhiều hồ sơ.</summary>
    private IActionResult NhapMucLuc(long? pk)
    {
        if (KiemDangNhap() is { } dn) return dn;
        HoSo? hs = null;
        if (pk is not null)
        {
            hs = Lay(Db.HoSoTrongPhamVi(Nd).Include(h => h.DonVi).Include(h => h.DotNopLuu).Where(h => h.Id == pk));
            if (MucLucExcel.LyDoKhongThem(Db, Nd, hs) is { } lyDo) return TuChoi($"Không bổ sung mục lục được: {lyDo}");
        }
        else if (!MucLucExcel.DuocVaoTrang(Db, Nd)) return TuChoi("Thiếu quyền nhập mục lục (cần quyền lập hồ sơ hoặc quyền của lưu trữ)");
        const string KHOA = "muc_luc_excel";
        var url = pk is null ? Url_("muc_luc_nhap_excel") : Url_("ho_so_muc_luc_excel", pk);
        if (Yc.Phien.Doc<TepTam>(KHOA) is { } cu && cu.HoSo != pk) BoTam(KHOA); // tệp của trang khác: bỏ
        if (NhanHoacBo(KHOA, url, "Chỉ nhận tệp Excel .xlsx.", pk) is { } r) return r;
        if (DangXem(KHOA) is not var (phien, nd)) return Ve("ho_so/muc_luc_excel.html", new() { ["form"] = new BieuTepHoSo(null, "Tệp mục lục (.xlsx)"), ["hs"] = hs });
        string tenTrang;
        List<SoCu.DongTep> ds;
        try { (tenTrang, ds) = MucLucExcel.DocTep(nd); }
        catch (LoiNghiepVu e) { BoTam(KHOA); BaoLoi(e.Message); return Den(url); }
        if (LaGui && Post.Co("nhap"))
        {
            var (n, soHs) = (0, 0);
            if (Thu(() => (n, soHs) = MucLucExcel.Nhap(Db, ds, Nd, phien.Ten, phien.Sha, hs)))
            {
                BoTam(KHOA);
                BaoXong($"Đã nhập {n} văn bản vào mục lục của {soHs} hồ sơ.");
                return Den(hs is null ? url : hs.TrangThai == TT.NHAP ? Url_("ho_so_lap", pk) : Url_("ho_so_chi_tiet", pk) + "#muc-luc");
            }
        }
        var (kq, loi) = MucLucExcel.KiemTra(Db, ds, Nd, hs);
        return Ve("ho_so/muc_luc_excel_xem.html", new()
        {
            ["phien"] = phien, ["hs"] = hs, ["ten_trang"] = tenTrang, ["loi"] = loi, ["so_dong"] = ds.Count, ["so_ho_so"] = kq.Select(k => k.Hs.Id).Distinct().Count(), ["so_canh_bao"] = kq.Count(k => k.CanhBao.Count > 0),
            ["ket_qua"] = kq.ConvertAll(k => new Tui
            {
                ["dong"] = k.DongSo, ["hs"] = k.Hs, ["stt"] = k.Stt, ["stt_tu_dong"] = k.SttTuDong, ["ngay"] = k.Ngay, ["trich_yeu"] = k.TrichYeu, ["so_ky_hieu"] = k.SoKyHieu, ["tac_gia"] = k.TacGia,
                ["to_so"] = k.ToSo, ["ghi_chu"] = k.GhiChu, ["canh_bao"] = k.CanhBao,
            }),
        });
    }

    // ---------------- Mở nhiều hồ sơ (M01) ----------------

    private const int MO_TOI_DA_MB = 20;
    private static BieuTepHoSo BieuMo(DuLieuGui? d) => new(d, "Tệp danh sách hồ sơ cần mở", ".xlsx,.xlsm,.xltx,.xltm,.xls,.ods,.csv,.tsv,.txt,.xml,.htm,.html");

    /// <summary>Mở nhiều hồ sơ (M01) từ Excel: kéo thả tệp, xem trước, báo lỗi từng ô, bấm Mở (tất cả hoặc không).</summary>
    [Trang("ho_so_mo_excel"), Quyen(QH.LAP)]
    public IActionResult MoHoSo()
    {
        const string KHOA = "mo_ho_so_excel";
        var url = Url_("ho_so_mo_excel");
        ContentResult TrangTaiLen(BieuTepHoSo form) => Ve("ho_so/mo_excel.html", new()
        {
            ["form"] = form, ["chua_co_danh_muc"] = !Db.LoaiHieuLuc().Any(), ["toi_da"] = MoHoSoExcel.TOI_DA_DONG, ["toi_da_mb"] = MO_TOI_DA_MB,
        });
        if (LaGui && Post.Tep("tep") is not null)
        {
            var form = BieuMo(Post);
            if (!form.HopLe()) return TrangTaiLen(form);
            var tep = form.Tep;
            if (tep.Length > MO_TOI_DA_MB * 1024 * 1024) { BaoLoi($"Tệp {tep.FileName} nặng quá {MO_TOI_DA_MB} MB. Hãy chia nhỏ tệp."); return Den(url); }
            var noiDung = tep.Byte();
            var sha = BamTep(noiDung);
            if (HV.DaNhapTep(Db, sha)) { BaoLoi($"Tệp {tep.FileName} đã được nhập trước đây (trùng nội dung), không nhập lại để tránh mở trùng hồ sơ."); return Den(url); }
            try { MoHoSoExcel.DocTep(noiDung, tep.FileName); }
            catch (LoiNghiepVu e) { BaoLoi($"Tệp {tep.FileName}: {e.Message}"); return Den(url); }
            GiuTam(KHOA, noiDung, Path.GetFileName(tep.FileName), sha);
            return Den(url);
        }
        if (Get.Lay("huy", "") != "") { BoTam(KHOA); return Den(url); }
        if (DangXem(KHOA) is not var (phien, nd)) return TrangTaiLen(BieuMo(null));
        MoHoSoExcel.DuLieuTep duLieu;
        try { duLieu = MoHoSoExcel.DocTep(nd, phien.Ten); }
        catch (LoiNghiepVu e) { BoTam(KHOA); BaoLoi(e.Message); return Den(url); }
        if (Get.Lay("tai_loi", "") != "")
        {
            var goc = new string([.. Path.GetFileNameWithoutExtension(phien.Ten).Normalize(NormalizationForm.FormC).Where(char.IsAscii)]);
            return Excel(MoHoSoExcel.TepDanhDauLoi(duLieu, MoHoSoExcel.KiemTra(Db, duLieu, Nd).Loi), $"danh_dau_loi_{(goc == "" ? "tep" : goc.Length > 60 ? goc[..60] : goc)}.xlsx");
        }
        if (LaGui && Post.Co("nhap"))
        {
            var n = 0;
            if (Thu(() => n = MoHoSoExcel.Nhap(Db, duLieu, Nd, phien.Ten, phien.Sha).Count))
            {
                BoTam(KHOA);
                BaoXong($"Đã mở {n} hồ sơ từ tệp {phien.Ten}. Nhập dần văn bản (mục lục) vào từng hồ sơ, hoặc nhập mục lục bằng Excel.");
                return Chuyen("ho_so_dang_lap");
            }
        }
        var (kq, loi) = MoHoSoExcel.KiemTra(Db, duLieu, Nd);
        return Ve("ho_so/mo_excel_xem.html", new()
        {
            ["phien"] = phien, ["du_lieu"] = new Tui { ["ten_trang"] = duLieu.TenTrang, ["dong_tieu_de"] = duLieu.DongTieuDe, ["bo_qua"] = duLieu.BoQua },
            ["ket_qua"] = kq.ConvertAll(k => new Tui
            {
                ["dong"] = k.DongSo, ["don_vi"] = k.DonVi, ["loai"] = k.Loai, ["tieu_de"] = k.TieuDe, ["ngay_mo"] = k.NgayMo, ["hinh_thuc"] = k.HinhThuc, ["ghi_chu"] = k.GhiChu, ["luu_y"] = k.LuuY,
            }),
            ["loi"] = loi, ["so_dong"] = duLieu.Ds.Count, ["so_dong_loi"] = loi.Select(x => x.Dong).Distinct().Count(), ["so_luu_y"] = kq.Count(k => k.LuuY.Count > 0), ["form"] = BieuMo(null),
        });
    }
}
