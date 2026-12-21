-- TestDatabaseConstraints.sql
-- Nhóm 17 | JewelryStore | SQL Server 2022 / EF Core 10
-- Đối chiếu JewelryStore_InitialCreate.sql (20261221035304_InitialCreate)
-- Chạy toàn bộ file trong một cửa sổ New Query RIÊNG, không bôi đen từng đoạn.
-- Chỉ chạy ở DB Development, không chạy ở DB thật hoặc trong transaction đang mở.
-- Mỗi test tạo fixture độc lập, ROLLBACK sau khi chạy, kể cả khi FAIL.
-- IDENTITY có thể tăng dù rollback; không reseed để tránh ảnh hưởng dữ liệu khác.
-- Không kiểm thử đăng nhập. Chuỗi MatKhau của fixture không phải mật khẩu sử dụng được.
-- PASS xác nhận đúng lỗi/ràng buộc (hoặc đúng kết quả assertion), không chứng minh toàn bộ Backend.
-- Một số CHECK có điều kiện giao nhau; SQL Server có thể báo một trong hai tên đã liệt kê.
USE [JewelryStore_Dev];
IF DB_NAME() <> N'JewelryStore_Dev'
    THROW 51000,N'Chỉ chạy trên JewelryStore_Dev.',1;
IF @@TRANCOUNT <> 0
    THROW 51000,N'Hãy dùng New Query mới, không có transaction đang mở.',1;
SET NOCOUNT ON;
SET IMPLICIT_TRANSACTIONS OFF;
SET XACT_ABORT ON;
SET ANSI_NULLS ON;
SET ANSI_WARNINGS ON;
SET ANSI_PADDING ON;
SET QUOTED_IDENTIFIER ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET ARITHABORT ON;
SET NUMERIC_ROUNDABORT OFF;

DECLARE @Expected TABLE (Loai varchar(10), Bang sysname, Ten sysname);
INSERT INTO @Expected VALUES
(N'PK', N'DICHVU', N'PK_DICHVU'),
(N'PK', N'DONVITINH', N'PK_DONVITINH'),
(N'PK', N'NGUOIDUNG', N'PK_NGUOIDUNG'),
(N'PK', N'NHACUNGCAP', N'PK_NHACUNGCAP'),
(N'PK', N'THAMSO', N'PK_THAMSO'),
(N'PK', N'LOAISANPHAM', N'PK_LOAISANPHAM'),
(N'PK', N'KYKETOAN', N'PK_KYKETOAN'),
(N'PK', N'NHATKYTHAYDOIQUYDINH', N'PK_NHATKYTHAYDOIQUYDINH'),
(N'PK', N'PHIEUBANHANG', N'PK_PHIEUBANHANG'),
(N'PK', N'PHIEUDICHVU', N'PK_PHIEUDICHVU'),
(N'PK', N'PHIEUKIEMKE', N'PK_PHIEUKIEMKE'),
(N'PK', N'PHIEUMUAHANG', N'PK_PHIEUMUAHANG'),
(N'PK', N'SANPHAM', N'PK_SANPHAM'),
(N'PK', N'BAOCAODOANHTHU_NGAY', N'PK_BAOCAODOANHTHU_NGAY'),
(N'PK', N'CT_PHIEUDICHVU', N'PK_CT_PHIEUDICHVU'),
(N'PK', N'THUTIENDICHVU', N'PK_THUTIENDICHVU'),
(N'PK', N'BAOCAOTONKHO_THANG', N'PK_BAOCAOTONKHO_THANG'),
(N'PK', N'CT_PHIEUBANHANG', N'PK_CT_PHIEUBANHANG'),
(N'PK', N'CT_PHIEUKIEMKE', N'PK_CT_PHIEUKIEMKE'),
(N'PK', N'CT_PHIEUMUAHANG', N'PK_CT_PHIEUMUAHANG'),
(N'PK', N'LICHSUTINHTRANG', N'PK_LICHSUTINHTRANG'),
(N'CHECK', N'DICHVU', N'CK_DICHVU_DonGiaCoBan'),
(N'CHECK', N'DICHVU', N'CK_DICHVU_MaDichVu'),
(N'CHECK', N'DICHVU', N'CK_DICHVU_TenDichVu'),
(N'CHECK', N'DICHVU', N'CK_DICHVU_TinhTrang'),
(N'CHECK', N'DONVITINH', N'CK_DONVITINH_MaDVT'),
(N'CHECK', N'DONVITINH', N'CK_DONVITINH_TenDVT'),
(N'CHECK', N'NGUOIDUNG', N'CK_NGUOIDUNG_MaNV'),
(N'CHECK', N'NGUOIDUNG', N'CK_NGUOIDUNG_MatKhau'),
(N'CHECK', N'NGUOIDUNG', N'CK_NGUOIDUNG_TenDangNhap'),
(N'CHECK', N'NGUOIDUNG', N'CK_NGUOIDUNG_TenNV'),
(N'CHECK', N'NGUOIDUNG', N'CK_NGUOIDUNG_TinhTrang'),
(N'CHECK', N'NGUOIDUNG', N'CK_NGUOIDUNG_VaiTro'),
(N'CHECK', N'NHACUNGCAP', N'CK_NHACUNGCAP_MaNCC'),
(N'CHECK', N'NHACUNGCAP', N'CK_NHACUNGCAP_TenNCC'),
(N'CHECK', N'NHACUNGCAP', N'CK_NHACUNGCAP_TinhTrang'),
(N'CHECK', N'THAMSO', N'CK_THAMSO_MaThamSo'),
(N'CHECK', N'THAMSO', N'CK_THAMSO_TiLeTraTruoc'),
(N'CHECK', N'LOAISANPHAM', N'CK_LOAISANPHAM_MaLoaiSP'),
(N'CHECK', N'LOAISANPHAM', N'CK_LOAISANPHAM_PhanTramLoiNhuan'),
(N'CHECK', N'LOAISANPHAM', N'CK_LOAISANPHAM_TenLoaiSP'),
(N'CHECK', N'KYKETOAN', N'CK_KYKETOAN_Nam'),
(N'CHECK', N'KYKETOAN', N'CK_KYKETOAN_NgayKhoa'),
(N'CHECK', N'KYKETOAN', N'CK_KYKETOAN_Thang'),
(N'CHECK', N'KYKETOAN', N'CK_KYKETOAN_ThongTinChotKy'),
(N'CHECK', N'KYKETOAN', N'CK_KYKETOAN_TrangThai'),
(N'CHECK', N'NHATKYTHAYDOIQUYDINH', N'CK_NHATKYTHAYDOIQUYDINH_GiaTriMoi'),
(N'CHECK', N'NHATKYTHAYDOIQUYDINH', N'CK_NHATKYTHAYDOIQUYDINH_LoaiQuyDinh'),
(N'CHECK', N'NHATKYTHAYDOIQUYDINH', N'CK_NHATKYTHAYDOIQUYDINH_MaDoiTuong'),
(N'CHECK', N'PHIEUBANHANG', N'CK_PHIEUBANHANG_PhuongThucThanhToan'),
(N'CHECK', N'PHIEUBANHANG', N'CK_PHIEUBANHANG_SoPhieuBan'),
(N'CHECK', N'PHIEUBANHANG', N'CK_PHIEUBANHANG_SoTienNhan'),
(N'CHECK', N'PHIEUBANHANG', N'CK_PHIEUBANHANG_ThanhToan'),
(N'CHECK', N'PHIEUBANHANG', N'CK_PHIEUBANHANG_TongTien'),
(N'CHECK', N'PHIEUDICHVU', N'CK_PHIEUDICHVU_SoDienThoai'),
(N'CHECK', N'PHIEUDICHVU', N'CK_PHIEUDICHVU_SoPhieuDV'),
(N'CHECK', N'PHIEUDICHVU', N'CK_PHIEUDICHVU_TenKhachHang'),
(N'CHECK', N'PHIEUDICHVU', N'CK_PHIEUDICHVU_TiLeTraTruocApDung'),
(N'CHECK', N'PHIEUKIEMKE', N'CK_PHIEUKIEMKE_NgayXacNhan'),
(N'CHECK', N'PHIEUKIEMKE', N'CK_PHIEUKIEMKE_NguoiXacNhan'),
(N'CHECK', N'PHIEUKIEMKE', N'CK_PHIEUKIEMKE_SoPhieuKK'),
(N'CHECK', N'PHIEUKIEMKE', N'CK_PHIEUKIEMKE_ThongTinXacNhan'),
(N'CHECK', N'PHIEUKIEMKE', N'CK_PHIEUKIEMKE_TrangThaiXacNhan'),
(N'CHECK', N'PHIEUMUAHANG', N'CK_PHIEUMUAHANG_NgayXuLy'),
(N'CHECK', N'PHIEUMUAHANG', N'CK_PHIEUMUAHANG_NguoiXuLy'),
(N'CHECK', N'PHIEUMUAHANG', N'CK_PHIEUMUAHANG_SoPhieuMua'),
(N'CHECK', N'PHIEUMUAHANG', N'CK_PHIEUMUAHANG_ThongTinXuLy'),
(N'CHECK', N'PHIEUMUAHANG', N'CK_PHIEUMUAHANG_TrangThaiXuLy'),
(N'CHECK', N'SANPHAM', N'CK_SANPHAM_DonGiaMua'),
(N'CHECK', N'SANPHAM', N'CK_SANPHAM_MaSP'),
(N'CHECK', N'SANPHAM', N'CK_SANPHAM_SoLuongTon'),
(N'CHECK', N'SANPHAM', N'CK_SANPHAM_TenSP'),
(N'CHECK', N'SANPHAM', N'CK_SANPHAM_TinhTrang'),
(N'CHECK', N'BAOCAODOANHTHU_NGAY', N'CK_BAOCAODOANHTHU_NGAY_DoanhThuBan'),
(N'CHECK', N'BAOCAODOANHTHU_NGAY', N'CK_BAOCAODOANHTHU_NGAY_DoanhThuDV'),
(N'CHECK', N'BAOCAODOANHTHU_NGAY', N'CK_BAOCAODOANHTHU_NGAY_PhatSinh'),
(N'CHECK', N'BAOCAODOANHTHU_NGAY', N'CK_BAOCAODOANHTHU_NGAY_SoGiaoDichBan'),
(N'CHECK', N'BAOCAODOANHTHU_NGAY', N'CK_BAOCAODOANHTHU_NGAY_SoGiaoDichDV'),
(N'CHECK', N'BAOCAODOANHTHU_NGAY', N'CK_BAOCAODOANHTHU_NGAY_TongDoanhThu'),
(N'CHECK', N'CT_PHIEUDICHVU', N'CK_CT_PHIEUDICHVU_ChiPhiRieng'),
(N'CHECK', N'CT_PHIEUDICHVU', N'CK_CT_PHIEUDICHVU_DonGiaDichVu'),
(N'CHECK', N'CT_PHIEUDICHVU', N'CK_CT_PHIEUDICHVU_MonDo'),
(N'CHECK', N'CT_PHIEUDICHVU', N'CK_CT_PHIEUDICHVU_SoDong'),
(N'CHECK', N'CT_PHIEUDICHVU', N'CK_CT_PHIEUDICHVU_SoLuong'),
(N'CHECK', N'CT_PHIEUDICHVU', N'CK_CT_PHIEUDICHVU_TinhTrang'),
(N'CHECK', N'CT_PHIEUDICHVU', N'CK_CT_PHIEUDICHVU_TraTruoc'),
(N'CHECK', N'THUTIENDICHVU', N'CK_THUTIENDICHVU_HinhThucThanhToan'),
(N'CHECK', N'THUTIENDICHVU', N'CK_THUTIENDICHVU_LoaiThu'),
(N'CHECK', N'THUTIENDICHVU', N'CK_THUTIENDICHVU_MaPhieuThuDV'),
(N'CHECK', N'THUTIENDICHVU', N'CK_THUTIENDICHVU_SoTienThu'),
(N'CHECK', N'BAOCAOTONKHO_THANG', N'CK_BAOCAOTONKHO_THANG_CongThuc'),
(N'CHECK', N'BAOCAOTONKHO_THANG', N'CK_BAOCAOTONKHO_THANG_SoLuongBan'),
(N'CHECK', N'BAOCAOTONKHO_THANG', N'CK_BAOCAOTONKHO_THANG_SoLuongMua'),
(N'CHECK', N'BAOCAOTONKHO_THANG', N'CK_BAOCAOTONKHO_THANG_TonCuoi'),
(N'CHECK', N'BAOCAOTONKHO_THANG', N'CK_BAOCAOTONKHO_THANG_TonDau'),
(N'CHECK', N'CT_PHIEUBANHANG', N'CK_CT_PHIEUBANHANG_DonGiaBan'),
(N'CHECK', N'CT_PHIEUBANHANG', N'CK_CT_PHIEUBANHANG_SoDong'),
(N'CHECK', N'CT_PHIEUBANHANG', N'CK_CT_PHIEUBANHANG_SoLuong'),
(N'CHECK', N'CT_PHIEUKIEMKE', N'CK_CT_PHIEUKIEMKE_LyDoChenhLech'),
(N'CHECK', N'CT_PHIEUKIEMKE', N'CK_CT_PHIEUKIEMKE_TonHeThong'),
(N'CHECK', N'CT_PHIEUKIEMKE', N'CK_CT_PHIEUKIEMKE_TonThucTe'),
(N'CHECK', N'CT_PHIEUMUAHANG', N'CK_CT_PHIEUMUAHANG_DonGiaMua'),
(N'CHECK', N'CT_PHIEUMUAHANG', N'CK_CT_PHIEUMUAHANG_SoDong'),
(N'CHECK', N'CT_PHIEUMUAHANG', N'CK_CT_PHIEUMUAHANG_SoLuong'),
(N'CHECK', N'LICHSUTINHTRANG', N'CK_LICHSUTINHTRANG_LyDo'),
(N'CHECK', N'LICHSUTINHTRANG', N'CK_LICHSUTINHTRANG_ThayDoi'),
(N'CHECK', N'LICHSUTINHTRANG', N'CK_LICHSUTINHTRANG_TinhTrangCu'),
(N'CHECK', N'LICHSUTINHTRANG', N'CK_LICHSUTINHTRANG_TinhTrangMoi'),
(N'FK', N'LOAISANPHAM', N'FK_LOAISANPHAM_DONVITINH_MaDVT'),
(N'FK', N'KYKETOAN', N'FK_KYKETOAN_NGUOIDUNG_MaNV_Chot'),
(N'FK', N'NHATKYTHAYDOIQUYDINH', N'FK_NHATKYTHAYDOIQUYDINH_NGUOIDUNG_MaNV_CapNhat'),
(N'FK', N'PHIEUBANHANG', N'FK_PHIEUBANHANG_NGUOIDUNG_MaNV_Lap'),
(N'FK', N'PHIEUDICHVU', N'FK_PHIEUDICHVU_NGUOIDUNG_MaNV_Lap'),
(N'FK', N'PHIEUKIEMKE', N'FK_PHIEUKIEMKE_NGUOIDUNG_MaNV_KiemKe'),
(N'FK', N'PHIEUKIEMKE', N'FK_PHIEUKIEMKE_NGUOIDUNG_MaNV_XacNhan'),
(N'FK', N'PHIEUMUAHANG', N'FK_PHIEUMUAHANG_NGUOIDUNG_MaNV_Lap'),
(N'FK', N'PHIEUMUAHANG', N'FK_PHIEUMUAHANG_NGUOIDUNG_MaNV_XuLy'),
(N'FK', N'PHIEUMUAHANG', N'FK_PHIEUMUAHANG_NHACUNGCAP_MaNCC'),
(N'FK', N'SANPHAM', N'FK_SANPHAM_LOAISANPHAM_MaLoaiSP'),
(N'FK', N'BAOCAODOANHTHU_NGAY', N'FK_BAOCAODOANHTHU_NGAY_KYKETOAN_MaKy'),
(N'FK', N'CT_PHIEUDICHVU', N'FK_CT_PHIEUDICHVU_DICHVU_MaDichVu'),
(N'FK', N'CT_PHIEUDICHVU', N'FK_CT_PHIEUDICHVU_PHIEUDICHVU_SoPhieuDV'),
(N'FK', N'THUTIENDICHVU', N'FK_THUTIENDICHVU_NGUOIDUNG_MaNV_Thu'),
(N'FK', N'THUTIENDICHVU', N'FK_THUTIENDICHVU_PHIEUDICHVU_SoPhieuDV'),
(N'FK', N'BAOCAOTONKHO_THANG', N'FK_BAOCAOTONKHO_THANG_KYKETOAN_MaKy'),
(N'FK', N'BAOCAOTONKHO_THANG', N'FK_BAOCAOTONKHO_THANG_SANPHAM_MaSP'),
(N'FK', N'CT_PHIEUBANHANG', N'FK_CT_PHIEUBANHANG_PHIEUBANHANG_SoPhieuBan'),
(N'FK', N'CT_PHIEUBANHANG', N'FK_CT_PHIEUBANHANG_SANPHAM_MaSP'),
(N'FK', N'CT_PHIEUKIEMKE', N'FK_CT_PHIEUKIEMKE_PHIEUKIEMKE_SoPhieuKK'),
(N'FK', N'CT_PHIEUKIEMKE', N'FK_CT_PHIEUKIEMKE_SANPHAM_MaSP'),
(N'FK', N'CT_PHIEUMUAHANG', N'FK_CT_PHIEUMUAHANG_PHIEUMUAHANG_SoPhieuMua'),
(N'FK', N'CT_PHIEUMUAHANG', N'FK_CT_PHIEUMUAHANG_SANPHAM_MaSP'),
(N'FK', N'LICHSUTINHTRANG', N'FK_LICHSUTINHTRANG_CT_PHIEUDICHVU_MaChiTiet'),
(N'FK', N'LICHSUTINHTRANG', N'FK_LICHSUTINHTRANG_NGUOIDUNG_MaNV'),
(N'UNIQUE', N'BAOCAODOANHTHU_NGAY', N'IX_BAOCAODOANHTHU_NGAY_MaKy_Ngay'),
(N'UNIQUE', N'BAOCAOTONKHO_THANG', N'IX_BAOCAOTONKHO_THANG_MaKy_MaSP'),
(N'UNIQUE', N'CT_PHIEUBANHANG', N'IX_CT_PHIEUBANHANG_SoPhieuBan_SoDong'),
(N'UNIQUE', N'CT_PHIEUDICHVU', N'IX_CT_PHIEUDICHVU_SoPhieuDV_SoDong'),
(N'UNIQUE', N'CT_PHIEUKIEMKE', N'IX_CT_PHIEUKIEMKE_SoPhieuKK_MaSP'),
(N'UNIQUE', N'CT_PHIEUMUAHANG', N'IX_CT_PHIEUMUAHANG_SoPhieuMua_MaSP'),
(N'UNIQUE', N'CT_PHIEUMUAHANG', N'IX_CT_PHIEUMUAHANG_SoPhieuMua_SoDong'),
(N'UNIQUE', N'DONVITINH', N'IX_DONVITINH_TenDVT'),
(N'UNIQUE', N'KYKETOAN', N'IX_KYKETOAN_Thang_Nam'),
(N'UNIQUE', N'LOAISANPHAM', N'IX_LOAISANPHAM_TenLoaiSP'),
(N'UNIQUE', N'NGUOIDUNG', N'IX_NGUOIDUNG_TenDangNhap'),
(N'DEFAULT', N'DICHVU', N'TinhTrang'),
(N'DEFAULT', N'NGUOIDUNG', N'CoQuyenChuyenNguoc'),
(N'DEFAULT', N'NGUOIDUNG', N'TinhTrang'),
(N'DEFAULT', N'NHACUNGCAP', N'TinhTrang'),
(N'DEFAULT', N'THAMSO', N'TiLeTraTruoc'),
(N'DEFAULT', N'KYKETOAN', N'TrangThai'),
(N'DEFAULT', N'NHATKYTHAYDOIQUYDINH', N'ThoiDiemCapNhat'),
(N'DEFAULT', N'PHIEUKIEMKE', N'TrangThaiXacNhan'),
(N'DEFAULT', N'PHIEUMUAHANG', N'TrangThaiXuLy'),
(N'DEFAULT', N'SANPHAM', N'SoLuongTon'),
(N'DEFAULT', N'SANPHAM', N'TinhTrang'),
(N'DEFAULT', N'CT_PHIEUDICHVU', N'ChiPhiRieng'),
(N'DEFAULT', N'CT_PHIEUDICHVU', N'TinhTrang'),
(N'DEFAULT', N'LICHSUTINHTRANG', N'ThoiDiemCapNhat');

DECLARE @Results TABLE (
    STT int IDENTITY(1,1), MaTest varchar(12), Nhom varchar(15),
    NoiDung nvarchar(300), KetQua varchar(5), MaLoi int NULL,
    RangBuocMongDoi nvarchar(300) NULL, ChiTiet nvarchar(4000) NULL
);
DECLARE @Actual TABLE (Loai varchar(10), Bang sysname, Ten sysname);
INSERT INTO @Actual
SELECT 'PK',t.name,k.name FROM sys.key_constraints k JOIN sys.tables t ON t.object_id=k.parent_object_id
JOIN sys.indexes i ON i.object_id=k.parent_object_id AND i.index_id=k.unique_index_id
WHERE k.type='PK' AND i.is_disabled=0 AND t.name<>'__EFMigrationsHistory' AND SCHEMA_NAME(t.schema_id)='dbo'
UNION ALL SELECT 'CHECK',t.name,c.name FROM sys.check_constraints c JOIN sys.tables t ON t.object_id=c.parent_object_id WHERE c.is_disabled=0 AND c.is_not_trusted=0 AND SCHEMA_NAME(t.schema_id)='dbo'
UNION ALL SELECT 'FK',t.name,f.name FROM sys.foreign_keys f JOIN sys.tables t ON t.object_id=f.parent_object_id WHERE f.is_disabled=0 AND f.is_not_trusted=0 AND f.delete_referential_action=0 AND f.update_referential_action=0 AND SCHEMA_NAME(t.schema_id)='dbo'
UNION ALL SELECT 'UNIQUE',t.name,i.name FROM sys.indexes i JOIN sys.tables t ON t.object_id=i.object_id WHERE i.is_unique=1 AND i.is_primary_key=0 AND i.is_disabled=0 AND i.has_filter=0 AND SCHEMA_NAME(t.schema_id)='dbo'
UNION ALL SELECT 'DEFAULT',t.name,c.name FROM sys.default_constraints d JOIN sys.tables t ON t.object_id=d.parent_object_id JOIN sys.columns c ON c.object_id=d.parent_object_id AND c.column_id=d.parent_column_id WHERE SCHEMA_NAME(t.schema_id)='dbo';
DECLARE @Groups TABLE(Loai varchar(10), SL int, MaTest varchar(12));
INSERT @Groups VALUES ('PK',21,'META02'),('FK',26,'META03'),('CHECK',87,'META04'),('UNIQUE',11,'META05'),('DEFAULT',14,'META06');
DECLARE @tables int=(SELECT COUNT(*) FROM sys.tables WHERE name<>'__EFMigrationsHistory' AND is_ms_shipped=0),
        @columns int=(SELECT COUNT(*) FROM sys.columns c JOIN sys.tables t ON c.object_id=t.object_id WHERE t.name<>'__EFMigrationsHistory' AND t.is_ms_shipped=0);
INSERT @Results(MaTest,Nhom,NoiDung,KetQua,ChiTiet)
VALUES ('META01','METADATA',N'21 bảng và 137 cột nghiệp vụ',CASE WHEN @tables=21 AND @columns=137 THEN 'PASS' ELSE 'FAIL' END,CONCAT(N'Bảng: ',@tables,N'; cột: ',@columns));
INSERT @Results(MaTest,Nhom,NoiDung,KetQua,ChiTiet)
SELECT g.MaTest,'METADATA',CONCAT(N'Danh sách ',g.Loai,N' theo migration'),
CASE WHEN (SELECT COUNT(*) FROM @Actual a WHERE a.Loai=g.Loai)=g.SL AND NOT EXISTS(SELECT 1 FROM @Expected e WHERE e.Loai=g.Loai AND NOT EXISTS(SELECT 1 FROM @Actual a WHERE a.Loai=e.Loai AND a.Bang=e.Bang AND a.Ten=e.Ten)) THEN 'PASS' ELSE 'FAIL' END,
CONCAT(N'Mong đợi: ',g.SL,N'; hiện có và hợp lệ: ',(SELECT COUNT(*) FROM @Actual a WHERE a.Loai=g.Loai))
FROM @Groups g;
INSERT @Results(MaTest,Nhom,NoiDung,KetQua,ChiTiet)
SELECT 'META07','METADATA',N'9 IDENTITY và cột ChenhLech PERSISTED',CASE WHEN (SELECT COUNT(*) FROM sys.identity_columns c JOIN sys.tables t ON t.object_id=c.object_id WHERE SCHEMA_NAME(t.schema_id)='dbo')=9 AND EXISTS(SELECT 1 FROM sys.computed_columns c WHERE c.object_id=OBJECT_ID(N'dbo.CT_PHIEUKIEMKE') AND c.name='ChenhLech' AND c.is_persisted=1) THEN 'PASS' ELSE 'FAIL' END,N'Kiểm tra metadata; công thức được kiểm tra ở TC10.';
INSERT @Results(MaTest,Nhom,NoiDung,KetQua,ChiTiet)
SELECT 'META08','SEED',N'THAMSO đúng một bản ghi, tỷ lệ hợp lệ',CASE WHEN (SELECT COUNT(*) FROM dbo.THAMSO)=1 AND EXISTS(SELECT 1 FROM dbo.THAMSO WHERE MaThamSo=1 AND TiLeTraTruoc BETWEEN 0 AND 1) THEN 'PASS' ELSE 'FAIL' END,N'Không yêu cầu luôn bằng 50% nếu quản lý đã thay đổi.';
INSERT @Results(MaTest,Nhom,NoiDung,KetQua,ChiTiet)
SELECT 'META09','METADATA',N'Đã áp dụng InitialCreate và SeedInitialSettings',CASE WHEN EXISTS(SELECT 1 FROM dbo.__EFMigrationsHistory WHERE MigrationId='20261221035304_InitialCreate') AND EXISTS(SELECT 1 FROM dbo.__EFMigrationsHistory WHERE MigrationId LIKE '%[_]SeedInitialSettings') THEN 'PASS' ELSE 'FAIL' END,N'Lịch sử migration.';

DECLARE @Tests TABLE (STT int IDENTITY(1,1), MaTest varchar(12), Nhom varchar(15), NoiDung nvarchar(300),
    ChuanBi nvarchar(max), LenhTest nvarchar(max), LoiMongDoi int, TenMongDoi nvarchar(128), TenThayThe nvarchar(128));
-- TC01 | Trùng khóa chính DONVITINH
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC01', N'PK', N'Trùng khóa chính DONVITINH', N'INSERT INTO dbo.[DONVITINH] ([MaDVT], [TenDVT], [ChoPhepSoLe])
VALUES (@p+''D'', N''Kiểm thử ''+@p+''D'', 1);', N'INSERT INTO dbo.[DONVITINH] ([MaDVT], [TenDVT], [ChoPhepSoLe])
VALUES (@p+''D'', N''Kiểm thử ''+@p+''PK2'', 1);', 2627, N'PK_DONVITINH', N'');

