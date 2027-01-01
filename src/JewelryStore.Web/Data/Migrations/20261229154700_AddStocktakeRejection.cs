using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JewelryStore.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddStocktakeRejection : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_PHIEUKIEMKE_ThongTinXacNhan",
                table: "PHIEUKIEMKE");

            migrationBuilder.DropCheckConstraint(
                name: "CK_PHIEUKIEMKE_TrangThaiXacNhan",
                table: "PHIEUKIEMKE");

            migrationBuilder.AddColumn<string>(
                name: "LyDoTuChoi",
                table: "PHIEUKIEMKE",
                type: "nvarchar(255)",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_PHIEUKIEMKE_ThongTinXacNhan",
                table: "PHIEUKIEMKE",
                sql: "(\r\n    [TrangThaiXacNhan] = N'Chờ xác nhận'\r\n    AND [MaNV_XacNhan] IS NULL\r\n    AND [NgayXacNhan] IS NULL\r\n    AND [LyDoTuChoi] IS NULL\r\n)\r\nOR\r\n(\r\n    [TrangThaiXacNhan] = N'Đã xác nhận'\r\n    AND [MaNV_XacNhan] IS NOT NULL\r\n    AND [NgayXacNhan] IS NOT NULL\r\n    AND [LyDoTuChoi] IS NULL\r\n)\r\nOR\r\n(\r\n    [TrangThaiXacNhan] = N'Từ chối'\r\n    AND [MaNV_XacNhan] IS NOT NULL\r\n    AND [NgayXacNhan] IS NOT NULL\r\n    AND [LyDoTuChoi] IS NOT NULL\r\n    AND LEN(REPLACE(REPLACE(REPLACE(\r\n        [LyDoTuChoi], CHAR(9), ''),\r\n        CHAR(10), ''), CHAR(13), '')) > 0\r\n)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_PHIEUKIEMKE_TrangThaiXacNhan",
                table: "PHIEUKIEMKE",
                sql: "[TrangThaiXacNhan] IN (N'Chờ xác nhận', N'Đã xác nhận', N'Từ chối')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_PHIEUKIEMKE_ThongTinXacNhan",
                table: "PHIEUKIEMKE");

            migrationBuilder.DropCheckConstraint(
                name: "CK_PHIEUKIEMKE_TrangThaiXacNhan",
                table: "PHIEUKIEMKE");

            migrationBuilder.DropColumn(
                name: "LyDoTuChoi",
                table: "PHIEUKIEMKE");

            migrationBuilder.AddCheckConstraint(
                name: "CK_PHIEUKIEMKE_ThongTinXacNhan",
                table: "PHIEUKIEMKE",
                sql: "(\r\n    [TrangThaiXacNhan] = N'Chờ xác nhận'\r\n    AND [MaNV_XacNhan] IS NULL\r\n    AND [NgayXacNhan] IS NULL\r\n)\r\nOR\r\n(\r\n    [TrangThaiXacNhan] = N'Đã xác nhận'\r\n    AND [MaNV_XacNhan] IS NOT NULL\r\n    AND [NgayXacNhan] IS NOT NULL\r\n)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_PHIEUKIEMKE_TrangThaiXacNhan",
                table: "PHIEUKIEMKE",
                sql: "[TrangThaiXacNhan] IN (N'Chờ xác nhận', N'Đã xác nhận')");
        }
    }
}
