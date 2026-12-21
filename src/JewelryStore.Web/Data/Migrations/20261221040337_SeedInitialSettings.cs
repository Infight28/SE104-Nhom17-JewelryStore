
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JewelryStore.Web.Data.Migrations
{
    public partial class SeedInitialSettings : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                IF NOT EXISTS (
                    SELECT 1
                    FROM dbo.THAMSO
                    WHERE MaThamSo = 1
                )
                BEGIN
                    INSERT INTO dbo.THAMSO
                        (MaThamSo, TiLeTraTruoc)
                    VALUES
                        (1, 0.5000);
                END
            ");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Giữ lại cấu hình hiện hành khi rollback.
        }
    }
}