-- TC02 | Trùng tên đơn vị tính
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC02', N'UNIQUE', N'Trùng tên đơn vị tính', N'INSERT INTO dbo.[DONVITINH] ([MaDVT], [TenDVT], [ChoPhepSoLe])
VALUES (@p+''D'', N''Kiểm thử ''+@p+''D'', 1);', N'INSERT INTO dbo.[DONVITINH] ([MaDVT], [TenDVT], [ChoPhepSoLe])
VALUES (@p+''D2'', N''Kiểm thử ''+@p+''D'', 1);', 2601, N'IX_DONVITINH_TenDVT', N'');

-- TC03 | Loại sản phẩm tham chiếu đơn vị không tồn tại
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC03', N'FK', N'Loại sản phẩm tham chiếu đơn vị không tồn tại', N'INSERT INTO dbo.[DONVITINH] ([MaDVT], [TenDVT], [ChoPhepSoLe])
VALUES (@p+''D'', N''Kiểm thử ''+@p+''D'', 1);', N'INSERT INTO dbo.[LOAISANPHAM] ([MaLoaiSP], [TenLoaiSP], [MaDVT], [PhanTramLoiNhuan])
VALUES (@p+''L'', N''Kiểm thử ''+@p+''L'', @p+''MISSING'', 0.05);', 547, N'FK_LOAISANPHAM_DONVITINH_MaDVT', N'');

-- TC04 | Tồn kho âm
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC04', N'CHECK', N'Tồn kho âm', N'INSERT INTO dbo.[DONVITINH] ([MaDVT], [TenDVT], [ChoPhepSoLe])
VALUES (@p+''D'', N''Kiểm thử ''+@p+''D'', 1);
INSERT INTO dbo.[LOAISANPHAM] ([MaLoaiSP], [TenLoaiSP], [MaDVT], [PhanTramLoiNhuan])
VALUES (@p+''L'', N''Kiểm thử ''+@p+''L'', @p+''D'', 0.05);', N'INSERT INTO dbo.[SANPHAM] ([MaSP], [TenSP], [MaLoaiSP], [DonGiaMua], [SoLuongTon], [TinhTrang])
VALUES (@p+''S'', N''Kiểm thử ''+@p+''S'', @p+''L'', 100, -1, N''Đang kinh doanh'');', 547, N'CK_SANPHAM_SoLuongTon', N'');

-- TC05 | Đơn giá chi tiết phiếu mua bằng 0
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC05', N'CHECK', N'Đơn giá chi tiết phiếu mua bằng 0', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NHACUNGCAP] ([MaNCC], [TenNCC], [TinhTrang])
VALUES (@p+''N'', N''Kiểm thử ''+@p+''N'', N''Đang hợp tác'');
INSERT INTO dbo.[PHIEUMUAHANG] ([SoPhieuMua], [NgayLap], [MaNCC], [MaNV_Lap], [TrangThaiXuLy], [MaNV_XuLy], [NgayXuLy], [LyDoXuLy])
VALUES (@p+''PM'', @now, @p+''N'', @p+''U'', N''Chờ duyệt'', NULL, NULL, NULL);
INSERT INTO dbo.[DONVITINH] ([MaDVT], [TenDVT], [ChoPhepSoLe])
VALUES (@p+''D'', N''Kiểm thử ''+@p+''D'', 1);
INSERT INTO dbo.[LOAISANPHAM] ([MaLoaiSP], [TenLoaiSP], [MaDVT], [PhanTramLoiNhuan])
VALUES (@p+''L'', N''Kiểm thử ''+@p+''L'', @p+''D'', 0.05);
INSERT INTO dbo.[SANPHAM] ([MaSP], [TenSP], [MaLoaiSP], [DonGiaMua], [SoLuongTon], [TinhTrang])
VALUES (@p+''S'', N''Kiểm thử ''+@p+''S'', @p+''L'', 100, 0, N''Đang kinh doanh'');', N'INSERT INTO dbo.[CT_PHIEUMUAHANG] ([SoPhieuMua], [SoDong], [MaSP], [SoLuong], [DonGiaMua])
VALUES (@p+''PM'', 1, @p+''S'', 1, 0);', 547, N'CK_CT_PHIEUMUAHANG_DonGiaMua', N'');

-- TC06 | Vai trò không hợp lệ
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC06', N'CHECK', N'Vai trò không hợp lệ', N'', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''Admin'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');', 547, N'CK_NGUOIDUNG_VaiTro', N'');

-- TC07 | Tỷ lệ trả trước vượt 100%
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC07', N'CHECK', N'Tỷ lệ trả trước vượt 100%', N'', N'UPDATE dbo.THAMSO SET TiLeTraTruoc = 1.0001 WHERE MaThamSo = 1;', 547, N'CK_THAMSO_TiLeTraTruoc', N'');

-- TC08 | Trạng thái phiếu mua không hợp lệ
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC08', N'CHECK', N'Trạng thái phiếu mua không hợp lệ', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NHACUNGCAP] ([MaNCC], [TenNCC], [TinhTrang])
VALUES (@p+''N'', N''Kiểm thử ''+@p+''N'', N''Đang hợp tác'');', N'INSERT INTO dbo.[PHIEUMUAHANG] ([SoPhieuMua], [NgayLap], [MaNCC], [MaNV_Lap], [TrangThaiXuLy], [MaNV_XuLy], [NgayXuLy], [LyDoXuLy])
VALUES (@p+''PM'', @now, @p+''N'', @p+''U'', N''Không hợp lệ'', NULL, NULL, NULL);', 547, N'CK_PHIEUMUAHANG_TrangThaiXuLy', N'CK_PHIEUMUAHANG_ThongTinXuLy');

-- TC09 | Sản phẩm mặc định tồn 0 và Đang kinh doanh
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC09', N'DEFAULT', N'Sản phẩm mặc định tồn 0 và Đang kinh doanh', N'INSERT INTO dbo.[DONVITINH] ([MaDVT], [TenDVT], [ChoPhepSoLe])
VALUES (@p+''D'', N''Kiểm thử ''+@p+''D'', 1);
INSERT INTO dbo.[LOAISANPHAM] ([MaLoaiSP], [TenLoaiSP], [MaDVT], [PhanTramLoiNhuan])
VALUES (@p+''L'', N''Kiểm thử ''+@p+''L'', @p+''D'', 0.05);', N'INSERT INTO dbo.[SANPHAM] ([MaSP], [TenSP], [MaLoaiSP], [DonGiaMua])
VALUES (@p+''S'', N''Kiểm thử ''+@p+''S'', @p+''L'', 100);
IF NOT EXISTS (SELECT 1 FROM dbo.SANPHAM WHERE MaSP=@p+''S'' AND SoLuongTon=0 AND TinhTrang=N''Đang kinh doanh'') THROW 51010,N''DEFAULT SANPHAM sai.'',1;', 0, N'', N'');

-- TC10 | Chênh lệch kiểm kê âm, dương và bằng 0
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC10', N'COMPUTED', N'Chênh lệch kiểm kê âm, dương và bằng 0', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[PHIEUKIEMKE] ([SoPhieuKK], [NgayKiemKe], [MaNV_KiemKe], [TrangThaiXacNhan], [MaNV_XacNhan], [NgayXacNhan])
VALUES (@p+''KK'', @now, @p+''U'', N''Chờ xác nhận'', NULL, NULL);
INSERT INTO dbo.[DONVITINH] ([MaDVT], [TenDVT], [ChoPhepSoLe])
VALUES (@p+''D'', N''Kiểm thử ''+@p+''D'', 1);
INSERT INTO dbo.[LOAISANPHAM] ([MaLoaiSP], [TenLoaiSP], [MaDVT], [PhanTramLoiNhuan])
VALUES (@p+''L'', N''Kiểm thử ''+@p+''L'', @p+''D'', 0.05);
INSERT INTO dbo.[SANPHAM] ([MaSP], [TenSP], [MaLoaiSP], [DonGiaMua], [SoLuongTon], [TinhTrang])
VALUES (@p+''S'', N''Kiểm thử ''+@p+''S'', @p+''L'', 100, 0, N''Đang kinh doanh'');', N'INSERT INTO dbo.[CT_PHIEUKIEMKE] ([SoPhieuKK], [MaSP], [TonHeThong], [TonThucTe], [LyDoChenhLech])
VALUES (@p+''KK'', @p+''S'', 5, 3, N''Chênh lệch kiểm thử'');
IF NOT EXISTS (SELECT 1 FROM dbo.CT_PHIEUKIEMKE WHERE SoPhieuKK=@p+''KK'' AND MaSP=@p+''S'' AND ChenhLech=-2) THROW 51010,N''Chênh lệch âm sai.'',1;
UPDATE dbo.CT_PHIEUKIEMKE SET TonThucTe=7 WHERE SoPhieuKK=@p+''KK'' AND MaSP=@p+''S'';
IF NOT EXISTS (SELECT 1 FROM dbo.CT_PHIEUKIEMKE WHERE SoPhieuKK=@p+''KK'' AND MaSP=@p+''S'' AND ChenhLech=2) THROW 51010,N''Chênh lệch dương sai.'',1;
UPDATE dbo.CT_PHIEUKIEMKE SET TonThucTe=5,LyDoChenhLech=NULL WHERE SoPhieuKK=@p+''KK'' AND MaSP=@p+''S'';
IF NOT EXISTS (SELECT 1 FROM dbo.CT_PHIEUKIEMKE WHERE SoPhieuKK=@p+''KK'' AND MaSP=@p+''S'' AND ChenhLech=0) THROW 51010,N''Chênh lệch 0 sai.'',1;', 0, N'', N'');

-- TC11 | Không xóa đơn vị đang được loại sản phẩm tham chiếu
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC11', N'DELETE', N'Không xóa đơn vị đang được loại sản phẩm tham chiếu', N'INSERT INTO dbo.[DONVITINH] ([MaDVT], [TenDVT], [ChoPhepSoLe])
VALUES (@p+''D'', N''Kiểm thử ''+@p+''D'', 1);
INSERT INTO dbo.[LOAISANPHAM] ([MaLoaiSP], [TenLoaiSP], [MaDVT], [PhanTramLoiNhuan])
VALUES (@p+''L'', N''Kiểm thử ''+@p+''L'', @p+''D'', 0.05);', N'DELETE FROM dbo.DONVITINH WHERE MaDVT=@p+''D'';', 547, N'FK_LOAISANPHAM_DONVITINH_MaDVT', N'');

-- TC12 | Tạo được dữ liệu hợp lệ ở 20 bảng và kiểm tra THAMSO
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC12', N'VALID', N'Tạo được dữ liệu hợp lệ ở 20 bảng và kiểm tra THAMSO', N'', N'INSERT INTO dbo.[DONVITINH] ([MaDVT], [TenDVT], [ChoPhepSoLe])
VALUES (@p+''D'', N''Kiểm thử ''+@p+''D'', 1);
INSERT INTO dbo.[LOAISANPHAM] ([MaLoaiSP], [TenLoaiSP], [MaDVT], [PhanTramLoiNhuan])
VALUES (@p+''L'', N''Kiểm thử ''+@p+''L'', @p+''D'', 0.05);
INSERT INTO dbo.[SANPHAM] ([MaSP], [TenSP], [MaLoaiSP], [DonGiaMua], [SoLuongTon], [TinhTrang])
VALUES (@p+''S'', N''Kiểm thử ''+@p+''S'', @p+''L'', 100, 0, N''Đang kinh doanh'');
INSERT INTO dbo.[NHACUNGCAP] ([MaNCC], [TenNCC], [TinhTrang])
VALUES (@p+''N'', N''Kiểm thử ''+@p+''N'', N''Đang hợp tác'');
INSERT INTO dbo.[DICHVU] ([MaDichVu], [TenDichVu], [DonGiaCoBan], [TinhTrang])
VALUES (@p+''V'', N''Kiểm thử ''+@p+''V'', 100, N''Đang hoạt động'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[PHIEUMUAHANG] ([SoPhieuMua], [NgayLap], [MaNCC], [MaNV_Lap], [TrangThaiXuLy], [MaNV_XuLy], [NgayXuLy], [LyDoXuLy])
VALUES (@p+''PM'', @now, @p+''N'', @p+''U'', N''Chờ duyệt'', NULL, NULL, NULL);
INSERT INTO dbo.[CT_PHIEUMUAHANG] ([SoPhieuMua], [SoDong], [MaSP], [SoLuong], [DonGiaMua])
VALUES (@p+''PM'', 1, @p+''S'', 1, 100);
INSERT INTO dbo.[PHIEUBANHANG] ([SoPhieuBan], [NgayLap], [MaNV_Lap], [PhuongThucThanhToan], [TongTien], [SoTienNhan])
VALUES (@p+''PB'', @now, @p+''U'', N''Tiền mặt'', 100, 100);
INSERT INTO dbo.[CT_PHIEUBANHANG] ([SoPhieuBan], [SoDong], [MaSP], [SoLuong], [DonGiaBan])
VALUES (@p+''PB'', 1, @p+''S'', 1, 100);
INSERT INTO dbo.[PHIEUDICHVU] ([SoPhieuDV], [NgayLap], [TenKhachHang], [SoDienThoai], [MaNV_Lap], [TiLeTraTruocApDung])
VALUES (@p+''PV'', @now, N''Kiểm thử ''+@p+''KH'', ''0000000000'', @p+''U'', 0.5);
INSERT INTO dbo.[CT_PHIEUDICHVU] ([SoPhieuDV], [SoDong], [MaDichVu], [DonGiaDichVu], [ChiPhiRieng], [SoLuong], [TraTruoc], [NgayGiaoDuKien], [TinhTrang], [MoTaMonDo], [TinhTrangTiepNhan])
VALUES (@p+''PV'', 1, @p+''V'', 100, 0, 1, 50, DATEADD(day,1,CONVERT(date,@now)), N''Chưa giao'', NULL, NULL);
SET @ctdv = CONVERT(bigint, SCOPE_IDENTITY());
INSERT INTO dbo.[THUTIENDICHVU] ([MaPhieuThuDV], [SoPhieuDV], [NgayThu], [SoTienThu], [LoaiThu], [HinhThucThanhToan], [MaNV_Thu])
VALUES (@p+''PT'', @p+''PV'', @now, 50, N''Thu trả trước'', N''Tiền mặt'', @p+''U'');
INSERT INTO dbo.[LICHSUTINHTRANG] ([MaChiTiet], [MaNV], [TinhTrangCu], [TinhTrangMoi], [LyDo])
VALUES (@ctdv, @p+''M'', N''Chưa giao'', N''Đã giao'', NULL);
INSERT INTO dbo.[PHIEUKIEMKE] ([SoPhieuKK], [NgayKiemKe], [MaNV_KiemKe], [TrangThaiXacNhan], [MaNV_XacNhan], [NgayXacNhan])
VALUES (@p+''KK'', @now, @p+''U'', N''Chờ xác nhận'', NULL, NULL);
INSERT INTO dbo.[CT_PHIEUKIEMKE] ([SoPhieuKK], [MaSP], [TonHeThong], [TonThucTe], [LyDoChenhLech])
VALUES (@p+''KK'', @p+''S'', 0, 1, N''Chênh lệch kiểm thử'');
INSERT INTO dbo.[KYKETOAN] ([Thang], [Nam], [TrangThai], [NgayChot], [NgayKhoa], [MaNV_Chot])
VALUES (1, @yr, N''Mở'', NULL, NULL, NULL);
SET @ky = CONVERT(bigint, SCOPE_IDENTITY());
INSERT INTO dbo.[BAOCAOTONKHO_THANG] ([MaKy], [MaSP], [TonDau], [SoLuongMua], [SoLuongBan], [TonCuoi])
VALUES (@ky, @p+''S'', 0, 10, 3, 7);
INSERT INTO dbo.[BAOCAODOANHTHU_NGAY] ([MaKy], [Ngay], [SoGiaoDichBan], [DoanhThuBan], [SoGiaoDichDV], [DoanhThuDV], [TongDoanhThuNgay])
VALUES (@ky, DATEFROMPARTS(@yr,1,1), 1, 100, 1, 50, 150);
INSERT INTO dbo.[NHATKYTHAYDOIQUYDINH] ([LoaiQuyDinh], [MaDoiTuong], [GiaTriCu], [GiaTriMoi], [MaNV_CapNhat])
VALUES (''TiLeTraTruoc'', ''THAMSO:1'', N''0.5000'', N''0.6000'', @p+''M'');
IF (SELECT COUNT(*) FROM dbo.THAMSO WHERE MaThamSo=1 AND TiLeTraTruoc BETWEEN 0 AND 1)<>1 THROW 51010,N''Thiếu cấu hình THAMSO hợp lệ.'',1;', 0, N'', N'');

-- TC13 | DICHVU.MaDichVu: chỉ chứa khoảng trắng/tab/xuống dòng
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC13', N'CHECK', N'DICHVU.MaDichVu: chỉ chứa khoảng trắng/tab/xuống dòng', N'', N'INSERT INTO dbo.[DICHVU] ([MaDichVu], [TenDichVu], [DonGiaCoBan], [TinhTrang])
VALUES ('' ''+CHAR(9)+CHAR(10)+CHAR(13), N''Kiểm thử ''+@p+''V'', 100, N''Đang hoạt động'');', 547, N'CK_DICHVU_MaDichVu', N'');

-- TC14 | DICHVU.TenDichVu: chỉ chứa khoảng trắng/tab/xuống dòng
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC14', N'CHECK', N'DICHVU.TenDichVu: chỉ chứa khoảng trắng/tab/xuống dòng', N'', N'INSERT INTO dbo.[DICHVU] ([MaDichVu], [TenDichVu], [DonGiaCoBan], [TinhTrang])
VALUES (@p+''V'', '' ''+CHAR(9)+CHAR(10)+CHAR(13), 100, N''Đang hoạt động'');', 547, N'CK_DICHVU_TenDichVu', N'');

-- TC15 | DONVITINH.MaDVT: chỉ chứa khoảng trắng/tab/xuống dòng
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC15', N'CHECK', N'DONVITINH.MaDVT: chỉ chứa khoảng trắng/tab/xuống dòng', N'', N'INSERT INTO dbo.[DONVITINH] ([MaDVT], [TenDVT], [ChoPhepSoLe])
VALUES ('' ''+CHAR(9)+CHAR(10)+CHAR(13), N''Kiểm thử ''+@p+''D'', 1);', 547, N'CK_DONVITINH_MaDVT', N'');

-- TC16 | DONVITINH.TenDVT: chỉ chứa khoảng trắng/tab/xuống dòng
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC16', N'CHECK', N'DONVITINH.TenDVT: chỉ chứa khoảng trắng/tab/xuống dòng', N'', N'INSERT INTO dbo.[DONVITINH] ([MaDVT], [TenDVT], [ChoPhepSoLe])
VALUES (@p+''D'', '' ''+CHAR(9)+CHAR(10)+CHAR(13), 1);', 547, N'CK_DONVITINH_TenDVT', N'');

-- TC17 | NGUOIDUNG.MaNV: chỉ chứa khoảng trắng/tab/xuống dòng
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC17', N'CHECK', N'NGUOIDUNG.MaNV: chỉ chứa khoảng trắng/tab/xuống dòng', N'', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES ('' ''+CHAR(9)+CHAR(10)+CHAR(13), N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');', 547, N'CK_NGUOIDUNG_MaNV', N'');

-- TC18 | NGUOIDUNG.MatKhau: chỉ chứa khoảng trắng/tab/xuống dòng
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC18', N'CHECK', N'NGUOIDUNG.MatKhau: chỉ chứa khoảng trắng/tab/xuống dòng', N'', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', '' ''+CHAR(9)+CHAR(10)+CHAR(13), 0, N''Đang làm việc'');', 547, N'CK_NGUOIDUNG_MatKhau', N'');

-- TC19 | NGUOIDUNG.TenDangNhap: chỉ chứa khoảng trắng/tab/xuống dòng
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC19', N'CHECK', N'NGUOIDUNG.TenDangNhap: chỉ chứa khoảng trắng/tab/xuống dòng', N'', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', '' ''+CHAR(9)+CHAR(10)+CHAR(13), ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');', 547, N'CK_NGUOIDUNG_TenDangNhap', N'');

-- TC20 | NGUOIDUNG.TenNV: chỉ chứa khoảng trắng/tab/xuống dòng
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC20', N'CHECK', N'NGUOIDUNG.TenNV: chỉ chứa khoảng trắng/tab/xuống dòng', N'', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', '' ''+CHAR(9)+CHAR(10)+CHAR(13), ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');', 547, N'CK_NGUOIDUNG_TenNV', N'');

-- TC21 | NHACUNGCAP.MaNCC: chỉ chứa khoảng trắng/tab/xuống dòng
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC21', N'CHECK', N'NHACUNGCAP.MaNCC: chỉ chứa khoảng trắng/tab/xuống dòng', N'', N'INSERT INTO dbo.[NHACUNGCAP] ([MaNCC], [TenNCC], [TinhTrang])
VALUES ('' ''+CHAR(9)+CHAR(10)+CHAR(13), N''Kiểm thử ''+@p+''N'', N''Đang hợp tác'');', 547, N'CK_NHACUNGCAP_MaNCC', N'');

-- TC22 | NHACUNGCAP.TenNCC: chỉ chứa khoảng trắng/tab/xuống dòng
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC22', N'CHECK', N'NHACUNGCAP.TenNCC: chỉ chứa khoảng trắng/tab/xuống dòng', N'', N'INSERT INTO dbo.[NHACUNGCAP] ([MaNCC], [TenNCC], [TinhTrang])
VALUES (@p+''N'', '' ''+CHAR(9)+CHAR(10)+CHAR(13), N''Đang hợp tác'');', 547, N'CK_NHACUNGCAP_TenNCC', N'');

-- TC23 | LOAISANPHAM.MaLoaiSP: chỉ chứa khoảng trắng/tab/xuống dòng
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC23', N'CHECK', N'LOAISANPHAM.MaLoaiSP: chỉ chứa khoảng trắng/tab/xuống dòng', N'INSERT INTO dbo.[DONVITINH] ([MaDVT], [TenDVT], [ChoPhepSoLe])
VALUES (@p+''D'', N''Kiểm thử ''+@p+''D'', 1);', N'INSERT INTO dbo.[LOAISANPHAM] ([MaLoaiSP], [TenLoaiSP], [MaDVT], [PhanTramLoiNhuan])
VALUES ('' ''+CHAR(9)+CHAR(10)+CHAR(13), N''Kiểm thử ''+@p+''L'', @p+''D'', 0.05);', 547, N'CK_LOAISANPHAM_MaLoaiSP', N'');

-- TC24 | LOAISANPHAM.TenLoaiSP: chỉ chứa khoảng trắng/tab/xuống dòng
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC24', N'CHECK', N'LOAISANPHAM.TenLoaiSP: chỉ chứa khoảng trắng/tab/xuống dòng', N'INSERT INTO dbo.[DONVITINH] ([MaDVT], [TenDVT], [ChoPhepSoLe])
VALUES (@p+''D'', N''Kiểm thử ''+@p+''D'', 1);', N'INSERT INTO dbo.[LOAISANPHAM] ([MaLoaiSP], [TenLoaiSP], [MaDVT], [PhanTramLoiNhuan])
VALUES (@p+''L'', '' ''+CHAR(9)+CHAR(10)+CHAR(13), @p+''D'', 0.05);', 547, N'CK_LOAISANPHAM_TenLoaiSP', N'');

-- TC25 | NHATKYTHAYDOIQUYDINH.GiaTriMoi: chỉ chứa khoảng trắng/tab/xuống dòng
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC25', N'CHECK', N'NHATKYTHAYDOIQUYDINH.GiaTriMoi: chỉ chứa khoảng trắng/tab/xuống dòng', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');', N'INSERT INTO dbo.[NHATKYTHAYDOIQUYDINH] ([LoaiQuyDinh], [MaDoiTuong], [GiaTriCu], [GiaTriMoi], [MaNV_CapNhat])
VALUES (''TiLeTraTruoc'', ''THAMSO:1'', N''0.5000'', '' ''+CHAR(9)+CHAR(10)+CHAR(13), @p+''M'');', 547, N'CK_NHATKYTHAYDOIQUYDINH_GiaTriMoi', N'');

-- TC26 | NHATKYTHAYDOIQUYDINH.LoaiQuyDinh: chỉ chứa khoảng trắng/tab/xuống dòng
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC26', N'CHECK', N'NHATKYTHAYDOIQUYDINH.LoaiQuyDinh: chỉ chứa khoảng trắng/tab/xuống dòng', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');', N'INSERT INTO dbo.[NHATKYTHAYDOIQUYDINH] ([LoaiQuyDinh], [MaDoiTuong], [GiaTriCu], [GiaTriMoi], [MaNV_CapNhat])
VALUES ('' ''+CHAR(9)+CHAR(10)+CHAR(13), ''THAMSO:1'', N''0.5000'', N''0.6000'', @p+''M'');', 547, N'CK_NHATKYTHAYDOIQUYDINH_LoaiQuyDinh', N'');

-- TC27 | NHATKYTHAYDOIQUYDINH.MaDoiTuong: chỉ chứa khoảng trắng/tab/xuống dòng
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC27', N'CHECK', N'NHATKYTHAYDOIQUYDINH.MaDoiTuong: chỉ chứa khoảng trắng/tab/xuống dòng', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');', N'INSERT INTO dbo.[NHATKYTHAYDOIQUYDINH] ([LoaiQuyDinh], [MaDoiTuong], [GiaTriCu], [GiaTriMoi], [MaNV_CapNhat])
VALUES (''TiLeTraTruoc'', '' ''+CHAR(9)+CHAR(10)+CHAR(13), N''0.5000'', N''0.6000'', @p+''M'');', 547, N'CK_NHATKYTHAYDOIQUYDINH_MaDoiTuong', N'');

-- TC28 | PHIEUBANHANG.SoPhieuBan: chỉ chứa khoảng trắng/tab/xuống dòng
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC28', N'CHECK', N'PHIEUBANHANG.SoPhieuBan: chỉ chứa khoảng trắng/tab/xuống dòng', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');', N'INSERT INTO dbo.[PHIEUBANHANG] ([SoPhieuBan], [NgayLap], [MaNV_Lap], [PhuongThucThanhToan], [TongTien], [SoTienNhan])
VALUES ('' ''+CHAR(9)+CHAR(10)+CHAR(13), @now, @p+''U'', N''Tiền mặt'', 100, 100);', 547, N'CK_PHIEUBANHANG_SoPhieuBan', N'');

