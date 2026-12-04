using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GenOnlineService.Migrations.MySql
{
    /// <inheritdoc />
    public partial class Groups : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "chat_group_invites",
                columns: table => new
                {
                    group_id = table.Column<long>(type: "bigint", nullable: false),
                    user_id = table.Column<long>(type: "bigint", nullable: false),
                    invited_by = table.Column<long>(type: "bigint", nullable: false),
                    created_at = table.Column<DateTime>(type: "datetime(6)", nullable: false),
                    expires_at = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_chat_group_invites", x => new { x.group_id, x.user_id });
                    table.ForeignKey(
                        name: "FK_chat_group_invites_chat_groups_group_id",
                        column: x => x.group_id,
                        principalTable: "chat_groups",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "chat_group_roles",
                columns: table => new
                {
                    group_id = table.Column<long>(type: "bigint", nullable: false),
                    role = table.Column<string>(type: "varchar(32)", maxLength: 32, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_chat_group_roles", x => new { x.group_id, x.role });
                    table.ForeignKey(
                        name: "FK_chat_group_roles_chat_groups_group_id",
                        column: x => x.group_id,
                        principalTable: "chat_groups",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "ix_chat_group_invites_expires_at",
                table: "chat_group_invites",
                column: "expires_at");

            migrationBuilder.CreateIndex(
                name: "ix_chat_group_invites_user_id",
                table: "chat_group_invites",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_chat_group_roles_role",
                table: "chat_group_roles",
                column: "role");

            // Links the staff group to the roles that exist from the start
            foreach (string role in new[] { "owner", "admin", "moderator" })
            {
                migrationBuilder.Sql("INSERT INTO chat_group_roles (group_id, role) SELECT id, '" + role + "' FROM chat_groups WHERE kind = 2 AND name = 'Staff'");
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "chat_group_invites");

            migrationBuilder.DropTable(
                name: "chat_group_roles");
        }
    }
}
