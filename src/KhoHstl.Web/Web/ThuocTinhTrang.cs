using KhoHstl.GiaoDien;
using Microsoft.AspNetCore.Mvc.Routing;

namespace KhoHstl.Web;

/// <summary>Khai báo một trang: tên trang trong bảng đường dẫn (duong_dan.json) và điều kiện vào.</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class TrangAttribute(string ten) : Attribute, IRouteTemplateProvider
{
    public string Ten => ten;
    /// <summary>Người chưa đăng nhập cũng vào được (trang tự kiểm tra thêm).</summary>
    public bool Khach { get; init; }
    /// <summary>Chỉ nhận thao tác gửi biểu mẫu (POST).</summary>
    public bool ChiGui { get; init; }
    /// <summary>Hỏi đăng nhập trước khi báo sai cách gọi (như bản cũ).</summary>
    public bool DangNhapTruoc { get; init; }
    public string? Template => DuongDan.MauRoute(ten);
    public int? Order => null;
    public string? Name => null;
}

/// <summary>Bắt buộc có quyền này (ở bất kỳ phạm vi nào); trang tự kiểm tra tiếp phạm vi đơn vị.</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class QuyenAttribute(string ma) : Attribute
{
    public string Ma => ma;
}

/// <summary>Không có dữ liệu cần tìm: trả trang 404.</summary>
public sealed class KhongTimThay() : Exception("Không tìm thấy");
