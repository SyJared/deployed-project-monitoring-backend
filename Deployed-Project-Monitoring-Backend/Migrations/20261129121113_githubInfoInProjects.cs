using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Deployed_Project_Monitoring_Backend.Migrations
{
    /// <inheritdoc />
    public partial class githubInfoInProjects : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "github_connected_at",
                table: "Projects",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "github_default_branch",
                table: "Projects",
                type: "character varying(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "github_repo",
                table: "Projects",
                type: "character varying(140)",
                maxLength: 140,
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "github_repo_id",
                table: "Projects",
                type: "bigint",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "github_connected_at",
                table: "Projects");

            migrationBuilder.DropColumn(
                name: "github_default_branch",
                table: "Projects");

            migrationBuilder.DropColumn(
                name: "github_repo",
                table: "Projects");

            migrationBuilder.DropColumn(
                name: "github_repo_id",
                table: "Projects");
        }
    }
}
