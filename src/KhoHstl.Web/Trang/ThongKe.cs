using System.Globalization;
using ClosedXML.Excel;
using KhoHstl.DuLieu;
using KhoHstl.GiaoDien;
using KhoHstl.NghiepVu;
using KhoHstl.Web;
using Microsoft.AspNetCore.Mvc;
using KT = KhoHstl.NghiepVu.KhaiThac;
using TK = KhoHstl.NghiepVu.ThongKe;

namespace KhoHstl.Trang;

public sealed class BieuKy : Bieu
{
    /// <summary>phamVi khác null: người dùng chỉ được xem số liệu của các đơn vị trong phạm vi phân quyền.</summary>
    public BieuKy(KhoDb db, DuLieuGui d, HashSet<long>? phamVi) : base(d)
    {
        Them("tu", ONgay.Tao("Từ ngày"));
        Them("den", ONgay.Tao("Đến ngày"));
        Them("don_vi", OChon.TuBang("Đơn vị hình thành hồ sơ", db.DonVi.Where(x => phamVi == null || phamVi.Contains(x.Id)).OrderBy(x => x.Ma), null, false)).NhanTrong = phamVi is null ? "Toàn chi nhánh" : "Toàn bộ đơn vị của tôi";
        GanLop();
    }
    protected override void SachChung() { if (Ngay("tu") > Ngay("den")) throw new LoiO("Từ ngày phải trước hoặc bằng đến ngày."); }
}

/// <summary>Trang Thống kê và tệp Excel báo cáo.</summary>
public sealed class ThongKeTrang : TrangHoSoChung
{
    private sealed record SoLieu(DateOnly Tu, DateOnly Den, DonVi? DonVi, DateTime ThoiDiem, List<TK.Dem> TheoDv, TK.Dem TongDv, List<TK.Dem> TheoNam, TK.Dem TongNam, List<TK.DongKho>? Kho, TK.Ky Ky, TK.HienTai HienTai, bool GioiHan);

    [Trang("bao_cao_thong_ke")]
    public IActionResult Xem()
    {
        if (!CoQuyen("bao_cao.xem")) return TuChoi("Thiếu quyền xem báo cáo thống kê");
        var (nay, pv) = (Gio.HomNay(), Db.PhamVi(Nd, "bao_cao.xem"));
        var form = new BieuKy(Db, Get.CacTen.Any() ? Get : new DuLieuGui(new Dictionary<string, Microsoft.Extensions.Primitives.StringValues> { ["tu"] = $"{nay.Year}-01-01", ["den"] = nay.ToString("yyyy-MM-dd") }), pv);
        if (!form.HopLe()) return Ve("bao_cao/thong_ke.html", new() { ["form"] = form, ["sl"] = null, ["bd"] = null, ["lk_the"] = new Tui() });
        var (tu, den, dv) = (form.Ngay("tu")!.Value, form.Ngay("den")!.Value, form.Lay<DonVi>("don_vi"));
        var dvs = pv; // chọn chi nhánh hoặc Hội sở: cộng mọi đơn vị bên dưới, chỉ trong phạm vi được phân quyền
        if (dv is not null) { dvs = dv.DsIdLoc(Db); if (pv is not null) dvs.IntersectWith(pv); }
        var ((theoDv, tongDv), (theoNam, tongNam)) = (TK.TheoDonVi(Db, dvs), TK.TheoNam(Db, dvs));
        var sl = new SoLieu(tu, den, dv, Gio.BayGio(), theoDv, tongDv, theoNam, tongNam, dvs is null ? TK.Kho(Db) : null, TK.TrongKy(Db, tu, den, dvs), TK.LucNay(Db, dvs), pv is not null);
        if (Get.Lay("xuat") == "excel")
        {
            Ghi(NhatKyHeThong.CacHanhDong.XUAT_DU_LIEU, "Báo cáo thống kê", moTa: $"Xuất Excel {tu:dd/MM/yyyy}–{den:dd/MM/yyyy}" + (dv is null ? "" : $", đơn vị {dv}"));
            return TaiVe(Excel(sl), BangExcel.LOAI, $"thong_ke_{tu:yyyyMMdd}_{den:yyyyMMdd}.xlsx");
        }
        return Ve("bao_cao/thong_ke.html", new() { ["form"] = form, ["sl"] = sl, ["bd"] = BieuDoKy(sl), ["lk_the"] = LienKetThe(sl) });
    }

    /// <summary>Đường dẫn trang `ten` kèm tham số; tham số trùng tên thì giá trị sau thắng.</summary>
    private static string Lk(string ten, params (string, object?)[] ts)
    {
        var d = new Dictionary<string, object?>();
        foreach (var (k, v) in ts) if (v is not null) d[k] = v;
        return Url_(ten) + "?" + ThamSo.Noi(d.Select(x => (x.Key, x.Value)));
    }

