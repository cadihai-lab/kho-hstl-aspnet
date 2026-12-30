-- Lớp bảo vệ ở CSDL: chặn xóa hồ sơ, chặn sửa nhật ký, khóa danh mục đã ban hành, kể cả khi chạy SQL trực tiếp.
-- Việc xóa có kiểm soát (chức năng Xóa dữ liệu) đặt SESSION_CONTEXT 'cho_xoa' = '1' trong lúc xóa. Nhật ký thì không ai xóa được.
-- Các khối ngăn nhau bằng dòng GO. Chạy lại được nhiều lần.

GO
CREATE OR ALTER TRIGGER chan_ho_so_hoso ON ho_so_hoso AFTER DELETE AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM deleted) OR CAST(SESSION_CONTEXT(N'cho_xoa') AS nvarchar(1)) = N'1' RETURN;
    THROW 50001, N'Bảng ho_so_hoso không cho phép xóa', 1;
END
GO
CREATE OR ALTER TRIGGER chan_ho_so_phong ON ho_so_phong AFTER DELETE AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM deleted) OR CAST(SESSION_CONTEXT(N'cho_xoa') AS nvarchar(1)) = N'1' RETURN;
    THROW 50001, N'Bảng ho_so_phong không cho phép xóa', 1;
END
GO
CREATE OR ALTER TRIGGER chan_ho_so_dotnopluu ON ho_so_dotnopluu AFTER DELETE AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM deleted) OR CAST(SESSION_CONTEXT(N'cho_xoa') AS nvarchar(1)) = N'1' RETURN;
    THROW 50001, N'Bảng ho_so_dotnopluu không cho phép xóa', 1;
END
GO
CREATE OR ALTER TRIGGER chan_ho_so_dotnhapkho ON ho_so_dotnhapkho AFTER DELETE AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM deleted) OR CAST(SESSION_CONTEXT(N'cho_xoa') AS nvarchar(1)) = N'1' RETURN;
    THROW 50001, N'Bảng ho_so_dotnhapkho không cho phép xóa', 1;
END
GO
CREATE OR ALTER TRIGGER chan_kho_vitri ON kho_vitri AFTER DELETE AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM deleted) OR CAST(SESSION_CONTEXT(N'cho_xoa') AS nvarchar(1)) = N'1' RETURN;
    THROW 50001, N'Bảng kho_vitri không cho phép xóa', 1;
END
GO
CREATE OR ALTER TRIGGER chan_kho_hop ON kho_hop AFTER DELETE AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM deleted) OR CAST(SESSION_CONTEXT(N'cho_xoa') AS nvarchar(1)) = N'1' RETURN;
    THROW 50001, N'Bảng kho_hop không cho phép xóa', 1;
END
GO
CREATE OR ALTER TRIGGER chan_khai_thac_phieuyeucau ON khai_thac_phieuyeucau AFTER DELETE AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM deleted) OR CAST(SESSION_CONTEXT(N'cho_xoa') AS nvarchar(1)) = N'1' RETURN;
    THROW 50001, N'Bảng khai_thac_phieuyeucau không cho phép xóa', 1;
END
GO
CREATE OR ALTER TRIGGER chan_khai_thac_giaonhan ON khai_thac_giaonhan AFTER DELETE AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM deleted) OR CAST(SESSION_CONTEXT(N'cho_xoa') AS nvarchar(1)) = N'1' RETURN;
    THROW 50001, N'Bảng khai_thac_giaonhan không cho phép xóa', 1;
END
GO
CREATE OR ALTER TRIGGER chan_khai_thac_bienbanhuhong ON khai_thac_bienbanhuhong AFTER DELETE AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM deleted) OR CAST(SESSION_CONTEXT(N'cho_xoa') AS nvarchar(1)) = N'1' RETURN;
    THROW 50001, N'Bảng khai_thac_bienbanhuhong không cho phép xóa', 1;
END
GO
CREATE OR ALTER TRIGGER chan_khai_thac_dongbienban ON khai_thac_dongbienban AFTER DELETE AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM deleted) OR CAST(SESSION_CONTEXT(N'cho_xoa') AS nvarchar(1)) = N'1' RETURN;
    THROW 50001, N'Bảng khai_thac_dongbienban không cho phép xóa', 1;
END
GO
CREATE OR ALTER TRIGGER chan_xet_huy_dotxethuy ON xet_huy_dotxethuy AFTER DELETE AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM deleted) OR CAST(SESSION_CONTEXT(N'cho_xoa') AS nvarchar(1)) = N'1' RETURN;
    THROW 50001, N'Bảng xet_huy_dotxethuy không cho phép xóa', 1;
