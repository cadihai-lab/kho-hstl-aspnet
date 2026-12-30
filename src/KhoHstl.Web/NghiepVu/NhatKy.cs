using System.Security.Cryptography;
using System.Text;
using KhoHstl.DuLieu;
using Microsoft.EntityFrameworkCore;

namespace KhoHstl.NghiepVu;

/// <summary>Ghi và kiểm tra nhật ký hệ thống có chuỗi băm. Cách băm trùng từng byte với bản cũ.</summary>
public static class NhatKy
{
    public static readonly string HashGoc = new('0', 64);

    public static string TinhHash(DateTime thoiGian, long? nguoiDungId, string? tenDangNhap, string? ip, string hanhDong,
        string? doiTuong, string? doiTuongId, string? moTa, object? truoc, object? sau, string hashTruoc)
    {
        var nd = new Dictionary<string, object?>
        {
            ["thoi_gian"] = ChuanHoaJson.IsoPython(thoiGian),
            ["nguoi_dung_id"] = nguoiDungId,
            ["ten_dang_nhap"] = tenDangNhap ?? "",
            ["dia_chi_ip"] = ip,
            ["hanh_dong"] = hanhDong,
            ["doi_tuong"] = doiTuong ?? "",
            ["doi_tuong_id"] = doiTuongId ?? "",
            ["mo_ta"] = moTa ?? "",
            ["du_lieu_truoc"] = truoc,
            ["du_lieu_sau"] = sau,
            ["hash_truoc"] = hashTruoc,
        };
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(ChuanHoaJson.Ghi(nd))));
    }

    /// <summary>Ghi một dòng nhật ký ngay vào CSDL, trong giao dịch hiện tại (hoặc giao dịch riêng nếu chưa có).</summary>
    public static void Ghi(this KhoDb db, string hanhDong, NguoiDung? nguoiDung = null, string tenDangNhap = "", string? ip = null,
        string doiTuong = "", object? doiTuongId = null, string moTa = "", object? truoc = null, object? sau = null)
    {
        if (nguoiDung is not null && tenDangNhap == "") tenDangNhap = nguoiDung.Username;
        ip ??= db.NguCanh.Ip;
        db.TronVen(() =>
        {
            db.Khoa("nhat_ky");
            var thoiGian = Gio.BayGio();
            var (ten, dt, dtId) = (Cat(tenDangNhap, 150), Cat(doiTuong, 100), Cat(doiTuongId?.ToString() ?? "", 64));
            var (jt, js) = (truoc is null ? null : ChuanHoaJson.Ghi(truoc), sau is null ? null : ChuanHoaJson.Ghi(sau));
            var hashTruoc = db.NhatKyHeThong.OrderByDescending(x => x.Id).Select(x => x.Hash).FirstOrDefault() ?? HashGoc;
            var hash = TinhHash(thoiGian, nguoiDung?.Id, ten, ip, hanhDong, dt, dtId, moTa,
                ChuanHoaJson.Doc(jt), ChuanHoaJson.Doc(js), hashTruoc);
            db.Database.ExecuteSql($"""
                INSERT INTO [dbo].[nhat_ky_nhatkyhethong] (thoi_gian, nguoi_dung_id, ten_dang_nhap, dia_chi_ip, hanh_dong, doi_tuong,
                    doi_tuong_id, mo_ta, du_lieu_truoc, du_lieu_sau, hash_truoc, hash)
                VALUES ({thoiGian}, {nguoiDung?.Id}, {ten}, {ip}, {hanhDong}, {dt}, {dtId}, {moTa}, {jt}, {js}, {hashTruoc}, {hash})
                """);
        });
    }

    /// <summary>Cắt chuỗi theo số ký tự (không cắt đôi một ký tự ngoài bảng mã cơ bản).</summary>
    private static string Cat(string s, int n) => s.Length <= n ? s : char.IsHighSurrogate(s[n - 1]) ? s[..(n - 1)] : s[..n];

    /// <summary>Duyệt toàn bộ nhật ký theo thứ tự ghi; trả về (hợp lệ, số dòng, danh sách lỗi).</summary>
    public static (bool HopLe, int SoDong, List<string> Loi) KiemTraChuoi(KhoDb db)
    {
        var loi = new List<string>();
        var hashTruoc = HashGoc;
        var n = 0;
        foreach (var d in db.NhatKyHeThong.AsNoTracking().OrderBy(x => x.Id).AsEnumerable())
        {
            n++;
            if (d.HashTruoc != hashTruoc) loi.Add($"Dòng {d.Id}: không nối đúng với dòng trước (có dòng bị xóa hoặc chèn).");
            var tinhLai = TinhHash(d.ThoiGian, d.NguoiDungId, d.TenDangNhap, d.DiaChiIp, d.HanhDong, d.DoiTuong, d.DoiTuongId,
                d.MoTa, ChuanHoaJson.Doc(d.DuLieuTruoc), ChuanHoaJson.Doc(d.DuLieuSau), d.HashTruoc);
            if (tinhLai != d.Hash) loi.Add($"Dòng {d.Id}: nội dung không khớp mã băm (đã bị sửa).");
            hashTruoc = d.Hash;
        }
        return (loi.Count == 0, n, loi);
    }
}