-- TC29 | PHIEUDICHVU.SoDienThoai: chỉ chứa khoảng trắng/tab/xuống dòng
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC29', N'CHECK', N'PHIEUDICHVU.SoDienThoai: chỉ chứa khoảng trắng/tab/xuống dòng', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');', N'INSERT INTO dbo.[PHIEUDICHVU] ([SoPhieuDV], [NgayLap], [TenKhachHang], [SoDienThoai], [MaNV_Lap], [TiLeTraTruocApDung])
VALUES (@p+''PV'', @now, N''Kiểm thử ''+@p+''KH'', '' ''+CHAR(9)+CHAR(10)+CHAR(13), @p+''U'', 0.5);', 547, N'CK_PHIEUDICHVU_SoDienThoai', N'');

-- TC30 | PHIEUDICHVU.SoPhieuDV: chỉ chứa khoảng trắng/tab/xuống dòng
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC30', N'CHECK', N'PHIEUDICHVU.SoPhieuDV: chỉ chứa khoảng trắng/tab/xuống dòng', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');', N'INSERT INTO dbo.[PHIEUDICHVU] ([SoPhieuDV], [NgayLap], [TenKhachHang], [SoDienThoai], [MaNV_Lap], [TiLeTraTruocApDung])
VALUES ('' ''+CHAR(9)+CHAR(10)+CHAR(13), @now, N''Kiểm thử ''+@p+''KH'', ''0000000000'', @p+''U'', 0.5);', 547, N'CK_PHIEUDICHVU_SoPhieuDV', N'');

-- TC31 | PHIEUDICHVU.TenKhachHang: chỉ chứa khoảng trắng/tab/xuống dòng
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC31', N'CHECK', N'PHIEUDICHVU.TenKhachHang: chỉ chứa khoảng trắng/tab/xuống dòng', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');', N'INSERT INTO dbo.[PHIEUDICHVU] ([SoPhieuDV], [NgayLap], [TenKhachHang], [SoDienThoai], [MaNV_Lap], [TiLeTraTruocApDung])
VALUES (@p+''PV'', @now, '' ''+CHAR(9)+CHAR(10)+CHAR(13), ''0000000000'', @p+''U'', 0.5);', 547, N'CK_PHIEUDICHVU_TenKhachHang', N'');

-- TC32 | PHIEUKIEMKE.SoPhieuKK: chỉ chứa khoảng trắng/tab/xuống dòng
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC32', N'CHECK', N'PHIEUKIEMKE.SoPhieuKK: chỉ chứa khoảng trắng/tab/xuống dòng', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');', N'INSERT INTO dbo.[PHIEUKIEMKE] ([SoPhieuKK], [NgayKiemKe], [MaNV_KiemKe], [TrangThaiXacNhan], [MaNV_XacNhan], [NgayXacNhan])
VALUES ('' ''+CHAR(9)+CHAR(10)+CHAR(13), @now, @p+''U'', N''Chờ xác nhận'', NULL, NULL);', 547, N'CK_PHIEUKIEMKE_SoPhieuKK', N'');

-- TC33 | PHIEUMUAHANG.SoPhieuMua: chỉ chứa khoảng trắng/tab/xuống dòng
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC33', N'CHECK', N'PHIEUMUAHANG.SoPhieuMua: chỉ chứa khoảng trắng/tab/xuống dòng', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NHACUNGCAP] ([MaNCC], [TenNCC], [TinhTrang])
VALUES (@p+''N'', N''Kiểm thử ''+@p+''N'', N''Đang hợp tác'');', N'INSERT INTO dbo.[PHIEUMUAHANG] ([SoPhieuMua], [NgayLap], [MaNCC], [MaNV_Lap], [TrangThaiXuLy], [MaNV_XuLy], [NgayXuLy], [LyDoXuLy])
VALUES ('' ''+CHAR(9)+CHAR(10)+CHAR(13), @now, @p+''N'', @p+''U'', N''Chờ duyệt'', NULL, NULL, NULL);', 547, N'CK_PHIEUMUAHANG_SoPhieuMua', N'');

-- TC34 | SANPHAM.MaSP: chỉ chứa khoảng trắng/tab/xuống dòng
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC34', N'CHECK', N'SANPHAM.MaSP: chỉ chứa khoảng trắng/tab/xuống dòng', N'INSERT INTO dbo.[DONVITINH] ([MaDVT], [TenDVT], [ChoPhepSoLe])
VALUES (@p+''D'', N''Kiểm thử ''+@p+''D'', 1);
INSERT INTO dbo.[LOAISANPHAM] ([MaLoaiSP], [TenLoaiSP], [MaDVT], [PhanTramLoiNhuan])
VALUES (@p+''L'', N''Kiểm thử ''+@p+''L'', @p+''D'', 0.05);', N'INSERT INTO dbo.[SANPHAM] ([MaSP], [TenSP], [MaLoaiSP], [DonGiaMua], [SoLuongTon], [TinhTrang])
VALUES ('' ''+CHAR(9)+CHAR(10)+CHAR(13), N''Kiểm thử ''+@p+''S'', @p+''L'', 100, 0, N''Đang kinh doanh'');', 547, N'CK_SANPHAM_MaSP', N'');

-- TC35 | SANPHAM.TenSP: chỉ chứa khoảng trắng/tab/xuống dòng
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC35', N'CHECK', N'SANPHAM.TenSP: chỉ chứa khoảng trắng/tab/xuống dòng', N'INSERT INTO dbo.[DONVITINH] ([MaDVT], [TenDVT], [ChoPhepSoLe])
VALUES (@p+''D'', N''Kiểm thử ''+@p+''D'', 1);
INSERT INTO dbo.[LOAISANPHAM] ([MaLoaiSP], [TenLoaiSP], [MaDVT], [PhanTramLoiNhuan])
VALUES (@p+''L'', N''Kiểm thử ''+@p+''L'', @p+''D'', 0.05);', N'INSERT INTO dbo.[SANPHAM] ([MaSP], [TenSP], [MaLoaiSP], [DonGiaMua], [SoLuongTon], [TinhTrang])
VALUES (@p+''S'', '' ''+CHAR(9)+CHAR(10)+CHAR(13), @p+''L'', 100, 0, N''Đang kinh doanh'');', 547, N'CK_SANPHAM_TenSP', N'');

-- TC36 | THUTIENDICHVU.MaPhieuThuDV: chỉ chứa khoảng trắng/tab/xuống dòng
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC36', N'CHECK', N'THUTIENDICHVU.MaPhieuThuDV: chỉ chứa khoảng trắng/tab/xuống dòng', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[PHIEUDICHVU] ([SoPhieuDV], [NgayLap], [TenKhachHang], [SoDienThoai], [MaNV_Lap], [TiLeTraTruocApDung])
VALUES (@p+''PV'', @now, N''Kiểm thử ''+@p+''KH'', ''0000000000'', @p+''U'', 0.5);', N'INSERT INTO dbo.[THUTIENDICHVU] ([MaPhieuThuDV], [SoPhieuDV], [NgayThu], [SoTienThu], [LoaiThu], [HinhThucThanhToan], [MaNV_Thu])
VALUES ('' ''+CHAR(9)+CHAR(10)+CHAR(13), @p+''PV'', @now, 50, N''Thu trả trước'', N''Tiền mặt'', @p+''U'');', 547, N'CK_THUTIENDICHVU_MaPhieuThuDV', N'');

-- TC37 | DICHVU: DonGiaCoBan không hợp lệ
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC37', N'CHECK', N'DICHVU: DonGiaCoBan không hợp lệ', N'', N'INSERT INTO dbo.[DICHVU] ([MaDichVu], [TenDichVu], [DonGiaCoBan], [TinhTrang])
VALUES (@p+''V'', N''Kiểm thử ''+@p+''V'', -1, N''Đang hoạt động'');', 547, N'CK_DICHVU_DonGiaCoBan', N'');

-- TC38 | DICHVU: TinhTrang không hợp lệ
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC38', N'CHECK', N'DICHVU: TinhTrang không hợp lệ', N'', N'INSERT INTO dbo.[DICHVU] ([MaDichVu], [TenDichVu], [DonGiaCoBan], [TinhTrang])
VALUES (@p+''V'', N''Kiểm thử ''+@p+''V'', 100, N''Sai'');', 547, N'CK_DICHVU_TinhTrang', N'');

-- TC39 | NGUOIDUNG: TinhTrang không hợp lệ
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC39', N'CHECK', N'NGUOIDUNG: TinhTrang không hợp lệ', N'', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Sai'');', 547, N'CK_NGUOIDUNG_TinhTrang', N'');

-- TC40 | NHACUNGCAP: TinhTrang không hợp lệ
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC40', N'CHECK', N'NHACUNGCAP: TinhTrang không hợp lệ', N'', N'INSERT INTO dbo.[NHACUNGCAP] ([MaNCC], [TenNCC], [TinhTrang])
VALUES (@p+''N'', N''Kiểm thử ''+@p+''N'', N''Sai'');', 547, N'CK_NHACUNGCAP_TinhTrang', N'');

-- TC41 | THAMSO: MaThamSo không hợp lệ
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC41', N'CHECK', N'THAMSO: MaThamSo không hợp lệ', N'', N'INSERT INTO dbo.[THAMSO] ([MaThamSo], [TiLeTraTruoc])
VALUES (2, 0.5);', 547, N'CK_THAMSO_MaThamSo', N'');

-- TC42 | LOAISANPHAM: PhanTramLoiNhuan không hợp lệ
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC42', N'CHECK', N'LOAISANPHAM: PhanTramLoiNhuan không hợp lệ', N'INSERT INTO dbo.[DONVITINH] ([MaDVT], [TenDVT], [ChoPhepSoLe])
VALUES (@p+''D'', N''Kiểm thử ''+@p+''D'', 1);', N'INSERT INTO dbo.[LOAISANPHAM] ([MaLoaiSP], [TenLoaiSP], [MaDVT], [PhanTramLoiNhuan])
VALUES (@p+''L'', N''Kiểm thử ''+@p+''L'', @p+''D'', -0.01);', 547, N'CK_LOAISANPHAM_PhanTramLoiNhuan', N'');

-- TC43 | KYKETOAN: Nam không hợp lệ
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC43', N'CHECK', N'KYKETOAN: Nam không hợp lệ', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');', N'INSERT INTO dbo.[KYKETOAN] ([Thang], [Nam], [TrangThai], [NgayChot], [NgayKhoa], [MaNV_Chot])
VALUES (1, 1999, N''Mở'', NULL, NULL, NULL);', 547, N'CK_KYKETOAN_Nam', N'');

-- TC44 | KYKETOAN: Thang không hợp lệ
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC44', N'CHECK', N'KYKETOAN: Thang không hợp lệ', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');', N'INSERT INTO dbo.[KYKETOAN] ([Thang], [Nam], [TrangThai], [NgayChot], [NgayKhoa], [MaNV_Chot])
VALUES (13, @yr, N''Mở'', NULL, NULL, NULL);', 547, N'CK_KYKETOAN_Thang', N'');

-- TC45 | KYKETOAN: NgayKhoa không hợp lệ
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC45', N'CHECK', N'KYKETOAN: NgayKhoa không hợp lệ', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');', N'INSERT INTO dbo.[KYKETOAN] ([Thang], [Nam], [TrangThai], [NgayChot], [NgayKhoa], [MaNV_Chot])
VALUES (1, @yr, N''Đã khóa'', @now, DATEADD(second,-1,@now), @p+''M'');', 547, N'CK_KYKETOAN_NgayKhoa', N'');

-- TC46 | KYKETOAN: ThongTinChotKy không hợp lệ
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC46', N'CHECK', N'KYKETOAN: ThongTinChotKy không hợp lệ', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');', N'INSERT INTO dbo.[KYKETOAN] ([Thang], [Nam], [TrangThai], [NgayChot], [NgayKhoa], [MaNV_Chot])
VALUES (1, @yr, N''Đã chốt'', NULL, NULL, NULL);', 547, N'CK_KYKETOAN_ThongTinChotKy', N'');

-- TC47 | KYKETOAN: TrangThai không hợp lệ
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC47', N'CHECK', N'KYKETOAN: TrangThai không hợp lệ', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');', N'INSERT INTO dbo.[KYKETOAN] ([Thang], [Nam], [TrangThai], [NgayChot], [NgayKhoa], [MaNV_Chot])
VALUES (1, @yr, N''Sai'', NULL, NULL, NULL);', 547, N'CK_KYKETOAN_TrangThai', N'CK_KYKETOAN_ThongTinChotKy');

-- TC48 | PHIEUBANHANG: PhuongThucThanhToan không hợp lệ
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC48', N'CHECK', N'PHIEUBANHANG: PhuongThucThanhToan không hợp lệ', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');', N'INSERT INTO dbo.[PHIEUBANHANG] ([SoPhieuBan], [NgayLap], [MaNV_Lap], [PhuongThucThanhToan], [TongTien], [SoTienNhan])
VALUES (@p+''PB'', @now, @p+''U'', N''Sai'', 100, 100);', 547, N'CK_PHIEUBANHANG_PhuongThucThanhToan', N'CK_PHIEUBANHANG_ThanhToan');

-- TC49 | PHIEUBANHANG: SoTienNhan không hợp lệ
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC49', N'CHECK', N'PHIEUBANHANG: SoTienNhan không hợp lệ', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');', N'INSERT INTO dbo.[PHIEUBANHANG] ([SoPhieuBan], [NgayLap], [MaNV_Lap], [PhuongThucThanhToan], [TongTien], [SoTienNhan])
VALUES (@p+''PB'', @now, @p+''U'', N''Tiền mặt'', 0, -1);', 547, N'CK_PHIEUBANHANG_SoTienNhan', N'CK_PHIEUBANHANG_ThanhToan');

-- TC50 | PHIEUBANHANG: ThanhToan không hợp lệ
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC50', N'CHECK', N'PHIEUBANHANG: ThanhToan không hợp lệ', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');', N'INSERT INTO dbo.[PHIEUBANHANG] ([SoPhieuBan], [NgayLap], [MaNV_Lap], [PhuongThucThanhToan], [TongTien], [SoTienNhan])
VALUES (@p+''PB'', @now, @p+''U'', N''Tiền mặt'', 100, 99);', 547, N'CK_PHIEUBANHANG_ThanhToan', N'');

-- TC51 | PHIEUBANHANG: TongTien không hợp lệ
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC51', N'CHECK', N'PHIEUBANHANG: TongTien không hợp lệ', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');', N'INSERT INTO dbo.[PHIEUBANHANG] ([SoPhieuBan], [NgayLap], [MaNV_Lap], [PhuongThucThanhToan], [TongTien], [SoTienNhan])
VALUES (@p+''PB'', @now, @p+''U'', N''Tiền mặt'', -1, 0);', 547, N'CK_PHIEUBANHANG_TongTien', N'');

-- TC52 | PHIEUDICHVU: TiLeTraTruocApDung không hợp lệ
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC52', N'CHECK', N'PHIEUDICHVU: TiLeTraTruocApDung không hợp lệ', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');', N'INSERT INTO dbo.[PHIEUDICHVU] ([SoPhieuDV], [NgayLap], [TenKhachHang], [SoDienThoai], [MaNV_Lap], [TiLeTraTruocApDung])
VALUES (@p+''PV'', @now, N''Kiểm thử ''+@p+''KH'', ''0000000000'', @p+''U'', 1.1);', 547, N'CK_PHIEUDICHVU_TiLeTraTruocApDung', N'');

-- TC53 | PHIEUKIEMKE: NgayXacNhan không hợp lệ
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC53', N'CHECK', N'PHIEUKIEMKE: NgayXacNhan không hợp lệ', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');', N'INSERT INTO dbo.[PHIEUKIEMKE] ([SoPhieuKK], [NgayKiemKe], [MaNV_KiemKe], [TrangThaiXacNhan], [MaNV_XacNhan], [NgayXacNhan])
VALUES (@p+''KK'', @now, @p+''U'', N''Đã xác nhận'', @p+''M'', DATEADD(second,-1,@now));', 547, N'CK_PHIEUKIEMKE_NgayXacNhan', N'');

-- TC54 | PHIEUKIEMKE: NguoiXacNhan không hợp lệ
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC54', N'CHECK', N'PHIEUKIEMKE: NguoiXacNhan không hợp lệ', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');', N'INSERT INTO dbo.[PHIEUKIEMKE] ([SoPhieuKK], [NgayKiemKe], [MaNV_KiemKe], [TrangThaiXacNhan], [MaNV_XacNhan], [NgayXacNhan])
VALUES (@p+''KK'', @now, @p+''U'', N''Đã xác nhận'', @p+''U'', @now);', 547, N'CK_PHIEUKIEMKE_NguoiXacNhan', N'');

-- TC55 | PHIEUKIEMKE: ThongTinXacNhan không hợp lệ
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC55', N'CHECK', N'PHIEUKIEMKE: ThongTinXacNhan không hợp lệ', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');', N'INSERT INTO dbo.[PHIEUKIEMKE] ([SoPhieuKK], [NgayKiemKe], [MaNV_KiemKe], [TrangThaiXacNhan], [MaNV_XacNhan], [NgayXacNhan])
VALUES (@p+''KK'', @now, @p+''U'', N''Đã xác nhận'', NULL, NULL);', 547, N'CK_PHIEUKIEMKE_ThongTinXacNhan', N'');

-- TC56 | PHIEUKIEMKE: TrangThaiXacNhan không hợp lệ
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC56', N'CHECK', N'PHIEUKIEMKE: TrangThaiXacNhan không hợp lệ', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');', N'INSERT INTO dbo.[PHIEUKIEMKE] ([SoPhieuKK], [NgayKiemKe], [MaNV_KiemKe], [TrangThaiXacNhan], [MaNV_XacNhan], [NgayXacNhan])
VALUES (@p+''KK'', @now, @p+''U'', N''Sai'', NULL, NULL);', 547, N'CK_PHIEUKIEMKE_TrangThaiXacNhan', N'CK_PHIEUKIEMKE_ThongTinXacNhan');

-- TC57 | PHIEUMUAHANG: NgayXuLy không hợp lệ
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC57', N'CHECK', N'PHIEUMUAHANG: NgayXuLy không hợp lệ', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NHACUNGCAP] ([MaNCC], [TenNCC], [TinhTrang])
VALUES (@p+''N'', N''Kiểm thử ''+@p+''N'', N''Đang hợp tác'');', N'INSERT INTO dbo.[PHIEUMUAHANG] ([SoPhieuMua], [NgayLap], [MaNCC], [MaNV_Lap], [TrangThaiXuLy], [MaNV_XuLy], [NgayXuLy], [LyDoXuLy])
VALUES (@p+''PM'', @now, @p+''N'', @p+''U'', N''Đã duyệt'', @p+''M'', DATEADD(second,-1,@now), NULL);', 547, N'CK_PHIEUMUAHANG_NgayXuLy', N'');

-- TC58 | PHIEUMUAHANG: NguoiXuLy không hợp lệ
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC58', N'CHECK', N'PHIEUMUAHANG: NguoiXuLy không hợp lệ', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NHACUNGCAP] ([MaNCC], [TenNCC], [TinhTrang])
VALUES (@p+''N'', N''Kiểm thử ''+@p+''N'', N''Đang hợp tác'');', N'INSERT INTO dbo.[PHIEUMUAHANG] ([SoPhieuMua], [NgayLap], [MaNCC], [MaNV_Lap], [TrangThaiXuLy], [MaNV_XuLy], [NgayXuLy], [LyDoXuLy])
VALUES (@p+''PM'', @now, @p+''N'', @p+''U'', N''Đã duyệt'', @p+''U'', @now, NULL);', 547, N'CK_PHIEUMUAHANG_NguoiXuLy', N'');

-- TC59 | PHIEUMUAHANG: ThongTinXuLy không hợp lệ
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC59', N'CHECK', N'PHIEUMUAHANG: ThongTinXuLy không hợp lệ', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NHACUNGCAP] ([MaNCC], [TenNCC], [TinhTrang])
VALUES (@p+''N'', N''Kiểm thử ''+@p+''N'', N''Đang hợp tác'');', N'INSERT INTO dbo.[PHIEUMUAHANG] ([SoPhieuMua], [NgayLap], [MaNCC], [MaNV_Lap], [TrangThaiXuLy], [MaNV_XuLy], [NgayXuLy], [LyDoXuLy])
VALUES (@p+''PM'', @now, @p+''N'', @p+''U'', N''Từ chối'', @p+''M'', @now, NULL);', 547, N'CK_PHIEUMUAHANG_ThongTinXuLy', N'');

-- TC60 | SANPHAM: DonGiaMua không hợp lệ
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC60', N'CHECK', N'SANPHAM: DonGiaMua không hợp lệ', N'INSERT INTO dbo.[DONVITINH] ([MaDVT], [TenDVT], [ChoPhepSoLe])
VALUES (@p+''D'', N''Kiểm thử ''+@p+''D'', 1);
INSERT INTO dbo.[LOAISANPHAM] ([MaLoaiSP], [TenLoaiSP], [MaDVT], [PhanTramLoiNhuan])
VALUES (@p+''L'', N''Kiểm thử ''+@p+''L'', @p+''D'', 0.05);', N'INSERT INTO dbo.[SANPHAM] ([MaSP], [TenSP], [MaLoaiSP], [DonGiaMua], [SoLuongTon], [TinhTrang])
VALUES (@p+''S'', N''Kiểm thử ''+@p+''S'', @p+''L'', -1, 0, N''Đang kinh doanh'');', 547, N'CK_SANPHAM_DonGiaMua', N'');

-- TC61 | SANPHAM: TinhTrang không hợp lệ
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC61', N'CHECK', N'SANPHAM: TinhTrang không hợp lệ', N'INSERT INTO dbo.[DONVITINH] ([MaDVT], [TenDVT], [ChoPhepSoLe])
VALUES (@p+''D'', N''Kiểm thử ''+@p+''D'', 1);
INSERT INTO dbo.[LOAISANPHAM] ([MaLoaiSP], [TenLoaiSP], [MaDVT], [PhanTramLoiNhuan])
VALUES (@p+''L'', N''Kiểm thử ''+@p+''L'', @p+''D'', 0.05);', N'INSERT INTO dbo.[SANPHAM] ([MaSP], [TenSP], [MaLoaiSP], [DonGiaMua], [SoLuongTon], [TinhTrang])
VALUES (@p+''S'', N''Kiểm thử ''+@p+''S'', @p+''L'', 100, 0, N''Sai'');', 547, N'CK_SANPHAM_TinhTrang', N'');

-- TC62 | BAOCAODOANHTHU_NGAY: DoanhThuBan không hợp lệ
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC62', N'CHECK', N'BAOCAODOANHTHU_NGAY: DoanhThuBan không hợp lệ', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[KYKETOAN] ([Thang], [Nam], [TrangThai], [NgayChot], [NgayKhoa], [MaNV_Chot])
VALUES (1, @yr, N''Mở'', NULL, NULL, NULL);
SET @ky = CONVERT(bigint, SCOPE_IDENTITY());', N'INSERT INTO dbo.[BAOCAODOANHTHU_NGAY] ([MaKy], [Ngay], [SoGiaoDichBan], [DoanhThuBan], [SoGiaoDichDV], [DoanhThuDV], [TongDoanhThuNgay])
VALUES (@ky, DATEFROMPARTS(@yr,1,1), 1, -1, 1, 50, 49);', 547, N'CK_BAOCAODOANHTHU_NGAY_DoanhThuBan', N'');

-- TC63 | BAOCAODOANHTHU_NGAY: DoanhThuDV không hợp lệ
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC63', N'CHECK', N'BAOCAODOANHTHU_NGAY: DoanhThuDV không hợp lệ', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[KYKETOAN] ([Thang], [Nam], [TrangThai], [NgayChot], [NgayKhoa], [MaNV_Chot])
VALUES (1, @yr, N''Mở'', NULL, NULL, NULL);
SET @ky = CONVERT(bigint, SCOPE_IDENTITY());', N'INSERT INTO dbo.[BAOCAODOANHTHU_NGAY] ([MaKy], [Ngay], [SoGiaoDichBan], [DoanhThuBan], [SoGiaoDichDV], [DoanhThuDV], [TongDoanhThuNgay])
VALUES (@ky, DATEFROMPARTS(@yr,1,1), 1, 100, 1, -1, 99);', 547, N'CK_BAOCAODOANHTHU_NGAY_DoanhThuDV', N'');

-- TC64 | BAOCAODOANHTHU_NGAY: PhatSinh không hợp lệ
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC64', N'CHECK', N'BAOCAODOANHTHU_NGAY: PhatSinh không hợp lệ', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[KYKETOAN] ([Thang], [Nam], [TrangThai], [NgayChot], [NgayKhoa], [MaNV_Chot])
VALUES (1, @yr, N''Mở'', NULL, NULL, NULL);
SET @ky = CONVERT(bigint, SCOPE_IDENTITY());', N'INSERT INTO dbo.[BAOCAODOANHTHU_NGAY] ([MaKy], [Ngay], [SoGiaoDichBan], [DoanhThuBan], [SoGiaoDichDV], [DoanhThuDV], [TongDoanhThuNgay])
VALUES (@ky, DATEFROMPARTS(@yr,1,1), 0, 0, 0, 0, 0);', 547, N'CK_BAOCAODOANHTHU_NGAY_PhatSinh', N'');

-- TC65 | BAOCAODOANHTHU_NGAY: SoGiaoDichBan không hợp lệ
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC65', N'CHECK', N'BAOCAODOANHTHU_NGAY: SoGiaoDichBan không hợp lệ', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[KYKETOAN] ([Thang], [Nam], [TrangThai], [NgayChot], [NgayKhoa], [MaNV_Chot])
VALUES (1, @yr, N''Mở'', NULL, NULL, NULL);
SET @ky = CONVERT(bigint, SCOPE_IDENTITY());', N'INSERT INTO dbo.[BAOCAODOANHTHU_NGAY] ([MaKy], [Ngay], [SoGiaoDichBan], [DoanhThuBan], [SoGiaoDichDV], [DoanhThuDV], [TongDoanhThuNgay])
VALUES (@ky, DATEFROMPARTS(@yr,1,1), -1, 100, 1, 50, 150);', 547, N'CK_BAOCAODOANHTHU_NGAY_SoGiaoDichBan', N'');

-- TC66 | BAOCAODOANHTHU_NGAY: SoGiaoDichDV không hợp lệ
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC66', N'CHECK', N'BAOCAODOANHTHU_NGAY: SoGiaoDichDV không hợp lệ', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[KYKETOAN] ([Thang], [Nam], [TrangThai], [NgayChot], [NgayKhoa], [MaNV_Chot])
VALUES (1, @yr, N''Mở'', NULL, NULL, NULL);
SET @ky = CONVERT(bigint, SCOPE_IDENTITY());', N'INSERT INTO dbo.[BAOCAODOANHTHU_NGAY] ([MaKy], [Ngay], [SoGiaoDichBan], [DoanhThuBan], [SoGiaoDichDV], [DoanhThuDV], [TongDoanhThuNgay])
VALUES (@ky, DATEFROMPARTS(@yr,1,1), 1, 100, -1, 50, 150);', 547, N'CK_BAOCAODOANHTHU_NGAY_SoGiaoDichDV', N'');

