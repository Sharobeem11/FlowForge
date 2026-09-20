using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FlowForge.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddExecutionInput : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Input",
                table: "Executions",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Input",
                table: "Executions");
        }
    }
}