END
GO
CREATE OR ALTER TRIGGER chan_xet_huy_dongdanhmuc ON xet_huy_dongdanhmuc AFTER DELETE AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM deleted) OR CAST(SESSION_CONTEXT(N'cho_xoa') AS nvarchar(1)) = N'1' RETURN;
    THROW 50001, N'Bảng xet_huy_dongdanhmuc không cho phép xóa', 1;
END
GO
CREATE OR ALTER TRIGGER chan_xet_huy_thanhvienhoidong ON xet_huy_thanhvienhoidong AFTER DELETE AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM deleted) OR CAST(SESSION_CONTEXT(N'cho_xoa') AS nvarchar(1)) = N'1' RETURN;
    THROW 50001, N'Bảng xet_huy_thanhvienhoidong không cho phép xóa', 1;
END
GO
CREATE OR ALTER TRIGGER chan_xet_huy_tepdot ON xet_huy_tepdot AFTER DELETE AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM deleted) OR CAST(SESSION_CONTEXT(N'cho_xoa') AS nvarchar(1)) = N'1' RETURN;
    THROW 50001, N'Bảng xet_huy_tepdot không cho phép xóa', 1;
END
GO
CREATE OR ALTER TRIGGER chan_xet_huy_ykiengiulai ON xet_huy_ykiengiulai AFTER DELETE AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM deleted) OR CAST(SESSION_CONTEXT(N'cho_xoa') AS nvarchar(1)) = N'1' RETURN;
    THROW 50001, N'Bảng xet_huy_ykiengiulai không cho phép xóa', 1;
END
GO
CREATE OR ALTER TRIGGER chan_kiem_ke_dotkiemke ON kiem_ke_dotkiemke AFTER DELETE AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM deleted) OR CAST(SESSION_CONTEXT(N'cho_xoa') AS nvarchar(1)) = N'1' RETURN;
    THROW 50001, N'Bảng kiem_ke_dotkiemke không cho phép xóa', 1;
END
GO
CREATE OR ALTER TRIGGER chan_kiem_ke_hopkiemke ON kiem_ke_hopkiemke AFTER DELETE AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM deleted) OR CAST(SESSION_CONTEXT(N'cho_xoa') AS nvarchar(1)) = N'1' RETURN;
    THROW 50001, N'Bảng kiem_ke_hopkiemke không cho phép xóa', 1;
END
GO
CREATE OR ALTER TRIGGER chan_kiem_ke_dongkiemke ON kiem_ke_dongkiemke AFTER DELETE AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM deleted) OR CAST(SESSION_CONTEXT(N'cho_xoa') AS nvarchar(1)) = N'1' RETURN;
    THROW 50001, N'Bảng kiem_ke_dongkiemke không cho phép xóa', 1;
END
GO
CREATE OR ALTER TRIGGER chan_dieu_chuyen_dotdieuchuyen ON dieu_chuyen_dotdieuchuyen AFTER DELETE AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM deleted) OR CAST(SESSION_CONTEXT(N'cho_xoa') AS nvarchar(1)) = N'1' RETURN;
    THROW 50001, N'Bảng dieu_chuyen_dotdieuchuyen không cho phép xóa', 1;
END
GO
CREATE OR ALTER TRIGGER chan_dieu_chuyen_dongdieuchuyen ON dieu_chuyen_dongdieuchuyen AFTER DELETE AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM deleted) OR CAST(SESSION_CONTEXT(N'cho_xoa') AS nvarchar(1)) = N'1' RETURN;
    THROW 50001, N'Bảng dieu_chuyen_dongdieuchuyen không cho phép xóa', 1;
END
GO
CREATE OR ALTER TRIGGER chan_kho_dichuyenhop ON kho_dichuyenhop AFTER UPDATE, DELETE AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM deleted) RETURN;
    IF NOT EXISTS (SELECT 1 FROM inserted) AND CAST(SESSION_CONTEXT(N'cho_xoa') AS nvarchar(1)) = N'1' RETURN;
    THROW 50001, N'Bảng kho_dichuyenhop không cho phép sửa, xóa', 1;
