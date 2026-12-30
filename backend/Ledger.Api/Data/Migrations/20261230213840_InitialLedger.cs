using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Ledger.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialLedger : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ledger",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false),
                    booked_minor = table.Column<long>(type: "bigint", nullable: false),
                    reserved_minor = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ledger", x => x.id);
                    table.CheckConstraint("ck_ledger_booked", "booked_minor >= 0");
                    table.CheckConstraint("ck_ledger_reserved", "reserved_minor >= 0 AND reserved_minor <= booked_minor");
                    table.CheckConstraint("ck_ledger_single_row", "id = 1");
                });

            migrationBuilder.CreateTable(
                name: "suspenses",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    reference = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    amount_minor = table.Column<long>(type: "bigint", nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    completed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_suspenses", x => x.id);
                    table.CheckConstraint("ck_suspenses_amount", "amount_minor > 0");
                    table.CheckConstraint("ck_suspenses_completed", "(status = 'Suspense') = (completed_at IS NULL)");
                    table.CheckConstraint("ck_suspenses_reference", "reference <> ''");
                    table.CheckConstraint("ck_suspenses_status", "status IN ('Suspense', 'Committed', 'Unwound')");
                });

            migrationBuilder.InsertData(
                table: "ledger",
                columns: new[] { "id", "booked_minor", "reserved_minor" },
                values: new object[] { 1, 100000L, 0L });

            migrationBuilder.CreateIndex(
                name: "IX_suspenses_reference",
                table: "suspenses",
                column: "reference",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ledger");

            migrationBuilder.DropTable(
                name: "suspenses");
        }
    }
}
