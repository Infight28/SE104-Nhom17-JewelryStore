
-- Du lieu mau danh cho moi truong Development

IF @@TRANCOUNT <> 0
BEGIN
    RAISERROR(N'Hãy chạy script trong cửa sổ New Query riêng.', 16, 1);
    RETURN;
END;

IF DB_NAME() <> N'JewelryStore_Dev'
BEGIN
    THROW 50001, N'Chỉ được chạy trên JewelryStore_Dev.', 1;
END;

SET IMPLICIT_TRANSACTIONS OFF;
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    -- 1. DON VI TINH
    INSERT INTO dbo.DONVITINH
        (MaDVT, TenDVT, ChoPhepSoLe)
    SELECT v.MaDVT, v.TenDVT, v.ChoPhepSoLe
    FROM (VALUES
        ('DEMO_DVT01', N'Chiếc', 0),
        ('DEMO_DVT02', N'Chỉ', 1),
        ('DEMO_DVT03', N'Lượng', 1),
        ('DEMO_DVT04', N'Gram', 1),
        ('DEMO_DVT05', N'Carat', 1)
    ) AS v(MaDVT, TenDVT, ChoPhepSoLe)
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.DONVITINH d
        WHERE d.MaDVT = v.MaDVT
    );

    -- 2. LOAI SAN PHAM
    INSERT INTO dbo.LOAISANPHAM
        (MaLoaiSP, TenLoaiSP, MaDVT, PhanTramLoiNhuan)
    SELECT v.MaLoaiSP, v.TenLoaiSP,
           v.MaDVT, v.PhanTramLoiNhuan
    FROM (VALUES
        ('DEMO_LSP01', N'Vàng 24K', 'DEMO_DVT02', 0.05),
        ('DEMO_LSP02', N'Vàng 18K', 'DEMO_DVT01', 0.10),
        ('DEMO_LSP03', N'Bạc', 'DEMO_DVT01', 0.15),
        ('DEMO_LSP04', N'Đá quý', 'DEMO_DVT05', 0.20)
    ) AS v(MaLoaiSP, TenLoaiSP, MaDVT, PhanTramLoiNhuan)
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.LOAISANPHAM l
        WHERE l.MaLoaiSP = v.MaLoaiSP
    );

    -- 3. SAN PHAM
    INSERT INTO dbo.SANPHAM
        (MaSP, TenSP, MaLoaiSP, DonGiaMua, SoLuongTon)
    SELECT v.MaSP, v.TenSP, v.MaLoaiSP, 0, 0
    FROM (VALUES
        ('DEMO_SP01', N'Vàng miếng 24K', 'DEMO_LSP01'),
        ('DEMO_SP02', N'Nhẫn trơn 24K', 'DEMO_LSP01'),
        ('DEMO_SP03', N'Nhẫn vàng 18K', 'DEMO_LSP02'),
        ('DEMO_SP04', N'Dây chuyền vàng 18K', 'DEMO_LSP02'),
        ('DEMO_SP05', N'Lắc tay bạc', 'DEMO_LSP03'),
        ('DEMO_SP06', N'Đá thạch anh', 'DEMO_LSP04')
    ) AS v(MaSP, TenSP, MaLoaiSP)
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.SANPHAM s
        WHERE s.MaSP = v.MaSP
    );

    -- 4. NHA CUNG CAP
    INSERT INTO dbo.NHACUNGCAP
        (MaNCC, TenNCC)
    SELECT v.MaNCC, v.TenNCC
    FROM (VALUES
        ('DEMO_NCC01', N'Nhà cung cấp vàng mẫu'),
        ('DEMO_NCC02', N'Nhà cung cấp bạc mẫu'),
        ('DEMO_NCC03', N'Nhà cung cấp đá quý mẫu')
    ) AS v(MaNCC, TenNCC)
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.NHACUNGCAP n
        WHERE n.MaNCC = v.MaNCC
    );

    -- 5. DICH VU
        -- Bo sung thong tin nha cung cap mau
    UPDATE n
    SET
        n.DiaChi = COALESCE(n.DiaChi, v.DiaChi),
        n.SoDienThoai = COALESCE(n.SoDienThoai, v.SoDienThoai)
    FROM dbo.NHACUNGCAP n
    INNER JOIN (VALUES
        ('DEMO_NCC01', N'Địa chỉ mẫu 01 - Quận 1', '0000000001'),
        ('DEMO_NCC02', N'Địa chỉ mẫu 02 - Quận 5', '0000000002'),
        ('DEMO_NCC03', N'Địa chỉ mẫu 03 - Thủ Đức', '0000000003')
    ) AS v(MaNCC, DiaChi, SoDienThoai)
        ON n.MaNCC = v.MaNCC
    WHERE n.DiaChi IS NULL
       OR n.SoDienThoai IS NULL;
    INSERT INTO dbo.DICHVU
        (MaDichVu, TenDichVu, DonGiaCoBan)
    SELECT v.MaDichVu, v.TenDichVu, v.DonGiaCoBan
    FROM (VALUES
        ('DEMO_DV01', N'Cân thử vàng', 50000),
        ('DEMO_DV02', N'Gia công nữ trang', 300000),
        ('DEMO_DV03', N'Sửa chữa trang sức', 150000),
        ('DEMO_DV04', N'Đánh bóng trang sức', 100000)
    ) AS v(MaDichVu, TenDichVu, DonGiaCoBan)
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.DICHVU d
        WHERE d.MaDichVu = v.MaDichVu
    );

    COMMIT TRANSACTION;

    PRINT N'Khởi tạo dữ liệu mẫu thành công.';

END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;

    THROW;
END CATCH;
