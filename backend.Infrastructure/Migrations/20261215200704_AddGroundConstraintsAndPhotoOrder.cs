using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace backend.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddGroundConstraintsAndPhotoOrder : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_GroundPhotos_GroundId",
                table: "GroundPhotos");

            migrationBuilder.AlterColumn<TimeOnly>(
                name: "OpeningTime",
                table: "Grounds",
                type: "time",
                nullable: false,
                oldClrType: typeof(TimeOnly),
                oldType: "time without time zone");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "Grounds",
                type: "character varying(150)",
                maxLength: 150,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<decimal>(
                name: "HourlyRate",
                table: "Grounds",
                type: "numeric(10,2)",
                precision: 10,
                scale: 2,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric");

            migrationBuilder.Sql(@"ALTER TABLE ""Grounds"" ALTER COLUMN ""Emirate"" TYPE character varying(30) USING (CASE ""Emirate"" WHEN 0 THEN 'AbuDhabi' WHEN 1 THEN 'Dubai' WHEN 2 THEN 'Sharjah' WHEN 3 THEN 'Ajman' WHEN 4 THEN 'UmmAlQuwain' WHEN 5 THEN 'RasAlKhaimah' WHEN 6 THEN 'Fujairah' END);");

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                table: "Grounds",
                type: "character varying(2000)",
                maxLength: 2000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);

            migrationBuilder.AlterColumn<TimeOnly>(
                name: "ClosingTime",
                table: "Grounds",
                type: "time",
                nullable: false,
                oldClrType: typeof(TimeOnly),
                oldType: "time without time zone");

            migrationBuilder.AlterColumn<string>(
                name: "Address",
                table: "Grounds",
                type: "character varying(300)",
                maxLength: 300,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<string>(
                name: "ImageUrl",
                table: "GroundPhotos",
                type: "character varying(500)",
                maxLength: 500,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.CreateIndex(
                name: "IX_Grounds_IsActive_Emirate",
                table: "Grounds",
                columns: new[] { "IsActive", "Emirate" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_Grounds_AtLeastOneDuration",
                table: "Grounds",
                sql: "\"AllowsSixtyMinutes\" OR \"AllowsNinetyMinutes\"");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Grounds_ClosingAfterOpening",
                table: "Grounds",
                sql: "\"ClosingTime\" > \"OpeningTime\"");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Grounds_HourlyRate_Positive",
                table: "Grounds",
                sql: "\"HourlyRate\" > 0");

            migrationBuilder.CreateIndex(
                name: "IX_GroundPhotos_GroundId_SortOrder",
                table: "GroundPhotos",
                columns: new[] { "GroundId", "SortOrder" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Grounds_IsActive_Emirate",
                table: "Grounds");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Grounds_AtLeastOneDuration",
                table: "Grounds");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Grounds_ClosingAfterOpening",
                table: "Grounds");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Grounds_HourlyRate_Positive",
                table: "Grounds");

            migrationBuilder.DropIndex(
                name: "IX_GroundPhotos_GroundId_SortOrder",
                table: "GroundPhotos");

            migrationBuilder.AlterColumn<TimeOnly>(
                name: "OpeningTime",
                table: "Grounds",
                type: "time without time zone",
                nullable: false,
                oldClrType: typeof(TimeOnly),
                oldType: "time");

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "Grounds",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(150)",
                oldMaxLength: 150);

            migrationBuilder.AlterColumn<decimal>(
                name: "HourlyRate",
                table: "Grounds",
                type: "numeric",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(10,2)",
                oldPrecision: 10,
                oldScale: 2);

            migrationBuilder.Sql(@"ALTER TABLE ""Grounds"" ALTER COLUMN ""Emirate"" TYPE integer USING (CASE ""Emirate"" WHEN 'AbuDhabi' THEN 0 WHEN 'Dubai' THEN 1 WHEN 'Sharjah' THEN 2 WHEN 'Ajman' THEN 3 WHEN 'UmmAlQuwain' THEN 4 WHEN 'RasAlKhaimah' THEN 5 WHEN 'Fujairah' THEN 6 END);");

            migrationBuilder.AlterColumn<string>(
                name: "Description",
                table: "Grounds",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(2000)",
                oldMaxLength: 2000,
                oldNullable: true);

            migrationBuilder.AlterColumn<TimeOnly>(
                name: "ClosingTime",
                table: "Grounds",
                type: "time without time zone",
                nullable: false,
                oldClrType: typeof(TimeOnly),
                oldType: "time");

            migrationBuilder.AlterColumn<string>(
                name: "Address",
                table: "Grounds",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(300)",
                oldMaxLength: 300);

            migrationBuilder.AlterColumn<string>(
                name: "ImageUrl",
                table: "GroundPhotos",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500);

            migrationBuilder.CreateIndex(
                name: "IX_GroundPhotos_GroundId",
                table: "GroundPhotos",
                column: "GroundId");
        }
    }
}
