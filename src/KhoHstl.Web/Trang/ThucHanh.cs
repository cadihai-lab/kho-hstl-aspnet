using KhoHstl.NghiepVu;
using KhoHstl.Web;
using Microsoft.AspNetCore.Mvc;
using HD = KhoHstl.DuLieu.NhatKyHeThong.CacHanhDong;

namespace KhoHstl.Trang;

/// <summary>Bắt đầu, kết thúc thực hành trên kho thử. Hai trang này luôn chạy ở kho thật (xem BoLocYeuCau).</summary>
public sealed class ThucHanhTrang : TrangHoSoChung
{
    [Trang("thuc_hanh_bat_dau", ChiGui = true, DangNhapTruoc = true)]
    public IActionResult BatDau([FromRoute] string ma)
    {
        if (!TinhHuong.DS.TryGetValue(ma, out var kb))
        {
            BaoLoi("Chưa có tình huống thực hành này.");
            return Chuyen("trang_chu");
        }
        var (nd, ten) = (Nd, "");
        if (!Thu(() => ten = KhoThu.BatDau(Db, nd, ma))) return Chuyen("trang_chu");
        Db.NguCanh.NguoiDung = nd;
        Yc.Phien.Dat(BoLocYeuCau.KHOA_THUC_HANH, new Dictionary<string, string> { ["ma"] = ma, ["schema"] = ten });
        Ghi(HD.THUC_HANH, "thuc_hanh", ma, $"Bắt đầu thực hành tình huống {ma} trên kho thử");
        return Chuyen(kb.Trang);
    }

    [Trang("thuc_hanh_ket_thuc", ChiGui = true, DangNhapTruoc = true)]
    public IActionResult KetThuc()
    {
        var tt = Yc.Phien.Doc<Dictionary<string, string>>(BoLocYeuCau.KHOA_THUC_HANH);
        Yc.Phien.Xoa(BoLocYeuCau.KHOA_THUC_HANH);
        KhoThu.XoaKho(Db, Nd.Id);
        if (tt is not null) Ghi(HD.THUC_HANH, "thuc_hanh", tt.GetValueOrDefault("ma", ""), "Kết thúc thực hành, đã xóa kho thử");
        BaoXong("Đã kết thúc thực hành. Dữ liệu thử đã được xóa, kho thật không bị thay đổi.");
        return Chuyen("trang_chu");
    }
}
