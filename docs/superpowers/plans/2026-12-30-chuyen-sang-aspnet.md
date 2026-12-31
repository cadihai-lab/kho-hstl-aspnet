# Chuyển sang ASP.NET Core: kế hoạch thực hiện

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans. Steps use checkbox (`- [ ]`) syntax.

**Goal:** Ứng dụng ASP.NET Core + SQL Server hoạt động như bản Django (commit 46d313a), cài một lần bấm trên Windows Server 2019.

**Architecture:** Một ứng dụng web `src/KhoHstl.Web` (.NET 10, controller, EF Core có lazy loading). Bảng và cột CSDL trùng tên
bản cũ. Mẫu HTML của bản cũ chép nguyên vào `src/KhoHstl.Web/Mau`, dựng bằng `BoDungTrang`. Đối chiếu bằng cách chạy hai
bản trên cùng dữ liệu giả rồi so HTML.

**Tech Stack:** .NET 10, EF Core 10 SqlServer + Proxies, ClosedXML, ExcelDataReader, QRCoder, xUnit, SQL Server 2025 Express.

**Spec:** docs/superpowers/specs/2026-12-30-chuyen-sang-aspnet.md

## Global Constraints
- Không có dữ liệu khách hàng thật trong kho mã, kiểm thử hay ảnh chụp.
- Không sửa kho mã Django. Không tự đặt số văn bản, thời hạn, quy trình.
- Đường dẫn, thông báo, quyền, nhật ký giữ nguyên như bản cũ. Tiếng Việt có dấu.
- Mật khẩu `pbkdf2_sha256$...` dùng tiếp được; băm nhật ký trùng từng byte với bản cũ.
- Mỗi yêu cầu web chạy trong một giao dịch, lỗi thì hoàn tác hết.
- Chạy trên Windows Server 2019 x64 không có Internet; tài khoản chạy web không sửa được cấu trúc CSDL và nhật ký.

## Review Focus
- Gõ ký tự đặc biệt của LIKE (`%`, `_`, `[`) vào ô tìm: tìm đúng ký tự đó.
- Hai người ghi cùng lúc: chuỗi băm nhật ký không rẽ nhánh, số hồ sơ không trùng.
- Trang mở quá 30 phút rồi mới gửi: báo rõ, không trang trắng.
- Chữ trong mẫu HTML luôn được thoát; người dùng không chèn được mã.
- Đường dẫn `next` ra trang ngoài bị bỏ qua.

## Các chặng
- [x] **1 Nền**: mô hình 38 bảng, trigger, bộ dựng trang, biểu mẫu, đăng nhập, phân quyền, nhật ký, tra cứu và chi tiết hồ sơ.
  Kiểm: `dotnet test`; các ca của `test_nen_tang` (đăng nhập, nhật ký, phạm vi) và `test_tim_kiem` chuyển sang C#.
- [x] **2 Chuyển dữ liệu**: lệnh `chuyen-du-lieu` PostgreSQL → SQL Server giữ id; công cụ so trang hai bản.
  Kiểm: đếm dòng từng bảng bằng nhau, chuỗi băm nhật ký cũ hợp lệ khi kiểm bằng bản mới.
- [x] **3 Bộ cài**: CAI_DAT.bat cài SQL Server Express, .NET, IIS, CSDL, chứng chỉ; kiểm trên Windows sạch ở GitHub Actions; đo tải 100 người.
- [x] **4 Tổng quan, người dùng, vai trò, đơn vị, nhật ký, danh mục, kho và sổ kho**
- [x] **5 Hồ sơ**: lập, nộp lưu, nhập kho, mẫu M01–M10, nhập Excel, phần không đăng nhập
- [x] **6 Khai thác** (M12–M15), **thời hạn, xét hủy** (M16–M18), **kiểm kê, điều chuyển, xóa dữ liệu**
- [x] **7 Thống kê, trợ lý, hướng dẫn, thực hành, sao lưu**
- [x] **8 So toàn bộ trang theo từng vai trò, rà soát mã, bộ cài cuối**

Mỗi chặng: viết kiểm thử (chuyển từ bản cũ) → chạy thấy hỏng → viết mã → chạy đạt → so trang → commit.