    /// <summary>Liên kết của 5 thẻ số: mở danh sách đã lọc đúng như con số, chỉ khi người dùng mở được trang đó.</summary>
    private Tui LienKetThe(SoLieu sl)
    {
        (string, object?) dv = ("don_vi", sl.DonVi?.Id), ql = ("trang_thai", LocHoSo.DANG_QUAN_LY);
        var lk = new Tui();
        if (Db.CoTheXem(Nd)) (lk["quan_ly"], lk["vinh_vien"], lk["co_thoi_han"]) = (Lk("ho_so_ds", ql, dv), Lk("ho_so_ds", ql, ("thoi_han", "VINH_VIEN"), dv), Lk("ho_so_ds", ql, ("thoi_han", "SO_NAM"), dv));
        if (CoQuyen(QX.LAP) || CoQuyen(QX.THUC_HIEN) || CoQuyen(QX.XEM)) lk["het_han"] = sl.DonVi is null ? Url_("het_han") : Lk("het_han", dv);
        if (KT.LapDuoc(Db, Nd) || KT.XemTatCa(Db, Nd)) lk["qua_han"] = Lk("phieu_ds", ("loc", "qua_han"));
        return lk;
    }

    /// <summary>Số liệu cho biểu đồ, dựng lại từ đúng các bảng đã có (không thêm chỉ tiêu).</summary>
    private static Tui BieuDoKy(SoLieu sl)
    {
        (string, object?) dv = ("don_vi", sl.DonVi?.Id), ql = ("trang_thai", LocHoSo.DANG_QUAN_LY), tu = ("tu", sl.Tu.ToString("yyyy-MM-dd")), den = ("den", sl.Den.ToString("yyyy-MM-dd"));
        var theoDv = sl.TheoDv.OrderByDescending(d => d.Tong).Select(d => new BieuDo.Muc(d.Ten != "" ? d.Ten : d.Ma, d.Tong, Lk("ho_so_ds", ql, dv, ("don_vi", d.DonViId), ("chi_don_vi", 1)), "Xem hồ sơ của đơn vị")).ToList();
        var theoNam = sl.TheoNam.Where(d => d.NamKetThuc is not (null or 0)).TakeLast(20).Select(d => new BieuDo.Muc(d.NamKetThuc!, d.Tong, Lk("ho_so_ds", ql, dv, ("nam_tu", d.NamKetThuc), ("nam_den", d.NamKetThuc)))).ToList();
        var k = sl.Ky;
        BieuDo.Muc[] hoatDong =
        [
            new("Tiếp nhận nộp lưu", k.TiepNhan, Lk("dot_nop_luu_ds", tu, den, dv), "Xem các đợt nộp lưu"), new("Nhập kho", k.NhapKho, Lk("nhap_kho_ds", tu, den, dv), "Xem lịch sử nhập kho"),
            new("Nhập từ dữ liệu cũ", k.DuLieuCu, Lk("ho_so_ds", ("nguon", "DU_LIEU_CU"), ("nhap_tu", tu.Item2), ("nhap_den", den.Item2), dv), "Xem hồ sơ nhập từ dữ liệu cũ"),
            new("Phiếu khai thác đã giao", k.KhaiThacPhieu, Lk("phieu_ds", tu, den, dv), "Xem các phiếu khai thác"),
            new("Hồ sơ đã tiêu hủy", k.DaHuy, Lk("ho_so_ds", ("trang_thai", "DA_HUY"), ("huy_tu", tu.Item2), ("huy_den", den.Item2), dv), "Xem hồ sơ đã tiêu hủy"),
        ];
        var (phan, tong) = BieuDo.CoCauThoiHan(sl.TongDv.VinhVien, sl.TongDv.CoThoiHan, sl.TongDv.Khac, m => Lk("ho_so_ds", ql, dv, ("thoi_han", m)));
        return new()
        {
            ["theo_dv"] = theoDv, ["toi_da_dv"] = theoDv.LonNhat(), ["theo_nam"] = theoNam, ["toi_da_nam"] = theoNam.LonNhat(), ["hoat_dong"] = hoatDong, ["toi_da_hd"] = hoatDong.LonNhat(),
            ["thoi_han"] = phan, ["tong"] = tong,
        };
    }

