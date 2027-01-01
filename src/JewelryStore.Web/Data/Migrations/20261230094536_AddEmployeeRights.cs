using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JewelryStore.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddEmployeeRights : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "QUYENNGUOIDUNG",
                columns: table => new
                {
                    MaNV = table.Column<string>(type: "varchar(20)", nullable: false),
                    MaQuyen = table.Column<string>(type: "varchar(30)", nullable: false),
                    DuocCap = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QUYENNGUOIDUNG", x => new { x.MaNV, x.MaQuyen });
                    table.CheckConstraint("CK_QUYENNGUOIDUNG_MaQuyen", "[MaQuyen] IN ('LapPhieuBan', 'LapPhieuDichVu', 'LapPhieuMua', 'LapPhieuKiemKe', 'XemGiaMua', 'QuanLyDanhMuc', 'XemBaoCaoTon', 'XemBaoCaoDoanhThu')");
                    table.ForeignKey(
                        name: "FK_QUYENNGUOIDUNG_NGUOIDUNG_MaNV",
                        column: x => x.MaNV,
                        principalTable: "NGUOIDUNG",
                        principalColumn: "MaNV",
                        onDelete: ReferentialAction.Cascade);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "QUYENNGUOIDUNG");
        }
    }
}
