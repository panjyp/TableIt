using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TableIt.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddWeights : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "WeightSchemes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ProjectId = table.Column<int>(type: "INTEGER", nullable: false),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    Ordinal = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WeightSchemes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WeightSchemes_Projects_ProjectId",
                        column: x => x.ProjectId,
                        principalTable: "Projects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "WeightValues",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ProjectId = table.Column<int>(type: "INTEGER", nullable: false),
                    RespondentId = table.Column<int>(type: "INTEGER", nullable: false),
                    WeightSchemeId = table.Column<int>(type: "INTEGER", nullable: false),
                    Value = table.Column<double>(type: "REAL", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WeightValues", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WeightValues_Respondents_RespondentId",
                        column: x => x.RespondentId,
                        principalTable: "Respondents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_WeightValues_WeightSchemes_WeightSchemeId",
                        column: x => x.WeightSchemeId,
                        principalTable: "WeightSchemes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_WeightSchemes_ProjectId_Ordinal",
                table: "WeightSchemes",
                columns: new[] { "ProjectId", "Ordinal" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WeightValues_RespondentId_WeightSchemeId",
                table: "WeightValues",
                columns: new[] { "RespondentId", "WeightSchemeId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WeightValues_WeightSchemeId",
                table: "WeightValues",
                column: "WeightSchemeId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "WeightValues");

            migrationBuilder.DropTable(
                name: "WeightSchemes");
        }
    }
}
