# Thiết kế: chuyển hệ thống quản lý kho HSTL sang ASP.NET Core

Bản thiết kế đầy đủ đã được chi nhánh duyệt ngày 30/12/2026: https://claude.ai/artifact/UubBbCMST6UUbnnMDag58S

Quyết định sau khi duyệt (30/12/2026):
- Bộ cài kèm sẵn SQL Server 2025 Express, bấm một lần là cài hết, không cần Internet.
- Làm hết các phần, không dừng xin duyệt từng chặng. Mốc đối chiếu: bản Django mới nhất, commit 46d313a.
- Trang HTML dùng lại nguyên các mẫu của bản cũ, qua bộ dựng trang nhỏ viết bằng C# (`GiaoDien/BoDungTrang`), thay vì
  chép tay 137 mẫu sang Razor. Lý do: giữ đúng từng trang và so được HTML hai bản với nhau; sửa ở bản cũ chép sang được.