-- TC67 | BAOCAODOANHTHU_NGAY: TongDoanhThu không hợp lệ
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC67', N'CHECK', N'BAOCAODOANHTHU_NGAY: TongDoanhThu không hợp lệ', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[KYKETOAN] ([Thang], [Nam], [TrangThai], [NgayChot], [NgayKhoa], [MaNV_Chot])
VALUES (1, @yr, N''Mở'', NULL, NULL, NULL);
SET @ky = CONVERT(bigint, SCOPE_IDENTITY());', N'INSERT INTO dbo.[BAOCAODOANHTHU_NGAY] ([MaKy], [Ngay], [SoGiaoDichBan], [DoanhThuBan], [SoGiaoDichDV], [DoanhThuDV], [TongDoanhThuNgay])
VALUES (@ky, DATEFROMPARTS(@yr,1,1), 1, 100, 1, 50, 151);', 547, N'CK_BAOCAODOANHTHU_NGAY_TongDoanhThu', N'');

-- TC68 | CT_PHIEUDICHVU: ChiPhiRieng không hợp lệ
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC68', N'CHECK', N'CT_PHIEUDICHVU: ChiPhiRieng không hợp lệ', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[PHIEUDICHVU] ([SoPhieuDV], [NgayLap], [TenKhachHang], [SoDienThoai], [MaNV_Lap], [TiLeTraTruocApDung])
VALUES (@p+''PV'', @now, N''Kiểm thử ''+@p+''KH'', ''0000000000'', @p+''U'', 0.5);
INSERT INTO dbo.[DICHVU] ([MaDichVu], [TenDichVu], [DonGiaCoBan], [TinhTrang])
VALUES (@p+''V'', N''Kiểm thử ''+@p+''V'', 100, N''Đang hoạt động'');', N'INSERT INTO dbo.[CT_PHIEUDICHVU] ([SoPhieuDV], [SoDong], [MaDichVu], [DonGiaDichVu], [ChiPhiRieng], [SoLuong], [TraTruoc], [NgayGiaoDuKien], [TinhTrang], [MoTaMonDo], [TinhTrangTiepNhan])
VALUES (@p+''PV'', 1, @p+''V'', 100, -1, 1, 50, DATEADD(day,1,CONVERT(date,@now)), N''Chưa giao'', NULL, NULL);', 547, N'CK_CT_PHIEUDICHVU_ChiPhiRieng', N'');

-- TC69 | CT_PHIEUDICHVU: DonGiaDichVu không hợp lệ
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC69', N'CHECK', N'CT_PHIEUDICHVU: DonGiaDichVu không hợp lệ', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[PHIEUDICHVU] ([SoPhieuDV], [NgayLap], [TenKhachHang], [SoDienThoai], [MaNV_Lap], [TiLeTraTruocApDung])
VALUES (@p+''PV'', @now, N''Kiểm thử ''+@p+''KH'', ''0000000000'', @p+''U'', 0.5);
INSERT INTO dbo.[DICHVU] ([MaDichVu], [TenDichVu], [DonGiaCoBan], [TinhTrang])
VALUES (@p+''V'', N''Kiểm thử ''+@p+''V'', 100, N''Đang hoạt động'');', N'INSERT INTO dbo.[CT_PHIEUDICHVU] ([SoPhieuDV], [SoDong], [MaDichVu], [DonGiaDichVu], [ChiPhiRieng], [SoLuong], [TraTruoc], [NgayGiaoDuKien], [TinhTrang], [MoTaMonDo], [TinhTrangTiepNhan])
VALUES (@p+''PV'', 1, @p+''V'', -1, 100, 1, 50, DATEADD(day,1,CONVERT(date,@now)), N''Chưa giao'', NULL, NULL);', 547, N'CK_CT_PHIEUDICHVU_DonGiaDichVu', N'');

-- TC70 | CT_PHIEUDICHVU: MonDo không hợp lệ
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC70', N'CHECK', N'CT_PHIEUDICHVU: MonDo không hợp lệ', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[PHIEUDICHVU] ([SoPhieuDV], [NgayLap], [TenKhachHang], [SoDienThoai], [MaNV_Lap], [TiLeTraTruocApDung])
VALUES (@p+''PV'', @now, N''Kiểm thử ''+@p+''KH'', ''0000000000'', @p+''U'', 0.5);
INSERT INTO dbo.[DICHVU] ([MaDichVu], [TenDichVu], [DonGiaCoBan], [TinhTrang])
VALUES (@p+''V'', N''Kiểm thử ''+@p+''V'', 100, N''Đang hoạt động'');', N'INSERT INTO dbo.[CT_PHIEUDICHVU] ([SoPhieuDV], [SoDong], [MaDichVu], [DonGiaDichVu], [ChiPhiRieng], [SoLuong], [TraTruoc], [NgayGiaoDuKien], [TinhTrang], [MoTaMonDo], [TinhTrangTiepNhan])
VALUES (@p+''PV'', 1, @p+''V'', 100, 0, 1, 50, DATEADD(day,1,CONVERT(date,@now)), N''Chưa giao'', N''Nhẫn'', NULL);', 547, N'CK_CT_PHIEUDICHVU_MonDo', N'');

-- TC71 | CT_PHIEUDICHVU: SoDong không hợp lệ
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC71', N'CHECK', N'CT_PHIEUDICHVU: SoDong không hợp lệ', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[PHIEUDICHVU] ([SoPhieuDV], [NgayLap], [TenKhachHang], [SoDienThoai], [MaNV_Lap], [TiLeTraTruocApDung])
VALUES (@p+''PV'', @now, N''Kiểm thử ''+@p+''KH'', ''0000000000'', @p+''U'', 0.5);
INSERT INTO dbo.[DICHVU] ([MaDichVu], [TenDichVu], [DonGiaCoBan], [TinhTrang])
VALUES (@p+''V'', N''Kiểm thử ''+@p+''V'', 100, N''Đang hoạt động'');', N'INSERT INTO dbo.[CT_PHIEUDICHVU] ([SoPhieuDV], [SoDong], [MaDichVu], [DonGiaDichVu], [ChiPhiRieng], [SoLuong], [TraTruoc], [NgayGiaoDuKien], [TinhTrang], [MoTaMonDo], [TinhTrangTiepNhan])
VALUES (@p+''PV'', 0, @p+''V'', 100, 0, 1, 50, DATEADD(day,1,CONVERT(date,@now)), N''Chưa giao'', NULL, NULL);', 547, N'CK_CT_PHIEUDICHVU_SoDong', N'');

-- TC72 | CT_PHIEUDICHVU: SoLuong không hợp lệ
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC72', N'CHECK', N'CT_PHIEUDICHVU: SoLuong không hợp lệ', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[PHIEUDICHVU] ([SoPhieuDV], [NgayLap], [TenKhachHang], [SoDienThoai], [MaNV_Lap], [TiLeTraTruocApDung])
VALUES (@p+''PV'', @now, N''Kiểm thử ''+@p+''KH'', ''0000000000'', @p+''U'', 0.5);
INSERT INTO dbo.[DICHVU] ([MaDichVu], [TenDichVu], [DonGiaCoBan], [TinhTrang])
VALUES (@p+''V'', N''Kiểm thử ''+@p+''V'', 100, N''Đang hoạt động'');', N'INSERT INTO dbo.[CT_PHIEUDICHVU] ([SoPhieuDV], [SoDong], [MaDichVu], [DonGiaDichVu], [ChiPhiRieng], [SoLuong], [TraTruoc], [NgayGiaoDuKien], [TinhTrang], [MoTaMonDo], [TinhTrangTiepNhan])
VALUES (@p+''PV'', 1, @p+''V'', 100, 0, 0, 0, DATEADD(day,1,CONVERT(date,@now)), N''Chưa giao'', NULL, NULL);', 547, N'CK_CT_PHIEUDICHVU_SoLuong', N'');

-- TC73 | CT_PHIEUDICHVU: TinhTrang không hợp lệ
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC73', N'CHECK', N'CT_PHIEUDICHVU: TinhTrang không hợp lệ', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[PHIEUDICHVU] ([SoPhieuDV], [NgayLap], [TenKhachHang], [SoDienThoai], [MaNV_Lap], [TiLeTraTruocApDung])
VALUES (@p+''PV'', @now, N''Kiểm thử ''+@p+''KH'', ''0000000000'', @p+''U'', 0.5);
INSERT INTO dbo.[DICHVU] ([MaDichVu], [TenDichVu], [DonGiaCoBan], [TinhTrang])
VALUES (@p+''V'', N''Kiểm thử ''+@p+''V'', 100, N''Đang hoạt động'');', N'INSERT INTO dbo.[CT_PHIEUDICHVU] ([SoPhieuDV], [SoDong], [MaDichVu], [DonGiaDichVu], [ChiPhiRieng], [SoLuong], [TraTruoc], [NgayGiaoDuKien], [TinhTrang], [MoTaMonDo], [TinhTrangTiepNhan])
VALUES (@p+''PV'', 1, @p+''V'', 100, 0, 1, 50, DATEADD(day,1,CONVERT(date,@now)), N''Sai'', NULL, NULL);', 547, N'CK_CT_PHIEUDICHVU_TinhTrang', N'');

-- TC74 | CT_PHIEUDICHVU: TraTruoc không hợp lệ
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC74', N'CHECK', N'CT_PHIEUDICHVU: TraTruoc không hợp lệ', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[PHIEUDICHVU] ([SoPhieuDV], [NgayLap], [TenKhachHang], [SoDienThoai], [MaNV_Lap], [TiLeTraTruocApDung])
VALUES (@p+''PV'', @now, N''Kiểm thử ''+@p+''KH'', ''0000000000'', @p+''U'', 0.5);
INSERT INTO dbo.[DICHVU] ([MaDichVu], [TenDichVu], [DonGiaCoBan], [TinhTrang])
VALUES (@p+''V'', N''Kiểm thử ''+@p+''V'', 100, N''Đang hoạt động'');', N'INSERT INTO dbo.[CT_PHIEUDICHVU] ([SoPhieuDV], [SoDong], [MaDichVu], [DonGiaDichVu], [ChiPhiRieng], [SoLuong], [TraTruoc], [NgayGiaoDuKien], [TinhTrang], [MoTaMonDo], [TinhTrangTiepNhan])
VALUES (@p+''PV'', 1, @p+''V'', 100, 0, 1, 101, DATEADD(day,1,CONVERT(date,@now)), N''Chưa giao'', NULL, NULL);', 547, N'CK_CT_PHIEUDICHVU_TraTruoc', N'');

-- TC75 | THUTIENDICHVU: HinhThucThanhToan không hợp lệ
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC75', N'CHECK', N'THUTIENDICHVU: HinhThucThanhToan không hợp lệ', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[PHIEUDICHVU] ([SoPhieuDV], [NgayLap], [TenKhachHang], [SoDienThoai], [MaNV_Lap], [TiLeTraTruocApDung])
VALUES (@p+''PV'', @now, N''Kiểm thử ''+@p+''KH'', ''0000000000'', @p+''U'', 0.5);', N'INSERT INTO dbo.[THUTIENDICHVU] ([MaPhieuThuDV], [SoPhieuDV], [NgayThu], [SoTienThu], [LoaiThu], [HinhThucThanhToan], [MaNV_Thu])
VALUES (@p+''PT'', @p+''PV'', @now, 50, N''Thu trả trước'', N''Sai'', @p+''U'');', 547, N'CK_THUTIENDICHVU_HinhThucThanhToan', N'');

-- TC76 | THUTIENDICHVU: LoaiThu không hợp lệ
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC76', N'CHECK', N'THUTIENDICHVU: LoaiThu không hợp lệ', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[PHIEUDICHVU] ([SoPhieuDV], [NgayLap], [TenKhachHang], [SoDienThoai], [MaNV_Lap], [TiLeTraTruocApDung])
VALUES (@p+''PV'', @now, N''Kiểm thử ''+@p+''KH'', ''0000000000'', @p+''U'', 0.5);', N'INSERT INTO dbo.[THUTIENDICHVU] ([MaPhieuThuDV], [SoPhieuDV], [NgayThu], [SoTienThu], [LoaiThu], [HinhThucThanhToan], [MaNV_Thu])
VALUES (@p+''PT'', @p+''PV'', @now, 50, N''Sai'', N''Tiền mặt'', @p+''U'');', 547, N'CK_THUTIENDICHVU_LoaiThu', N'');

-- TC77 | THUTIENDICHVU: SoTienThu không hợp lệ
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC77', N'CHECK', N'THUTIENDICHVU: SoTienThu không hợp lệ', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[PHIEUDICHVU] ([SoPhieuDV], [NgayLap], [TenKhachHang], [SoDienThoai], [MaNV_Lap], [TiLeTraTruocApDung])
VALUES (@p+''PV'', @now, N''Kiểm thử ''+@p+''KH'', ''0000000000'', @p+''U'', 0.5);', N'INSERT INTO dbo.[THUTIENDICHVU] ([MaPhieuThuDV], [SoPhieuDV], [NgayThu], [SoTienThu], [LoaiThu], [HinhThucThanhToan], [MaNV_Thu])
VALUES (@p+''PT'', @p+''PV'', @now, 0, N''Thu trả trước'', N''Tiền mặt'', @p+''U'');', 547, N'CK_THUTIENDICHVU_SoTienThu', N'');

-- TC78 | BAOCAOTONKHO_THANG: CongThuc không hợp lệ
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC78', N'CHECK', N'BAOCAOTONKHO_THANG: CongThuc không hợp lệ', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[KYKETOAN] ([Thang], [Nam], [TrangThai], [NgayChot], [NgayKhoa], [MaNV_Chot])
VALUES (1, @yr, N''Mở'', NULL, NULL, NULL);
SET @ky = CONVERT(bigint, SCOPE_IDENTITY());
INSERT INTO dbo.[DONVITINH] ([MaDVT], [TenDVT], [ChoPhepSoLe])
VALUES (@p+''D'', N''Kiểm thử ''+@p+''D'', 1);
INSERT INTO dbo.[LOAISANPHAM] ([MaLoaiSP], [TenLoaiSP], [MaDVT], [PhanTramLoiNhuan])
VALUES (@p+''L'', N''Kiểm thử ''+@p+''L'', @p+''D'', 0.05);
INSERT INTO dbo.[SANPHAM] ([MaSP], [TenSP], [MaLoaiSP], [DonGiaMua], [SoLuongTon], [TinhTrang])
VALUES (@p+''S'', N''Kiểm thử ''+@p+''S'', @p+''L'', 100, 0, N''Đang kinh doanh'');', N'INSERT INTO dbo.[BAOCAOTONKHO_THANG] ([MaKy], [MaSP], [TonDau], [SoLuongMua], [SoLuongBan], [TonCuoi])
VALUES (@ky, @p+''S'', 0, 10, 3, 8);', 547, N'CK_BAOCAOTONKHO_THANG_CongThuc', N'');

-- TC79 | BAOCAOTONKHO_THANG: SoLuongBan không hợp lệ
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC79', N'CHECK', N'BAOCAOTONKHO_THANG: SoLuongBan không hợp lệ', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[KYKETOAN] ([Thang], [Nam], [TrangThai], [NgayChot], [NgayKhoa], [MaNV_Chot])
VALUES (1, @yr, N''Mở'', NULL, NULL, NULL);
SET @ky = CONVERT(bigint, SCOPE_IDENTITY());
INSERT INTO dbo.[DONVITINH] ([MaDVT], [TenDVT], [ChoPhepSoLe])
VALUES (@p+''D'', N''Kiểm thử ''+@p+''D'', 1);
INSERT INTO dbo.[LOAISANPHAM] ([MaLoaiSP], [TenLoaiSP], [MaDVT], [PhanTramLoiNhuan])
VALUES (@p+''L'', N''Kiểm thử ''+@p+''L'', @p+''D'', 0.05);
INSERT INTO dbo.[SANPHAM] ([MaSP], [TenSP], [MaLoaiSP], [DonGiaMua], [SoLuongTon], [TinhTrang])
VALUES (@p+''S'', N''Kiểm thử ''+@p+''S'', @p+''L'', 100, 0, N''Đang kinh doanh'');', N'INSERT INTO dbo.[BAOCAOTONKHO_THANG] ([MaKy], [MaSP], [TonDau], [SoLuongMua], [SoLuongBan], [TonCuoi])
VALUES (@ky, @p+''S'', 0, 10, -1, 11);', 547, N'CK_BAOCAOTONKHO_THANG_SoLuongBan', N'');

-- TC80 | BAOCAOTONKHO_THANG: SoLuongMua không hợp lệ
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC80', N'CHECK', N'BAOCAOTONKHO_THANG: SoLuongMua không hợp lệ', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[KYKETOAN] ([Thang], [Nam], [TrangThai], [NgayChot], [NgayKhoa], [MaNV_Chot])
VALUES (1, @yr, N''Mở'', NULL, NULL, NULL);
SET @ky = CONVERT(bigint, SCOPE_IDENTITY());
INSERT INTO dbo.[DONVITINH] ([MaDVT], [TenDVT], [ChoPhepSoLe])
VALUES (@p+''D'', N''Kiểm thử ''+@p+''D'', 1);
INSERT INTO dbo.[LOAISANPHAM] ([MaLoaiSP], [TenLoaiSP], [MaDVT], [PhanTramLoiNhuan])
VALUES (@p+''L'', N''Kiểm thử ''+@p+''L'', @p+''D'', 0.05);
INSERT INTO dbo.[SANPHAM] ([MaSP], [TenSP], [MaLoaiSP], [DonGiaMua], [SoLuongTon], [TinhTrang])
VALUES (@p+''S'', N''Kiểm thử ''+@p+''S'', @p+''L'', 100, 0, N''Đang kinh doanh'');', N'INSERT INTO dbo.[BAOCAOTONKHO_THANG] ([MaKy], [MaSP], [TonDau], [SoLuongMua], [SoLuongBan], [TonCuoi])
VALUES (@ky, @p+''S'', 10, -1, 3, 6);', 547, N'CK_BAOCAOTONKHO_THANG_SoLuongMua', N'');

-- TC81 | BAOCAOTONKHO_THANG: TonCuoi không hợp lệ
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC81', N'CHECK', N'BAOCAOTONKHO_THANG: TonCuoi không hợp lệ', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[KYKETOAN] ([Thang], [Nam], [TrangThai], [NgayChot], [NgayKhoa], [MaNV_Chot])
VALUES (1, @yr, N''Mở'', NULL, NULL, NULL);
SET @ky = CONVERT(bigint, SCOPE_IDENTITY());
INSERT INTO dbo.[DONVITINH] ([MaDVT], [TenDVT], [ChoPhepSoLe])
VALUES (@p+''D'', N''Kiểm thử ''+@p+''D'', 1);
INSERT INTO dbo.[LOAISANPHAM] ([MaLoaiSP], [TenLoaiSP], [MaDVT], [PhanTramLoiNhuan])
VALUES (@p+''L'', N''Kiểm thử ''+@p+''L'', @p+''D'', 0.05);
INSERT INTO dbo.[SANPHAM] ([MaSP], [TenSP], [MaLoaiSP], [DonGiaMua], [SoLuongTon], [TinhTrang])
VALUES (@p+''S'', N''Kiểm thử ''+@p+''S'', @p+''L'', 100, 0, N''Đang kinh doanh'');', N'INSERT INTO dbo.[BAOCAOTONKHO_THANG] ([MaKy], [MaSP], [TonDau], [SoLuongMua], [SoLuongBan], [TonCuoi])
VALUES (@ky, @p+''S'', 0, 10, 11, -1);', 547, N'CK_BAOCAOTONKHO_THANG_TonCuoi', N'');

-- TC82 | BAOCAOTONKHO_THANG: TonDau không hợp lệ
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC82', N'CHECK', N'BAOCAOTONKHO_THANG: TonDau không hợp lệ', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[KYKETOAN] ([Thang], [Nam], [TrangThai], [NgayChot], [NgayKhoa], [MaNV_Chot])
VALUES (1, @yr, N''Mở'', NULL, NULL, NULL);
SET @ky = CONVERT(bigint, SCOPE_IDENTITY());
INSERT INTO dbo.[DONVITINH] ([MaDVT], [TenDVT], [ChoPhepSoLe])
VALUES (@p+''D'', N''Kiểm thử ''+@p+''D'', 1);
INSERT INTO dbo.[LOAISANPHAM] ([MaLoaiSP], [TenLoaiSP], [MaDVT], [PhanTramLoiNhuan])
VALUES (@p+''L'', N''Kiểm thử ''+@p+''L'', @p+''D'', 0.05);
INSERT INTO dbo.[SANPHAM] ([MaSP], [TenSP], [MaLoaiSP], [DonGiaMua], [SoLuongTon], [TinhTrang])
VALUES (@p+''S'', N''Kiểm thử ''+@p+''S'', @p+''L'', 100, 0, N''Đang kinh doanh'');', N'INSERT INTO dbo.[BAOCAOTONKHO_THANG] ([MaKy], [MaSP], [TonDau], [SoLuongMua], [SoLuongBan], [TonCuoi])
VALUES (@ky, @p+''S'', -1, 10, 3, 6);', 547, N'CK_BAOCAOTONKHO_THANG_TonDau', N'');

-- TC83 | CT_PHIEUBANHANG: DonGiaBan không hợp lệ
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC83', N'CHECK', N'CT_PHIEUBANHANG: DonGiaBan không hợp lệ', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[PHIEUBANHANG] ([SoPhieuBan], [NgayLap], [MaNV_Lap], [PhuongThucThanhToan], [TongTien], [SoTienNhan])
VALUES (@p+''PB'', @now, @p+''U'', N''Tiền mặt'', 100, 100);
INSERT INTO dbo.[DONVITINH] ([MaDVT], [TenDVT], [ChoPhepSoLe])
VALUES (@p+''D'', N''Kiểm thử ''+@p+''D'', 1);
INSERT INTO dbo.[LOAISANPHAM] ([MaLoaiSP], [TenLoaiSP], [MaDVT], [PhanTramLoiNhuan])
VALUES (@p+''L'', N''Kiểm thử ''+@p+''L'', @p+''D'', 0.05);
INSERT INTO dbo.[SANPHAM] ([MaSP], [TenSP], [MaLoaiSP], [DonGiaMua], [SoLuongTon], [TinhTrang])
VALUES (@p+''S'', N''Kiểm thử ''+@p+''S'', @p+''L'', 100, 0, N''Đang kinh doanh'');', N'INSERT INTO dbo.[CT_PHIEUBANHANG] ([SoPhieuBan], [SoDong], [MaSP], [SoLuong], [DonGiaBan])
VALUES (@p+''PB'', 1, @p+''S'', 1, -1);', 547, N'CK_CT_PHIEUBANHANG_DonGiaBan', N'');

-- TC84 | CT_PHIEUBANHANG: SoDong không hợp lệ
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC84', N'CHECK', N'CT_PHIEUBANHANG: SoDong không hợp lệ', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[PHIEUBANHANG] ([SoPhieuBan], [NgayLap], [MaNV_Lap], [PhuongThucThanhToan], [TongTien], [SoTienNhan])
VALUES (@p+''PB'', @now, @p+''U'', N''Tiền mặt'', 100, 100);
INSERT INTO dbo.[DONVITINH] ([MaDVT], [TenDVT], [ChoPhepSoLe])
VALUES (@p+''D'', N''Kiểm thử ''+@p+''D'', 1);
INSERT INTO dbo.[LOAISANPHAM] ([MaLoaiSP], [TenLoaiSP], [MaDVT], [PhanTramLoiNhuan])
VALUES (@p+''L'', N''Kiểm thử ''+@p+''L'', @p+''D'', 0.05);
INSERT INTO dbo.[SANPHAM] ([MaSP], [TenSP], [MaLoaiSP], [DonGiaMua], [SoLuongTon], [TinhTrang])
VALUES (@p+''S'', N''Kiểm thử ''+@p+''S'', @p+''L'', 100, 0, N''Đang kinh doanh'');', N'INSERT INTO dbo.[CT_PHIEUBANHANG] ([SoPhieuBan], [SoDong], [MaSP], [SoLuong], [DonGiaBan])
VALUES (@p+''PB'', 0, @p+''S'', 1, 100);', 547, N'CK_CT_PHIEUBANHANG_SoDong', N'');

-- TC85 | CT_PHIEUBANHANG: SoLuong không hợp lệ
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC85', N'CHECK', N'CT_PHIEUBANHANG: SoLuong không hợp lệ', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[PHIEUBANHANG] ([SoPhieuBan], [NgayLap], [MaNV_Lap], [PhuongThucThanhToan], [TongTien], [SoTienNhan])
VALUES (@p+''PB'', @now, @p+''U'', N''Tiền mặt'', 100, 100);
INSERT INTO dbo.[DONVITINH] ([MaDVT], [TenDVT], [ChoPhepSoLe])
VALUES (@p+''D'', N''Kiểm thử ''+@p+''D'', 1);
INSERT INTO dbo.[LOAISANPHAM] ([MaLoaiSP], [TenLoaiSP], [MaDVT], [PhanTramLoiNhuan])
VALUES (@p+''L'', N''Kiểm thử ''+@p+''L'', @p+''D'', 0.05);
INSERT INTO dbo.[SANPHAM] ([MaSP], [TenSP], [MaLoaiSP], [DonGiaMua], [SoLuongTon], [TinhTrang])
VALUES (@p+''S'', N''Kiểm thử ''+@p+''S'', @p+''L'', 100, 0, N''Đang kinh doanh'');', N'INSERT INTO dbo.[CT_PHIEUBANHANG] ([SoPhieuBan], [SoDong], [MaSP], [SoLuong], [DonGiaBan])
VALUES (@p+''PB'', 1, @p+''S'', 0, 100);', 547, N'CK_CT_PHIEUBANHANG_SoLuong', N'');

-- TC86 | CT_PHIEUKIEMKE: LyDoChenhLech không hợp lệ
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC86', N'CHECK', N'CT_PHIEUKIEMKE: LyDoChenhLech không hợp lệ', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[PHIEUKIEMKE] ([SoPhieuKK], [NgayKiemKe], [MaNV_KiemKe], [TrangThaiXacNhan], [MaNV_XacNhan], [NgayXacNhan])
VALUES (@p+''KK'', @now, @p+''U'', N''Chờ xác nhận'', NULL, NULL);
INSERT INTO dbo.[DONVITINH] ([MaDVT], [TenDVT], [ChoPhepSoLe])
VALUES (@p+''D'', N''Kiểm thử ''+@p+''D'', 1);
INSERT INTO dbo.[LOAISANPHAM] ([MaLoaiSP], [TenLoaiSP], [MaDVT], [PhanTramLoiNhuan])
VALUES (@p+''L'', N''Kiểm thử ''+@p+''L'', @p+''D'', 0.05);
INSERT INTO dbo.[SANPHAM] ([MaSP], [TenSP], [MaLoaiSP], [DonGiaMua], [SoLuongTon], [TinhTrang])
VALUES (@p+''S'', N''Kiểm thử ''+@p+''S'', @p+''L'', 100, 0, N''Đang kinh doanh'');', N'INSERT INTO dbo.[CT_PHIEUKIEMKE] ([SoPhieuKK], [MaSP], [TonHeThong], [TonThucTe], [LyDoChenhLech])
VALUES (@p+''KK'', @p+''S'', 0, 1, NULL);', 547, N'CK_CT_PHIEUKIEMKE_LyDoChenhLech', N'');

