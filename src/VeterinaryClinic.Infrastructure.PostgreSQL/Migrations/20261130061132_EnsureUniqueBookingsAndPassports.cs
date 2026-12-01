using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VeterinaryClinic.Infrastructure.PostgreSQL.Migrations;

/// <inheritdoc />
public partial class EnsureUniqueBookingsAndPassports : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_appointments_pet_id",
            table: "appointments");

        migrationBuilder.DropIndex(
            name: "IX_appointments_veterinarian_id",
            table: "appointments");

        migrationBuilder.CreateIndex(
            name: "ux_veterinarians_passport_number",
            table: "veterinarians",
            column: "passport_number",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ux_appointments_pet_start",
            table: "appointments",
            columns: new[] { "pet_id", "starts_at" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ux_appointments_veterinarian_start",
            table: "appointments",
            columns: new[] { "veterinarian_id", "starts_at" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "ux_veterinarians_passport_number",
            table: "veterinarians");

        migrationBuilder.DropIndex(
            name: "ux_appointments_pet_start",
            table: "appointments");

        migrationBuilder.DropIndex(
            name: "ux_appointments_veterinarian_start",
            table: "appointments");

        migrationBuilder.CreateIndex(
            name: "IX_appointments_pet_id",
            table: "appointments",
            column: "pet_id");

        migrationBuilder.CreateIndex(
            name: "IX_appointments_veterinarian_id",
            table: "appointments",
            column: "veterinarian_id");
    }
}
