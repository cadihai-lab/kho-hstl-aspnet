using System.Text.RegularExpressions;
using KhoHstl.GiaoDien;
using Microsoft.EntityFrameworkCore;

namespace KhoHstl.DuLieu;

/// <summary>Cơ cấu: Agribank CN Khánh Hòa là đơn vị chung, dưới có Hội sở và các chi nhánh loại II. Hội sở không phải một chi
/// nhánh riêng: phông, mẫu biểu, phân quyền của Hội sở vẫn đứng tên Agribank CN Khánh Hòa. Không xóa đơn vị.</summary>
public partial class DonVi : ICoKiemTra
{
    public override string ToString() => $"{Ma} - {Ten}";

    /// <summary>Tên ghi ở đầu mẫu biểu: bỏ chữ "Agribank" đứng đầu vì hai dòng trên đã ghi đủ tên Ngân hàng.</summary>
    public static string TenInMau(string? ten) => ChuAgribank().Replace(ten ?? "", "");

    [GeneratedRegex(@"^\s*agribank\s+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ChuAgribank();

    /// <summary>Tên ghi ở dòng "TÊN ĐƠN VỊ" của mẫu biểu QT 2719: chi nhánh chứa đơn vị này, không có thì đơn vị cấp cao nhất.</summary>
    public string TenTrenMau
    {
        get
        {
            var daQua = new HashSet<long>();
            for (var dv = this; dv is not null && daQua.Add(dv.Id); dv = dv.DonViCha)
                if (dv.Loai == CacLoai.CHI_NHANH || dv.DonViChaId is null) return TenInMau(dv.Ten);
            return TenInMau(Ten);
        }
    }

    /// <summary>Tên phòng ghi dưới tên chi nhánh ở đầu mẫu biểu; để trống nếu đơn vị là chi nhánh.</summary>
    public string TenPhongTrenMau => Loai == CacLoai.CHI_NHANH ? "" : Ten;

    public string TenLoai => Loai == CacLoai.CHI_NHANH && DonViChaId is not null ? "Chi nhánh loại II" : LoaiHienThi;

    /// <summary>Id của mọi đơn vị cấp dưới (không gồm chính nó).</summary>
    public HashSet<long> DsIdHauDue(KhoDb db) => Xuong(db, false);

    /// <summary>Id khi lọc, thống kê: chi nhánh hoặc Hội sở lấy cả đơn vị bên dưới, phòng thì chỉ phòng đó. Nơi gọi phải tự
    /// giới hạn theo phân quyền.</summary>
    public HashSet<long> DsIdLoc(KhoDb db)
    {
        HashSet<long> ds = Loai is CacLoai.CHI_NHANH or CacLoai.HOI_SO ? DsIdHauDue(db) : [];
        ds.Add(Id);
        return ds;
    }

    /// <summary>Như DsIdLoc, nhận id từ đường dẫn; id không có thật thì tập rỗng.</summary>
    public static HashSet<long> DsIdLocTheoId(KhoDb db, long id) => db.DonVi.Find(id)?.DsIdLoc(db) ?? [];

    /// <summary>Chi nhánh chứa đơn vị này (chính nó nếu là chi nhánh); không có thì đơn vị cấp cao nhất.</summary>
    public DonVi ChiNhanh()
    {
        var dv = this;
        var daQua = new HashSet<long>();
        while (dv.Loai != CacLoai.CHI_NHANH && dv.DonViCha is { } cha && daQua.Add(dv.Id)) dv = cha;
        return dv;
    }

    /// <summary>Id thuộc riêng chi nhánh này: chính nó và cấp dưới, không gồm chi nhánh cấp dưới.</summary>
    public HashSet<long> DsIdCuaChiNhanh(KhoDb db)
    {
        var ds = Xuong(db, true);
        ds.Add(Id);
        return ds;
    }

    private HashSet<long> Xuong(KhoDb db, bool dungOChiNhanh)
    {
        var ra = new HashSet<long>();
        for (List<long> xet = [Id]; xet.Count > 0;)
        {
            var q = db.DonVi.Where(d => d.DonViChaId != null && xet.Contains(d.DonViChaId.Value));
            if (dungOChiNhanh) q = q.Where(d => d.Loai != CacLoai.CHI_NHANH);
            xet = [.. q.Select(d => d.Id).ToList().Where(ra.Add)];
        }
        return ra;
    }

    public void KiemTra(KhoDb db)
    {
        Ma = Ma.Trim().ToUpperInvariant();
        static LoiNghiepVu Loi(string o, string s) => new(s) { TheoO = { [o] = s } };
        if (Id != 0 && DonViChaId is { } idCha && (idCha == Id || DsIdHauDue(db).Contains(idCha)))
            throw Loi("don_vi_cha", "Không được chọn chính đơn vị này hoặc đơn vị cấp dưới làm cấp trên.");
        var cha = DonViChaId is { } i ? db.DonVi.Find(i) : null;
        if (Loai == CacLoai.HOI_SO)
        {
            if (cha?.Loai != CacLoai.CHI_NHANH) throw Loi("don_vi_cha", "Hội sở phải trực thuộc một chi nhánh.");
            if (db.DonVi.Any(d => d.Loai == CacLoai.HOI_SO && d.DonViChaId == cha.Id && d.Id != Id)) throw Loi("loai", $"{cha.Ten} đã có Hội sở.");
        }
        if (Loai == CacLoai.CHI_NHANH && cha is not null && cha.Loai != CacLoai.CHI_NHANH)
            throw Loi("don_vi_cha", "Chi nhánh phải trực thuộc chi nhánh cấp trên, không thuộc Hội sở hay phòng.");
    }
}

public partial class NguoiDung
{
    public override string ToString() => HoTen.Length > 0 ? $"{HoTen} ({Username})" : Username;
    public bool IsAuthenticated => true;
    public bool DangBiTamKhoa => KhoaDen is { } k && k > Gio.BayGio();
}

public partial class Quyen { public override string ToString() => Ten; }
public partial class VaiTro { public override string ToString() => Ten; }

public partial class PhanCong : ICoKiemTra
{
    public override string ToString() => $"{NguoiDung.Username}: {VaiTro.Ten} ({DonViPhamVi?.Ma ?? "toàn chi nhánh"})";

    public bool ConHieuLuc => ThoiDiemKetThuc is null && TuNgay <= Gio.HomNay() && (DenNgay is null || Gio.HomNay() <= DenNgay);

    public void KiemTra(KhoDb db)
    {
        if (DenNgay < TuNgay) throw new LoiNghiepVu("Ngày kết thúc phải sau hoặc bằng ngày bắt đầu.") { TheoO = { ["den_ngay"] = "Ngày kết thúc phải sau hoặc bằng ngày bắt đầu." } };
    }
}
