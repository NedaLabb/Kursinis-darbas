using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GymOccupancy.Migrations
{
    public partial class AddCurrentOccupancy : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CurrentPeopleCount",
                table: "Clubs",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "ClubVisitors",
                columns: table => new
                {
                    ClubId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    VisitorId = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClubVisitors", x => new { x.ClubId, x.VisitorId });
                });

            migrationBuilder.Sql("""
                ;WITH LastVisits AS
                (
                    SELECT v.ClubId, v.VisitorId, v.[Type],
                           ROW_NUMBER() OVER (
                               PARTITION BY v.ClubId, v.VisitorId
                               ORDER BY v.OccurredAt DESC, v.EventId DESC
                           ) AS RowNumber
                    FROM VisitEvents AS v
                    INNER JOIN Clubs AS c
                        ON c.ClubId = v.ClubId AND c.CompanyId = v.CompanyId
                )
                INSERT INTO ClubVisitors (ClubId, VisitorId)
                SELECT ClubId, VisitorId
                FROM LastVisits
                WHERE RowNumber = 1 AND [Type] = 'Entry';

                UPDATE c
                SET CurrentPeopleCount = (
                    SELECT COUNT(*)
                    FROM ClubVisitors AS cv
                    WHERE cv.ClubId = c.ClubId
                )
                FROM Clubs AS c;
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ClubVisitors");

            migrationBuilder.DropColumn(
                name: "CurrentPeopleCount",
                table: "Clubs");
        }
    }
}