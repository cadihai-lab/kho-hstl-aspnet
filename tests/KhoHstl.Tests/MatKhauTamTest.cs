using KhoHstl.DuLieu;
using KhoHstl.GiaoDien;
using KhoHstl.NghiepVu;
using KhoHstl.Trang;

namespace KhoHstl.Tests;

/// <summary>Chi nhánh yêu cầu 30/12/2026: mật khẩu tạm của mọi tài khoản là 1, vào rồi đổi.</summary>
public class MatKhauTamTest
{
    private static BieuMatKhauTam Gui(string a, string b) =>
        new(new NguoiDung { Username = "an" }, new DuLieuGui(new Dictionary<string, Microsoft.Extensions.Primitives.StringValues> { ["mat_khau"] = a, ["nhap_lai"] = b }));

    [Fact] public void Bo_trong_thi_mat_khau_tam_la_1() { var f = Gui("", ""); Assert.True(f.HopLe()); Assert.Equal("1", f.MatKhauMoi); }
    [Fact] public void Go_1_cung_duoc() { var f = Gui("1", "1"); Assert.True(f.HopLe()); Assert.Equal("1", f.MatKhauMoi); }
    [Fact] public void Go_mat_khau_khac_van_theo_quy_tac() => Assert.False(Gui("12", "12").HopLe());
    [Fact] public void Hai_o_khac_nhau_thi_bao_loi() => Assert.False(Gui("1", "").HopLe());

    [Fact]
    public void Nguoi_dung_khong_duoc_doi_sang_lai_1()
    {
        var nd = new NguoiDung { Username = "an", Password = MatKhau.TaoBam("1", 1000) };
        var f = new BieuDoiMatKhau(nd, new DuLieuGui(new Dictionary<string, Microsoft.Extensions.Primitives.StringValues> { ["old_password"] = "1", ["new_password1"] = "1", ["new_password2"] = "1" }));
        Assert.False(f.HopLe());
        Assert.True(f.CoLoi("new_password2"));
        Assert.False(f.CoLoi("old_password"));
    }
}