END
GO
CREATE OR ALTER TRIGGER chan_nhat_ky_nhatkyhethong ON nhat_ky_nhatkyhethong AFTER UPDATE, DELETE AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM deleted) THROW 50002, N'Nhật ký hệ thống chỉ cho phép thêm mới', 1;
END
GO
-- TRUNCATE không chạy trigger; bảng đang bị một khóa ngoại trỏ tới thì SQL Server không cho TRUNCATE.
IF OBJECT_ID('nhat_ky_chan_truncate') IS NULL
    CREATE TABLE nhat_ky_chan_truncate (id bigint NOT NULL PRIMARY KEY REFERENCES nhat_ky_nhatkyhethong(id), CONSTRAINT nhat_ky_chan_truncate_trong CHECK (1 = 0))
GO
-- Danh mục đã ban hành chỉ được đổi một thứ: HIEU_LUC -> HET_HIEU_LUC khi bị thay thế.
CREATE OR ALTER TRIGGER chan_danh_muc_bangdanhmuc ON danh_muc_bangdanhmuc AFTER UPDATE, DELETE AS
BEGIN
    SET NOCOUNT ON;
    IF NOT EXISTS (SELECT 1 FROM deleted) OR CAST(SESSION_CONTEXT(N'cho_xoa') AS nvarchar(1)) = N'1' RETURN;
    IF NOT EXISTS (SELECT 1 FROM inserted) THROW 50003, N'Không được xóa danh mục hồ sơ', 1;
    IF EXISTS (SELECT 1 FROM deleted d JOIN inserted i ON i.id = d.id
               WHERE d.trang_thai <> 'NHAP' AND NOT (d.trang_thai = 'HIEU_LUC' AND i.trang_thai = 'HET_HIEU_LUC'))
        OR EXISTS (SELECT id, so_quyet_dinh, ngay_quyet_dinh, nguoi_ky, hieu_luc_tu, trich_yeu, thay_the_id, tep_quyet_dinh, nguoi_nhap_cuoi_id, nguoi_da_sua, nguoi_tao_id, ngay_tao, nguoi_ghi_nhan_id, thoi_diem_ghi_nhan FROM inserted WHERE id IN (SELECT id FROM deleted WHERE trang_thai <> 'NHAP')
                   EXCEPT SELECT id, so_quyet_dinh, ngay_quyet_dinh, nguoi_ky, hieu_luc_tu, trich_yeu, thay_the_id, tep_quyet_dinh, nguoi_nhap_cuoi_id, nguoi_da_sua, nguoi_tao_id, ngay_tao, nguoi_ghi_nhan_id, thoi_diem_ghi_nhan FROM deleted)
        THROW 50003, N'Danh mục hồ sơ đã ban hành, không sửa được', 1;
END
GO
CREATE OR ALTER TRIGGER chan_danh_muc_loaihoso ON danh_muc_loaihoso AFTER INSERT, UPDATE, DELETE AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM deleted x JOIN danh_muc_bangdanhmuc b ON b.id = x.bang_id WHERE b.trang_thai <> 'NHAP')
        AND NOT (NOT EXISTS (SELECT 1 FROM inserted) AND ISNULL(CAST(SESSION_CONTEXT(N'cho_xoa') AS nvarchar(1)), N'') = N'1')
        THROW 50003, N'Danh mục đã ban hành, không sửa hoặc xóa dòng được', 1;
    IF EXISTS (SELECT 1 FROM inserted x JOIN danh_muc_bangdanhmuc b ON b.id = x.bang_id WHERE b.trang_thai <> 'NHAP')
        THROW 50003, N'Danh mục đã ban hành, không thêm dòng được', 1;
END
GO
CREATE OR ALTER TRIGGER chan_danh_muc_nhomhoso ON danh_muc_nhomhoso AFTER INSERT, UPDATE, DELETE AS
BEGIN
    SET NOCOUNT ON;
    IF EXISTS (SELECT 1 FROM deleted x JOIN danh_muc_bangdanhmuc b ON b.id = x.bang_id WHERE b.trang_thai <> 'NHAP')
        AND NOT (NOT EXISTS (SELECT 1 FROM inserted) AND ISNULL(CAST(SESSION_CONTEXT(N'cho_xoa') AS nvarchar(1)), N'') = N'1')
        THROW 50003, N'Danh mục đã ban hành, không sửa hoặc xóa dòng được', 1;
    IF EXISTS (SELECT 1 FROM inserted x JOIN danh_muc_bangdanhmuc b ON b.id = x.bang_id WHERE b.trang_thai <> 'NHAP')
        THROW 50003, N'Danh mục đã ban hành, không thêm dòng được', 1;
END
