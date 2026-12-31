using System.Linq.Expressions;
using KhoHstl.DuLieu;
using KhoHstl.GiaoDien;
using HD = KhoHstl.DuLieu.NhatKyHeThong.CacHanhDong;
using K = KhoHstl.DuLieu.LoaiHoSo.CacLoaiThoiHan;
using TT = KhoHstl.DuLieu.HoSo.CacTrangThai;

namespace KhoHstl.NghiepVu;

/// <summary>
/// Sửa thời hạn bảo quản của hồ sơ đã nộp lưu: từng hồ sơ hoặc theo lô. Thời hạn không do hệ thống tự suy ra: người sửa chọn mục danh mục
/// đang hiệu lực, hoặc ghi "Vĩnh viễn" / "N năm", và bắt buộc ghi căn cứ. Mỗi hồ sơ được sửa ghi một dòng nhật ký.
/// Chi nhánh xác nhận 04/12/2026: cán bộ lưu trữ (quyền tiếp nhận) được sửa mọi thời hạn, kể cả bỏ "Vĩnh viễn".
/// </summary>
public static class ThoiHan
{
    public static readonly string[] TRANG_THAI_SUA_DUOC = [TT.CHO_TIEP_NHAN, TT.DA_NOP_LUU, TT.TRONG_KHO];
    /// <summary>Lô lớn hơn thì chia nhỏ theo bộ lọc (mỗi hồ sơ một dòng nhật ký).</summary>
    public const int TOI_DA_MOT_LO = 5000;
    private static readonly string[] DongRaSoat = ["Chưa có thời hạn", "Chưa gán thời hạn"];

    /// <summary>null nếu sửa được thời hạn; ngược lại là câu giải thích.</summary>
    public static string? LyDoKhongSua(KhoDb db, HoSo h) =>
        !TRANG_THAI_SUA_DUOC.Contains(h.TrangThai) ? $"Hồ sơ đang ở trạng thái '{h.TrangThaiHienThi}'."
        : db.HoSo.Where(x => x.Id == h.Id).DangXetHuy().Any() ? "Hồ sơ đang có trong danh mục của một đợt xét hủy chưa xong; bỏ khỏi danh mục trước."
        : null;

    /// <summary>(sửa được, không sửa được) trên cùng tập hồ sơ.</summary>
    public static (IQueryable<HoSo> Duoc, IQueryable<HoSo> Khong) TachSuaDuoc(KhoDb db, IQueryable<HoSo> q)
    {
        var dangXet = db.HoSo.DangXetHuy();
        return (q.Where(h => TRANG_THAI_SUA_DUOC.Contains(h.TrangThai) && !dangXet.Any(x => x.Id == h.Id)),
                q.Where(h => !TRANG_THAI_SUA_DUOC.Contains(h.TrangThai) || dangXet.Any(x => x.Id == h.Id)));
    }

    /// <summary>Bỏ các dòng "cần rà soát" nói về việc chưa có thời hạn, giữ các dòng khác (vị trí, năm...).</summary>
    public static string BoDongThoiHan(string canRaSoat) => string.Join('\n', canRaSoat.ReplaceLineEndings("\n").Split('\n')
        .Where(d => d.Trim() != "" && !DongRaSoat.Any(x => d.Trim().StartsWith(x, StringComparison.Ordinal))));

    /// <summary>
    /// Ghi thời hạn mới cho các hồ sơ trong một giao dịch; hồ sơ không sửa được thì dừng cả lô. xongRaSoat xóa hết nội dung "cần rà soát";
    /// chiBoRaSoatThoiHan chỉ bỏ các dòng về thời hạn. Trả về số hồ sơ đã đổi.
    /// </summary>
    public static int ApDung(KhoDb db, ICollection<long> dsId, NguoiDung nd, string? canCu, LoaiHoSo? loaiHoSo = null, string? loai = null, int? soNam = null,
        bool xongRaSoat = false, bool chiBoRaSoatThoiHan = false, string moTaLo = "")
    {
        canCu = (canCu ?? "").Trim();
        if (canCu == "") throw new LoiNghiepVu("Phải ghi căn cứ của thời hạn (mục danh mục, bìa hồ sơ, văn bản...).");
        if (dsId.Count == 0) throw new LoiNghiepVu("Chưa chọn hồ sơ nào.");
        if (dsId.Count > TOI_DA_MOT_LO) throw new LoiNghiepVu($"Mỗi lần sửa tối đa {TOI_DA_MOT_LO} hồ sơ; lọc hẹp hơn rồi làm nhiều lần.");
        var (loaiMoi, namMoi, hienThi) = loaiHoSo is not null ? (loaiHoSo.LoaiThoiHan, loaiHoSo.SoNam, loaiHoSo.ThoiHanHienThi)
            : loai == K.VINH_VIEN ? (loai, null, "Vĩnh viễn")
            : loai == K.SO_NAM && soNam is > 0 ? (loai, soNam, $"{soNam} năm")
            : throw new LoiNghiepVu("Chưa chọn thời hạn.");
        return db.TronVen(() =>
        {
            var ds = db.KhoaDong<HoSo>(dsId);
            if (ds.Count != dsId.Distinct().Count()) throw new LoiNghiepVu("Có hồ sơ không còn tồn tại; tải lại trang.");
            var (_, khong) = TachSuaDuoc(db, db.HoSo.Where(h => dsId.Contains(h.Id)));
            if (khong.OrderBy(h => h.Id).FirstOrDefault() is { } hong) throw new LoiNghiepVu($"{hong}: {LyDoKhongSua(db, hong)}");
            static Tui Anh(HoSo h) => new() { ["thoi_han"] = h.ThoiHanHienThi, ["loai_ho_so"] = h.LoaiHoSo?.Ma ?? "", ["can_cu"] = h.ThoiHanCanCu, ["can_ra_soat"] = h.CanRaSoat };
            var canCuGhi = canCu.Length > 300 ? canCu[..300] : canCu;
            var soDoi = 0;
            foreach (var h in ds)
            {
                var truoc = Anh(h);
                var raSoat = xongRaSoat ? "" : chiBoRaSoatThoiHan ? BoDongThoiHan(h.CanRaSoat) : h.CanRaSoat;
                if ((h.ThoiHanLoai, h.ThoiHanSoNam, h.ThoiHanHienThi) == (loaiMoi, namMoi, hienThi) && (loaiHoSo is null || h.LoaiHoSoId == loaiHoSo.Id)
                    && h.ThoiHanCanCu == canCu && raSoat == h.CanRaSoat) continue;
                (h.ThoiHanLoai, h.ThoiHanSoNam, h.ThoiHanHienThi, h.ThoiHanCanCu, h.CanRaSoat) = (loaiMoi, namMoi, hienThi, canCuGhi, raSoat);
                if (loaiHoSo is not null) h.LoaiHoSo = loaiHoSo;
                db.SaveChanges();
                db.Ghi(HD.SUA, nd, doiTuong: "ho_so.HoSo", doiTuongId: h.Id,
                    moTa: $"Sửa thời hạn {h}: {((string)truoc["thoi_han"]! is { Length: > 0 } cu ? cu : "chưa có")} → {hienThi}. Căn cứ: {canCu}" + (moTaLo != "" ? $" ({moTaLo})" : ""),
                    truoc: truoc, sau: Anh(h));
                soDoi++;
            }
            return soDoi;
        });
    }
}
