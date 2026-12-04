using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenOnlineService.Migrations.Postgres
{
    /// <inheritdoc />
    public partial class Api : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "user_devices");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "user_devices",
                columns: table => new
                {
                    user_id = table.Column<long>(type: "bigint", nullable: false),
                    hwid_0 = table.Column<string>(type: "varchar(128)", nullable: false),
                    hwid_1 = table.Column<string>(type: "varchar(128)", nullable: false),
                    hwid_2 = table.Column<string>(type: "varchar(128)", nullable: false),
                    ip_addr = table.Column<string>(type: "varchar(45)", nullable: false),
                    hwid_3 = table.Column<string>(type: "varchar(50)", nullable: false),
                    hwid_4 = table.Column<string>(type: "varchar(50)", nullable: false),
                    hwid_5 = table.Column<string>(type: "varchar(50)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_user_devices", x => new { x.user_id, x.hwid_0, x.hwid_1, x.hwid_2, x.ip_addr });
                });
        }
    }
}
