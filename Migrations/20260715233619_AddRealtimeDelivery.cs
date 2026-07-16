using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Messenger.Migrations
{
	/// <inheritdoc />
	public partial class AddRealtimeDelivery : Migration
	{
		/// <inheritdoc />
		protected override void Up(MigrationBuilder migrationBuilder)
		{
			migrationBuilder.DropIndex(
				name: "IX_Messages_UserId",
				table: "Messages");

			migrationBuilder.AddColumn<Guid>(
				name: "ClientMessageId",
				table: "Messages",
				type: "uuid",
				nullable: false,
				defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

			migrationBuilder.Sql("""
                UPDATE "Messages"
                SET "ClientMessageId" = gen_random_uuid()
                WHERE "ClientMessageId" = '00000000-0000-0000-0000-000000000000';
                """);

			migrationBuilder.CreateTable(
				name: "MessageDeliveries",
				columns: table => new
				{
					MessageId = table.Column<int>(type: "integer", nullable: false),
					UserId = table.Column<int>(type: "integer", nullable: false),
					Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
					UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
				},
				constraints: table =>
				{
					table.PrimaryKey("PK_MessageDeliveries", x => new { x.MessageId, x.UserId });
					table.ForeignKey(
						name: "FK_MessageDeliveries_Messages_MessageId",
						column: x => x.MessageId,
						principalTable: "Messages",
						principalColumn: "Id",
						onDelete: ReferentialAction.Cascade);
				});

			migrationBuilder.CreateIndex(
				name: "IX_Messages_UserId_ClientMessageId",
				table: "Messages",
				columns: new[] { "UserId", "ClientMessageId" },
				unique: true);
		}

		/// <inheritdoc />
		protected override void Down(MigrationBuilder migrationBuilder)
		{
			migrationBuilder.DropTable(
				name: "MessageDeliveries");

			migrationBuilder.DropIndex(
				name: "IX_Messages_UserId_ClientMessageId",
				table: "Messages");

			migrationBuilder.DropColumn(
				name: "ClientMessageId",
				table: "Messages");

			migrationBuilder.CreateIndex(
				name: "IX_Messages_UserId",
				table: "Messages",
				column: "UserId");
		}
	}
}