    private static byte[] Excel(SoLieu sl)
    {
        using var wb = new XLWorkbook();
        var phamVi = sl.DonVi?.ToString() ?? (sl.GioiHan ? "Các đơn vị trong phạm vi được phân quyền" : "Toàn chi nhánh");
        void Trang(string ten, string tieuDe, object?[] dau, IEnumerable<object?[]> dong)
        {
            var ws = wb.AddWorksheet(ten);
            BangExcel.Dat(ws.Cell(1, 1), tieuDe);
            (ws.Cell(1, 1).Style.Font.Bold, ws.Cell(1, 1).Style.Font.FontSize) = (true, 13);
            BangExcel.Dat(ws.Cell(2, 1), $"Phạm vi: {phamVi}. Số liệu lấy từ hệ thống lúc {Gio.DiaPhuong(sl.ThoiDiem):HH:mm dd/MM/yyyy}.");
            List<object?[]> ds = [dau, .. dong];
            for (var i = 0; i < ds.Count; i++) BangExcel.ThemDong(ws, ds[i], i + 4);
            ws.Row(4).Style.Font.Bold = true;
            for (var j = 0; j < ds.Max(d => d.Length); j++)
                ws.Column(j + 1).Width = Math.Clamp(ds.Max(d => j < d.Length && d[j] is not (null or 0 or 0L) ? Convert.ToString(d[j], CultureInfo.InvariantCulture)!.Length : 0) + 2, 10, 45);
        }
        static object?[] Dv(string ma, string ten, TK.Dem d) => [ma, ten, d.Tong, d.VinhVien, d.CoThoiHan, d.Khac, d.Giay, d.DienTu, d.ChuaVaoKho, d.ChoHuy, d.SoTo];
        static object?[] Nam(object nam, TK.Dem d) => [nam, d.Tong, d.VinhVien, d.CoThoiHan, d.Khac];
        Trang("Theo đơn vị", "Hồ sơ lưu trữ đang quản lý theo đơn vị", ["Mã", "Đơn vị", "Tổng", "Vĩnh viễn", "Có thời hạn", "Khác", "Giấy", "Điện tử", "Chưa vào kho", "Chờ tiêu hủy", "Số tờ/trang"],
            sl.TheoDv.Select(d => Dv(d.Ma, d.Ten, d)).Append(Dv("", "Cộng", sl.TongDv)));
        Trang("Theo năm", "Hồ sơ lưu trữ đang quản lý theo năm kết thúc", ["Năm kết thúc", "Tổng", "Vĩnh viễn", "Có thời hạn", "Khác"],
            sl.TheoNam.Select(d => Nam(d.NamKetThuc is null or 0 ? "Chưa rõ" : d.NamKetThuc, d)).Append(Nam("Cộng", sl.TongNam)));
        if (sl.Kho is not null)
            Trang("Kho", "Sức chứa kho", ["Mã kho", "Tên kho", "Hộp đang dùng", "Sức chứa (hộp)", "Tỷ lệ %", "Hồ sơ trong kho"], sl.Kho.Select(k => new object?[] { k.Kho.Ma, k.Kho.Ten, k.SoHop, k.SucChua, k.TyLe, k.SoHoSo }));
        var (ky, ht) = (sl.Ky, sl.HienTai);
        Trang("Trong kỳ", $"Hoạt động từ {sl.Tu:dd/MM/yyyy} đến {sl.Den:dd/MM/yyyy}", ["Chỉ tiêu", "Số liệu"],
        [
            ["Hồ sơ lưu trữ tiếp nhận nộp lưu", ky.TiepNhan], ["Hồ sơ nhập kho", ky.NhapKho], ["Hồ sơ nhập từ dữ liệu cũ", ky.DuLieuCu], ["Phiếu khai thác đã giao tài liệu", ky.KhaiThacPhieu],
            ["  trong đó người ngoài Agribank", ky.KhaiThacNgoai], .. ky.KhaiThac.Select(k => new object?[] { $"  {k.HinhThuc}: số phiếu / số lượng", k.SoPhieu, k.SoLuong }),
            ["Đợt xét hủy đã hủy xong", ky.DotHuy], ["Hồ sơ đã tiêu hủy", ky.DaHuy], ["Đợt kiểm kê hoàn tất", ky.DotKiemKe],
            ["  Kiểm kê: thiếu (không kể đang mượn) / hư hỏng / thừa", ky.KkThieu, ky.KkHuHong, ky.KkThua], .. ky.DieuChuyen.Select(k => new object?[] { $"Điều chuyển {k.Loai}: số đợt / số hồ sơ", k.SoDot, k.SoHoSo }),
            [], ["Tại thời điểm lấy số liệu"], ["Hồ sơ đã hết thời hạn, chưa đưa vào đợt xét hủy", ht.HetHanChuaXet], ["Phiếu khai thác quá hạn trả", ht.QuaHanTra],
        ]);
        return BangExcel.Luu(wb);
    }
}
