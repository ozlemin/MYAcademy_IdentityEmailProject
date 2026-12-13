using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MYAcademy_IdentityEmailProject.Migrations
{
    /// <inheritdoc />
    public partial class mig3_MessageStatesAndCodeExpire : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Messages_Categories_CategoryId",
                table: "Messages");

            migrationBuilder.AddColumn<bool>(
                name: "IsDeletedByReceiver",
                table: "Messages",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsDeletedBySender",
                table: "Messages",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsDraft",
                table: "Messages",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsStarredByReceiver",
                table: "Messages",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsStarredBySender",
                table: "Messages",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "ReceiverCategoryId",
                table: "Messages",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SenderCategoryId",
                table: "Messages",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ValidCodeExpireTime",
                table: "AspNetUsers",
                type: "datetime2",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Messages_ReceiverCategoryId",
                table: "Messages",
                column: "ReceiverCategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_Messages_SenderCategoryId",
                table: "Messages",
                column: "SenderCategoryId");

            migrationBuilder.AddForeignKey(
                name: "FK_Messages_Categories_CategoryId",
                table: "Messages",
                column: "CategoryId",
                principalTable: "Categories",
                principalColumn: "CategoryId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Messages_Categories_ReceiverCategoryId",
                table: "Messages",
                column: "ReceiverCategoryId",
                principalTable: "Categories",
                principalColumn: "CategoryId");

            migrationBuilder.AddForeignKey(
                name: "FK_Messages_Categories_SenderCategoryId",
                table: "Messages",
                column: "SenderCategoryId",
                principalTable: "Categories",
                principalColumn: "CategoryId");

            migrationBuilder.Sql("UPDATE Messages SET SenderCategoryId = CategoryId, ReceiverCategoryId = CategoryId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Messages_Categories_CategoryId",
                table: "Messages");

            migrationBuilder.DropForeignKey(
                name: "FK_Messages_Categories_ReceiverCategoryId",
                table: "Messages");

            migrationBuilder.DropForeignKey(
                name: "FK_Messages_Categories_SenderCategoryId",
                table: "Messages");

            migrationBuilder.DropIndex(
                name: "IX_Messages_ReceiverCategoryId",
                table: "Messages");

            migrationBuilder.DropIndex(
                name: "IX_Messages_SenderCategoryId",
                table: "Messages");

            migrationBuilder.DropColumn(
                name: "IsDeletedByReceiver",
                table: "Messages");

            migrationBuilder.DropColumn(
                name: "IsDeletedBySender",
                table: "Messages");

            migrationBuilder.DropColumn(
                name: "IsDraft",
                table: "Messages");

            migrationBuilder.DropColumn(
                name: "IsStarredByReceiver",
                table: "Messages");

            migrationBuilder.DropColumn(
                name: "IsStarredBySender",
                table: "Messages");

            migrationBuilder.DropColumn(
                name: "ReceiverCategoryId",
                table: "Messages");

            migrationBuilder.DropColumn(
                name: "SenderCategoryId",
                table: "Messages");

            migrationBuilder.DropColumn(
                name: "ValidCodeExpireTime",
                table: "AspNetUsers");

            migrationBuilder.AddForeignKey(
                name: "FK_Messages_Categories_CategoryId",
                table: "Messages",
                column: "CategoryId",
                principalTable: "Categories",
                principalColumn: "CategoryId",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
