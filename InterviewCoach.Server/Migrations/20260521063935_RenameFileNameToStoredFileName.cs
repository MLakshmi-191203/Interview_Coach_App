using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InterviewCoach.Server.Migrations
{
    /// <inheritdoc />
    public partial class RenameFileNameToStoredFileName : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "FileName",
                table: "Resumes",
                newName: "StoredFileName");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "StoredFileName",
                table: "Resumes",
                newName: "FileName");
        }
    }
}
