using KhoHstl.DuLieu;
using KhoHstl.GiaoDien;
using KhoHstl.Web;
using Microsoft.AspNetCore.Mvc;
using XDL = KhoHstl.NghiepVu.XoaDuLieu;

namespace KhoHstl.Trang;

public sealed class XoaDuLieuTrang : TrangWeb
{
    private const int MOI_LAN = 100;

    /// <summary>Trang của quản trị: mọi loại dữ liệu trong phạm vi được giao, tìm và chọn nhiều dòng để xóa.</summary>
    [Trang("xoa_quan_tri"), Quyen(XDL.XOA_TAT_CA)]
    public IActionResult QuanTri()
    {
        var ma = Get.Lay("loai", "") is { } l && XDL.LOAI.ContainsKey(l) ? l : "danh-muc";
        var lx = XDL.LOAI[ma];
        var q = LayGet("q");
        if (q.Length > 100) q = q[..100];
        var trang = new TrangDs<IThucThe>(XDL.TrongPhamViQuanTri(Db, Nd, lx, q), 50, Get.Lay("trang"));
        return Ve("xoa_du_lieu/quan_tri.html", new()
        {
            ["ds_loai"] = XDL.LOAI.Select(x => (x.Key, x.Value.Ten)).ToList(), ["loai"] = ma, ["lx"] = lx, ["trang"] = trang, ["q"] = q,
            ["dong"] = trang.ObjectList.Select(o => Dong(lx, o)).ToList(), ["tham_so"] = ThamSo.Noi([("loai", ma), ("q", q)]),
        });
    }

    private static Tui Dong(XDL.Loai lx, IThucThe o) => new() { ["o"] = o, ["ten"] = XDL.TenHienThi(o), ["tt"] = XDL.TrangThaiChu(o), ["nhap"] = lx.ChuaDuyet(o) };

    /// <summary>Mở trang (?id=..&amp;id=..): nêu rõ sẽ mất gì. Gửi biểu mẫu: xóa. Quyền kiểm tra theo từng dòng, cả hai lần.</summary>
    [Trang("xoa_xac_nhan")]
    public IActionResult XacNhan([FromRoute] string loai)
    {
        if (!XDL.LOAI.TryGetValue(loai, out var lx)) throw new KhongTimThay();
        var nguon = LaGui ? Post : Get;
        var ids = KhoTrang.DsId(nguon, int.MaxValue).ToHashSet();
        var ve = nguon.Lay("ve", "");
        if (!Url.IsLocalUrl(ve)) ve = Url_(lx.TrangDs);
        if (ids.Count is 0 or > MOI_LAN)
        {
            BaoLoi(ids.Count == 0 ? "Chọn ít nhất một dòng để xóa." : $"Mỗi lần xóa tối đa {MOI_LAN} dòng.");
            return Den(ve);
        }
        var ds = lx.Con(Db, ids: ids).ToList().OrderBy(XDL.Id).ToList();
        if (ds.Count == 0)
        {
            BaoLoi("Dữ liệu đã được xóa hoặc không còn tồn tại.");
            return Den(ve);
        }
        if (ds.Exists(o => !XDL.DuocXoa(Db, Nd, lx, o))) return TuChoi($"Không được xóa {lx.Ten.ToLowerInvariant()} này: đã được phê duyệt hoặc ngoài phạm vi của bạn");
        List<string> loi = [];
        if (LaGui)
            try
            {
                var n = XDL.Xoa(Db, loai, ids, Nd, Post.Lay("ly_do", ""));
                BaoXong($"Đã xóa {n} mục: {lx.Ten.ToLowerInvariant()}.");
                return Den(ve);
            }
            catch (LoiNghiepVu e) { loi = [.. e.CacLoi]; }
        var dong = ds.Select(o =>
        {
            var d = Dong(lx, o);
            (d["he_qua"], d["chan"]) = (lx.HeQua(Db, o), lx.Chan(Db, o));
            return d;
        }).ToList();
        return Ve("xoa_du_lieu/xac_nhan.html", new()
        {
            ["lx"] = lx, ["loai"] = loai, ["dong"] = dong, ["ve"] = ve, ["loi"] = loi, ["can_ly_do"] = dong.Exists(d => d["nhap"] is false),
            ["bi_chan"] = dong.Exists(d => d["chan"] is not null), ["ly_do"] = Post.Lay("ly_do", ""),
        });
    }
}
