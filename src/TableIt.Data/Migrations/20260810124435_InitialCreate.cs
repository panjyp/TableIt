using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TableIt.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Projects",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", nullable: false),
                    ImportedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    SourceQstPath = table.Column<string>(type: "TEXT", nullable: false),
                    SourceDatPath = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Projects", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "BannerFiles",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ProjectId = table.Column<int>(type: "INTEGER", nullable: false),
                    SourceBanPath = table.Column<string>(type: "TEXT", nullable: false),
                    NumColumns = table.Column<short>(type: "INTEGER", nullable: false),
                    AColumn = table.Column<short>(type: "INTEGER", nullable: false),
                    BNumber = table.Column<short>(type: "INTEGER", nullable: false),
                    JobNumber = table.Column<int>(type: "INTEGER", nullable: false),
                    BDate = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Title = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BannerFiles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BannerFiles_Projects_ProjectId",
                        column: x => x.ProjectId,
                        principalTable: "Projects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Questions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ProjectId = table.Column<int>(type: "INTEGER", nullable: false),
                    Qid = table.Column<string>(type: "TEXT", nullable: false),
                    QType = table.Column<short>(type: "INTEGER", nullable: false),
                    VarName = table.Column<string>(type: "TEXT", nullable: false),
                    QText = table.Column<string>(type: "TEXT", nullable: false),
                    NumKeys = table.Column<short>(type: "INTEGER", nullable: false),
                    MaxResp = table.Column<short>(type: "INTEGER", nullable: false),
                    RespList = table.Column<string>(type: "TEXT", nullable: false),
                    NumNets = table.Column<short>(type: "INTEGER", nullable: false),
                    NetList = table.Column<string>(type: "TEXT", nullable: false),
                    BaseType = table.Column<short>(type: "INTEGER", nullable: false),
                    BaseCriteria = table.Column<string>(type: "TEXT", nullable: false),
                    Percent = table.Column<bool>(type: "INTEGER", nullable: false),
                    TopBox = table.Column<short>(type: "INTEGER", nullable: false),
                    BottomBox = table.Column<short>(type: "INTEGER", nullable: false),
                    ShowMean = table.Column<bool>(type: "INTEGER", nullable: false),
                    ShowMedian = table.Column<bool>(type: "INTEGER", nullable: false),
                    ShowStdev = table.Column<bool>(type: "INTEGER", nullable: false),
                    ShowStdErr = table.Column<bool>(type: "INTEGER", nullable: false),
                    MeanDiff = table.Column<bool>(type: "INTEGER", nullable: false),
                    PropDiff = table.Column<bool>(type: "INTEGER", nullable: false),
                    PropDiffCol = table.Column<bool>(type: "INTEGER", nullable: false),
                    TbDiff = table.Column<bool>(type: "INTEGER", nullable: false),
                    StatConf = table.Column<short>(type: "INTEGER", nullable: false),
                    DkIn = table.Column<bool>(type: "INTEGER", nullable: false),
                    RefIn = table.Column<bool>(type: "INTEGER", nullable: false),
                    DisplayOrder = table.Column<short>(type: "INTEGER", nullable: false),
                    DisplayOrderList = table.Column<string>(type: "TEXT", nullable: false),
                    OmitZeroes = table.Column<bool>(type: "INTEGER", nullable: false),
                    ShowCv = table.Column<bool>(type: "INTEGER", nullable: false),
                    ShowMode = table.Column<bool>(type: "INTEGER", nullable: false),
                    ShowVariance = table.Column<bool>(type: "INTEGER", nullable: false),
                    GroupName = table.Column<string>(type: "TEXT", nullable: false),
                    DataStartIndex = table.Column<int>(type: "INTEGER", nullable: false),
                    DataNumIndex = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Questions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Questions_Projects_ProjectId",
                        column: x => x.ProjectId,
                        principalTable: "Projects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Respondents",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ProjectId = table.Column<int>(type: "INTEGER", nullable: false),
                    RowNumber = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Respondents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Respondents_Projects_ProjectId",
                        column: x => x.ProjectId,
                        principalTable: "Projects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "BannerColumns",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    BannerFileId = table.Column<int>(type: "INTEGER", nullable: false),
                    Ordinal = table.Column<int>(type: "INTEGER", nullable: false),
                    CNumber = table.Column<short>(type: "INTEGER", nullable: false),
                    CtLabel = table.Column<string>(type: "TEXT", nullable: false),
                    ClLabel = table.Column<string>(type: "TEXT", nullable: false),
                    BCriteria = table.Column<string>(type: "TEXT", nullable: false),
                    BoolIndex = table.Column<short>(type: "INTEGER", nullable: false),
                    IsDiff = table.Column<bool>(type: "INTEGER", nullable: false),
                    Diff1 = table.Column<short>(type: "INTEGER", nullable: false),
                    Diff2 = table.Column<short>(type: "INTEGER", nullable: false),
                    StatLabel = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BannerColumns", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BannerColumns_BannerFiles_BannerFileId",
                        column: x => x.BannerFileId,
                        principalTable: "BannerFiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "BannerRuns",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ProjectId = table.Column<int>(type: "INTEGER", nullable: false),
                    BannerFileId = table.Column<int>(type: "INTEGER", nullable: false),
                    RunAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    DocxPath = table.Column<string>(type: "TEXT", nullable: false),
                    ResultsJson = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BannerRuns", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BannerRuns_BannerFiles_BannerFileId",
                        column: x => x.BannerFileId,
                        principalTable: "BannerFiles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ResponseValues",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    ProjectId = table.Column<int>(type: "INTEGER", nullable: false),
                    RespondentId = table.Column<int>(type: "INTEGER", nullable: false),
                    ColumnIndex = table.Column<int>(type: "INTEGER", nullable: false),
                    Value = table.Column<double>(type: "REAL", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ResponseValues", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ResponseValues_Respondents_RespondentId",
                        column: x => x.RespondentId,
                        principalTable: "Respondents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BannerColumns_BannerFileId_Ordinal",
                table: "BannerColumns",
                columns: new[] { "BannerFileId", "Ordinal" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BannerFiles_ProjectId",
                table: "BannerFiles",
                column: "ProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_BannerRuns_BannerFileId",
                table: "BannerRuns",
                column: "BannerFileId");

            migrationBuilder.CreateIndex(
                name: "IX_BannerRuns_ProjectId_BannerFileId_RunAtUtc",
                table: "BannerRuns",
                columns: new[] { "ProjectId", "BannerFileId", "RunAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Projects_Name",
                table: "Projects",
                column: "Name");

            migrationBuilder.CreateIndex(
                name: "IX_Questions_ProjectId_Qid",
                table: "Questions",
                columns: new[] { "ProjectId", "Qid" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Respondents_ProjectId_RowNumber",
                table: "Respondents",
                columns: new[] { "ProjectId", "RowNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ResponseValues_ProjectId_ColumnIndex",
                table: "ResponseValues",
                columns: new[] { "ProjectId", "ColumnIndex" });

            migrationBuilder.CreateIndex(
                name: "IX_ResponseValues_RespondentId_ColumnIndex",
                table: "ResponseValues",
                columns: new[] { "RespondentId", "ColumnIndex" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BannerColumns");

            migrationBuilder.DropTable(
                name: "BannerRuns");

            migrationBuilder.DropTable(
                name: "Questions");

            migrationBuilder.DropTable(
                name: "ResponseValues");

            migrationBuilder.DropTable(
                name: "BannerFiles");

            migrationBuilder.DropTable(
                name: "Respondents");

            migrationBuilder.DropTable(
                name: "Projects");
        }
    }
}
