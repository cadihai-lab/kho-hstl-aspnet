# Thiết kế: chuyển hệ thống quản lý kho HSTL sang ASP.NET Core

Bản thiết kế đầy đủ đã được chi nhánh duyệt ngày 30/12/2026: https://claude.ai/artifact/UubBbCMST6UUbnnMDag58S

Quyết định sau khi duyệt (30/12/2026):
- Bộ cài kèm sẵn SQL Server 2025 Express, bấm một lần là cài hết, không cần Internet.
- Làm hết các phần, không dừng xin duyệt từng chặng. Mốc đối chiếu: bản Django mới nhất, commit 46d313a.
- Trang HTML dùng lại nguyên các mẫu của bản cũ, qua bộ dựng trang nhỏ viết bằng C# (`GiaoDien/BoDungTrang`), thay vì
  chép tay 137 mẫu sang Razor. Lý do: giữ đúng từng trang và so được HTML hai bản với nhau; sửa ở bản cũ chép sang được.

Yêu cầu thêm của chi nhánh (30/12/2026, 14:26 và 14:27), chỉ làm ở bản ASP.NET Core:
- Mọi mẫu in tải được tệp Word (.docx) sửa được. Tệp Word dựng từ chính trang in nên nội dung luôn khớp.
- In gáy hồ sơ (rộng tối đa 5 cm) và gáy hộp (rộng tối đa 10 cm), nhiều cái trên khổ A4, có mã QR. QR chứa đúng mã
  hồ sơ, mã hộp như các nhãn hiện có, để trang quét QR và kiểm kê đọc được ngay.
- Mật khẩu tạm của mọi tài khoản là "1" (kể cả quản trị, kể cả tài khoản chuyển từ bản cũ, tạo mới, đặt lại). Lần đăng
  nhập đầu bắt buộc đổi; mật khẩu mới vẫn theo quy tắc hiện có (từ 10 ký tự).