-- TC87 | CT_PHIEUKIEMKE: TonHeThong không hợp lệ
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC87', N'CHECK', N'CT_PHIEUKIEMKE: TonHeThong không hợp lệ', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[PHIEUKIEMKE] ([SoPhieuKK], [NgayKiemKe], [MaNV_KiemKe], [TrangThaiXacNhan], [MaNV_XacNhan], [NgayXacNhan])
VALUES (@p+''KK'', @now, @p+''U'', N''Chờ xác nhận'', NULL, NULL);
INSERT INTO dbo.[DONVITINH] ([MaDVT], [TenDVT], [ChoPhepSoLe])
VALUES (@p+''D'', N''Kiểm thử ''+@p+''D'', 1);
INSERT INTO dbo.[LOAISANPHAM] ([MaLoaiSP], [TenLoaiSP], [MaDVT], [PhanTramLoiNhuan])
VALUES (@p+''L'', N''Kiểm thử ''+@p+''L'', @p+''D'', 0.05);
INSERT INTO dbo.[SANPHAM] ([MaSP], [TenSP], [MaLoaiSP], [DonGiaMua], [SoLuongTon], [TinhTrang])
VALUES (@p+''S'', N''Kiểm thử ''+@p+''S'', @p+''L'', 100, 0, N''Đang kinh doanh'');', N'INSERT INTO dbo.[CT_PHIEUKIEMKE] ([SoPhieuKK], [MaSP], [TonHeThong], [TonThucTe], [LyDoChenhLech])
VALUES (@p+''KK'', @p+''S'', -1, 1, N''Chênh lệch kiểm thử'');', 547, N'CK_CT_PHIEUKIEMKE_TonHeThong', N'');

-- TC88 | CT_PHIEUKIEMKE: TonThucTe không hợp lệ
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC88', N'CHECK', N'CT_PHIEUKIEMKE: TonThucTe không hợp lệ', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[PHIEUKIEMKE] ([SoPhieuKK], [NgayKiemKe], [MaNV_KiemKe], [TrangThaiXacNhan], [MaNV_XacNhan], [NgayXacNhan])
VALUES (@p+''KK'', @now, @p+''U'', N''Chờ xác nhận'', NULL, NULL);
INSERT INTO dbo.[DONVITINH] ([MaDVT], [TenDVT], [ChoPhepSoLe])
VALUES (@p+''D'', N''Kiểm thử ''+@p+''D'', 1);
INSERT INTO dbo.[LOAISANPHAM] ([MaLoaiSP], [TenLoaiSP], [MaDVT], [PhanTramLoiNhuan])
VALUES (@p+''L'', N''Kiểm thử ''+@p+''L'', @p+''D'', 0.05);
INSERT INTO dbo.[SANPHAM] ([MaSP], [TenSP], [MaLoaiSP], [DonGiaMua], [SoLuongTon], [TinhTrang])
VALUES (@p+''S'', N''Kiểm thử ''+@p+''S'', @p+''L'', 100, 0, N''Đang kinh doanh'');', N'INSERT INTO dbo.[CT_PHIEUKIEMKE] ([SoPhieuKK], [MaSP], [TonHeThong], [TonThucTe], [LyDoChenhLech])
VALUES (@p+''KK'', @p+''S'', 0, -1, N''Chênh lệch kiểm thử'');', 547, N'CK_CT_PHIEUKIEMKE_TonThucTe', N'');

-- TC89 | CT_PHIEUMUAHANG: SoDong không hợp lệ
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC89', N'CHECK', N'CT_PHIEUMUAHANG: SoDong không hợp lệ', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NHACUNGCAP] ([MaNCC], [TenNCC], [TinhTrang])
VALUES (@p+''N'', N''Kiểm thử ''+@p+''N'', N''Đang hợp tác'');
INSERT INTO dbo.[PHIEUMUAHANG] ([SoPhieuMua], [NgayLap], [MaNCC], [MaNV_Lap], [TrangThaiXuLy], [MaNV_XuLy], [NgayXuLy], [LyDoXuLy])
VALUES (@p+''PM'', @now, @p+''N'', @p+''U'', N''Chờ duyệt'', NULL, NULL, NULL);
INSERT INTO dbo.[DONVITINH] ([MaDVT], [TenDVT], [ChoPhepSoLe])
VALUES (@p+''D'', N''Kiểm thử ''+@p+''D'', 1);
INSERT INTO dbo.[LOAISANPHAM] ([MaLoaiSP], [TenLoaiSP], [MaDVT], [PhanTramLoiNhuan])
VALUES (@p+''L'', N''Kiểm thử ''+@p+''L'', @p+''D'', 0.05);
INSERT INTO dbo.[SANPHAM] ([MaSP], [TenSP], [MaLoaiSP], [DonGiaMua], [SoLuongTon], [TinhTrang])
VALUES (@p+''S'', N''Kiểm thử ''+@p+''S'', @p+''L'', 100, 0, N''Đang kinh doanh'');', N'INSERT INTO dbo.[CT_PHIEUMUAHANG] ([SoPhieuMua], [SoDong], [MaSP], [SoLuong], [DonGiaMua])
VALUES (@p+''PM'', 0, @p+''S'', 1, 100);', 547, N'CK_CT_PHIEUMUAHANG_SoDong', N'');

-- TC90 | CT_PHIEUMUAHANG: SoLuong không hợp lệ
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC90', N'CHECK', N'CT_PHIEUMUAHANG: SoLuong không hợp lệ', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NHACUNGCAP] ([MaNCC], [TenNCC], [TinhTrang])
VALUES (@p+''N'', N''Kiểm thử ''+@p+''N'', N''Đang hợp tác'');
INSERT INTO dbo.[PHIEUMUAHANG] ([SoPhieuMua], [NgayLap], [MaNCC], [MaNV_Lap], [TrangThaiXuLy], [MaNV_XuLy], [NgayXuLy], [LyDoXuLy])
VALUES (@p+''PM'', @now, @p+''N'', @p+''U'', N''Chờ duyệt'', NULL, NULL, NULL);
INSERT INTO dbo.[DONVITINH] ([MaDVT], [TenDVT], [ChoPhepSoLe])
VALUES (@p+''D'', N''Kiểm thử ''+@p+''D'', 1);
INSERT INTO dbo.[LOAISANPHAM] ([MaLoaiSP], [TenLoaiSP], [MaDVT], [PhanTramLoiNhuan])
VALUES (@p+''L'', N''Kiểm thử ''+@p+''L'', @p+''D'', 0.05);
INSERT INTO dbo.[SANPHAM] ([MaSP], [TenSP], [MaLoaiSP], [DonGiaMua], [SoLuongTon], [TinhTrang])
VALUES (@p+''S'', N''Kiểm thử ''+@p+''S'', @p+''L'', 100, 0, N''Đang kinh doanh'');', N'INSERT INTO dbo.[CT_PHIEUMUAHANG] ([SoPhieuMua], [SoDong], [MaSP], [SoLuong], [DonGiaMua])
VALUES (@p+''PM'', 1, @p+''S'', 0, 100);', 547, N'CK_CT_PHIEUMUAHANG_SoLuong', N'');

-- TC91 | LICHSUTINHTRANG: LyDo không hợp lệ
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC91', N'CHECK', N'LICHSUTINHTRANG: LyDo không hợp lệ', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[PHIEUDICHVU] ([SoPhieuDV], [NgayLap], [TenKhachHang], [SoDienThoai], [MaNV_Lap], [TiLeTraTruocApDung])
VALUES (@p+''PV'', @now, N''Kiểm thử ''+@p+''KH'', ''0000000000'', @p+''U'', 0.5);
INSERT INTO dbo.[DICHVU] ([MaDichVu], [TenDichVu], [DonGiaCoBan], [TinhTrang])
VALUES (@p+''V'', N''Kiểm thử ''+@p+''V'', 100, N''Đang hoạt động'');
INSERT INTO dbo.[CT_PHIEUDICHVU] ([SoPhieuDV], [SoDong], [MaDichVu], [DonGiaDichVu], [ChiPhiRieng], [SoLuong], [TraTruoc], [NgayGiaoDuKien], [TinhTrang], [MoTaMonDo], [TinhTrangTiepNhan])
VALUES (@p+''PV'', 1, @p+''V'', 100, 0, 1, 50, DATEADD(day,1,CONVERT(date,@now)), N''Chưa giao'', NULL, NULL);
SET @ctdv = CONVERT(bigint, SCOPE_IDENTITY());', N'INSERT INTO dbo.[LICHSUTINHTRANG] ([MaChiTiet], [MaNV], [TinhTrangCu], [TinhTrangMoi], [LyDo])
VALUES (@ctdv, @p+''M'', N''Đã giao'', N''Chưa giao'', '' ''+CHAR(9)+CHAR(10)+CHAR(13));', 547, N'CK_LICHSUTINHTRANG_LyDo', N'');

-- TC92 | LICHSUTINHTRANG: ThayDoi không hợp lệ
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC92', N'CHECK', N'LICHSUTINHTRANG: ThayDoi không hợp lệ', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[PHIEUDICHVU] ([SoPhieuDV], [NgayLap], [TenKhachHang], [SoDienThoai], [MaNV_Lap], [TiLeTraTruocApDung])
VALUES (@p+''PV'', @now, N''Kiểm thử ''+@p+''KH'', ''0000000000'', @p+''U'', 0.5);
INSERT INTO dbo.[DICHVU] ([MaDichVu], [TenDichVu], [DonGiaCoBan], [TinhTrang])
VALUES (@p+''V'', N''Kiểm thử ''+@p+''V'', 100, N''Đang hoạt động'');
INSERT INTO dbo.[CT_PHIEUDICHVU] ([SoPhieuDV], [SoDong], [MaDichVu], [DonGiaDichVu], [ChiPhiRieng], [SoLuong], [TraTruoc], [NgayGiaoDuKien], [TinhTrang], [MoTaMonDo], [TinhTrangTiepNhan])
VALUES (@p+''PV'', 1, @p+''V'', 100, 0, 1, 50, DATEADD(day,1,CONVERT(date,@now)), N''Chưa giao'', NULL, NULL);
SET @ctdv = CONVERT(bigint, SCOPE_IDENTITY());', N'INSERT INTO dbo.[LICHSUTINHTRANG] ([MaChiTiet], [MaNV], [TinhTrangCu], [TinhTrangMoi], [LyDo])
VALUES (@ctdv, @p+''M'', N''Chưa giao'', N''Chưa giao'', NULL);', 547, N'CK_LICHSUTINHTRANG_ThayDoi', N'');

-- TC93 | LICHSUTINHTRANG: TinhTrangCu không hợp lệ
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC93', N'CHECK', N'LICHSUTINHTRANG: TinhTrangCu không hợp lệ', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[PHIEUDICHVU] ([SoPhieuDV], [NgayLap], [TenKhachHang], [SoDienThoai], [MaNV_Lap], [TiLeTraTruocApDung])
VALUES (@p+''PV'', @now, N''Kiểm thử ''+@p+''KH'', ''0000000000'', @p+''U'', 0.5);
INSERT INTO dbo.[DICHVU] ([MaDichVu], [TenDichVu], [DonGiaCoBan], [TinhTrang])
VALUES (@p+''V'', N''Kiểm thử ''+@p+''V'', 100, N''Đang hoạt động'');
INSERT INTO dbo.[CT_PHIEUDICHVU] ([SoPhieuDV], [SoDong], [MaDichVu], [DonGiaDichVu], [ChiPhiRieng], [SoLuong], [TraTruoc], [NgayGiaoDuKien], [TinhTrang], [MoTaMonDo], [TinhTrangTiepNhan])
VALUES (@p+''PV'', 1, @p+''V'', 100, 0, 1, 50, DATEADD(day,1,CONVERT(date,@now)), N''Chưa giao'', NULL, NULL);
SET @ctdv = CONVERT(bigint, SCOPE_IDENTITY());', N'INSERT INTO dbo.[LICHSUTINHTRANG] ([MaChiTiet], [MaNV], [TinhTrangCu], [TinhTrangMoi], [LyDo])
VALUES (@ctdv, @p+''M'', N''Sai'', N''Đã giao'', NULL);', 547, N'CK_LICHSUTINHTRANG_TinhTrangCu', N'');

-- TC94 | LICHSUTINHTRANG: TinhTrangMoi không hợp lệ
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC94', N'CHECK', N'LICHSUTINHTRANG: TinhTrangMoi không hợp lệ', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[PHIEUDICHVU] ([SoPhieuDV], [NgayLap], [TenKhachHang], [SoDienThoai], [MaNV_Lap], [TiLeTraTruocApDung])
VALUES (@p+''PV'', @now, N''Kiểm thử ''+@p+''KH'', ''0000000000'', @p+''U'', 0.5);
INSERT INTO dbo.[DICHVU] ([MaDichVu], [TenDichVu], [DonGiaCoBan], [TinhTrang])
VALUES (@p+''V'', N''Kiểm thử ''+@p+''V'', 100, N''Đang hoạt động'');
INSERT INTO dbo.[CT_PHIEUDICHVU] ([SoPhieuDV], [SoDong], [MaDichVu], [DonGiaDichVu], [ChiPhiRieng], [SoLuong], [TraTruoc], [NgayGiaoDuKien], [TinhTrang], [MoTaMonDo], [TinhTrangTiepNhan])
VALUES (@p+''PV'', 1, @p+''V'', 100, 0, 1, 50, DATEADD(day,1,CONVERT(date,@now)), N''Chưa giao'', NULL, NULL);
SET @ctdv = CONVERT(bigint, SCOPE_IDENTITY());', N'INSERT INTO dbo.[LICHSUTINHTRANG] ([MaChiTiet], [MaNV], [TinhTrangCu], [TinhTrangMoi], [LyDo])
VALUES (@ctdv, @p+''M'', N''Chưa giao'', N''Sai'', NULL);', 547, N'CK_LICHSUTINHTRANG_TinhTrangMoi', N'');

-- TC95 | Tỷ lệ trả trước âm
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC95', N'CHECK', N'Tỷ lệ trả trước âm', N'', N'UPDATE dbo.THAMSO SET TiLeTraTruoc = -0.0001 WHERE MaThamSo = 1;', 547, N'CK_THAMSO_TiLeTraTruoc', N'');

-- TC96 | Đơn giá chi tiết phiếu mua âm
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC96', N'CHECK', N'Đơn giá chi tiết phiếu mua âm', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NHACUNGCAP] ([MaNCC], [TenNCC], [TinhTrang])
VALUES (@p+''N'', N''Kiểm thử ''+@p+''N'', N''Đang hợp tác'');
INSERT INTO dbo.[PHIEUMUAHANG] ([SoPhieuMua], [NgayLap], [MaNCC], [MaNV_Lap], [TrangThaiXuLy], [MaNV_XuLy], [NgayXuLy], [LyDoXuLy])
VALUES (@p+''PM'', @now, @p+''N'', @p+''U'', N''Chờ duyệt'', NULL, NULL, NULL);
INSERT INTO dbo.[DONVITINH] ([MaDVT], [TenDVT], [ChoPhepSoLe])
VALUES (@p+''D'', N''Kiểm thử ''+@p+''D'', 1);
INSERT INTO dbo.[LOAISANPHAM] ([MaLoaiSP], [TenLoaiSP], [MaDVT], [PhanTramLoiNhuan])
VALUES (@p+''L'', N''Kiểm thử ''+@p+''L'', @p+''D'', 0.05);
INSERT INTO dbo.[SANPHAM] ([MaSP], [TenSP], [MaLoaiSP], [DonGiaMua], [SoLuongTon], [TinhTrang])
VALUES (@p+''S'', N''Kiểm thử ''+@p+''S'', @p+''L'', 100, 0, N''Đang kinh doanh'');', N'INSERT INTO dbo.[CT_PHIEUMUAHANG] ([SoPhieuMua], [SoDong], [MaSP], [SoLuong], [DonGiaMua])
VALUES (@p+''PM'', 1, @p+''S'', 1, -0.01);', 547, N'CK_CT_PHIEUMUAHANG_DonGiaMua', N'');

-- TC97 | Phiếu đã duyệt thiếu người và ngày xử lý
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC97', N'CHECK', N'Phiếu đã duyệt thiếu người và ngày xử lý', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NHACUNGCAP] ([MaNCC], [TenNCC], [TinhTrang])
VALUES (@p+''N'', N''Kiểm thử ''+@p+''N'', N''Đang hợp tác'');', N'INSERT INTO dbo.[PHIEUMUAHANG] ([SoPhieuMua], [NgayLap], [MaNCC], [MaNV_Lap], [TrangThaiXuLy], [MaNV_XuLy], [NgayXuLy], [LyDoXuLy])
VALUES (@p+''PM'', @now, @p+''N'', @p+''U'', N''Đã duyệt'', NULL, NULL, NULL);', 547, N'CK_PHIEUMUAHANG_ThongTinXuLy', N'');

-- TC98 | Từ chối phiếu mua nhưng lý do toàn khoảng trắng
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC98', N'CHECK', N'Từ chối phiếu mua nhưng lý do toàn khoảng trắng', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NHACUNGCAP] ([MaNCC], [TenNCC], [TinhTrang])
VALUES (@p+''N'', N''Kiểm thử ''+@p+''N'', N''Đang hợp tác'');', N'INSERT INTO dbo.[PHIEUMUAHANG] ([SoPhieuMua], [NgayLap], [MaNCC], [MaNV_Lap], [TrangThaiXuLy], [MaNV_XuLy], [NgayXuLy], [LyDoXuLy])
VALUES (@p+''PM'', @now, @p+''N'', @p+''U'', N''Từ chối'', @p+''M'', @now, '' ''+CHAR(9)+CHAR(10)+CHAR(13));', 547, N'CK_PHIEUMUAHANG_ThongTinXuLy', N'');

-- TC99 | Phiếu chờ duyệt có thông tin xử lý
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC99', N'CHECK', N'Phiếu chờ duyệt có thông tin xử lý', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NHACUNGCAP] ([MaNCC], [TenNCC], [TinhTrang])
VALUES (@p+''N'', N''Kiểm thử ''+@p+''N'', N''Đang hợp tác'');', N'INSERT INTO dbo.[PHIEUMUAHANG] ([SoPhieuMua], [NgayLap], [MaNCC], [MaNV_Lap], [TrangThaiXuLy], [MaNV_XuLy], [NgayXuLy], [LyDoXuLy])
VALUES (@p+''PM'', @now, @p+''N'', @p+''U'', N''Chờ duyệt'', @p+''M'', @now, NULL);', 547, N'CK_PHIEUMUAHANG_ThongTinXuLy', N'');

-- TC100 | Chuyển khoản không đúng tổng tiền
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC100', N'CHECK', N'Chuyển khoản không đúng tổng tiền', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');', N'INSERT INTO dbo.[PHIEUBANHANG] ([SoPhieuBan], [NgayLap], [MaNV_Lap], [PhuongThucThanhToan], [TongTien], [SoTienNhan])
VALUES (@p+''PB'', @now, @p+''U'', N''Chuyển khoản'', 100, 101);', 547, N'CK_PHIEUBANHANG_ThanhToan', N'');

-- TC101 | Trả trước âm
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC101', N'CHECK', N'Trả trước âm', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[PHIEUDICHVU] ([SoPhieuDV], [NgayLap], [TenKhachHang], [SoDienThoai], [MaNV_Lap], [TiLeTraTruocApDung])
VALUES (@p+''PV'', @now, N''Kiểm thử ''+@p+''KH'', ''0000000000'', @p+''U'', 0.5);
INSERT INTO dbo.[DICHVU] ([MaDichVu], [TenDichVu], [DonGiaCoBan], [TinhTrang])
VALUES (@p+''V'', N''Kiểm thử ''+@p+''V'', 100, N''Đang hoạt động'');', N'INSERT INTO dbo.[CT_PHIEUDICHVU] ([SoPhieuDV], [SoDong], [MaDichVu], [DonGiaDichVu], [ChiPhiRieng], [SoLuong], [TraTruoc], [NgayGiaoDuKien], [TinhTrang], [MoTaMonDo], [TinhTrangTiepNhan])
VALUES (@p+''PV'', 1, @p+''V'', 100, 0, 1, -0.01, DATEADD(day,1,CONVERT(date,@now)), N''Chưa giao'', NULL, NULL);', 547, N'CK_CT_PHIEUDICHVU_TraTruoc', N'');

-- TC102 | Nhận giữ món đồ nhưng số lượng khác 1
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC102', N'CHECK', N'Nhận giữ món đồ nhưng số lượng khác 1', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[PHIEUDICHVU] ([SoPhieuDV], [NgayLap], [TenKhachHang], [SoDienThoai], [MaNV_Lap], [TiLeTraTruocApDung])
VALUES (@p+''PV'', @now, N''Kiểm thử ''+@p+''KH'', ''0000000000'', @p+''U'', 0.5);
INSERT INTO dbo.[DICHVU] ([MaDichVu], [TenDichVu], [DonGiaCoBan], [TinhTrang])
VALUES (@p+''V'', N''Kiểm thử ''+@p+''V'', 100, N''Đang hoạt động'');', N'INSERT INTO dbo.[CT_PHIEUDICHVU] ([SoPhieuDV], [SoDong], [MaDichVu], [DonGiaDichVu], [ChiPhiRieng], [SoLuong], [TraTruoc], [NgayGiaoDuKien], [TinhTrang], [MoTaMonDo], [TinhTrangTiepNhan])
VALUES (@p+''PV'', 1, @p+''V'', 100, 0, 2, 50, DATEADD(day,1,CONVERT(date,@now)), N''Chưa giao'', N''Nhẫn'', N''Tốt'');', 547, N'CK_CT_PHIEUDICHVU_MonDo', N'');

-- TC103 | Mô tả món đồ chỉ chứa khoảng trắng
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC103', N'CHECK', N'Mô tả món đồ chỉ chứa khoảng trắng', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[PHIEUDICHVU] ([SoPhieuDV], [NgayLap], [TenKhachHang], [SoDienThoai], [MaNV_Lap], [TiLeTraTruocApDung])
VALUES (@p+''PV'', @now, N''Kiểm thử ''+@p+''KH'', ''0000000000'', @p+''U'', 0.5);
INSERT INTO dbo.[DICHVU] ([MaDichVu], [TenDichVu], [DonGiaCoBan], [TinhTrang])
VALUES (@p+''V'', N''Kiểm thử ''+@p+''V'', 100, N''Đang hoạt động'');', N'INSERT INTO dbo.[CT_PHIEUDICHVU] ([SoPhieuDV], [SoDong], [MaDichVu], [DonGiaDichVu], [ChiPhiRieng], [SoLuong], [TraTruoc], [NgayGiaoDuKien], [TinhTrang], [MoTaMonDo], [TinhTrangTiepNhan])
VALUES (@p+''PV'', 1, @p+''V'', 100, 0, 1, 50, DATEADD(day,1,CONVERT(date,@now)), N''Chưa giao'', '' ''+CHAR(9)+CHAR(10)+CHAR(13), N''Tốt'');', 547, N'CK_CT_PHIEUDICHVU_MonDo', N'');

-- TC104 | Kiểm kê chênh lệch nhưng lý do toàn khoảng trắng
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC104', N'CHECK', N'Kiểm kê chênh lệch nhưng lý do toàn khoảng trắng', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[PHIEUKIEMKE] ([SoPhieuKK], [NgayKiemKe], [MaNV_KiemKe], [TrangThaiXacNhan], [MaNV_XacNhan], [NgayXacNhan])
VALUES (@p+''KK'', @now, @p+''U'', N''Chờ xác nhận'', NULL, NULL);
INSERT INTO dbo.[DONVITINH] ([MaDVT], [TenDVT], [ChoPhepSoLe])
VALUES (@p+''D'', N''Kiểm thử ''+@p+''D'', 1);
INSERT INTO dbo.[LOAISANPHAM] ([MaLoaiSP], [TenLoaiSP], [MaDVT], [PhanTramLoiNhuan])
VALUES (@p+''L'', N''Kiểm thử ''+@p+''L'', @p+''D'', 0.05);
INSERT INTO dbo.[SANPHAM] ([MaSP], [TenSP], [MaLoaiSP], [DonGiaMua], [SoLuongTon], [TinhTrang])
VALUES (@p+''S'', N''Kiểm thử ''+@p+''S'', @p+''L'', 100, 0, N''Đang kinh doanh'');', N'INSERT INTO dbo.[CT_PHIEUKIEMKE] ([SoPhieuKK], [MaSP], [TonHeThong], [TonThucTe], [LyDoChenhLech])
VALUES (@p+''KK'', @p+''S'', 0, 1, '' ''+CHAR(9)+CHAR(10)+CHAR(13));', 547, N'CK_CT_PHIEUKIEMKE_LyDoChenhLech', N'');

-- TC105 | Kỳ đã khóa thiếu ngày khóa
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC105', N'CHECK', N'Kỳ đã khóa thiếu ngày khóa', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');', N'INSERT INTO dbo.[KYKETOAN] ([Thang], [Nam], [TrangThai], [NgayChot], [NgayKhoa], [MaNV_Chot])
VALUES (1, @yr, N''Đã khóa'', @now, NULL, @p+''M'');', 547, N'CK_KYKETOAN_ThongTinChotKy', N'');

-- TC106 | KYKETOAN.MaNV_Chot: khóa ngoại không tồn tại
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC106', N'FK', N'KYKETOAN.MaNV_Chot: khóa ngoại không tồn tại', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');', N'INSERT INTO dbo.[KYKETOAN] ([Thang], [Nam], [TrangThai], [NgayChot], [NgayKhoa], [MaNV_Chot])
VALUES (1, @yr, N''Đã chốt'', @now, NULL, @p+''MISSING'');', 547, N'FK_KYKETOAN_NGUOIDUNG_MaNV_Chot', N'');

-- TC107 | NHATKYTHAYDOIQUYDINH.MaNV_CapNhat: khóa ngoại không tồn tại
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC107', N'FK', N'NHATKYTHAYDOIQUYDINH.MaNV_CapNhat: khóa ngoại không tồn tại', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');', N'INSERT INTO dbo.[NHATKYTHAYDOIQUYDINH] ([LoaiQuyDinh], [MaDoiTuong], [GiaTriCu], [GiaTriMoi], [MaNV_CapNhat])
VALUES (''TiLeTraTruoc'', ''THAMSO:1'', N''0.5000'', N''0.6000'', @p+''MISSING'');', 547, N'FK_NHATKYTHAYDOIQUYDINH_NGUOIDUNG_MaNV_CapNhat', N'');

-- TC108 | PHIEUBANHANG.MaNV_Lap: khóa ngoại không tồn tại
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC108', N'FK', N'PHIEUBANHANG.MaNV_Lap: khóa ngoại không tồn tại', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');', N'INSERT INTO dbo.[PHIEUBANHANG] ([SoPhieuBan], [NgayLap], [MaNV_Lap], [PhuongThucThanhToan], [TongTien], [SoTienNhan])
VALUES (@p+''PB'', @now, @p+''MISSING'', N''Tiền mặt'', 100, 100);', 547, N'FK_PHIEUBANHANG_NGUOIDUNG_MaNV_Lap', N'');

