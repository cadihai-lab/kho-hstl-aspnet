# Kho HSTL, bản ASP.NET Core

Hệ thống quản lý hồ sơ, tài liệu và kho lưu trữ, chạy trên Windows Server 2019 trở lên trong mạng nội bộ không có Internet.
Viết lại từ bản Django `cadihai-lab/quan-ly-kho-hstl` (bản đó giữ nguyên): cùng địa chỉ trang, cùng quyền, cùng dữ liệu.

- ASP.NET Core 10 chạy trong IIS, EF Core 10, SQL Server 2025 Express.
- Thêm so với bản cũ: mọi mẫu in tải được dạng Word, gáy hồ sơ và gáy hộp có mã QR, mật khẩu tạm là 1 và phải đổi khi đăng nhập lần đầu.

## Cài, cập nhật, chuyển dữ liệu
Lấy gói ở trang Releases. Cách làm từng bước: [cai_dat/HUONG_DAN.txt](cai_dat/HUONG_DAN.txt).

| Gói | Dùng khi |
|---|---|
| `KhoHSTL_CaiDat_<số>.zip` | Cài lần đầu: kèm sẵn .NET và SQL Server |
| `KhoHSTL_CapNhat_<số>.zip` | Các lần cập nhật sau, giữ nguyên dữ liệu |
| `KhoHSTL_LayDuLieuCu_<số>.zip` | Chạy trên máy đang có bản cũ để lấy dữ liệu mang sang |

## Mã nguồn
- `src/KhoHstl.Web/Mau`: mẫu trang, chép nguyên từ bản cũ; `GiaoDien`: bộ dựng các mẫu này.
- `Trang`: các trang; `NghiepVu`: quy tắc nghiệp vụ; `DuLieu`: bảng, trigger, thủ tục; `Lenh`: lệnh quản trị; `In`: xuất Word và gáy.
- Đổi cấu trúc bảng: sửa lớp trong `DuLieu` rồi `dotnet ef migrations add <Ten> --project src/KhoHstl.Web`.

## Kiểm thử
- `dotnet test tests/KhoHstl.Tests`. Các phép thử cần SQL Server chỉ chạy khi có biến `KHO_THU_SQL` (chuỗi kết nối quyền quản trị, không ghi tên CSDL).
- `tests/KhoHstl.DoiChieu`: phát lại các yêu cầu đã ghi từ bộ kiểm thử của bản cũ và so trang, tệp, dữ liệu. Bản ghi tạo bằng công cụ trong `tests/doi_chieu`, không nằm trong kho mã.
- GitHub Actions `dong-goi.yml`: đóng gói, cài thật trên máy Windows Server sạch, thử cập nhật, sao lưu, phục hồi, chuyển dữ liệu; đạt hết mới phát hành gói.

Không đưa dữ liệu thật của chi nhánh vào kho mã này.
