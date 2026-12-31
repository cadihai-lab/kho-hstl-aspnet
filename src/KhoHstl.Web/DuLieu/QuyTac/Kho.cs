using KhoHstl.GiaoDien;
using Microsoft.EntityFrameworkCore;

namespace KhoHstl.DuLieu;

public partial class ViTri : ICoKiemTra
{
    public override string ToString() => $"{LoaiHienThi} {Ten} ({Ma})";

    /// <summary>Các cấp trên, từ gần tới xa.</summary>
    public List<ViTri> DsToTien()
    {
        var (ds, daQua) = (new List<ViTri>(), new HashSet<long>());
        for (var n = ViTriCha; n is not null && daQua.Add(n.Id); n = n.ViTriCha) ds.Add(n);
        return ds;
    }

    public HashSet<long> DsIdHauDue(KhoDb db)
    {
        var ra = new HashSet<long>();
        for (List<long> xet = [Id]; xet.Count > 0;)
            xet = [.. db.ViTri.Where(v => v.ViTriChaId != null && xet.Contains(v.ViTriChaId.Value)).Select(v => v.Id).ToList().Where(ra.Add)];
        return ra;
    }

    /// <summary>Chính vị trí này và mọi cấp dưới.</summary>
    public HashSet<long> DsIdCaNhanh(KhoDb db) { var ds = DsIdHauDue(db); ds.Add(Id); return ds; }

    /// <summary>Tên trong danh sách con: bỏ phần " - K01 - D01" thừa, không kèm mã.</summary>
    public string TenNgan => Ten.Split(" - ")[0].Trim() is { Length: > 0 } t ? t : Ten;
    public string DuongDan => string.Join(" › ", DsToTien().AsEnumerable().Reverse().Append(this).Select(v => v.Ten));
    /// <summary>Đã vẽ sơ đồ mặt bằng (chỉ ở cấp kho).</summary>
    public bool CoSoDo => SoDo is not (null or "" or "{}" or "null");
    public int SoHop(KhoDb db) { var ids = DsIdCaNhanh(db); return db.Hop.Count(h => h.ConSuDung && ids.Contains(h.ViTriId)); }
    [System.ComponentModel.DataAnnotations.Schema.NotMapped] public ViTri KhoGoc => Kho ?? this;

    public void KiemTra(KhoDb db)
    {
        static LoiNghiepVu Loi(string o, string s) => new(s) { TheoO = { [o] = s } };
        Ma = Ma.Trim().ToUpperInvariant();
        if (db.ViTri.Any(v => v.Ma.ToUpper() == Ma && v.Id != Id)) throw Loi("ma", "Mã vị trí đã tồn tại.");
        if (Loai == CacLoai.KHO)
        {
            if (ViTriChaId is not null) throw Loi("vi_tri_cha", "Kho là cấp cao nhất, không thuộc vị trí nào.");
        }
        else
        {
            if (ViTriChaId is null) throw Loi("vi_tri_cha", "Phải chọn vị trí cấp trên.");
            if (DonViQuanLyId is not null || TenPhong.Length > 0) throw new LoiNghiepVu("Đơn vị quản lý và tên phông chỉ nhập ở cấp Kho.");
            if (Id != 0 && (ViTriChaId == Id || DsIdHauDue(db).Contains(ViTriChaId.Value))) throw Loi("vi_tri_cha", "Không thể đặt vị trí vào chính nó hoặc cấp dưới của nó.");
            if (!db.ViTri.Find(ViTriChaId)!.ConSuDung && ConSuDung) throw Loi("vi_tri_cha", "Vị trí cấp trên đã ngừng sử dụng.");
        }
        if (SucChuaHop is { } s && Id != 0 && SoHop(db) is var co && s < co) throw Loi("suc_chua_hop", $"Đang có {co} hộp, sức chứa không được nhỏ hơn.");
    }

    /// <summary>Lưu vị trí, tính lại kho gốc cho nó và mọi cấp dưới.</summary>
    public void Luu(KhoDb db) => db.TronVen(() =>
    {
        ViTriCha = ViTriChaId is { } cha ? db.ViTri.Find(cha) : null;
        var toTien = DsToTien();
        KhoId = toTien.Count > 0 ? toTien[^1].Id : null;
        if (db.Entry(this).State == EntityState.Detached) db.Add(this);
        db.SaveChanges();
        var ids = DsIdHauDue(db);
        var kho = KhoId ?? Id;
        if (ids.Count > 0) db.ViTri.Where(v => ids.Contains(v.Id)).ExecuteUpdate(s => s.SetProperty(v => v.KhoId, kho));
    });
}

