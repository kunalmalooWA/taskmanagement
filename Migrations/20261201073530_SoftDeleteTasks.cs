using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TaskManagement.Migrations;

/// <inheritdoc />
public partial class _20261201073530_SoftDeleteTasks : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTime>(
            name: "DeletedAt",
            table: "TaskEntries",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "DeletedById",
            table: "TaskEntries",
            type: "uuid",
            nullable: true);

        migrationBuilder.AddColumn<bool>(
            name: "IsDeleted",
            table: "TaskEntries",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.CreateIndex(
            name: "IX_TaskEntries_DeletedById",
            table: "TaskEntries",
            column: "DeletedById");

        migrationBuilder.AddForeignKey(
            name: "FK_TaskEntries_AspNetUsers_DeletedById",
            table: "TaskEntries",
            column: "DeletedById",
            principalTable: "AspNetUsers",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_TaskEntries_AspNetUsers_DeletedById",
            table: "TaskEntries");

        migrationBuilder.DropIndex(
            name: "IX_TaskEntries_DeletedById",
            table: "TaskEntries");

        migrationBuilder.DropColumn(
            name: "DeletedAt",
            table: "TaskEntries");

        migrationBuilder.DropColumn(
            name: "DeletedById",
            table: "TaskEntries");

        migrationBuilder.DropColumn(
            name: "IsDeleted",
            table: "TaskEntries");
    }
}