-- TC109 | PHIEUDICHVU.MaNV_Lap: khóa ngoại không tồn tại
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC109', N'FK', N'PHIEUDICHVU.MaNV_Lap: khóa ngoại không tồn tại', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');', N'INSERT INTO dbo.[PHIEUDICHVU] ([SoPhieuDV], [NgayLap], [TenKhachHang], [SoDienThoai], [MaNV_Lap], [TiLeTraTruocApDung])
VALUES (@p+''PV'', @now, N''Kiểm thử ''+@p+''KH'', ''0000000000'', @p+''MISSING'', 0.5);', 547, N'FK_PHIEUDICHVU_NGUOIDUNG_MaNV_Lap', N'');

-- TC110 | PHIEUKIEMKE.MaNV_KiemKe: khóa ngoại không tồn tại
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC110', N'FK', N'PHIEUKIEMKE.MaNV_KiemKe: khóa ngoại không tồn tại', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');', N'INSERT INTO dbo.[PHIEUKIEMKE] ([SoPhieuKK], [NgayKiemKe], [MaNV_KiemKe], [TrangThaiXacNhan], [MaNV_XacNhan], [NgayXacNhan])
VALUES (@p+''KK'', @now, @p+''MISSING'', N''Chờ xác nhận'', NULL, NULL);', 547, N'FK_PHIEUKIEMKE_NGUOIDUNG_MaNV_KiemKe', N'');

-- TC111 | PHIEUKIEMKE.MaNV_XacNhan: khóa ngoại không tồn tại
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC111', N'FK', N'PHIEUKIEMKE.MaNV_XacNhan: khóa ngoại không tồn tại', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');', N'INSERT INTO dbo.[PHIEUKIEMKE] ([SoPhieuKK], [NgayKiemKe], [MaNV_KiemKe], [TrangThaiXacNhan], [MaNV_XacNhan], [NgayXacNhan])
VALUES (@p+''KK'', @now, @p+''U'', N''Đã xác nhận'', @p+''MISSING'', @now);', 547, N'FK_PHIEUKIEMKE_NGUOIDUNG_MaNV_XacNhan', N'');

-- TC112 | PHIEUMUAHANG.MaNV_Lap: khóa ngoại không tồn tại
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC112', N'FK', N'PHIEUMUAHANG.MaNV_Lap: khóa ngoại không tồn tại', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NHACUNGCAP] ([MaNCC], [TenNCC], [TinhTrang])
VALUES (@p+''N'', N''Kiểm thử ''+@p+''N'', N''Đang hợp tác'');', N'INSERT INTO dbo.[PHIEUMUAHANG] ([SoPhieuMua], [NgayLap], [MaNCC], [MaNV_Lap], [TrangThaiXuLy], [MaNV_XuLy], [NgayXuLy], [LyDoXuLy])
VALUES (@p+''PM'', @now, @p+''N'', @p+''MISSING'', N''Chờ duyệt'', NULL, NULL, NULL);', 547, N'FK_PHIEUMUAHANG_NGUOIDUNG_MaNV_Lap', N'');

-- TC113 | PHIEUMUAHANG.MaNV_XuLy: khóa ngoại không tồn tại
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC113', N'FK', N'PHIEUMUAHANG.MaNV_XuLy: khóa ngoại không tồn tại', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NHACUNGCAP] ([MaNCC], [TenNCC], [TinhTrang])
VALUES (@p+''N'', N''Kiểm thử ''+@p+''N'', N''Đang hợp tác'');', N'INSERT INTO dbo.[PHIEUMUAHANG] ([SoPhieuMua], [NgayLap], [MaNCC], [MaNV_Lap], [TrangThaiXuLy], [MaNV_XuLy], [NgayXuLy], [LyDoXuLy])
VALUES (@p+''PM'', @now, @p+''N'', @p+''U'', N''Đã duyệt'', @p+''MISSING'', @now, NULL);', 547, N'FK_PHIEUMUAHANG_NGUOIDUNG_MaNV_XuLy', N'');

-- TC114 | PHIEUMUAHANG.MaNCC: khóa ngoại không tồn tại
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC114', N'FK', N'PHIEUMUAHANG.MaNCC: khóa ngoại không tồn tại', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NHACUNGCAP] ([MaNCC], [TenNCC], [TinhTrang])
VALUES (@p+''N'', N''Kiểm thử ''+@p+''N'', N''Đang hợp tác'');', N'INSERT INTO dbo.[PHIEUMUAHANG] ([SoPhieuMua], [NgayLap], [MaNCC], [MaNV_Lap], [TrangThaiXuLy], [MaNV_XuLy], [NgayXuLy], [LyDoXuLy])
VALUES (@p+''PM'', @now, @p+''MISSING'', @p+''U'', N''Chờ duyệt'', NULL, NULL, NULL);', 547, N'FK_PHIEUMUAHANG_NHACUNGCAP_MaNCC', N'');

-- TC115 | SANPHAM.MaLoaiSP: khóa ngoại không tồn tại
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC115', N'FK', N'SANPHAM.MaLoaiSP: khóa ngoại không tồn tại', N'INSERT INTO dbo.[DONVITINH] ([MaDVT], [TenDVT], [ChoPhepSoLe])
VALUES (@p+''D'', N''Kiểm thử ''+@p+''D'', 1);
INSERT INTO dbo.[LOAISANPHAM] ([MaLoaiSP], [TenLoaiSP], [MaDVT], [PhanTramLoiNhuan])
VALUES (@p+''L'', N''Kiểm thử ''+@p+''L'', @p+''D'', 0.05);', N'INSERT INTO dbo.[SANPHAM] ([MaSP], [TenSP], [MaLoaiSP], [DonGiaMua], [SoLuongTon], [TinhTrang])
VALUES (@p+''S'', N''Kiểm thử ''+@p+''S'', @p+''MISSING'', 100, 0, N''Đang kinh doanh'');', 547, N'FK_SANPHAM_LOAISANPHAM_MaLoaiSP', N'');

-- TC116 | BAOCAODOANHTHU_NGAY.MaKy: khóa ngoại không tồn tại
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC116', N'FK', N'BAOCAODOANHTHU_NGAY.MaKy: khóa ngoại không tồn tại', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[KYKETOAN] ([Thang], [Nam], [TrangThai], [NgayChot], [NgayKhoa], [MaNV_Chot])
VALUES (1, @yr, N''Mở'', NULL, NULL, NULL);
SET @ky = CONVERT(bigint, SCOPE_IDENTITY());', N'INSERT INTO dbo.[BAOCAODOANHTHU_NGAY] ([MaKy], [Ngay], [SoGiaoDichBan], [DoanhThuBan], [SoGiaoDichDV], [DoanhThuDV], [TongDoanhThuNgay])
VALUES (-1, DATEFROMPARTS(@yr,1,1), 1, 100, 1, 50, 150);', 547, N'FK_BAOCAODOANHTHU_NGAY_KYKETOAN_MaKy', N'');

-- TC117 | CT_PHIEUDICHVU.MaDichVu: khóa ngoại không tồn tại
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC117', N'FK', N'CT_PHIEUDICHVU.MaDichVu: khóa ngoại không tồn tại', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[PHIEUDICHVU] ([SoPhieuDV], [NgayLap], [TenKhachHang], [SoDienThoai], [MaNV_Lap], [TiLeTraTruocApDung])
VALUES (@p+''PV'', @now, N''Kiểm thử ''+@p+''KH'', ''0000000000'', @p+''U'', 0.5);
INSERT INTO dbo.[DICHVU] ([MaDichVu], [TenDichVu], [DonGiaCoBan], [TinhTrang])
VALUES (@p+''V'', N''Kiểm thử ''+@p+''V'', 100, N''Đang hoạt động'');', N'INSERT INTO dbo.[CT_PHIEUDICHVU] ([SoPhieuDV], [SoDong], [MaDichVu], [DonGiaDichVu], [ChiPhiRieng], [SoLuong], [TraTruoc], [NgayGiaoDuKien], [TinhTrang], [MoTaMonDo], [TinhTrangTiepNhan])
VALUES (@p+''PV'', 1, @p+''MISSING'', 100, 0, 1, 50, DATEADD(day,1,CONVERT(date,@now)), N''Chưa giao'', NULL, NULL);', 547, N'FK_CT_PHIEUDICHVU_DICHVU_MaDichVu', N'');

-- TC118 | CT_PHIEUDICHVU.SoPhieuDV: khóa ngoại không tồn tại
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC118', N'FK', N'CT_PHIEUDICHVU.SoPhieuDV: khóa ngoại không tồn tại', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[PHIEUDICHVU] ([SoPhieuDV], [NgayLap], [TenKhachHang], [SoDienThoai], [MaNV_Lap], [TiLeTraTruocApDung])
VALUES (@p+''PV'', @now, N''Kiểm thử ''+@p+''KH'', ''0000000000'', @p+''U'', 0.5);
INSERT INTO dbo.[DICHVU] ([MaDichVu], [TenDichVu], [DonGiaCoBan], [TinhTrang])
VALUES (@p+''V'', N''Kiểm thử ''+@p+''V'', 100, N''Đang hoạt động'');', N'INSERT INTO dbo.[CT_PHIEUDICHVU] ([SoPhieuDV], [SoDong], [MaDichVu], [DonGiaDichVu], [ChiPhiRieng], [SoLuong], [TraTruoc], [NgayGiaoDuKien], [TinhTrang], [MoTaMonDo], [TinhTrangTiepNhan])
VALUES (@p+''MISSING'', 1, @p+''V'', 100, 0, 1, 50, DATEADD(day,1,CONVERT(date,@now)), N''Chưa giao'', NULL, NULL);', 547, N'FK_CT_PHIEUDICHVU_PHIEUDICHVU_SoPhieuDV', N'');

-- TC119 | THUTIENDICHVU.MaNV_Thu: khóa ngoại không tồn tại
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC119', N'FK', N'THUTIENDICHVU.MaNV_Thu: khóa ngoại không tồn tại', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[PHIEUDICHVU] ([SoPhieuDV], [NgayLap], [TenKhachHang], [SoDienThoai], [MaNV_Lap], [TiLeTraTruocApDung])
VALUES (@p+''PV'', @now, N''Kiểm thử ''+@p+''KH'', ''0000000000'', @p+''U'', 0.5);', N'INSERT INTO dbo.[THUTIENDICHVU] ([MaPhieuThuDV], [SoPhieuDV], [NgayThu], [SoTienThu], [LoaiThu], [HinhThucThanhToan], [MaNV_Thu])
VALUES (@p+''PT'', @p+''PV'', @now, 50, N''Thu trả trước'', N''Tiền mặt'', @p+''MISSING'');', 547, N'FK_THUTIENDICHVU_NGUOIDUNG_MaNV_Thu', N'');

-- TC120 | THUTIENDICHVU.SoPhieuDV: khóa ngoại không tồn tại
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC120', N'FK', N'THUTIENDICHVU.SoPhieuDV: khóa ngoại không tồn tại', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[PHIEUDICHVU] ([SoPhieuDV], [NgayLap], [TenKhachHang], [SoDienThoai], [MaNV_Lap], [TiLeTraTruocApDung])
VALUES (@p+''PV'', @now, N''Kiểm thử ''+@p+''KH'', ''0000000000'', @p+''U'', 0.5);', N'INSERT INTO dbo.[THUTIENDICHVU] ([MaPhieuThuDV], [SoPhieuDV], [NgayThu], [SoTienThu], [LoaiThu], [HinhThucThanhToan], [MaNV_Thu])
VALUES (@p+''PT'', @p+''MISSING'', @now, 50, N''Thu trả trước'', N''Tiền mặt'', @p+''U'');', 547, N'FK_THUTIENDICHVU_PHIEUDICHVU_SoPhieuDV', N'');

-- TC121 | BAOCAOTONKHO_THANG.MaKy: khóa ngoại không tồn tại
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC121', N'FK', N'BAOCAOTONKHO_THANG.MaKy: khóa ngoại không tồn tại', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[KYKETOAN] ([Thang], [Nam], [TrangThai], [NgayChot], [NgayKhoa], [MaNV_Chot])
VALUES (1, @yr, N''Mở'', NULL, NULL, NULL);
SET @ky = CONVERT(bigint, SCOPE_IDENTITY());
INSERT INTO dbo.[DONVITINH] ([MaDVT], [TenDVT], [ChoPhepSoLe])
VALUES (@p+''D'', N''Kiểm thử ''+@p+''D'', 1);
INSERT INTO dbo.[LOAISANPHAM] ([MaLoaiSP], [TenLoaiSP], [MaDVT], [PhanTramLoiNhuan])
VALUES (@p+''L'', N''Kiểm thử ''+@p+''L'', @p+''D'', 0.05);
INSERT INTO dbo.[SANPHAM] ([MaSP], [TenSP], [MaLoaiSP], [DonGiaMua], [SoLuongTon], [TinhTrang])
VALUES (@p+''S'', N''Kiểm thử ''+@p+''S'', @p+''L'', 100, 0, N''Đang kinh doanh'');', N'INSERT INTO dbo.[BAOCAOTONKHO_THANG] ([MaKy], [MaSP], [TonDau], [SoLuongMua], [SoLuongBan], [TonCuoi])
VALUES (-1, @p+''S'', 0, 10, 3, 7);', 547, N'FK_BAOCAOTONKHO_THANG_KYKETOAN_MaKy', N'');

-- TC122 | BAOCAOTONKHO_THANG.MaSP: khóa ngoại không tồn tại
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC122', N'FK', N'BAOCAOTONKHO_THANG.MaSP: khóa ngoại không tồn tại', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[KYKETOAN] ([Thang], [Nam], [TrangThai], [NgayChot], [NgayKhoa], [MaNV_Chot])
VALUES (1, @yr, N''Mở'', NULL, NULL, NULL);
SET @ky = CONVERT(bigint, SCOPE_IDENTITY());
INSERT INTO dbo.[DONVITINH] ([MaDVT], [TenDVT], [ChoPhepSoLe])
VALUES (@p+''D'', N''Kiểm thử ''+@p+''D'', 1);
INSERT INTO dbo.[LOAISANPHAM] ([MaLoaiSP], [TenLoaiSP], [MaDVT], [PhanTramLoiNhuan])
VALUES (@p+''L'', N''Kiểm thử ''+@p+''L'', @p+''D'', 0.05);
INSERT INTO dbo.[SANPHAM] ([MaSP], [TenSP], [MaLoaiSP], [DonGiaMua], [SoLuongTon], [TinhTrang])
VALUES (@p+''S'', N''Kiểm thử ''+@p+''S'', @p+''L'', 100, 0, N''Đang kinh doanh'');', N'INSERT INTO dbo.[BAOCAOTONKHO_THANG] ([MaKy], [MaSP], [TonDau], [SoLuongMua], [SoLuongBan], [TonCuoi])
VALUES (@ky, @p+''MISSING'', 0, 10, 3, 7);', 547, N'FK_BAOCAOTONKHO_THANG_SANPHAM_MaSP', N'');

-- TC123 | CT_PHIEUBANHANG.SoPhieuBan: khóa ngoại không tồn tại
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC123', N'FK', N'CT_PHIEUBANHANG.SoPhieuBan: khóa ngoại không tồn tại', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[PHIEUBANHANG] ([SoPhieuBan], [NgayLap], [MaNV_Lap], [PhuongThucThanhToan], [TongTien], [SoTienNhan])
VALUES (@p+''PB'', @now, @p+''U'', N''Tiền mặt'', 100, 100);
INSERT INTO dbo.[DONVITINH] ([MaDVT], [TenDVT], [ChoPhepSoLe])
VALUES (@p+''D'', N''Kiểm thử ''+@p+''D'', 1);
INSERT INTO dbo.[LOAISANPHAM] ([MaLoaiSP], [TenLoaiSP], [MaDVT], [PhanTramLoiNhuan])
VALUES (@p+''L'', N''Kiểm thử ''+@p+''L'', @p+''D'', 0.05);
INSERT INTO dbo.[SANPHAM] ([MaSP], [TenSP], [MaLoaiSP], [DonGiaMua], [SoLuongTon], [TinhTrang])
VALUES (@p+''S'', N''Kiểm thử ''+@p+''S'', @p+''L'', 100, 0, N''Đang kinh doanh'');', N'INSERT INTO dbo.[CT_PHIEUBANHANG] ([SoPhieuBan], [SoDong], [MaSP], [SoLuong], [DonGiaBan])
VALUES (@p+''MISSING'', 1, @p+''S'', 1, 100);', 547, N'FK_CT_PHIEUBANHANG_PHIEUBANHANG_SoPhieuBan', N'');

-- TC124 | CT_PHIEUBANHANG.MaSP: khóa ngoại không tồn tại
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC124', N'FK', N'CT_PHIEUBANHANG.MaSP: khóa ngoại không tồn tại', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[PHIEUBANHANG] ([SoPhieuBan], [NgayLap], [MaNV_Lap], [PhuongThucThanhToan], [TongTien], [SoTienNhan])
VALUES (@p+''PB'', @now, @p+''U'', N''Tiền mặt'', 100, 100);
INSERT INTO dbo.[DONVITINH] ([MaDVT], [TenDVT], [ChoPhepSoLe])
VALUES (@p+''D'', N''Kiểm thử ''+@p+''D'', 1);
INSERT INTO dbo.[LOAISANPHAM] ([MaLoaiSP], [TenLoaiSP], [MaDVT], [PhanTramLoiNhuan])
VALUES (@p+''L'', N''Kiểm thử ''+@p+''L'', @p+''D'', 0.05);
INSERT INTO dbo.[SANPHAM] ([MaSP], [TenSP], [MaLoaiSP], [DonGiaMua], [SoLuongTon], [TinhTrang])
VALUES (@p+''S'', N''Kiểm thử ''+@p+''S'', @p+''L'', 100, 0, N''Đang kinh doanh'');', N'INSERT INTO dbo.[CT_PHIEUBANHANG] ([SoPhieuBan], [SoDong], [MaSP], [SoLuong], [DonGiaBan])
VALUES (@p+''PB'', 1, @p+''MISSING'', 1, 100);', 547, N'FK_CT_PHIEUBANHANG_SANPHAM_MaSP', N'');

-- TC125 | CT_PHIEUKIEMKE.SoPhieuKK: khóa ngoại không tồn tại
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC125', N'FK', N'CT_PHIEUKIEMKE.SoPhieuKK: khóa ngoại không tồn tại', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[PHIEUKIEMKE] ([SoPhieuKK], [NgayKiemKe], [MaNV_KiemKe], [TrangThaiXacNhan], [MaNV_XacNhan], [NgayXacNhan])
VALUES (@p+''KK'', @now, @p+''U'', N''Chờ xác nhận'', NULL, NULL);
INSERT INTO dbo.[DONVITINH] ([MaDVT], [TenDVT], [ChoPhepSoLe])
VALUES (@p+''D'', N''Kiểm thử ''+@p+''D'', 1);
INSERT INTO dbo.[LOAISANPHAM] ([MaLoaiSP], [TenLoaiSP], [MaDVT], [PhanTramLoiNhuan])
VALUES (@p+''L'', N''Kiểm thử ''+@p+''L'', @p+''D'', 0.05);
INSERT INTO dbo.[SANPHAM] ([MaSP], [TenSP], [MaLoaiSP], [DonGiaMua], [SoLuongTon], [TinhTrang])
VALUES (@p+''S'', N''Kiểm thử ''+@p+''S'', @p+''L'', 100, 0, N''Đang kinh doanh'');', N'INSERT INTO dbo.[CT_PHIEUKIEMKE] ([SoPhieuKK], [MaSP], [TonHeThong], [TonThucTe], [LyDoChenhLech])
VALUES (@p+''MISSING'', @p+''S'', 0, 1, N''Chênh lệch kiểm thử'');', 547, N'FK_CT_PHIEUKIEMKE_PHIEUKIEMKE_SoPhieuKK', N'');

-- TC126 | CT_PHIEUKIEMKE.MaSP: khóa ngoại không tồn tại
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC126', N'FK', N'CT_PHIEUKIEMKE.MaSP: khóa ngoại không tồn tại', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[PHIEUKIEMKE] ([SoPhieuKK], [NgayKiemKe], [MaNV_KiemKe], [TrangThaiXacNhan], [MaNV_XacNhan], [NgayXacNhan])
VALUES (@p+''KK'', @now, @p+''U'', N''Chờ xác nhận'', NULL, NULL);
INSERT INTO dbo.[DONVITINH] ([MaDVT], [TenDVT], [ChoPhepSoLe])
VALUES (@p+''D'', N''Kiểm thử ''+@p+''D'', 1);
INSERT INTO dbo.[LOAISANPHAM] ([MaLoaiSP], [TenLoaiSP], [MaDVT], [PhanTramLoiNhuan])
VALUES (@p+''L'', N''Kiểm thử ''+@p+''L'', @p+''D'', 0.05);
INSERT INTO dbo.[SANPHAM] ([MaSP], [TenSP], [MaLoaiSP], [DonGiaMua], [SoLuongTon], [TinhTrang])
VALUES (@p+''S'', N''Kiểm thử ''+@p+''S'', @p+''L'', 100, 0, N''Đang kinh doanh'');', N'INSERT INTO dbo.[CT_PHIEUKIEMKE] ([SoPhieuKK], [MaSP], [TonHeThong], [TonThucTe], [LyDoChenhLech])
VALUES (@p+''KK'', @p+''MISSING'', 0, 1, N''Chênh lệch kiểm thử'');', 547, N'FK_CT_PHIEUKIEMKE_SANPHAM_MaSP', N'');

-- TC127 | CT_PHIEUMUAHANG.SoPhieuMua: khóa ngoại không tồn tại
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC127', N'FK', N'CT_PHIEUMUAHANG.SoPhieuMua: khóa ngoại không tồn tại', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NHACUNGCAP] ([MaNCC], [TenNCC], [TinhTrang])
VALUES (@p+''N'', N''Kiểm thử ''+@p+''N'', N''Đang hợp tác'');
INSERT INTO dbo.[PHIEUMUAHANG] ([SoPhieuMua], [NgayLap], [MaNCC], [MaNV_Lap], [TrangThaiXuLy], [MaNV_XuLy], [NgayXuLy], [LyDoXuLy])
VALUES (@p+''PM'', @now, @p+''N'', @p+''U'', N''Chờ duyệt'', NULL, NULL, NULL);
INSERT INTO dbo.[DONVITINH] ([MaDVT], [TenDVT], [ChoPhepSoLe])
VALUES (@p+''D'', N''Kiểm thử ''+@p+''D'', 1);
INSERT INTO dbo.[LOAISANPHAM] ([MaLoaiSP], [TenLoaiSP], [MaDVT], [PhanTramLoiNhuan])
VALUES (@p+''L'', N''Kiểm thử ''+@p+''L'', @p+''D'', 0.05);
INSERT INTO dbo.[SANPHAM] ([MaSP], [TenSP], [MaLoaiSP], [DonGiaMua], [SoLuongTon], [TinhTrang])
VALUES (@p+''S'', N''Kiểm thử ''+@p+''S'', @p+''L'', 100, 0, N''Đang kinh doanh'');', N'INSERT INTO dbo.[CT_PHIEUMUAHANG] ([SoPhieuMua], [SoDong], [MaSP], [SoLuong], [DonGiaMua])
VALUES (@p+''MISSING'', 1, @p+''S'', 1, 100);', 547, N'FK_CT_PHIEUMUAHANG_PHIEUMUAHANG_SoPhieuMua', N'');

-- TC128 | CT_PHIEUMUAHANG.MaSP: khóa ngoại không tồn tại
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC128', N'FK', N'CT_PHIEUMUAHANG.MaSP: khóa ngoại không tồn tại', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NHACUNGCAP] ([MaNCC], [TenNCC], [TinhTrang])
VALUES (@p+''N'', N''Kiểm thử ''+@p+''N'', N''Đang hợp tác'');
INSERT INTO dbo.[PHIEUMUAHANG] ([SoPhieuMua], [NgayLap], [MaNCC], [MaNV_Lap], [TrangThaiXuLy], [MaNV_XuLy], [NgayXuLy], [LyDoXuLy])
VALUES (@p+''PM'', @now, @p+''N'', @p+''U'', N''Chờ duyệt'', NULL, NULL, NULL);
INSERT INTO dbo.[DONVITINH] ([MaDVT], [TenDVT], [ChoPhepSoLe])
VALUES (@p+''D'', N''Kiểm thử ''+@p+''D'', 1);
INSERT INTO dbo.[LOAISANPHAM] ([MaLoaiSP], [TenLoaiSP], [MaDVT], [PhanTramLoiNhuan])
VALUES (@p+''L'', N''Kiểm thử ''+@p+''L'', @p+''D'', 0.05);
INSERT INTO dbo.[SANPHAM] ([MaSP], [TenSP], [MaLoaiSP], [DonGiaMua], [SoLuongTon], [TinhTrang])
VALUES (@p+''S'', N''Kiểm thử ''+@p+''S'', @p+''L'', 100, 0, N''Đang kinh doanh'');', N'INSERT INTO dbo.[CT_PHIEUMUAHANG] ([SoPhieuMua], [SoDong], [MaSP], [SoLuong], [DonGiaMua])
VALUES (@p+''PM'', 1, @p+''MISSING'', 1, 100);', 547, N'FK_CT_PHIEUMUAHANG_SANPHAM_MaSP', N'');

-- TC129 | LICHSUTINHTRANG.MaChiTiet: khóa ngoại không tồn tại
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC129', N'FK', N'LICHSUTINHTRANG.MaChiTiet: khóa ngoại không tồn tại', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[PHIEUDICHVU] ([SoPhieuDV], [NgayLap], [TenKhachHang], [SoDienThoai], [MaNV_Lap], [TiLeTraTruocApDung])
VALUES (@p+''PV'', @now, N''Kiểm thử ''+@p+''KH'', ''0000000000'', @p+''U'', 0.5);
INSERT INTO dbo.[DICHVU] ([MaDichVu], [TenDichVu], [DonGiaCoBan], [TinhTrang])
VALUES (@p+''V'', N''Kiểm thử ''+@p+''V'', 100, N''Đang hoạt động'');
INSERT INTO dbo.[CT_PHIEUDICHVU] ([SoPhieuDV], [SoDong], [MaDichVu], [DonGiaDichVu], [ChiPhiRieng], [SoLuong], [TraTruoc], [NgayGiaoDuKien], [TinhTrang], [MoTaMonDo], [TinhTrangTiepNhan])
VALUES (@p+''PV'', 1, @p+''V'', 100, 0, 1, 50, DATEADD(day,1,CONVERT(date,@now)), N''Chưa giao'', NULL, NULL);
SET @ctdv = CONVERT(bigint, SCOPE_IDENTITY());', N'INSERT INTO dbo.[LICHSUTINHTRANG] ([MaChiTiet], [MaNV], [TinhTrangCu], [TinhTrangMoi], [LyDo])
VALUES (-1, @p+''M'', N''Chưa giao'', N''Đã giao'', NULL);', 547, N'FK_LICHSUTINHTRANG_CT_PHIEUDICHVU_MaChiTiet', N'');

