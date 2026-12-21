using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JewelryStore.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DICHVU",
                columns: table => new
                {
                    MaDichVu = table.Column<string>(type: "varchar(20)", nullable: false),
                    TenDichVu = table.Column<string>(type: "nvarchar(150)", nullable: false),
                    DonGiaCoBan = table.Column<decimal>(type: "decimal(19,2)", nullable: false),
                    TinhTrang = table.Column<string>(type: "nvarchar(50)", nullable: false, defaultValue: "Đang hoạt động")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DICHVU", x => x.MaDichVu);
                    table.CheckConstraint("CK_DICHVU_DonGiaCoBan", "[DonGiaCoBan] >= 0");
                    table.CheckConstraint("CK_DICHVU_MaDichVu", "LEN(REPLACE(REPLACE(REPLACE([MaDichVu], CHAR(9), ''), CHAR(10), ''), CHAR(13), '')) > 0");
                    table.CheckConstraint("CK_DICHVU_TenDichVu", "LEN(REPLACE(REPLACE(REPLACE([TenDichVu], CHAR(9), ''), CHAR(10), ''), CHAR(13), '')) > 0");
                    table.CheckConstraint("CK_DICHVU_TinhTrang", "[TinhTrang] IN (N'Đang hoạt động', N'Ngừng hoạt động')");
                });

            migrationBuilder.CreateTable(
                name: "DONVITINH",
                columns: table => new
                {
                    MaDVT = table.Column<string>(type: "varchar(20)", nullable: false),
                    TenDVT = table.Column<string>(type: "nvarchar(50)", nullable: false),
                    ChoPhepSoLe = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DONVITINH", x => x.MaDVT);
                    table.CheckConstraint("CK_DONVITINH_MaDVT", "LEN(REPLACE(REPLACE(REPLACE([MaDVT], CHAR(9), ''), CHAR(10), ''), CHAR(13), '')) > 0");
                    table.CheckConstraint("CK_DONVITINH_TenDVT", "LEN(REPLACE(REPLACE(REPLACE([TenDVT], CHAR(9), ''), CHAR(10), ''), CHAR(13), '')) > 0");
                });

            migrationBuilder.CreateTable(
                name: "NGUOIDUNG",
                columns: table => new
                {
                    MaNV = table.Column<string>(type: "varchar(20)", nullable: false),
                    TenNV = table.Column<string>(type: "nvarchar(100)", nullable: false),
                    VaiTro = table.Column<string>(type: "varchar(20)", nullable: false),
                    TenDangNhap = table.Column<string>(type: "varchar(50)", nullable: false),
                    MatKhau = table.Column<string>(type: "varchar(255)", nullable: false),
                    CoQuyenChuyenNguoc = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    TinhTrang = table.Column<string>(type: "nvarchar(30)", nullable: false, defaultValue: "Đang làm việc")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NGUOIDUNG", x => x.MaNV);
                    table.CheckConstraint("CK_NGUOIDUNG_MaNV", "LEN(REPLACE(REPLACE(REPLACE([MaNV], CHAR(9), ''), CHAR(10), ''), CHAR(13), '')) > 0");
                    table.CheckConstraint("CK_NGUOIDUNG_MatKhau", "LEN(REPLACE(REPLACE(REPLACE([MatKhau], CHAR(9), ''), CHAR(10), ''), CHAR(13), '')) > 0");
                    table.CheckConstraint("CK_NGUOIDUNG_TenDangNhap", "LEN(REPLACE(REPLACE(REPLACE([TenDangNhap], CHAR(9), ''), CHAR(10), ''), CHAR(13), '')) > 0");
                    table.CheckConstraint("CK_NGUOIDUNG_TenNV", "LEN(REPLACE(REPLACE(REPLACE([TenNV], CHAR(9), ''), CHAR(10), ''), CHAR(13), '')) > 0");
                    table.CheckConstraint("CK_NGUOIDUNG_TinhTrang", "[TinhTrang] IN (N'Đang làm việc', N'Đã nghỉ việc')");
                    table.CheckConstraint("CK_NGUOIDUNG_VaiTro", "[VaiTro] IN ('NhanVienBanHang', 'NhanVienKho', 'QuanLy')");
                });

            migrationBuilder.CreateTable(
                name: "NHACUNGCAP",
                columns: table => new
                {
                    MaNCC = table.Column<string>(type: "varchar(20)", nullable: false),
                    TenNCC = table.Column<string>(type: "nvarchar(150)", nullable: false),
                    DiaChi = table.Column<string>(type: "nvarchar(255)", nullable: true),
                    SoDienThoai = table.Column<string>(type: "varchar(20)", nullable: true),
                    TinhTrang = table.Column<string>(type: "nvarchar(50)", nullable: false, defaultValue: "Đang hợp tác")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NHACUNGCAP", x => x.MaNCC);
                    table.CheckConstraint("CK_NHACUNGCAP_MaNCC", "LEN(REPLACE(REPLACE(REPLACE([MaNCC], CHAR(9), ''), CHAR(10), ''), CHAR(13), '')) > 0");
                    table.CheckConstraint("CK_NHACUNGCAP_TenNCC", "LEN(REPLACE(REPLACE(REPLACE([TenNCC], CHAR(9), ''), CHAR(10), ''), CHAR(13), '')) > 0");
                    table.CheckConstraint("CK_NHACUNGCAP_TinhTrang", "[TinhTrang] IN (N'Đang hợp tác', N'Ngừng hợp tác')");
                });

            migrationBuilder.CreateTable(
                name: "THAMSO",
                columns: table => new
                {
                    MaThamSo = table.Column<byte>(type: "tinyint", nullable: false),
                    TiLeTraTruoc = table.Column<decimal>(type: "decimal(5,4)", nullable: false, defaultValue: 0.5000m)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_THAMSO", x => x.MaThamSo);
                    table.CheckConstraint("CK_THAMSO_MaThamSo", "[MaThamSo] = 1");
                    table.CheckConstraint("CK_THAMSO_TiLeTraTruoc", "[TiLeTraTruoc] >= 0 AND [TiLeTraTruoc] <= 1");
                });

            migrationBuilder.CreateTable(
                name: "LOAISANPHAM",
                columns: table => new
                {
                    MaLoaiSP = table.Column<string>(type: "varchar(20)", nullable: false),
                    TenLoaiSP = table.Column<string>(type: "nvarchar(100)", nullable: false),
                    MaDVT = table.Column<string>(type: "varchar(20)", nullable: false),
                    PhanTramLoiNhuan = table.Column<decimal>(type: "decimal(9,6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LOAISANPHAM", x => x.MaLoaiSP);
                    table.CheckConstraint("CK_LOAISANPHAM_MaLoaiSP", "LEN(REPLACE(REPLACE(REPLACE([MaLoaiSP], CHAR(9), ''), CHAR(10), ''), CHAR(13), '')) > 0");
                    table.CheckConstraint("CK_LOAISANPHAM_PhanTramLoiNhuan", "[PhanTramLoiNhuan] >= 0");
                    table.CheckConstraint("CK_LOAISANPHAM_TenLoaiSP", "LEN(REPLACE(REPLACE(REPLACE([TenLoaiSP], CHAR(9), ''), CHAR(10), ''), CHAR(13), '')) > 0");
                    table.ForeignKey(
                        name: "FK_LOAISANPHAM_DONVITINH_MaDVT",
                        column: x => x.MaDVT,
                        principalTable: "DONVITINH",
                        principalColumn: "MaDVT");
                });

            migrationBuilder.CreateTable(
                name: "KYKETOAN",
                columns: table => new
                {
                    MaKy = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Thang = table.Column<int>(type: "int", nullable: false),
                    Nam = table.Column<int>(type: "int", nullable: false),
                    TrangThai = table.Column<string>(type: "nvarchar(30)", nullable: false, defaultValue: "Mở"),
                    NgayChot = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    NgayKhoa = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    MaNV_Chot = table.Column<string>(type: "varchar(20)", nullable: true),
                    GhiChu = table.Column<string>(type: "nvarchar(255)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KYKETOAN", x => x.MaKy);
                    table.CheckConstraint("CK_KYKETOAN_Nam", "[Nam] >= 2000");
                    table.CheckConstraint("CK_KYKETOAN_NgayKhoa", "[NgayKhoa] IS NULL OR ([NgayChot] IS NOT NULL AND [NgayKhoa] >= [NgayChot])");
                    table.CheckConstraint("CK_KYKETOAN_Thang", "[Thang] >= 1 AND [Thang] <= 12");
                    table.CheckConstraint("CK_KYKETOAN_ThongTinChotKy", "(\r\n    [TrangThai] = N'Mở'\r\n    AND [MaNV_Chot] IS NULL\r\n    AND [NgayChot] IS NULL\r\n    AND [NgayKhoa] IS NULL\r\n)\r\nOR\r\n(\r\n    [TrangThai] = N'Đã chốt'\r\n    AND [MaNV_Chot] IS NOT NULL\r\n    AND [NgayChot] IS NOT NULL\r\n    AND [NgayKhoa] IS NULL\r\n)\r\nOR\r\n(\r\n    [TrangThai] = N'Đã khóa'\r\n    AND [MaNV_Chot] IS NOT NULL\r\n    AND [NgayChot] IS NOT NULL\r\n    AND [NgayKhoa] IS NOT NULL\r\n)");
                    table.CheckConstraint("CK_KYKETOAN_TrangThai", "[TrangThai] IN (N'Mở', N'Đã chốt', N'Đã khóa')");
                    table.ForeignKey(
                        name: "FK_KYKETOAN_NGUOIDUNG_MaNV_Chot",
                        column: x => x.MaNV_Chot,
                        principalTable: "NGUOIDUNG",
                        principalColumn: "MaNV");
                });

            migrationBuilder.CreateTable(
                name: "NHATKYTHAYDOIQUYDINH",
                columns: table => new
                {
                    MaNhatKy = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LoaiQuyDinh = table.Column<string>(type: "varchar(40)", nullable: false),
                    MaDoiTuong = table.Column<string>(type: "varchar(50)", nullable: false),
                    GiaTriCu = table.Column<string>(type: "nvarchar(500)", nullable: true),
                    GiaTriMoi = table.Column<string>(type: "nvarchar(500)", nullable: false),
                    ThoiDiemCapNhat = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSDATETIME()"),
                    MaNV_CapNhat = table.Column<string>(type: "varchar(20)", nullable: false),
                    GhiChu = table.Column<string>(type: "nvarchar(255)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NHATKYTHAYDOIQUYDINH", x => x.MaNhatKy);
                    table.CheckConstraint("CK_NHATKYTHAYDOIQUYDINH_GiaTriMoi", "LEN(REPLACE(REPLACE(REPLACE([GiaTriMoi], CHAR(9), ''), CHAR(10), ''), CHAR(13), '')) > 0");
                    table.CheckConstraint("CK_NHATKYTHAYDOIQUYDINH_LoaiQuyDinh", "LEN(REPLACE(REPLACE(REPLACE([LoaiQuyDinh], CHAR(9), ''), CHAR(10), ''), CHAR(13), '')) > 0");
                    table.CheckConstraint("CK_NHATKYTHAYDOIQUYDINH_MaDoiTuong", "LEN(REPLACE(REPLACE(REPLACE([MaDoiTuong], CHAR(9), ''), CHAR(10), ''), CHAR(13), '')) > 0");
                    table.ForeignKey(
                        name: "FK_NHATKYTHAYDOIQUYDINH_NGUOIDUNG_MaNV_CapNhat",
                        column: x => x.MaNV_CapNhat,
                        principalTable: "NGUOIDUNG",
                        principalColumn: "MaNV");
                });

            migrationBuilder.CreateTable(
                name: "PHIEUBANHANG",
                columns: table => new
                {
                    SoPhieuBan = table.Column<string>(type: "varchar(20)", nullable: false),
                    NgayLap = table.Column<DateTime>(type: "datetime2(0)", nullable: false),
                    TenKhachHang = table.Column<string>(type: "nvarchar(100)", nullable: true),
                    MaNV_Lap = table.Column<string>(type: "varchar(20)", nullable: false),
                    PhuongThucThanhToan = table.Column<string>(type: "nvarchar(30)", nullable: false),
                    TongTien = table.Column<decimal>(type: "decimal(19,2)", nullable: false),
                    SoTienNhan = table.Column<decimal>(type: "decimal(19,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PHIEUBANHANG", x => x.SoPhieuBan);
                    table.CheckConstraint("CK_PHIEUBANHANG_PhuongThucThanhToan", "[PhuongThucThanhToan] IN (N'Tiền mặt', N'Chuyển khoản')");
                    table.CheckConstraint("CK_PHIEUBANHANG_SoPhieuBan", "LEN(REPLACE(REPLACE(REPLACE([SoPhieuBan], CHAR(9), ''), CHAR(10), ''), CHAR(13), '')) > 0");
                    table.CheckConstraint("CK_PHIEUBANHANG_SoTienNhan", "[SoTienNhan] >= 0");
                    table.CheckConstraint("CK_PHIEUBANHANG_ThanhToan", "(\r\n    [PhuongThucThanhToan] = N'Tiền mặt'\r\n    AND [SoTienNhan] >= [TongTien]\r\n)\r\nOR\r\n(\r\n    [PhuongThucThanhToan] = N'Chuyển khoản'\r\n    AND [SoTienNhan] = [TongTien]\r\n)");
                    table.CheckConstraint("CK_PHIEUBANHANG_TongTien", "[TongTien] >= 0");
                    table.ForeignKey(
                        name: "FK_PHIEUBANHANG_NGUOIDUNG_MaNV_Lap",
                        column: x => x.MaNV_Lap,
                        principalTable: "NGUOIDUNG",
                        principalColumn: "MaNV");
                });

            migrationBuilder.CreateTable(
                name: "PHIEUDICHVU",
                columns: table => new
                {
                    SoPhieuDV = table.Column<string>(type: "varchar(20)", nullable: false),
                    NgayLap = table.Column<DateTime>(type: "datetime2(0)", nullable: false),
                    TenKhachHang = table.Column<string>(type: "nvarchar(100)", nullable: false),
                    SoDienThoai = table.Column<string>(type: "varchar(20)", nullable: false),
                    MaNV_Lap = table.Column<string>(type: "varchar(20)", nullable: false),
                    TiLeTraTruocApDung = table.Column<decimal>(type: "decimal(5,4)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PHIEUDICHVU", x => x.SoPhieuDV);
                    table.CheckConstraint("CK_PHIEUDICHVU_SoDienThoai", "LEN(REPLACE(REPLACE(REPLACE([SoDienThoai], CHAR(9), ''), CHAR(10), ''), CHAR(13), '')) > 0");
                    table.CheckConstraint("CK_PHIEUDICHVU_SoPhieuDV", "LEN(REPLACE(REPLACE(REPLACE([SoPhieuDV], CHAR(9), ''), CHAR(10), ''), CHAR(13), '')) > 0");
                    table.CheckConstraint("CK_PHIEUDICHVU_TenKhachHang", "LEN(REPLACE(REPLACE(REPLACE([TenKhachHang], CHAR(9), ''), CHAR(10), ''), CHAR(13), '')) > 0");
                    table.CheckConstraint("CK_PHIEUDICHVU_TiLeTraTruocApDung", "[TiLeTraTruocApDung] >= 0 AND [TiLeTraTruocApDung] <= 1");
                    table.ForeignKey(
                        name: "FK_PHIEUDICHVU_NGUOIDUNG_MaNV_Lap",
                        column: x => x.MaNV_Lap,
                        principalTable: "NGUOIDUNG",
                        principalColumn: "MaNV");
                });

            migrationBuilder.CreateTable(
                name: "PHIEUKIEMKE",
                columns: table => new
                {
                    SoPhieuKK = table.Column<string>(type: "varchar(20)", nullable: false),
                    NgayKiemKe = table.Column<DateTime>(type: "datetime2(0)", nullable: false),
                    MaNV_KiemKe = table.Column<string>(type: "varchar(20)", nullable: false),
                    TrangThaiXacNhan = table.Column<string>(type: "nvarchar(30)", nullable: false, defaultValue: "Chờ xác nhận"),
                    MaNV_XacNhan = table.Column<string>(type: "varchar(20)", nullable: true),
                    NgayXacNhan = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    GhiChu = table.Column<string>(type: "nvarchar(255)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PHIEUKIEMKE", x => x.SoPhieuKK);
                    table.CheckConstraint("CK_PHIEUKIEMKE_NgayXacNhan", "[NgayXacNhan] IS NULL OR [NgayXacNhan] >= [NgayKiemKe]");
                    table.CheckConstraint("CK_PHIEUKIEMKE_NguoiXacNhan", "[MaNV_XacNhan] IS NULL OR [MaNV_XacNhan] <> [MaNV_KiemKe]");
                    table.CheckConstraint("CK_PHIEUKIEMKE_SoPhieuKK", "LEN(REPLACE(REPLACE(REPLACE([SoPhieuKK], CHAR(9), ''), CHAR(10), ''), CHAR(13), '')) > 0");
                    table.CheckConstraint("CK_PHIEUKIEMKE_ThongTinXacNhan", "(\r\n    [TrangThaiXacNhan] = N'Chờ xác nhận'\r\n    AND [MaNV_XacNhan] IS NULL\r\n    AND [NgayXacNhan] IS NULL\r\n)\r\nOR\r\n(\r\n    [TrangThaiXacNhan] = N'Đã xác nhận'\r\n    AND [MaNV_XacNhan] IS NOT NULL\r\n    AND [NgayXacNhan] IS NOT NULL\r\n)");
                    table.CheckConstraint("CK_PHIEUKIEMKE_TrangThaiXacNhan", "[TrangThaiXacNhan] IN (N'Chờ xác nhận', N'Đã xác nhận')");
                    table.ForeignKey(
                        name: "FK_PHIEUKIEMKE_NGUOIDUNG_MaNV_KiemKe",
                        column: x => x.MaNV_KiemKe,
                        principalTable: "NGUOIDUNG",
                        principalColumn: "MaNV");
                    table.ForeignKey(
                        name: "FK_PHIEUKIEMKE_NGUOIDUNG_MaNV_XacNhan",
                        column: x => x.MaNV_XacNhan,
                        principalTable: "NGUOIDUNG",
                        principalColumn: "MaNV");
                });

            migrationBuilder.CreateTable(
                name: "PHIEUMUAHANG",
                columns: table => new
                {
                    SoPhieuMua = table.Column<string>(type: "varchar(20)", nullable: false),
                    NgayLap = table.Column<DateTime>(type: "datetime2(0)", nullable: false),
                    MaNCC = table.Column<string>(type: "varchar(20)", nullable: false),
                    MaNV_Lap = table.Column<string>(type: "varchar(20)", nullable: false),
                    TrangThaiXuLy = table.Column<string>(type: "nvarchar(30)", nullable: false, defaultValue: "Chờ duyệt"),
                    MaNV_XuLy = table.Column<string>(type: "varchar(20)", nullable: true),
                    NgayXuLy = table.Column<DateTime>(type: "datetime2(0)", nullable: true),
                    LyDoXuLy = table.Column<string>(type: "nvarchar(255)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PHIEUMUAHANG", x => x.SoPhieuMua);
                    table.CheckConstraint("CK_PHIEUMUAHANG_NgayXuLy", "[NgayXuLy] IS NULL OR [NgayXuLy] >= [NgayLap]");
                    table.CheckConstraint("CK_PHIEUMUAHANG_NguoiXuLy", "[MaNV_XuLy] IS NULL OR [MaNV_XuLy] <> [MaNV_Lap]");
                    table.CheckConstraint("CK_PHIEUMUAHANG_SoPhieuMua", "LEN(REPLACE(REPLACE(REPLACE([SoPhieuMua], CHAR(9), ''), CHAR(10), ''), CHAR(13), '')) > 0");
                    table.CheckConstraint("CK_PHIEUMUAHANG_ThongTinXuLy", "(\r\n    [TrangThaiXuLy] = N'Chờ duyệt'\r\n    AND [MaNV_XuLy] IS NULL\r\n    AND [NgayXuLy] IS NULL\r\n    AND [LyDoXuLy] IS NULL\r\n)\r\nOR\r\n(\r\n    [TrangThaiXuLy] = N'Đã duyệt'\r\n    AND [MaNV_XuLy] IS NOT NULL\r\n    AND [NgayXuLy] IS NOT NULL\r\n    AND [LyDoXuLy] IS NULL\r\n)\r\nOR\r\n(\r\n    [TrangThaiXuLy] = N'Từ chối'\r\n    AND [MaNV_XuLy] IS NOT NULL\r\n    AND [NgayXuLy] IS NOT NULL\r\n    AND [LyDoXuLy] IS NOT NULL\r\n    AND LEN(REPLACE(REPLACE(REPLACE(\r\n        [LyDoXuLy], CHAR(9), ''),\r\n        CHAR(10), ''), CHAR(13), '')) > 0\r\n)");
                    table.CheckConstraint("CK_PHIEUMUAHANG_TrangThaiXuLy", "[TrangThaiXuLy] IN (N'Chờ duyệt', N'Đã duyệt', N'Từ chối')");
                    table.ForeignKey(
                        name: "FK_PHIEUMUAHANG_NGUOIDUNG_MaNV_Lap",
                        column: x => x.MaNV_Lap,
                        principalTable: "NGUOIDUNG",
                        principalColumn: "MaNV");
                    table.ForeignKey(
                        name: "FK_PHIEUMUAHANG_NGUOIDUNG_MaNV_XuLy",
                        column: x => x.MaNV_XuLy,
                        principalTable: "NGUOIDUNG",
                        principalColumn: "MaNV");
                    table.ForeignKey(
                        name: "FK_PHIEUMUAHANG_NHACUNGCAP_MaNCC",
                        column: x => x.MaNCC,
                        principalTable: "NHACUNGCAP",
                        principalColumn: "MaNCC");
                });

            migrationBuilder.CreateTable(
                name: "SANPHAM",
                columns: table => new
                {
                    MaSP = table.Column<string>(type: "varchar(20)", nullable: false),
                    TenSP = table.Column<string>(type: "nvarchar(150)", nullable: false),
                    MaLoaiSP = table.Column<string>(type: "varchar(20)", nullable: false),
                    DonGiaMua = table.Column<decimal>(type: "decimal(19,2)", nullable: false),
                    SoLuongTon = table.Column<decimal>(type: "decimal(18,3)", nullable: false, defaultValue: 0m),
                    TinhTrang = table.Column<string>(type: "nvarchar(50)", nullable: false, defaultValue: "Đang kinh doanh")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SANPHAM", x => x.MaSP);
                    table.CheckConstraint("CK_SANPHAM_DonGiaMua", "[DonGiaMua] >= 0");
                    table.CheckConstraint("CK_SANPHAM_MaSP", "LEN(REPLACE(REPLACE(REPLACE([MaSP], CHAR(9), ''), CHAR(10), ''), CHAR(13), '')) > 0");
                    table.CheckConstraint("CK_SANPHAM_SoLuongTon", "[SoLuongTon] >= 0");
                    table.CheckConstraint("CK_SANPHAM_TenSP", "LEN(REPLACE(REPLACE(REPLACE([TenSP], CHAR(9), ''), CHAR(10), ''), CHAR(13), '')) > 0");
                    table.CheckConstraint("CK_SANPHAM_TinhTrang", "[TinhTrang] IN (N'Đang kinh doanh', N'Ngừng kinh doanh')");
                    table.ForeignKey(
                        name: "FK_SANPHAM_LOAISANPHAM_MaLoaiSP",
                        column: x => x.MaLoaiSP,
                        principalTable: "LOAISANPHAM",
                        principalColumn: "MaLoaiSP");
                });

            migrationBuilder.CreateTable(
                name: "BAOCAODOANHTHU_NGAY",
                columns: table => new
                {
                    MaBCDT_Ngay = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaKy = table.Column<long>(type: "bigint", nullable: false),
                    Ngay = table.Column<DateOnly>(type: "date", nullable: false),
                    SoGiaoDichBan = table.Column<int>(type: "int", nullable: false),
                    DoanhThuBan = table.Column<decimal>(type: "decimal(19,2)", nullable: false),
                    SoGiaoDichDV = table.Column<int>(type: "int", nullable: false),
                    DoanhThuDV = table.Column<decimal>(type: "decimal(19,2)", nullable: false),
                    TongDoanhThuNgay = table.Column<decimal>(type: "decimal(19,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BAOCAODOANHTHU_NGAY", x => x.MaBCDT_Ngay);
                    table.CheckConstraint("CK_BAOCAODOANHTHU_NGAY_DoanhThuBan", "[DoanhThuBan] >= 0");
                    table.CheckConstraint("CK_BAOCAODOANHTHU_NGAY_DoanhThuDV", "[DoanhThuDV] >= 0");
                    table.CheckConstraint("CK_BAOCAODOANHTHU_NGAY_PhatSinh", "[SoGiaoDichBan] > 0 OR [SoGiaoDichDV] > 0");
                    table.CheckConstraint("CK_BAOCAODOANHTHU_NGAY_SoGiaoDichBan", "[SoGiaoDichBan] >= 0");
                    table.CheckConstraint("CK_BAOCAODOANHTHU_NGAY_SoGiaoDichDV", "[SoGiaoDichDV] >= 0");
                    table.CheckConstraint("CK_BAOCAODOANHTHU_NGAY_TongDoanhThu", "[TongDoanhThuNgay] >= 0 AND [TongDoanhThuNgay] = [DoanhThuBan] + [DoanhThuDV]");
                    table.ForeignKey(
                        name: "FK_BAOCAODOANHTHU_NGAY_KYKETOAN_MaKy",
                        column: x => x.MaKy,
                        principalTable: "KYKETOAN",
                        principalColumn: "MaKy");
                });

            migrationBuilder.CreateTable(
                name: "CT_PHIEUDICHVU",
                columns: table => new
                {
                    MaChiTiet = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SoPhieuDV = table.Column<string>(type: "varchar(20)", nullable: false),
                    SoDong = table.Column<int>(type: "int", nullable: false),
                    MaDichVu = table.Column<string>(type: "varchar(20)", nullable: false),
                    DonGiaDichVu = table.Column<decimal>(type: "decimal(19,2)", nullable: false),
                    ChiPhiRieng = table.Column<decimal>(type: "decimal(19,2)", nullable: false, defaultValue: 0m),
                    SoLuong = table.Column<int>(type: "int", nullable: false),
                    TraTruoc = table.Column<decimal>(type: "decimal(19,2)", nullable: false),
                    NgayGiaoDuKien = table.Column<DateOnly>(type: "date", nullable: false),
                    TinhTrang = table.Column<string>(type: "nvarchar(20)", nullable: false, defaultValue: "Chưa giao"),
                    GhiChu = table.Column<string>(type: "nvarchar(500)", nullable: true),
                    MoTaMonDo = table.Column<string>(type: "nvarchar(500)", nullable: true),
                    TinhTrangTiepNhan = table.Column<string>(type: "nvarchar(500)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CT_PHIEUDICHVU", x => x.MaChiTiet);
                    table.CheckConstraint("CK_CT_PHIEUDICHVU_ChiPhiRieng", "[ChiPhiRieng] >= 0");
                    table.CheckConstraint("CK_CT_PHIEUDICHVU_DonGiaDichVu", "[DonGiaDichVu] >= 0");
                    table.CheckConstraint("CK_CT_PHIEUDICHVU_MonDo", "(\r\n    [MoTaMonDo] IS NULL\r\n    AND [TinhTrangTiepNhan] IS NULL\r\n)\r\nOR\r\n(\r\n    [SoLuong] = 1\r\n    AND [MoTaMonDo] IS NOT NULL\r\n    AND [TinhTrangTiepNhan] IS NOT NULL\r\n    AND LEN(REPLACE(REPLACE(REPLACE(\r\n        [MoTaMonDo], CHAR(9), ''),\r\n        CHAR(10), ''), CHAR(13), '')) > 0\r\n    AND LEN(REPLACE(REPLACE(REPLACE(\r\n        [TinhTrangTiepNhan], CHAR(9), ''),\r\n        CHAR(10), ''), CHAR(13), '')) > 0\r\n)");
                    table.CheckConstraint("CK_CT_PHIEUDICHVU_SoDong", "[SoDong] > 0");
                    table.CheckConstraint("CK_CT_PHIEUDICHVU_SoLuong", "[SoLuong] > 0");
                    table.CheckConstraint("CK_CT_PHIEUDICHVU_TinhTrang", "[TinhTrang] IN (N'Chưa giao', N'Đã giao')");
                    table.CheckConstraint("CK_CT_PHIEUDICHVU_TraTruoc", "[TraTruoc] >= 0\r\nAND [TraTruoc] <= ROUND(\r\n    [SoLuong] *\r\n    ([DonGiaDichVu] + [ChiPhiRieng]), 2)");
                    table.ForeignKey(
                        name: "FK_CT_PHIEUDICHVU_DICHVU_MaDichVu",
                        column: x => x.MaDichVu,
                        principalTable: "DICHVU",
                        principalColumn: "MaDichVu");
                    table.ForeignKey(
                        name: "FK_CT_PHIEUDICHVU_PHIEUDICHVU_SoPhieuDV",
                        column: x => x.SoPhieuDV,
                        principalTable: "PHIEUDICHVU",
                        principalColumn: "SoPhieuDV");
                });

            migrationBuilder.CreateTable(
                name: "THUTIENDICHVU",
                columns: table => new
                {
                    MaPhieuThuDV = table.Column<string>(type: "varchar(20)", nullable: false),
                    SoPhieuDV = table.Column<string>(type: "varchar(20)", nullable: false),
                    NgayThu = table.Column<DateTime>(type: "datetime2(0)", nullable: false),
                    SoTienThu = table.Column<decimal>(type: "decimal(19,2)", nullable: false),
                    LoaiThu = table.Column<string>(type: "nvarchar(50)", nullable: false),
                    HinhThucThanhToan = table.Column<string>(type: "nvarchar(30)", nullable: false),
                    MaNV_Thu = table.Column<string>(type: "varchar(20)", nullable: false),
                    GhiChu = table.Column<string>(type: "nvarchar(255)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_THUTIENDICHVU", x => x.MaPhieuThuDV);
                    table.CheckConstraint("CK_THUTIENDICHVU_HinhThucThanhToan", "[HinhThucThanhToan] IN (N'Tiền mặt', N'Chuyển khoản')");
                    table.CheckConstraint("CK_THUTIENDICHVU_LoaiThu", "[LoaiThu] IN (N'Thu trả trước', N'Thu phần còn lại')");
                    table.CheckConstraint("CK_THUTIENDICHVU_MaPhieuThuDV", "LEN(REPLACE(REPLACE(REPLACE([MaPhieuThuDV], CHAR(9), ''), CHAR(10), ''), CHAR(13), '')) > 0");
                    table.CheckConstraint("CK_THUTIENDICHVU_SoTienThu", "[SoTienThu] > 0");
                    table.ForeignKey(
                        name: "FK_THUTIENDICHVU_NGUOIDUNG_MaNV_Thu",
                        column: x => x.MaNV_Thu,
                        principalTable: "NGUOIDUNG",
                        principalColumn: "MaNV");
                    table.ForeignKey(
                        name: "FK_THUTIENDICHVU_PHIEUDICHVU_SoPhieuDV",
                        column: x => x.SoPhieuDV,
                        principalTable: "PHIEUDICHVU",
                        principalColumn: "SoPhieuDV");
                });

            migrationBuilder.CreateTable(
                name: "BAOCAOTONKHO_THANG",
                columns: table => new
                {
                    MaBCTon = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaKy = table.Column<long>(type: "bigint", nullable: false),
                    MaSP = table.Column<string>(type: "varchar(20)", nullable: false),
                    TonDau = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    SoLuongMua = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    SoLuongBan = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    TonCuoi = table.Column<decimal>(type: "decimal(18,3)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BAOCAOTONKHO_THANG", x => x.MaBCTon);
                    table.CheckConstraint("CK_BAOCAOTONKHO_THANG_CongThuc", "[TonCuoi] = [TonDau] + [SoLuongMua] - [SoLuongBan]");
                    table.CheckConstraint("CK_BAOCAOTONKHO_THANG_SoLuongBan", "[SoLuongBan] >= 0");
                    table.CheckConstraint("CK_BAOCAOTONKHO_THANG_SoLuongMua", "[SoLuongMua] >= 0");
                    table.CheckConstraint("CK_BAOCAOTONKHO_THANG_TonCuoi", "[TonCuoi] >= 0");
                    table.CheckConstraint("CK_BAOCAOTONKHO_THANG_TonDau", "[TonDau] >= 0");
                    table.ForeignKey(
                        name: "FK_BAOCAOTONKHO_THANG_KYKETOAN_MaKy",
                        column: x => x.MaKy,
                        principalTable: "KYKETOAN",
                        principalColumn: "MaKy");
                    table.ForeignKey(
                        name: "FK_BAOCAOTONKHO_THANG_SANPHAM_MaSP",
                        column: x => x.MaSP,
                        principalTable: "SANPHAM",
                        principalColumn: "MaSP");
                });

            migrationBuilder.CreateTable(
                name: "CT_PHIEUBANHANG",
                columns: table => new
                {
                    MaCTPB = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SoPhieuBan = table.Column<string>(type: "varchar(20)", nullable: false),
                    SoDong = table.Column<int>(type: "int", nullable: false),
                    MaSP = table.Column<string>(type: "varchar(20)", nullable: false),
                    SoLuong = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    DonGiaBan = table.Column<decimal>(type: "decimal(19,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CT_PHIEUBANHANG", x => x.MaCTPB);
                    table.CheckConstraint("CK_CT_PHIEUBANHANG_DonGiaBan", "[DonGiaBan] >= 0");
                    table.CheckConstraint("CK_CT_PHIEUBANHANG_SoDong", "[SoDong] > 0");
                    table.CheckConstraint("CK_CT_PHIEUBANHANG_SoLuong", "[SoLuong] > 0");
                    table.ForeignKey(
                        name: "FK_CT_PHIEUBANHANG_PHIEUBANHANG_SoPhieuBan",
                        column: x => x.SoPhieuBan,
                        principalTable: "PHIEUBANHANG",
                        principalColumn: "SoPhieuBan");
                    table.ForeignKey(
                        name: "FK_CT_PHIEUBANHANG_SANPHAM_MaSP",
                        column: x => x.MaSP,
                        principalTable: "SANPHAM",
                        principalColumn: "MaSP");
                });

            migrationBuilder.CreateTable(
                name: "CT_PHIEUKIEMKE",
                columns: table => new
                {
                    MaCTKK = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SoPhieuKK = table.Column<string>(type: "varchar(20)", nullable: false),
                    MaSP = table.Column<string>(type: "varchar(20)", nullable: false),
                    TonHeThong = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    TonThucTe = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    ChenhLech = table.Column<decimal>(type: "decimal(18,3)", nullable: false, computedColumnSql: "CONVERT(decimal(18,3), [TonThucTe] - [TonHeThong])", stored: true),
                    LyDoChenhLech = table.Column<string>(type: "nvarchar(255)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CT_PHIEUKIEMKE", x => x.MaCTKK);
                    table.CheckConstraint("CK_CT_PHIEUKIEMKE_LyDoChenhLech", "[TonThucTe] = [TonHeThong]\r\nOR\r\n(\r\n    [LyDoChenhLech] IS NOT NULL\r\n    AND LEN(REPLACE(REPLACE(REPLACE(\r\n        [LyDoChenhLech], CHAR(9), ''),\r\n        CHAR(10), ''), CHAR(13), '')) > 0\r\n)");
                    table.CheckConstraint("CK_CT_PHIEUKIEMKE_TonHeThong", "[TonHeThong] >= 0");
                    table.CheckConstraint("CK_CT_PHIEUKIEMKE_TonThucTe", "[TonThucTe] >= 0");
                    table.ForeignKey(
                        name: "FK_CT_PHIEUKIEMKE_PHIEUKIEMKE_SoPhieuKK",
                        column: x => x.SoPhieuKK,
                        principalTable: "PHIEUKIEMKE",
                        principalColumn: "SoPhieuKK");
                    table.ForeignKey(
                        name: "FK_CT_PHIEUKIEMKE_SANPHAM_MaSP",
                        column: x => x.MaSP,
                        principalTable: "SANPHAM",
                        principalColumn: "MaSP");
                });

            migrationBuilder.CreateTable(
                name: "CT_PHIEUMUAHANG",
                columns: table => new
                {
                    MaCTPM = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SoPhieuMua = table.Column<string>(type: "varchar(20)", nullable: false),
                    SoDong = table.Column<int>(type: "int", nullable: false),
                    MaSP = table.Column<string>(type: "varchar(20)", nullable: false),
                    SoLuong = table.Column<decimal>(type: "decimal(18,3)", nullable: false),
                    DonGiaMua = table.Column<decimal>(type: "decimal(19,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CT_PHIEUMUAHANG", x => x.MaCTPM);
                    table.CheckConstraint("CK_CT_PHIEUMUAHANG_DonGiaMua", "[DonGiaMua] > 0");
                    table.CheckConstraint("CK_CT_PHIEUMUAHANG_SoDong", "[SoDong] > 0");
                    table.CheckConstraint("CK_CT_PHIEUMUAHANG_SoLuong", "[SoLuong] > 0");
                    table.ForeignKey(
                        name: "FK_CT_PHIEUMUAHANG_PHIEUMUAHANG_SoPhieuMua",
                        column: x => x.SoPhieuMua,
                        principalTable: "PHIEUMUAHANG",
                        principalColumn: "SoPhieuMua");
                    table.ForeignKey(
                        name: "FK_CT_PHIEUMUAHANG_SANPHAM_MaSP",
                        column: x => x.MaSP,
                        principalTable: "SANPHAM",
                        principalColumn: "MaSP");
                });

            migrationBuilder.CreateTable(
                name: "LICHSUTINHTRANG",
                columns: table => new
                {
                    MaLichSu = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaChiTiet = table.Column<long>(type: "bigint", nullable: false),
                    MaNV = table.Column<string>(type: "varchar(20)", nullable: false),
                    ThoiDiemCapNhat = table.Column<DateTime>(type: "datetime2(0)", nullable: false, defaultValueSql: "SYSDATETIME()"),
                    TinhTrangCu = table.Column<string>(type: "nvarchar(20)", nullable: false),
                    TinhTrangMoi = table.Column<string>(type: "nvarchar(20)", nullable: false),
                    LyDo = table.Column<string>(type: "nvarchar(500)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LICHSUTINHTRANG", x => x.MaLichSu);
                    table.CheckConstraint("CK_LICHSUTINHTRANG_LyDo", "(\r\n    [TinhTrangCu] <> N'Đã giao'\r\n    OR [TinhTrangMoi] <> N'Chưa giao'\r\n)\r\nOR\r\n(\r\n    [LyDo] IS NOT NULL\r\n    AND LEN(REPLACE(REPLACE(REPLACE(\r\n        [LyDo], CHAR(9), ''),\r\n        CHAR(10), ''), CHAR(13), '')) > 0\r\n)");
                    table.CheckConstraint("CK_LICHSUTINHTRANG_ThayDoi", "[TinhTrangCu] <> [TinhTrangMoi]");
                    table.CheckConstraint("CK_LICHSUTINHTRANG_TinhTrangCu", "[TinhTrangCu] IN (N'Chưa giao', N'Đã giao')");
                    table.CheckConstraint("CK_LICHSUTINHTRANG_TinhTrangMoi", "[TinhTrangMoi] IN (N'Chưa giao', N'Đã giao')");
                    table.ForeignKey(
                        name: "FK_LICHSUTINHTRANG_CT_PHIEUDICHVU_MaChiTiet",
                        column: x => x.MaChiTiet,
                        principalTable: "CT_PHIEUDICHVU",
                        principalColumn: "MaChiTiet");
                    table.ForeignKey(
                        name: "FK_LICHSUTINHTRANG_NGUOIDUNG_MaNV",
                        column: x => x.MaNV,
                        principalTable: "NGUOIDUNG",
                        principalColumn: "MaNV");
                });

            migrationBuilder.CreateIndex(
                name: "IX_BAOCAODOANHTHU_NGAY_MaKy_Ngay",
                table: "BAOCAODOANHTHU_NGAY",
                columns: new[] { "MaKy", "Ngay" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BAOCAOTONKHO_THANG_MaKy_MaSP",
                table: "BAOCAOTONKHO_THANG",
                columns: new[] { "MaKy", "MaSP" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BAOCAOTONKHO_THANG_MaSP",
                table: "BAOCAOTONKHO_THANG",
                column: "MaSP");

            migrationBuilder.CreateIndex(
                name: "IX_CT_PHIEUBANHANG_MaSP",
                table: "CT_PHIEUBANHANG",
                column: "MaSP");

            migrationBuilder.CreateIndex(
                name: "IX_CT_PHIEUBANHANG_SoPhieuBan_SoDong",
                table: "CT_PHIEUBANHANG",
                columns: new[] { "SoPhieuBan", "SoDong" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CT_PHIEUDICHVU_MaDichVu",
                table: "CT_PHIEUDICHVU",
                column: "MaDichVu");

            migrationBuilder.CreateIndex(
                name: "IX_CT_PHIEUDICHVU_SoPhieuDV_SoDong",
                table: "CT_PHIEUDICHVU",
                columns: new[] { "SoPhieuDV", "SoDong" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CT_PHIEUKIEMKE_MaSP",
                table: "CT_PHIEUKIEMKE",
                column: "MaSP");

            migrationBuilder.CreateIndex(
                name: "IX_CT_PHIEUKIEMKE_SoPhieuKK_MaSP",
                table: "CT_PHIEUKIEMKE",
                columns: new[] { "SoPhieuKK", "MaSP" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CT_PHIEUMUAHANG_MaSP",
                table: "CT_PHIEUMUAHANG",
                column: "MaSP");

            migrationBuilder.CreateIndex(
                name: "IX_CT_PHIEUMUAHANG_SoPhieuMua_MaSP",
                table: "CT_PHIEUMUAHANG",
                columns: new[] { "SoPhieuMua", "MaSP" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CT_PHIEUMUAHANG_SoPhieuMua_SoDong",
                table: "CT_PHIEUMUAHANG",
                columns: new[] { "SoPhieuMua", "SoDong" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_DONVITINH_TenDVT",
                table: "DONVITINH",
                column: "TenDVT",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_KYKETOAN_MaNV_Chot",
                table: "KYKETOAN",
                column: "MaNV_Chot");

            migrationBuilder.CreateIndex(
                name: "IX_KYKETOAN_Thang_Nam",
                table: "KYKETOAN",
                columns: new[] { "Thang", "Nam" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LICHSUTINHTRANG_MaChiTiet",
                table: "LICHSUTINHTRANG",
                column: "MaChiTiet");

            migrationBuilder.CreateIndex(
                name: "IX_LICHSUTINHTRANG_MaNV",
                table: "LICHSUTINHTRANG",
                column: "MaNV");

            migrationBuilder.CreateIndex(
                name: "IX_LOAISANPHAM_MaDVT",
                table: "LOAISANPHAM",
                column: "MaDVT");

            migrationBuilder.CreateIndex(
                name: "IX_LOAISANPHAM_TenLoaiSP",
                table: "LOAISANPHAM",
                column: "TenLoaiSP",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NGUOIDUNG_TenDangNhap",
                table: "NGUOIDUNG",
                column: "TenDangNhap",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NHATKYTHAYDOIQUYDINH_MaNV_CapNhat",
                table: "NHATKYTHAYDOIQUYDINH",
                column: "MaNV_CapNhat");

            migrationBuilder.CreateIndex(
                name: "IX_PHIEUBANHANG_MaNV_Lap",
                table: "PHIEUBANHANG",
                column: "MaNV_Lap");

            migrationBuilder.CreateIndex(
                name: "IX_PHIEUDICHVU_MaNV_Lap",
                table: "PHIEUDICHVU",
                column: "MaNV_Lap");

            migrationBuilder.CreateIndex(
                name: "IX_PHIEUKIEMKE_MaNV_KiemKe",
                table: "PHIEUKIEMKE",
                column: "MaNV_KiemKe");

            migrationBuilder.CreateIndex(
                name: "IX_PHIEUKIEMKE_MaNV_XacNhan",
                table: "PHIEUKIEMKE",
                column: "MaNV_XacNhan");

            migrationBuilder.CreateIndex(
                name: "IX_PHIEUMUAHANG_MaNCC",
                table: "PHIEUMUAHANG",
                column: "MaNCC");

            migrationBuilder.CreateIndex(
                name: "IX_PHIEUMUAHANG_MaNV_Lap",
                table: "PHIEUMUAHANG",
                column: "MaNV_Lap");

            migrationBuilder.CreateIndex(
                name: "IX_PHIEUMUAHANG_MaNV_XuLy",
                table: "PHIEUMUAHANG",
                column: "MaNV_XuLy");

            migrationBuilder.CreateIndex(
                name: "IX_SANPHAM_MaLoaiSP",
                table: "SANPHAM",
                column: "MaLoaiSP");

            migrationBuilder.CreateIndex(
                name: "IX_THUTIENDICHVU_MaNV_Thu",
                table: "THUTIENDICHVU",
                column: "MaNV_Thu");

            migrationBuilder.CreateIndex(
                name: "IX_THUTIENDICHVU_SoPhieuDV",
                table: "THUTIENDICHVU",
                column: "SoPhieuDV");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BAOCAODOANHTHU_NGAY");

            migrationBuilder.DropTable(
                name: "BAOCAOTONKHO_THANG");

            migrationBuilder.DropTable(
                name: "CT_PHIEUBANHANG");

            migrationBuilder.DropTable(
                name: "CT_PHIEUKIEMKE");

            migrationBuilder.DropTable(
                name: "CT_PHIEUMUAHANG");

            migrationBuilder.DropTable(
                name: "LICHSUTINHTRANG");

            migrationBuilder.DropTable(
                name: "NHATKYTHAYDOIQUYDINH");

            migrationBuilder.DropTable(
                name: "THAMSO");

            migrationBuilder.DropTable(
                name: "THUTIENDICHVU");

            migrationBuilder.DropTable(
                name: "KYKETOAN");

            migrationBuilder.DropTable(
                name: "PHIEUBANHANG");

            migrationBuilder.DropTable(
                name: "PHIEUKIEMKE");

            migrationBuilder.DropTable(
                name: "PHIEUMUAHANG");

            migrationBuilder.DropTable(
                name: "SANPHAM");

            migrationBuilder.DropTable(
                name: "CT_PHIEUDICHVU");

            migrationBuilder.DropTable(
                name: "NHACUNGCAP");

            migrationBuilder.DropTable(
                name: "LOAISANPHAM");

            migrationBuilder.DropTable(
                name: "DICHVU");

            migrationBuilder.DropTable(
                name: "PHIEUDICHVU");

            migrationBuilder.DropTable(
                name: "DONVITINH");

            migrationBuilder.DropTable(
                name: "NGUOIDUNG");
        }
    }
}
