using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PracticeManager.Staff.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class OrganizationAndContractDetails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "telegram",
                table: "teachers",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "vk",
                table: "teachers",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "whatsapp",
                table: "teachers",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ogrnip",
                table: "organizations",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "practice_supervisor_email",
                table: "organizations",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "practice_supervisor_full_name",
                table: "organizations",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "practice_supervisor_phone",
                table: "organizations",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "practice_supervisor_position",
                table: "organizations",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "website",
                table: "organizations",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "college_type",
                table: "college_settings",
                type: "text",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "contract_participants",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    contract_id = table.Column<Guid>(type: "uuid", nullable: false),
                    participant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_contract_participants", x => x.id);
                    table.ForeignKey(
                        name: "FK_contract_participants_contracts_contract_id",
                        column: x => x.contract_id,
                        principalTable: "contracts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_contract_participants_practice_participants_participant_id",
                        column: x => x.participant_id,
                        principalTable: "practice_participants",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_contract_participants_contract_id_participant_id",
                table: "contract_participants",
                columns: new[] { "contract_id", "participant_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_contract_participants_participant_id",
                table: "contract_participants",
                column: "participant_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "contract_participants");

            migrationBuilder.DropColumn(
                name: "telegram",
                table: "teachers");

            migrationBuilder.DropColumn(
                name: "vk",
                table: "teachers");

            migrationBuilder.DropColumn(
                name: "whatsapp",
                table: "teachers");

            migrationBuilder.DropColumn(
                name: "ogrnip",
                table: "organizations");

            migrationBuilder.DropColumn(
                name: "practice_supervisor_email",
                table: "organizations");

            migrationBuilder.DropColumn(
                name: "practice_supervisor_full_name",
                table: "organizations");

            migrationBuilder.DropColumn(
                name: "practice_supervisor_phone",
                table: "organizations");

            migrationBuilder.DropColumn(
                name: "practice_supervisor_position",
                table: "organizations");

            migrationBuilder.DropColumn(
                name: "website",
                table: "organizations");

            migrationBuilder.DropColumn(
                name: "college_type",
                table: "college_settings");
        }
    }
}