public partial class Hop : ICoKiemTra
{
    public override string ToString() => $"{LoaiHienThi} số {Ma}";

    public void KiemTra(KhoDb db)
    {
        Ma = Ma.Trim().ToUpperInvariant();
        if (db.Hop.Any(h => h.Ma.ToUpper() == Ma && h.Id != Id)) throw new LoiNghiepVu("Số hộp/cặp/bìa đã tồn tại.") { TheoO = { ["ma"] = "Số hộp/cặp/bìa đã tồn tại." } };
    }
}

public partial class SoRaVaoKho : ICoKiemTra
{
    /// <summary>Mã QR mở trang đối chiếu, chỉ gán khi in sổ.</summary>
    [System.ComponentModel.DataAnnotations.Schema.NotMapped] public AnToan? Qr { get; set; }

    public void KiemTra(KhoDb db)
    {
        if (KhoId != 0 && db.ViTri.Find(KhoId)?.Loai != ViTri.CacLoai.KHO) throw new LoiNghiepVu("Chọn kho.") { TheoO = { ["kho"] = "Chọn kho." } };
        if (GioRa < GioVao) throw new LoiNghiepVu("Giờ ra trước giờ vào.") { TheoO = { ["gio_ra"] = "Giờ ra trước giờ vào." } };
    }
}

public partial class SoBanGiaoChiaKhoa : ICoKiemTra
{
    [System.ComponentModel.DataAnnotations.Schema.NotMapped] public AnToan? Qr { get; set; }

    public void KiemTra(KhoDb db)
    {
        static LoiNghiepVu Loi(string o, string s) => new(s) { TheoO = { [o] = s } };
        if (KhoId != 0 && db.ViTri.Find(KhoId)?.Loai != ViTri.CacLoai.KHO) throw Loi("kho", "Chọn kho.");
        if (Loai == CacLoai.DU_PHONG && NguoiGiuDuPhong.Trim() == "") throw Loi("nguoi_giu_du_phong", "Bàn giao chìa khóa dự phòng phải ghi người giữ.");
        if (NguoiNhanId is { } n && n == NguoiGhiId) throw Loi("nguoi_nhan", "Bên nhận phải là người khác người ghi sổ.");
    }
}

public partial class BangDanhMuc
{
    public override string ToString() => $"Danh mục theo QĐ {SoQuyetDinh}";
    /// <summary>Số dòng, trang danh sách tự gán.</summary>
    [System.ComponentModel.DataAnnotations.Schema.NotMapped] public int SoDong { get; set; }
    public bool SuaDuoc => TrangThai == CacTrangThai.NHAP;
    /// <summary>Id mọi người đã nhập, sửa: không ai trong số này được tự ghi nhận ban hành.</summary>
    [System.ComponentModel.DataAnnotations.Schema.NotMapped]
    public List<long> DsNguoiDaSua
    {
        get => System.Text.Json.JsonSerializer.Deserialize<List<long>>(NguoiDaSua) ?? [];
        set => NguoiDaSua = System.Text.Json.JsonSerializer.Serialize(value);
    }
}

public partial class NhomHoSo { public override string ToString() => Ten; }

public partial class LoaiHoSo : ICoKiemTra
{
    public override string ToString() => $"{Ma} - {(Ten.Length > 80 ? Ten[..80] : Ten)}";
    public string ThoiHanHienThi => LoaiThoiHan switch { CacLoaiThoiHan.VINH_VIEN => "Vĩnh viễn", CacLoaiThoiHan.SO_NAM => $"{SoNam} năm", _ => ThoiHanNguyenVan };

    public void KiemTra(KhoDb db)
    {
        static LoiNghiepVu Loi(string o, string s) => new(s) { TheoO = { [o] = s } };
        var (lo, hi) = (db.CauHinhChung.THOI_HAN_NAM_TOI_THIEU, db.CauHinhChung.THOI_HAN_NAM_TOI_DA);
        if (LoaiThoiHan == CacLoaiThoiHan.SO_NAM)
        {
            if (SoNam is not { } n || n < lo || n > hi) throw Loi("so_nam", $"Thời hạn có thời hạn phải từ {lo} đến {hi} năm (QĐ 424 Điều 9).");
        }
        else if (SoNam is not null) throw Loi("so_nam", "Chỉ ghi số năm khi loại thời hạn là Số năm.");
        if (NhomId != 0 && BangId != 0 && db.NhomHoSo.Find(NhomId)?.BangId != BangId) throw Loi("nhom", "Nhóm không thuộc danh mục này.");
    }
}
