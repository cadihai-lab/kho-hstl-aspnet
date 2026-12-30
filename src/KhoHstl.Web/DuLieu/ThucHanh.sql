-- Kho thử của chế độ Thực hành: mỗi người một schema thuc_hanh_<id> chứa bản sao dữ liệu, xóa khi kết thúc. Tài khoản chạy web không có
-- quyền tạo bảng; nó chỉ gọi được ba thủ tục dưới đây, các thủ tục chạy với quyền chủ CSDL và chỉ nhận mã người dùng (số).

GO
CREATE OR ALTER PROCEDURE dbo.thuc_hanh_xoa @id bigint WITH EXECUTE AS OWNER AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @s sysname = CONCAT(N'thuc_hanh_', @id), @sql nvarchar(max) = N'';
    IF @id <= 0 OR SCHEMA_ID(@s) IS NULL RETURN;
    SELECT @sql += N'DROP TABLE ' + QUOTENAME(@s) + N'.' + QUOTENAME(name) + N';' FROM sys.tables WHERE schema_id = SCHEMA_ID(@s);
    SET @sql += N'DROP SCHEMA ' + QUOTENAME(@s) + N';';
    EXEC sp_executesql @sql;
END
GO
CREATE OR ALTER PROCEDURE dbo.thuc_hanh_tao @id bigint WITH EXECUTE AS OWNER AS
BEGIN
    SET NOCOUNT ON;
    IF @id <= 0 THROW 50001, N'Mã người dùng không hợp lệ', 1;
    EXEC dbo.thuc_hanh_xoa @id;
    DECLARE @s nvarchar(200) = QUOTENAME(CONCAT(N'thuc_hanh_', @id)), @sql nvarchar(max);
    SET @sql = N'CREATE SCHEMA ' + @s + N' AUTHORIZATION dbo';
    EXEC sp_executesql @sql;
    -- Không sao: phiên đăng nhập, bảng của chính chế độ thực hành. Nhật ký: chỉ sao cấu trúc, kho thử có nhật ký riêng.
    DECLARE @bang TABLE (id int PRIMARY KEY, ten nvarchar(200));
    INSERT @bang SELECT object_id, QUOTENAME(name) FROM sys.tables
        WHERE schema_id = SCHEMA_ID(N'dbo') AND name NOT IN (N'phien_dang_nhap', N'thuc_hanh_thuchanhphien', N'__EFMigrationsHistory');
    SET @sql = N'';
    SELECT @sql += N'SELECT ' + IIF(ten = N'[nhat_ky_nhatkyhethong]', N'TOP 0 ', N'') + N'* INTO ' + @s + N'.' + ten + N' FROM dbo.' + ten + N';' FROM @bang;
    EXEC sp_executesql @sql;
    -- Khóa chính, chỉ mục như bảng thật.
    SET @sql = N'';
    SELECT @sql += N'CREATE ' + IIF(i.is_unique = 1, N'UNIQUE ', N'') + IIF(i.type = 1, N'CLUSTERED ', N'') + N'INDEX ' + QUOTENAME(i.name) + N' ON ' + @s + N'.' + b.ten + N' ('
        + STUFF((SELECT N',' + QUOTENAME(c.name) + IIF(k.is_descending_key = 1, N' DESC', N'') FROM sys.index_columns k JOIN sys.columns c ON c.object_id = k.object_id AND c.column_id = k.column_id
                 WHERE k.object_id = i.object_id AND k.index_id = i.index_id AND k.is_included_column = 0 ORDER BY k.key_ordinal FOR XML PATH(''), TYPE).value('.', 'nvarchar(max)'), 1, 1, N'') + N')'
        + ISNULL(N' WHERE ' + i.filter_definition, N'') + N';'
        FROM @bang b JOIN sys.indexes i ON i.object_id = b.id WHERE i.type IN (1, 2) ORDER BY i.type;
    EXEC sp_executesql @sql;
    -- Không ai đăng nhập được bằng kho thử, mật khẩu thật không mang theo. Người giả có mã từ 9.000.001, cao hơn mọi mã thật.
    SET @sql = N'UPDATE ' + @s + N'.[tai_khoan_nguoidung] SET password = N''!'' + CONVERT(nvarchar(36), NEWID()), bat_buoc_doi_mat_khau = 0, so_lan_dang_nhap_sai = 0, khoa_den = NULL;'
        + N'DBCC CHECKIDENT (N''' + @s + N'.[tai_khoan_nguoidung]'', RESEED, 9000000) WITH NO_INFOMSGS;';
    EXEC sp_executesql @sql;
END
GO
CREATE OR ALTER PROCEDURE dbo.thuc_hanh_ds WITH EXECUTE AS OWNER AS
    SELECT CAST(SUBSTRING(name, 11, 19) AS bigint) AS Value FROM sys.schemas WHERE name LIKE N'thuc[_]hanh[_][0-9]%' AND SUBSTRING(name, 11, 100) NOT LIKE N'%[^0-9]%';
