using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TaskTracker.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddLinkedTaskId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "LinkedTaskId",
                table: "Tasks",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Tasks_LinkedTaskId",
                table: "Tasks",
                column: "LinkedTaskId");

            migrationBuilder.AddForeignKey(
                name: "FK_Tasks_Tasks_LinkedTaskId",
                table: "Tasks",
                column: "LinkedTaskId",
                principalTable: "Tasks",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Tasks_Tasks_LinkedTaskId",
                table: "Tasks");

            migrationBuilder.DropIndex(
                name: "IX_Tasks_LinkedTaskId",
                table: "Tasks");

            migrationBuilder.DropColumn(
                name: "LinkedTaskId",
                table: "Tasks");
        }
    }
}
