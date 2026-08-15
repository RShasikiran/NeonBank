using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NeonBank.Migrations
{
    /// <inheritdoc />
    public partial class AddTransactionPinHash : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "TransactionPinHash",
                table: "Accounts",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TransactionPinHash",
                table: "Accounts");
        }
    }
}