-- TC130 | LICHSUTINHTRANG.MaNV: khóa ngoại không tồn tại
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC130', N'FK', N'LICHSUTINHTRANG.MaNV: khóa ngoại không tồn tại', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[PHIEUDICHVU] ([SoPhieuDV], [NgayLap], [TenKhachHang], [SoDienThoai], [MaNV_Lap], [TiLeTraTruocApDung])
VALUES (@p+''PV'', @now, N''Kiểm thử ''+@p+''KH'', ''0000000000'', @p+''U'', 0.5);
INSERT INTO dbo.[DICHVU] ([MaDichVu], [TenDichVu], [DonGiaCoBan], [TinhTrang])
VALUES (@p+''V'', N''Kiểm thử ''+@p+''V'', 100, N''Đang hoạt động'');
INSERT INTO dbo.[CT_PHIEUDICHVU] ([SoPhieuDV], [SoDong], [MaDichVu], [DonGiaDichVu], [ChiPhiRieng], [SoLuong], [TraTruoc], [NgayGiaoDuKien], [TinhTrang], [MoTaMonDo], [TinhTrangTiepNhan])
VALUES (@p+''PV'', 1, @p+''V'', 100, 0, 1, 50, DATEADD(day,1,CONVERT(date,@now)), N''Chưa giao'', NULL, NULL);
SET @ctdv = CONVERT(bigint, SCOPE_IDENTITY());', N'INSERT INTO dbo.[LICHSUTINHTRANG] ([MaChiTiet], [MaNV], [TinhTrangCu], [TinhTrangMoi], [LyDo])
VALUES (@ctdv, @p+''MISSING'', N''Chưa giao'', N''Đã giao'', NULL);', 547, N'FK_LICHSUTINHTRANG_NGUOIDUNG_MaNV', N'');

-- TC131 | BAOCAODOANHTHU_NGAY: trùng (MaKy, Ngay)
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC131', N'UNIQUE', N'BAOCAODOANHTHU_NGAY: trùng (MaKy, Ngay)', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[KYKETOAN] ([Thang], [Nam], [TrangThai], [NgayChot], [NgayKhoa], [MaNV_Chot])
VALUES (1, @yr, N''Mở'', NULL, NULL, NULL);
SET @ky = CONVERT(bigint, SCOPE_IDENTITY());
INSERT INTO dbo.[BAOCAODOANHTHU_NGAY] ([MaKy], [Ngay], [SoGiaoDichBan], [DoanhThuBan], [SoGiaoDichDV], [DoanhThuDV], [TongDoanhThuNgay])
VALUES (@ky, DATEFROMPARTS(@yr,1,1), 1, 100, 1, 50, 150);', N'INSERT INTO dbo.[BAOCAODOANHTHU_NGAY] ([MaKy], [Ngay], [SoGiaoDichBan], [DoanhThuBan], [SoGiaoDichDV], [DoanhThuDV], [TongDoanhThuNgay])
VALUES (@ky, DATEFROMPARTS(@yr,1,1), 1, 100, 1, 50, 150);', 2601, N'IX_BAOCAODOANHTHU_NGAY_MaKy_Ngay', N'');

-- TC132 | BAOCAOTONKHO_THANG: trùng (MaKy, MaSP)
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC132', N'UNIQUE', N'BAOCAOTONKHO_THANG: trùng (MaKy, MaSP)', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[KYKETOAN] ([Thang], [Nam], [TrangThai], [NgayChot], [NgayKhoa], [MaNV_Chot])
VALUES (1, @yr, N''Mở'', NULL, NULL, NULL);
SET @ky = CONVERT(bigint, SCOPE_IDENTITY());
INSERT INTO dbo.[DONVITINH] ([MaDVT], [TenDVT], [ChoPhepSoLe])
VALUES (@p+''D'', N''Kiểm thử ''+@p+''D'', 1);
INSERT INTO dbo.[LOAISANPHAM] ([MaLoaiSP], [TenLoaiSP], [MaDVT], [PhanTramLoiNhuan])
VALUES (@p+''L'', N''Kiểm thử ''+@p+''L'', @p+''D'', 0.05);
INSERT INTO dbo.[SANPHAM] ([MaSP], [TenSP], [MaLoaiSP], [DonGiaMua], [SoLuongTon], [TinhTrang])
VALUES (@p+''S'', N''Kiểm thử ''+@p+''S'', @p+''L'', 100, 0, N''Đang kinh doanh'');
INSERT INTO dbo.[BAOCAOTONKHO_THANG] ([MaKy], [MaSP], [TonDau], [SoLuongMua], [SoLuongBan], [TonCuoi])
VALUES (@ky, @p+''S'', 0, 10, 3, 7);', N'INSERT INTO dbo.[BAOCAOTONKHO_THANG] ([MaKy], [MaSP], [TonDau], [SoLuongMua], [SoLuongBan], [TonCuoi])
VALUES (@ky, @p+''S'', 0, 10, 3, 7);', 2601, N'IX_BAOCAOTONKHO_THANG_MaKy_MaSP', N'');

-- TC133 | CT_PHIEUBANHANG: trùng (SoPhieuBan, SoDong)
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC133', N'UNIQUE', N'CT_PHIEUBANHANG: trùng (SoPhieuBan, SoDong)', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[PHIEUBANHANG] ([SoPhieuBan], [NgayLap], [MaNV_Lap], [PhuongThucThanhToan], [TongTien], [SoTienNhan])
VALUES (@p+''PB'', @now, @p+''U'', N''Tiền mặt'', 100, 100);
INSERT INTO dbo.[DONVITINH] ([MaDVT], [TenDVT], [ChoPhepSoLe])
VALUES (@p+''D'', N''Kiểm thử ''+@p+''D'', 1);
INSERT INTO dbo.[LOAISANPHAM] ([MaLoaiSP], [TenLoaiSP], [MaDVT], [PhanTramLoiNhuan])
VALUES (@p+''L'', N''Kiểm thử ''+@p+''L'', @p+''D'', 0.05);
INSERT INTO dbo.[SANPHAM] ([MaSP], [TenSP], [MaLoaiSP], [DonGiaMua], [SoLuongTon], [TinhTrang])
VALUES (@p+''S'', N''Kiểm thử ''+@p+''S'', @p+''L'', 100, 0, N''Đang kinh doanh'');
INSERT INTO dbo.[CT_PHIEUBANHANG] ([SoPhieuBan], [SoDong], [MaSP], [SoLuong], [DonGiaBan])
VALUES (@p+''PB'', 1, @p+''S'', 1, 100);', N'INSERT INTO dbo.[CT_PHIEUBANHANG] ([SoPhieuBan], [SoDong], [MaSP], [SoLuong], [DonGiaBan])
VALUES (@p+''PB'', 1, @p+''S'', 1, 100);', 2601, N'IX_CT_PHIEUBANHANG_SoPhieuBan_SoDong', N'');

-- TC134 | CT_PHIEUDICHVU: trùng (SoPhieuDV, SoDong)
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC134', N'UNIQUE', N'CT_PHIEUDICHVU: trùng (SoPhieuDV, SoDong)', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[PHIEUDICHVU] ([SoPhieuDV], [NgayLap], [TenKhachHang], [SoDienThoai], [MaNV_Lap], [TiLeTraTruocApDung])
VALUES (@p+''PV'', @now, N''Kiểm thử ''+@p+''KH'', ''0000000000'', @p+''U'', 0.5);
INSERT INTO dbo.[DICHVU] ([MaDichVu], [TenDichVu], [DonGiaCoBan], [TinhTrang])
VALUES (@p+''V'', N''Kiểm thử ''+@p+''V'', 100, N''Đang hoạt động'');
INSERT INTO dbo.[CT_PHIEUDICHVU] ([SoPhieuDV], [SoDong], [MaDichVu], [DonGiaDichVu], [ChiPhiRieng], [SoLuong], [TraTruoc], [NgayGiaoDuKien], [TinhTrang], [MoTaMonDo], [TinhTrangTiepNhan])
VALUES (@p+''PV'', 1, @p+''V'', 100, 0, 1, 50, DATEADD(day,1,CONVERT(date,@now)), N''Chưa giao'', NULL, NULL);
SET @ctdv = CONVERT(bigint, SCOPE_IDENTITY());', N'INSERT INTO dbo.[CT_PHIEUDICHVU] ([SoPhieuDV], [SoDong], [MaDichVu], [DonGiaDichVu], [ChiPhiRieng], [SoLuong], [TraTruoc], [NgayGiaoDuKien], [TinhTrang], [MoTaMonDo], [TinhTrangTiepNhan])
VALUES (@p+''PV'', 1, @p+''V'', 100, 0, 1, 50, DATEADD(day,1,CONVERT(date,@now)), N''Chưa giao'', NULL, NULL);', 2601, N'IX_CT_PHIEUDICHVU_SoPhieuDV_SoDong', N'');

-- TC135 | CT_PHIEUKIEMKE: trùng (SoPhieuKK, MaSP)
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC135', N'UNIQUE', N'CT_PHIEUKIEMKE: trùng (SoPhieuKK, MaSP)', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[PHIEUKIEMKE] ([SoPhieuKK], [NgayKiemKe], [MaNV_KiemKe], [TrangThaiXacNhan], [MaNV_XacNhan], [NgayXacNhan])
VALUES (@p+''KK'', @now, @p+''U'', N''Chờ xác nhận'', NULL, NULL);
INSERT INTO dbo.[DONVITINH] ([MaDVT], [TenDVT], [ChoPhepSoLe])
VALUES (@p+''D'', N''Kiểm thử ''+@p+''D'', 1);
INSERT INTO dbo.[LOAISANPHAM] ([MaLoaiSP], [TenLoaiSP], [MaDVT], [PhanTramLoiNhuan])
VALUES (@p+''L'', N''Kiểm thử ''+@p+''L'', @p+''D'', 0.05);
INSERT INTO dbo.[SANPHAM] ([MaSP], [TenSP], [MaLoaiSP], [DonGiaMua], [SoLuongTon], [TinhTrang])
VALUES (@p+''S'', N''Kiểm thử ''+@p+''S'', @p+''L'', 100, 0, N''Đang kinh doanh'');
INSERT INTO dbo.[CT_PHIEUKIEMKE] ([SoPhieuKK], [MaSP], [TonHeThong], [TonThucTe], [LyDoChenhLech])
VALUES (@p+''KK'', @p+''S'', 0, 1, N''Chênh lệch kiểm thử'');', N'INSERT INTO dbo.[CT_PHIEUKIEMKE] ([SoPhieuKK], [MaSP], [TonHeThong], [TonThucTe], [LyDoChenhLech])
VALUES (@p+''KK'', @p+''S'', 0, 1, N''Chênh lệch kiểm thử'');', 2601, N'IX_CT_PHIEUKIEMKE_SoPhieuKK_MaSP', N'');

-- TC136 | CT_PHIEUMUAHANG: trùng (SoPhieuMua, MaSP)
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC136', N'UNIQUE', N'CT_PHIEUMUAHANG: trùng (SoPhieuMua, MaSP)', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NHACUNGCAP] ([MaNCC], [TenNCC], [TinhTrang])
VALUES (@p+''N'', N''Kiểm thử ''+@p+''N'', N''Đang hợp tác'');
INSERT INTO dbo.[PHIEUMUAHANG] ([SoPhieuMua], [NgayLap], [MaNCC], [MaNV_Lap], [TrangThaiXuLy], [MaNV_XuLy], [NgayXuLy], [LyDoXuLy])
VALUES (@p+''PM'', @now, @p+''N'', @p+''U'', N''Chờ duyệt'', NULL, NULL, NULL);
INSERT INTO dbo.[DONVITINH] ([MaDVT], [TenDVT], [ChoPhepSoLe])
VALUES (@p+''D'', N''Kiểm thử ''+@p+''D'', 1);
INSERT INTO dbo.[LOAISANPHAM] ([MaLoaiSP], [TenLoaiSP], [MaDVT], [PhanTramLoiNhuan])
VALUES (@p+''L'', N''Kiểm thử ''+@p+''L'', @p+''D'', 0.05);
INSERT INTO dbo.[SANPHAM] ([MaSP], [TenSP], [MaLoaiSP], [DonGiaMua], [SoLuongTon], [TinhTrang])
VALUES (@p+''S'', N''Kiểm thử ''+@p+''S'', @p+''L'', 100, 0, N''Đang kinh doanh'');
INSERT INTO dbo.[CT_PHIEUMUAHANG] ([SoPhieuMua], [SoDong], [MaSP], [SoLuong], [DonGiaMua])
VALUES (@p+''PM'', 1, @p+''S'', 1, 100);', N'INSERT INTO dbo.[CT_PHIEUMUAHANG] ([SoPhieuMua], [SoDong], [MaSP], [SoLuong], [DonGiaMua])
VALUES (@p+''PM'', 2, @p+''S'', 1, 100);', 2601, N'IX_CT_PHIEUMUAHANG_SoPhieuMua_MaSP', N'');

-- TC137 | CT_PHIEUMUAHANG: trùng (SoPhieuMua, SoDong)
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC137', N'UNIQUE', N'CT_PHIEUMUAHANG: trùng (SoPhieuMua, SoDong)', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NHACUNGCAP] ([MaNCC], [TenNCC], [TinhTrang])
VALUES (@p+''N'', N''Kiểm thử ''+@p+''N'', N''Đang hợp tác'');
INSERT INTO dbo.[PHIEUMUAHANG] ([SoPhieuMua], [NgayLap], [MaNCC], [MaNV_Lap], [TrangThaiXuLy], [MaNV_XuLy], [NgayXuLy], [LyDoXuLy])
VALUES (@p+''PM'', @now, @p+''N'', @p+''U'', N''Chờ duyệt'', NULL, NULL, NULL);
INSERT INTO dbo.[DONVITINH] ([MaDVT], [TenDVT], [ChoPhepSoLe])
VALUES (@p+''D'', N''Kiểm thử ''+@p+''D'', 1);
INSERT INTO dbo.[LOAISANPHAM] ([MaLoaiSP], [TenLoaiSP], [MaDVT], [PhanTramLoiNhuan])
VALUES (@p+''L'', N''Kiểm thử ''+@p+''L'', @p+''D'', 0.05);
INSERT INTO dbo.[SANPHAM] ([MaSP], [TenSP], [MaLoaiSP], [DonGiaMua], [SoLuongTon], [TinhTrang])
VALUES (@p+''S'', N''Kiểm thử ''+@p+''S'', @p+''L'', 100, 0, N''Đang kinh doanh'');
INSERT INTO dbo.[CT_PHIEUMUAHANG] ([SoPhieuMua], [SoDong], [MaSP], [SoLuong], [DonGiaMua])
VALUES (@p+''PM'', 1, @p+''S'', 1, 100);
INSERT INTO dbo.[SANPHAM] ([MaSP], [TenSP], [MaLoaiSP], [DonGiaMua], [SoLuongTon], [TinhTrang])
VALUES (@p+''S2'', N''Kiểm thử ''+@p+''S2'', @p+''L'', 100, 0, N''Đang kinh doanh'');', N'INSERT INTO dbo.[CT_PHIEUMUAHANG] ([SoPhieuMua], [SoDong], [MaSP], [SoLuong], [DonGiaMua])
VALUES (@p+''PM'', 1, @p+''S2'', 1, 100);', 2601, N'IX_CT_PHIEUMUAHANG_SoPhieuMua_SoDong', N'');

-- TC138 | KYKETOAN: trùng (Thang, Nam)
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC138', N'UNIQUE', N'KYKETOAN: trùng (Thang, Nam)', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[KYKETOAN] ([Thang], [Nam], [TrangThai], [NgayChot], [NgayKhoa], [MaNV_Chot])
VALUES (1, @yr, N''Mở'', NULL, NULL, NULL);
SET @ky = CONVERT(bigint, SCOPE_IDENTITY());', N'INSERT INTO dbo.[KYKETOAN] ([Thang], [Nam], [TrangThai], [NgayChot], [NgayKhoa], [MaNV_Chot])
VALUES (1, @yr, N''Mở'', NULL, NULL, NULL);', 2601, N'IX_KYKETOAN_Thang_Nam', N'');

-- TC139 | LOAISANPHAM: trùng (TenLoaiSP)
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC139', N'UNIQUE', N'LOAISANPHAM: trùng (TenLoaiSP)', N'INSERT INTO dbo.[DONVITINH] ([MaDVT], [TenDVT], [ChoPhepSoLe])
VALUES (@p+''D'', N''Kiểm thử ''+@p+''D'', 1);
INSERT INTO dbo.[LOAISANPHAM] ([MaLoaiSP], [TenLoaiSP], [MaDVT], [PhanTramLoiNhuan])
VALUES (@p+''L'', N''Kiểm thử ''+@p+''L'', @p+''D'', 0.05);', N'INSERT INTO dbo.[LOAISANPHAM] ([MaLoaiSP], [TenLoaiSP], [MaDVT], [PhanTramLoiNhuan])
VALUES (@p+''L2'', N''Kiểm thử ''+@p+''L'', @p+''D'', 0.05);', 2601, N'IX_LOAISANPHAM_TenLoaiSP', N'');

-- TC140 | NGUOIDUNG: trùng (TenDangNhap)
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC140', N'UNIQUE', N'NGUOIDUNG: trùng (TenDangNhap)', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U2'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');', 2601, N'IX_NGUOIDUNG_TenDangNhap', N'');

-- TC141 | DICHVU: trùng khóa chính MaDichVu
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC141', N'PK', N'DICHVU: trùng khóa chính MaDichVu', N'INSERT INTO dbo.[DICHVU] ([MaDichVu], [TenDichVu], [DonGiaCoBan], [TinhTrang])
VALUES (@p+''V'', N''Kiểm thử ''+@p+''V'', 100, N''Đang hoạt động'');', N'INSERT INTO dbo.[DICHVU] ([MaDichVu], [TenDichVu], [DonGiaCoBan], [TinhTrang])
VALUES (@p+''V'', N''Kiểm thử ''+@p+''V'', 100, N''Đang hoạt động'');', 2627, N'PK_DICHVU', N'');

-- TC142 | NGUOIDUNG: trùng khóa chính MaNV
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC142', N'PK', N'NGUOIDUNG: trùng khóa chính MaNV', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U2'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');', 2627, N'PK_NGUOIDUNG', N'');

-- TC143 | NHACUNGCAP: trùng khóa chính MaNCC
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC143', N'PK', N'NHACUNGCAP: trùng khóa chính MaNCC', N'INSERT INTO dbo.[NHACUNGCAP] ([MaNCC], [TenNCC], [TinhTrang])
VALUES (@p+''N'', N''Kiểm thử ''+@p+''N'', N''Đang hợp tác'');', N'INSERT INTO dbo.[NHACUNGCAP] ([MaNCC], [TenNCC], [TinhTrang])
VALUES (@p+''N'', N''Kiểm thử ''+@p+''N'', N''Đang hợp tác'');', 2627, N'PK_NHACUNGCAP', N'');

-- TC144 | THAMSO: trùng khóa chính MaThamSo
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC144', N'PK', N'THAMSO: trùng khóa chính MaThamSo', N'', N'INSERT INTO dbo.[THAMSO] ([MaThamSo], [TiLeTraTruoc])
VALUES (1, 0.5);', 2627, N'PK_THAMSO', N'');

-- TC145 | LOAISANPHAM: trùng khóa chính MaLoaiSP
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC145', N'PK', N'LOAISANPHAM: trùng khóa chính MaLoaiSP', N'INSERT INTO dbo.[DONVITINH] ([MaDVT], [TenDVT], [ChoPhepSoLe])
VALUES (@p+''D'', N''Kiểm thử ''+@p+''D'', 1);
INSERT INTO dbo.[LOAISANPHAM] ([MaLoaiSP], [TenLoaiSP], [MaDVT], [PhanTramLoiNhuan])
VALUES (@p+''L'', N''Kiểm thử ''+@p+''L'', @p+''D'', 0.05);', N'INSERT INTO dbo.[LOAISANPHAM] ([MaLoaiSP], [TenLoaiSP], [MaDVT], [PhanTramLoiNhuan])
VALUES (@p+''L'', N''Kiểm thử ''+@p+''L2'', @p+''D'', 0.05);', 2627, N'PK_LOAISANPHAM', N'');

-- TC146 | PHIEUBANHANG: trùng khóa chính SoPhieuBan
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC146', N'PK', N'PHIEUBANHANG: trùng khóa chính SoPhieuBan', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[PHIEUBANHANG] ([SoPhieuBan], [NgayLap], [MaNV_Lap], [PhuongThucThanhToan], [TongTien], [SoTienNhan])
VALUES (@p+''PB'', @now, @p+''U'', N''Tiền mặt'', 100, 100);', N'INSERT INTO dbo.[PHIEUBANHANG] ([SoPhieuBan], [NgayLap], [MaNV_Lap], [PhuongThucThanhToan], [TongTien], [SoTienNhan])
VALUES (@p+''PB'', @now, @p+''U'', N''Tiền mặt'', 100, 100);', 2627, N'PK_PHIEUBANHANG', N'');

-- TC147 | PHIEUDICHVU: trùng khóa chính SoPhieuDV
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC147', N'PK', N'PHIEUDICHVU: trùng khóa chính SoPhieuDV', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[PHIEUDICHVU] ([SoPhieuDV], [NgayLap], [TenKhachHang], [SoDienThoai], [MaNV_Lap], [TiLeTraTruocApDung])
VALUES (@p+''PV'', @now, N''Kiểm thử ''+@p+''KH'', ''0000000000'', @p+''U'', 0.5);', N'INSERT INTO dbo.[PHIEUDICHVU] ([SoPhieuDV], [NgayLap], [TenKhachHang], [SoDienThoai], [MaNV_Lap], [TiLeTraTruocApDung])
VALUES (@p+''PV'', @now, N''Kiểm thử ''+@p+''KH'', ''0000000000'', @p+''U'', 0.5);', 2627, N'PK_PHIEUDICHVU', N'');

-- TC148 | PHIEUKIEMKE: trùng khóa chính SoPhieuKK
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC148', N'PK', N'PHIEUKIEMKE: trùng khóa chính SoPhieuKK', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[PHIEUKIEMKE] ([SoPhieuKK], [NgayKiemKe], [MaNV_KiemKe], [TrangThaiXacNhan], [MaNV_XacNhan], [NgayXacNhan])
VALUES (@p+''KK'', @now, @p+''U'', N''Chờ xác nhận'', NULL, NULL);', N'INSERT INTO dbo.[PHIEUKIEMKE] ([SoPhieuKK], [NgayKiemKe], [MaNV_KiemKe], [TrangThaiXacNhan], [MaNV_XacNhan], [NgayXacNhan])
VALUES (@p+''KK'', @now, @p+''U'', N''Chờ xác nhận'', NULL, NULL);', 2627, N'PK_PHIEUKIEMKE', N'');

-- TC149 | PHIEUMUAHANG: trùng khóa chính SoPhieuMua
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC149', N'PK', N'PHIEUMUAHANG: trùng khóa chính SoPhieuMua', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NHACUNGCAP] ([MaNCC], [TenNCC], [TinhTrang])
VALUES (@p+''N'', N''Kiểm thử ''+@p+''N'', N''Đang hợp tác'');
INSERT INTO dbo.[PHIEUMUAHANG] ([SoPhieuMua], [NgayLap], [MaNCC], [MaNV_Lap], [TrangThaiXuLy], [MaNV_XuLy], [NgayXuLy], [LyDoXuLy])
VALUES (@p+''PM'', @now, @p+''N'', @p+''U'', N''Chờ duyệt'', NULL, NULL, NULL);', N'INSERT INTO dbo.[PHIEUMUAHANG] ([SoPhieuMua], [NgayLap], [MaNCC], [MaNV_Lap], [TrangThaiXuLy], [MaNV_XuLy], [NgayXuLy], [LyDoXuLy])
VALUES (@p+''PM'', @now, @p+''N'', @p+''U'', N''Chờ duyệt'', NULL, NULL, NULL);', 2627, N'PK_PHIEUMUAHANG', N'');

-- TC150 | SANPHAM: trùng khóa chính MaSP
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC150', N'PK', N'SANPHAM: trùng khóa chính MaSP', N'INSERT INTO dbo.[DONVITINH] ([MaDVT], [TenDVT], [ChoPhepSoLe])
VALUES (@p+''D'', N''Kiểm thử ''+@p+''D'', 1);
INSERT INTO dbo.[LOAISANPHAM] ([MaLoaiSP], [TenLoaiSP], [MaDVT], [PhanTramLoiNhuan])
VALUES (@p+''L'', N''Kiểm thử ''+@p+''L'', @p+''D'', 0.05);
INSERT INTO dbo.[SANPHAM] ([MaSP], [TenSP], [MaLoaiSP], [DonGiaMua], [SoLuongTon], [TinhTrang])
VALUES (@p+''S'', N''Kiểm thử ''+@p+''S'', @p+''L'', 100, 0, N''Đang kinh doanh'');', N'INSERT INTO dbo.[SANPHAM] ([MaSP], [TenSP], [MaLoaiSP], [DonGiaMua], [SoLuongTon], [TinhTrang])
VALUES (@p+''S'', N''Kiểm thử ''+@p+''S'', @p+''L'', 100, 0, N''Đang kinh doanh'');', 2627, N'PK_SANPHAM', N'');

-- TC151 | THUTIENDICHVU: trùng khóa chính MaPhieuThuDV
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC151', N'PK', N'THUTIENDICHVU: trùng khóa chính MaPhieuThuDV', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[PHIEUDICHVU] ([SoPhieuDV], [NgayLap], [TenKhachHang], [SoDienThoai], [MaNV_Lap], [TiLeTraTruocApDung])
VALUES (@p+''PV'', @now, N''Kiểm thử ''+@p+''KH'', ''0000000000'', @p+''U'', 0.5);
INSERT INTO dbo.[THUTIENDICHVU] ([MaPhieuThuDV], [SoPhieuDV], [NgayThu], [SoTienThu], [LoaiThu], [HinhThucThanhToan], [MaNV_Thu])
VALUES (@p+''PT'', @p+''PV'', @now, 50, N''Thu trả trước'', N''Tiền mặt'', @p+''U'');', N'INSERT INTO dbo.[THUTIENDICHVU] ([MaPhieuThuDV], [SoPhieuDV], [NgayThu], [SoTienThu], [LoaiThu], [HinhThucThanhToan], [MaNV_Thu])
VALUES (@p+''PT'', @p+''PV'', @now, 50, N''Thu trả trước'', N''Tiền mặt'', @p+''U'');', 2627, N'PK_THUTIENDICHVU', N'');

-- TC152 | DICHVU: mặc định TinhTrang
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC152', N'DEFAULT', N'DICHVU: mặc định TinhTrang', N'', N'DECLARE @start datetime2(0)=SYSDATETIME();
INSERT INTO dbo.[DICHVU] ([MaDichVu], [TenDichVu], [DonGiaCoBan])
VALUES (@p+''V'', N''Kiểm thử ''+@p+''V'', 100);
IF NOT EXISTS (SELECT 1 FROM dbo.[DICHVU] WHERE MaDichVu=@p+''V'' AND TinhTrang=N''Đang hoạt động'') THROW 51010,N''Giá trị DEFAULT sai.'',1;', 0, N'', N'');

-- TC153 | NGUOIDUNG: mặc định CoQuyenChuyenNguoc, TinhTrang
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC153', N'DEFAULT', N'NGUOIDUNG: mặc định CoQuyenChuyenNguoc, TinhTrang', N'', N'DECLARE @start datetime2(0)=SYSDATETIME();
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'');
IF NOT EXISTS (SELECT 1 FROM dbo.[NGUOIDUNG] WHERE MaNV=@p+''U'' AND CoQuyenChuyenNguoc=0 AND TinhTrang=N''Đang làm việc'') THROW 51010,N''Giá trị DEFAULT sai.'',1;', 0, N'', N'');

-- TC154 | NHACUNGCAP: mặc định TinhTrang
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC154', N'DEFAULT', N'NHACUNGCAP: mặc định TinhTrang', N'', N'DECLARE @start datetime2(0)=SYSDATETIME();
INSERT INTO dbo.[NHACUNGCAP] ([MaNCC], [TenNCC])
VALUES (@p+''N'', N''Kiểm thử ''+@p+''N'');
IF NOT EXISTS (SELECT 1 FROM dbo.[NHACUNGCAP] WHERE MaNCC=@p+''N'' AND TinhTrang=N''Đang hợp tác'') THROW 51010,N''Giá trị DEFAULT sai.'',1;', 0, N'', N'');

-- TC155 | THAMSO: mặc định TiLeTraTruoc
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC155', N'DEFAULT', N'THAMSO: mặc định TiLeTraTruoc', N'', N'DECLARE @start datetime2(0)=SYSDATETIME();
UPDATE dbo.THAMSO SET TiLeTraTruoc=DEFAULT WHERE MaThamSo=1;
IF NOT EXISTS (SELECT 1 FROM dbo.[THAMSO] WHERE MaThamSo=1 AND TiLeTraTruoc=0.5000) THROW 51010,N''Giá trị DEFAULT sai.'',1;', 0, N'', N'');

-- TC156 | KYKETOAN: mặc định TrangThai
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC156', N'DEFAULT', N'KYKETOAN: mặc định TrangThai', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');', N'DECLARE @start datetime2(0)=SYSDATETIME();
INSERT INTO dbo.[KYKETOAN] ([Thang], [Nam], [NgayChot], [NgayKhoa], [MaNV_Chot])
VALUES (1, @yr, NULL, NULL, NULL);
IF NOT EXISTS (SELECT 1 FROM dbo.[KYKETOAN] WHERE Thang=1 AND Nam=@yr AND TrangThai=N''Mở'') THROW 51010,N''Giá trị DEFAULT sai.'',1;', 0, N'', N'');

-- TC157 | NHATKYTHAYDOIQUYDINH: mặc định ThoiDiemCapNhat
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC157', N'DEFAULT', N'NHATKYTHAYDOIQUYDINH: mặc định ThoiDiemCapNhat', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');', N'DECLARE @start datetime2(0)=SYSDATETIME();
INSERT INTO dbo.[NHATKYTHAYDOIQUYDINH] ([LoaiQuyDinh], [MaDoiTuong], [GiaTriCu], [GiaTriMoi], [MaNV_CapNhat])
VALUES (''TiLeTraTruoc'', ''THAMSO:1'', N''0.5000'', N''0.6000'', @p+''M'');
IF NOT EXISTS (SELECT 1 FROM dbo.[NHATKYTHAYDOIQUYDINH] WHERE MaNV_CapNhat=@p+''M'' AND ThoiDiemCapNhat BETWEEN DATEADD(second,-1,@start) AND DATEADD(second,1,CONVERT(datetime2(0),SYSDATETIME()))) THROW 51010,N''Giá trị DEFAULT sai.'',1;', 0, N'', N'');

-- TC158 | PHIEUKIEMKE: mặc định TrangThaiXacNhan
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC158', N'DEFAULT', N'PHIEUKIEMKE: mặc định TrangThaiXacNhan', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');', N'DECLARE @start datetime2(0)=SYSDATETIME();
INSERT INTO dbo.[PHIEUKIEMKE] ([SoPhieuKK], [NgayKiemKe], [MaNV_KiemKe], [MaNV_XacNhan], [NgayXacNhan])
VALUES (@p+''KK'', @now, @p+''U'', NULL, NULL);
IF NOT EXISTS (SELECT 1 FROM dbo.[PHIEUKIEMKE] WHERE SoPhieuKK=@p+''KK'' AND TrangThaiXacNhan=N''Chờ xác nhận'') THROW 51010,N''Giá trị DEFAULT sai.'',1;', 0, N'', N'');

-- TC159 | PHIEUMUAHANG: mặc định TrangThaiXuLy
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC159', N'DEFAULT', N'PHIEUMUAHANG: mặc định TrangThaiXuLy', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NHACUNGCAP] ([MaNCC], [TenNCC], [TinhTrang])
VALUES (@p+''N'', N''Kiểm thử ''+@p+''N'', N''Đang hợp tác'');', N'DECLARE @start datetime2(0)=SYSDATETIME();
INSERT INTO dbo.[PHIEUMUAHANG] ([SoPhieuMua], [NgayLap], [MaNCC], [MaNV_Lap], [MaNV_XuLy], [NgayXuLy], [LyDoXuLy])
VALUES (@p+''PM'', @now, @p+''N'', @p+''U'', NULL, NULL, NULL);
IF NOT EXISTS (SELECT 1 FROM dbo.[PHIEUMUAHANG] WHERE SoPhieuMua=@p+''PM'' AND TrangThaiXuLy=N''Chờ duyệt'') THROW 51010,N''Giá trị DEFAULT sai.'',1;', 0, N'', N'');

-- TC160 | CT_PHIEUDICHVU: mặc định ChiPhiRieng, TinhTrang
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC160', N'DEFAULT', N'CT_PHIEUDICHVU: mặc định ChiPhiRieng, TinhTrang', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[PHIEUDICHVU] ([SoPhieuDV], [NgayLap], [TenKhachHang], [SoDienThoai], [MaNV_Lap], [TiLeTraTruocApDung])
VALUES (@p+''PV'', @now, N''Kiểm thử ''+@p+''KH'', ''0000000000'', @p+''U'', 0.5);
INSERT INTO dbo.[DICHVU] ([MaDichVu], [TenDichVu], [DonGiaCoBan], [TinhTrang])
VALUES (@p+''V'', N''Kiểm thử ''+@p+''V'', 100, N''Đang hoạt động'');', N'DECLARE @start datetime2(0)=SYSDATETIME();
INSERT INTO dbo.[CT_PHIEUDICHVU] ([SoPhieuDV], [SoDong], [MaDichVu], [DonGiaDichVu], [SoLuong], [TraTruoc], [NgayGiaoDuKien], [MoTaMonDo], [TinhTrangTiepNhan])
VALUES (@p+''PV'', 1, @p+''V'', 100, 1, 50, DATEADD(day,1,CONVERT(date,@now)), NULL, NULL);
IF NOT EXISTS (SELECT 1 FROM dbo.[CT_PHIEUDICHVU] WHERE SoPhieuDV=@p+''PV'' AND SoDong=1 AND ChiPhiRieng=0 AND TinhTrang=N''Chưa giao'') THROW 51010,N''Giá trị DEFAULT sai.'',1;', 0, N'', N'');

-- TC161 | LICHSUTINHTRANG: mặc định ThoiDiemCapNhat
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC161', N'DEFAULT', N'LICHSUTINHTRANG: mặc định ThoiDiemCapNhat', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[PHIEUDICHVU] ([SoPhieuDV], [NgayLap], [TenKhachHang], [SoDienThoai], [MaNV_Lap], [TiLeTraTruocApDung])
VALUES (@p+''PV'', @now, N''Kiểm thử ''+@p+''KH'', ''0000000000'', @p+''U'', 0.5);
INSERT INTO dbo.[DICHVU] ([MaDichVu], [TenDichVu], [DonGiaCoBan], [TinhTrang])
VALUES (@p+''V'', N''Kiểm thử ''+@p+''V'', 100, N''Đang hoạt động'');
INSERT INTO dbo.[CT_PHIEUDICHVU] ([SoPhieuDV], [SoDong], [MaDichVu], [DonGiaDichVu], [ChiPhiRieng], [SoLuong], [TraTruoc], [NgayGiaoDuKien], [TinhTrang], [MoTaMonDo], [TinhTrangTiepNhan])
VALUES (@p+''PV'', 1, @p+''V'', 100, 0, 1, 50, DATEADD(day,1,CONVERT(date,@now)), N''Chưa giao'', NULL, NULL);
SET @ctdv = CONVERT(bigint, SCOPE_IDENTITY());', N'DECLARE @start datetime2(0)=SYSDATETIME();
INSERT INTO dbo.[LICHSUTINHTRANG] ([MaChiTiet], [MaNV], [TinhTrangCu], [TinhTrangMoi], [LyDo])
VALUES (@ctdv, @p+''M'', N''Chưa giao'', N''Đã giao'', NULL);
IF NOT EXISTS (SELECT 1 FROM dbo.[LICHSUTINHTRANG] WHERE MaChiTiet=@ctdv AND ThoiDiemCapNhat BETWEEN DATEADD(second,-1,@start) AND DATEADD(second,1,CONVERT(datetime2(0),SYSDATETIME()))) THROW 51010,N''Giá trị DEFAULT sai.'',1;', 0, N'', N'');

-- TC162 | Đơn giá mua nhỏ nhất dương ở 2 chữ số
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC162', N'VALID', N'Đơn giá mua nhỏ nhất dương ở 2 chữ số', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NHACUNGCAP] ([MaNCC], [TenNCC], [TinhTrang])
VALUES (@p+''N'', N''Kiểm thử ''+@p+''N'', N''Đang hợp tác'');
INSERT INTO dbo.[PHIEUMUAHANG] ([SoPhieuMua], [NgayLap], [MaNCC], [MaNV_Lap], [TrangThaiXuLy], [MaNV_XuLy], [NgayXuLy], [LyDoXuLy])
VALUES (@p+''PM'', @now, @p+''N'', @p+''U'', N''Chờ duyệt'', NULL, NULL, NULL);
INSERT INTO dbo.[DONVITINH] ([MaDVT], [TenDVT], [ChoPhepSoLe])
VALUES (@p+''D'', N''Kiểm thử ''+@p+''D'', 1);
INSERT INTO dbo.[LOAISANPHAM] ([MaLoaiSP], [TenLoaiSP], [MaDVT], [PhanTramLoiNhuan])
VALUES (@p+''L'', N''Kiểm thử ''+@p+''L'', @p+''D'', 0.05);
INSERT INTO dbo.[SANPHAM] ([MaSP], [TenSP], [MaLoaiSP], [DonGiaMua], [SoLuongTon], [TinhTrang])
VALUES (@p+''S'', N''Kiểm thử ''+@p+''S'', @p+''L'', 100, 0, N''Đang kinh doanh'');', N'INSERT INTO dbo.[CT_PHIEUMUAHANG] ([SoPhieuMua], [SoDong], [MaSP], [SoLuong], [DonGiaMua])
VALUES (@p+''PM'', 1, @p+''S'', 1, 0.01);', 0, N'', N'');

-- TC163 | Giá mua hiện hành được phép bằng 0
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC163', N'VALID', N'Giá mua hiện hành được phép bằng 0', N'INSERT INTO dbo.[DONVITINH] ([MaDVT], [TenDVT], [ChoPhepSoLe])
VALUES (@p+''D'', N''Kiểm thử ''+@p+''D'', 1);
INSERT INTO dbo.[LOAISANPHAM] ([MaLoaiSP], [TenLoaiSP], [MaDVT], [PhanTramLoiNhuan])
VALUES (@p+''L'', N''Kiểm thử ''+@p+''L'', @p+''D'', 0.05);', N'INSERT INTO dbo.[SANPHAM] ([MaSP], [TenSP], [MaLoaiSP], [DonGiaMua], [SoLuongTon], [TinhTrang])
VALUES (@p+''S'', N''Kiểm thử ''+@p+''S'', @p+''L'', 0, 0, N''Đang kinh doanh'');', 0, N'', N'');

-- TC164 | Nhận giữ một món đồ, trả đủ
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC164', N'VALID', N'Nhận giữ một món đồ, trả đủ', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[PHIEUDICHVU] ([SoPhieuDV], [NgayLap], [TenKhachHang], [SoDienThoai], [MaNV_Lap], [TiLeTraTruocApDung])
VALUES (@p+''PV'', @now, N''Kiểm thử ''+@p+''KH'', ''0000000000'', @p+''U'', 0.5);
INSERT INTO dbo.[DICHVU] ([MaDichVu], [TenDichVu], [DonGiaCoBan], [TinhTrang])
VALUES (@p+''V'', N''Kiểm thử ''+@p+''V'', 100, N''Đang hoạt động'');', N'INSERT INTO dbo.[CT_PHIEUDICHVU] ([SoPhieuDV], [SoDong], [MaDichVu], [DonGiaDichVu], [ChiPhiRieng], [SoLuong], [TraTruoc], [NgayGiaoDuKien], [TinhTrang], [MoTaMonDo], [TinhTrangTiepNhan])
VALUES (@p+''PV'', 1, @p+''V'', 100, 0, 1, 100, DATEADD(day,1,CONVERT(date,@now)), N''Chưa giao'', N''Nhẫn'', N''Tốt'');', 0, N'', N'');

-- TC165 | Phiếu mua đã duyệt đầy đủ thông tin
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC165', N'VALID', N'Phiếu mua đã duyệt đầy đủ thông tin', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NHACUNGCAP] ([MaNCC], [TenNCC], [TinhTrang])
VALUES (@p+''N'', N''Kiểm thử ''+@p+''N'', N''Đang hợp tác'');', N'INSERT INTO dbo.[PHIEUMUAHANG] ([SoPhieuMua], [NgayLap], [MaNCC], [MaNV_Lap], [TrangThaiXuLy], [MaNV_XuLy], [NgayXuLy], [LyDoXuLy])
VALUES (@p+''PM'', @now, @p+''N'', @p+''U'', N''Đã duyệt'', @p+''M'', @now, NULL);', 0, N'', N'');

-- TC166 | Phiếu mua từ chối có lý do
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC166', N'VALID', N'Phiếu mua từ chối có lý do', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NHACUNGCAP] ([MaNCC], [TenNCC], [TinhTrang])
VALUES (@p+''N'', N''Kiểm thử ''+@p+''N'', N''Đang hợp tác'');', N'INSERT INTO dbo.[PHIEUMUAHANG] ([SoPhieuMua], [NgayLap], [MaNCC], [MaNV_Lap], [TrangThaiXuLy], [MaNV_XuLy], [NgayXuLy], [LyDoXuLy])
VALUES (@p+''PM'', @now, @p+''N'', @p+''U'', N''Từ chối'', @p+''M'', @now, N''Không hợp lệ'');', 0, N'', N'');

-- TC167 | Phiếu kiểm kê xác nhận bởi người khác
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC167', N'VALID', N'Phiếu kiểm kê xác nhận bởi người khác', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');', N'INSERT INTO dbo.[PHIEUKIEMKE] ([SoPhieuKK], [NgayKiemKe], [MaNV_KiemKe], [TrangThaiXacNhan], [MaNV_XacNhan], [NgayXacNhan])
VALUES (@p+''KK'', @now, @p+''U'', N''Đã xác nhận'', @p+''M'', @now);', 0, N'', N'');

-- TC168 | Tiền mặt nhận dư hợp lệ
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC168', N'VALID', N'Tiền mặt nhận dư hợp lệ', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');', N'INSERT INTO dbo.[PHIEUBANHANG] ([SoPhieuBan], [NgayLap], [MaNV_Lap], [PhuongThucThanhToan], [TongTien], [SoTienNhan])
VALUES (@p+''PB'', @now, @p+''U'', N''Tiền mặt'', 100, 120);', 0, N'', N'');

-- TC169 | Chuyển khoản đúng tổng tiền
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC169', N'VALID', N'Chuyển khoản đúng tổng tiền', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');', N'INSERT INTO dbo.[PHIEUBANHANG] ([SoPhieuBan], [NgayLap], [MaNV_Lap], [PhuongThucThanhToan], [TongTien], [SoTienNhan])
VALUES (@p+''PB'', @now, @p+''U'', N''Chuyển khoản'', 100, 100);', 0, N'', N'');

-- TC170 | Kỳ đã khóa đầy đủ thông tin
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC170', N'VALID', N'Kỳ đã khóa đầy đủ thông tin', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');', N'INSERT INTO dbo.[KYKETOAN] ([Thang], [Nam], [TrangThai], [NgayChot], [NgayKhoa], [MaNV_Chot])
VALUES (1, @yr, N''Đã khóa'', @now, @now, @p+''M'');', 0, N'', N'');

-- TC171 | Chuyển ngược có lý do
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC171', N'VALID', N'Chuyển ngược có lý do', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', ''NhanVienKho'', @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''M'', N''Kiểm thử ''+@p+''M'', ''QuanLy'', @p+''M'', ''!TEST_ONLY_NOT_A_LOGIN!'', 1, N''Đang làm việc'');
INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''B'', N''Kiểm thử ''+@p+''B'', ''NhanVienBanHang'', @p+''B'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');
INSERT INTO dbo.[PHIEUDICHVU] ([SoPhieuDV], [NgayLap], [TenKhachHang], [SoDienThoai], [MaNV_Lap], [TiLeTraTruocApDung])
VALUES (@p+''PV'', @now, N''Kiểm thử ''+@p+''KH'', ''0000000000'', @p+''U'', 0.5);
INSERT INTO dbo.[DICHVU] ([MaDichVu], [TenDichVu], [DonGiaCoBan], [TinhTrang])
VALUES (@p+''V'', N''Kiểm thử ''+@p+''V'', 100, N''Đang hoạt động'');
INSERT INTO dbo.[CT_PHIEUDICHVU] ([SoPhieuDV], [SoDong], [MaDichVu], [DonGiaDichVu], [ChiPhiRieng], [SoLuong], [TraTruoc], [NgayGiaoDuKien], [TinhTrang], [MoTaMonDo], [TinhTrangTiepNhan])
VALUES (@p+''PV'', 1, @p+''V'', 100, 0, 1, 50, DATEADD(day,1,CONVERT(date,@now)), N''Chưa giao'', NULL, NULL);
SET @ctdv = CONVERT(bigint, SCOPE_IDENTITY());', N'INSERT INTO dbo.[LICHSUTINHTRANG] ([MaChiTiet], [MaNV], [TinhTrangCu], [TinhTrangMoi], [LyDo])
VALUES (@ctdv, @p+''M'', N''Đã giao'', N''Chưa giao'', N''Cập nhật nhầm'');', 0, N'', N'');

-- TC172 | THAMSO chấp nhận hai biên 0% và 100%
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC172', N'VALID', N'THAMSO chấp nhận hai biên 0% và 100%', N'', N'UPDATE dbo.THAMSO SET TiLeTraTruoc=0 WHERE MaThamSo=1;
IF @@ROWCOUNT<>1 THROW 51010,N''Thiếu THAMSO.'',1;
UPDATE dbo.THAMSO SET TiLeTraTruoc=1 WHERE MaThamSo=1;
IF @@ROWCOUNT<>1 THROW 51010,N''Thiếu THAMSO.'',1;', 0, N'', N'');

-- TC173 | Tên nhà cung cấp bắt buộc
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC173', N'NOT NULL', N'Tên nhà cung cấp bắt buộc', N'', N'INSERT INTO dbo.[NHACUNGCAP] ([MaNCC], [TenNCC], [TinhTrang])
VALUES (@p+''N'', NULL, N''Đang hợp tác'');', 515, N'TenNCC', N'');

-- TC174 | Vai trò bắt buộc
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC174', N'NOT NULL', N'Vai trò bắt buộc', N'', N'INSERT INTO dbo.[NGUOIDUNG] ([MaNV], [TenNV], [VaiTro], [TenDangNhap], [MatKhau], [CoQuyenChuyenNguoc], [TinhTrang])
VALUES (@p+''U'', N''Kiểm thử ''+@p+''U'', NULL, @p+''U'', ''!TEST_ONLY_NOT_A_LOGIN!'', 0, N''Đang làm việc'');', 515, N'VaiTro', N'');

-- TC175 | Thông tin liên hệ nhà cung cấp được phép NULL
INSERT @Tests(MaTest,Nhom,NoiDung,ChuanBi,LenhTest,LoiMongDoi,TenMongDoi,TenThayThe)
VALUES (N'TC175', N'VALID', N'Thông tin liên hệ nhà cung cấp được phép NULL', N'', N'INSERT INTO dbo.[NHACUNGCAP] ([MaNCC], [TenNCC], [TinhTrang], [DiaChi], [SoDienThoai])
VALUES (@p+''N'', N''Kiểm thử ''+@p+''N'', N''Đang hợp tác'', NULL, NULL);', 0, N'', N'');

-- Bộ chạy: chuẩn bị và hành động kiểm thử tách riêng để lỗi fixture không bị tính PASS.
DECLARE @p varchar(12)='T'+LEFT(REPLACE(CONVERT(varchar(36),NEWID()),'-',''),11),
    @now datetime2(0)=SYSDATETIME(), @yr int=9000,
    @ky bigint, @ctdv bigint, @i int=1, @n int=(SELECT COUNT(*) FROM @Tests),
    @code varchar(12), @grp varchar(15), @desc nvarchar(300), @pre nvarchar(max), @act nvarchar(max),
    @expectedErr int, @name nvarchar(128), @alt nvarchar(128), @phase varchar(10),
    @err int, @msg nvarchar(4000), @ok bit;
-- Chọn một năm chưa dùng cho fixture kỳ kế toán, không chạm vào kỳ nghiệp vụ có sẵn.
WHILE @yr<=9999 AND EXISTS(SELECT 1 FROM dbo.KYKETOAN WHERE Thang=1 AND Nam=@yr)
    SET @yr+=1;
IF @yr>9999 THROW 51000,N'Không còn năm kiểm thử trống.',1;

WHILE @i<=@n
BEGIN
    SELECT @code=MaTest,@grp=Nhom,@desc=NoiDung,@pre=ChuanBi,@act=LenhTest,
           @expectedErr=LoiMongDoi,@name=TenMongDoi,@alt=TenThayThe FROM @Tests WHERE STT=@i;
    SET @ky=NULL; SET @ctdv=NULL; SET @phase='SETUP';
    BEGIN TRY
        BEGIN TRANSACTION;
        IF LEN(@pre)>0 EXEC sys.sp_executesql @pre,
            N'@p varchar(12),@now datetime2(0),@yr int,@ky bigint OUTPUT,@ctdv bigint OUTPUT',
            @p=@p,@now=@now,@yr=@yr,@ky=@ky OUTPUT,@ctdv=@ctdv OUTPUT;
        SET @phase='ACTION';
        EXEC sys.sp_executesql @act,
            N'@p varchar(12),@now datetime2(0),@yr int,@ky bigint,@ctdv bigint',
            @p=@p,@now=@now,@yr=@yr,@ky=@ky,@ctdv=@ctdv;
        IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
        INSERT @Results(MaTest,Nhom,NoiDung,KetQua,MaLoi,RangBuocMongDoi,ChiTiet)
        VALUES(@code,@grp,@desc,CASE WHEN @expectedErr=0 THEN 'PASS' ELSE 'FAIL' END,0,NULLIF(CONCAT(@name,CASE WHEN @alt<>'' THEN CONCAT(' / ',@alt) ELSE '' END),''),
            CASE WHEN @expectedErr=0 THEN N'Thực thi và kiểm tra thành công; đã rollback.' ELSE N'SQL Server chấp nhận dữ liệu sai; đã rollback.' END);
    END TRY
    BEGIN CATCH
        SELECT @err=ERROR_NUMBER(),@msg=ERROR_MESSAGE();
        IF XACT_STATE()<>0 ROLLBACK TRANSACTION;
        SET @ok=CASE WHEN @phase='ACTION' AND @expectedErr<>0
            AND (@err=@expectedErr OR (@grp='UNIQUE' AND @err IN (2601,2627)))
            AND (CHARINDEX(@name,@msg)>0 OR (@alt<>'' AND CHARINDEX(@alt,@msg)>0)) THEN 1 ELSE 0 END;
        INSERT @Results(MaTest,Nhom,NoiDung,KetQua,MaLoi,RangBuocMongDoi,ChiTiet)
        VALUES(@code,@grp,@desc,CASE WHEN @ok=1 THEN 'PASS' ELSE 'FAIL' END,@err,
            NULLIF(CONCAT(@name,CASE WHEN @alt<>'' THEN CONCAT(' / ',@alt) ELSE '' END),''),
            CONCAT(CASE WHEN @phase='SETUP' THEN N'Lỗi dữ liệu chuẩn bị: ' ELSE N'' END,@msg));
    END CATCH;
    SET @i+=1;
END;

-- Kết quả 1: tổng hợp để chụp màn hình bàn giao.
SELECT COUNT(*) AS TongTest,
       SUM(CASE WHEN KetQua='PASS' THEN 1 ELSE 0 END) AS SoPass,
       SUM(CASE WHEN KetQua='FAIL' THEN 1 ELSE 0 END) AS SoFail,
       CAST(100.0*SUM(CASE WHEN KetQua='PASS' THEN 1 ELSE 0 END)/NULLIF(COUNT(*),0) AS decimal(5,2)) AS TiLePass,
       @@TRANCOUNT AS SoTransactionConMo
FROM @Results;
-- Kết quả 2: thống kê từng nhóm.
SELECT Nhom, COUNT(*) AS TongTest, SUM(CASE WHEN KetQua='PASS' THEN 1 ELSE 0 END) AS SoPass,
       SUM(CASE WHEN KetQua='FAIL' THEN 1 ELSE 0 END) AS SoFail FROM @Results GROUP BY Nhom ORDER BY Nhom;
-- Kết quả 3: chi tiết lỗi (bảng trống nếu không có FAIL).
SELECT MaTest,Nhom,NoiDung,MaLoi,RangBuocMongDoi,ChiTiet FROM @Results WHERE KetQua='FAIL' ORDER BY STT;
-- Kết quả 4: toàn bộ case.
SELECT MaTest,Nhom,NoiDung,KetQua,MaLoi,RangBuocMongDoi,ChiTiet FROM @Results ORDER BY STT;
-- Kết quả 5: tên ràng buộc thiếu/vô hiệu hóa/không trusted, nếu có.
SELECT e.Loai,e.Bang,e.Ten FROM @Expected e WHERE NOT EXISTS(SELECT 1 FROM @Actual a WHERE a.Loai=e.Loai AND a.Bang=e.Bang AND a.Ten=e.Ten) ORDER BY e.Loai,e.Bang,e.Ten;
