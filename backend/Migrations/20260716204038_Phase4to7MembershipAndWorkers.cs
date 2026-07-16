using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace backend.Migrations
{
    /// <inheritdoc />
    public partial class Phase4to7MembershipAndWorkers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Messages_UserId",
                table: "Messages");

            migrationBuilder.AddColumn<DateTime>(
                name: "CreatedAt",
                table: "Rooms",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "NOW()");

            migrationBuilder.AddColumn<Guid>(
                name: "CreatedByUserId",
                table: "Rooms",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "LastSequenceNumber",
                table: "Rooms",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<int>(
                name: "Type",
                table: "Rooms",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<Guid>(
                name: "ClientMessageId",
                table: "Messages",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "SequenceNumber",
                table: "Messages",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            // Backfill creators from first message sender, else first user
            migrationBuilder.Sql("""
                UPDATE "Rooms" r
                SET "CreatedByUserId" = COALESCE(
                    (SELECT m."UserId" FROM "Messages" m WHERE m."RoomId" = r."Id" ORDER BY m."SentAt" LIMIT 1),
                    (SELECT u."Id" FROM "Users" u ORDER BY u."Username" LIMIT 1)
                )
                WHERE r."CreatedByUserId" IS NULL;
                """);

            // If still null (empty DB with rooms but no users — delete orphan rooms)
            migrationBuilder.Sql("""DELETE FROM "Rooms" WHERE "CreatedByUserId" IS NULL;""");

            migrationBuilder.AlterColumn<Guid>(
                name: "CreatedByUserId",
                table: "Rooms",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            // Unique ClientMessageId per existing message
            migrationBuilder.Sql("""UPDATE "Messages" SET "ClientMessageId" = gen_random_uuid() WHERE "ClientMessageId" IS NULL;""");

            migrationBuilder.AlterColumn<Guid>(
                name: "ClientMessageId",
                table: "Messages",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            // Per-room sequence numbers by SentAt
            migrationBuilder.Sql("""
                WITH numbered AS (
                    SELECT "Id",
                           ROW_NUMBER() OVER (PARTITION BY "RoomId" ORDER BY "SentAt", "Id") AS seq
                    FROM "Messages"
                )
                UPDATE "Messages" m
                SET "SequenceNumber" = numbered.seq
                FROM numbered
                WHERE m."Id" = numbered."Id";
                """);

            migrationBuilder.Sql("""
                UPDATE "Rooms" r
                SET "LastSequenceNumber" = COALESCE(
                    (SELECT MAX(m."SequenceNumber") FROM "Messages" m WHERE m."RoomId" = r."Id"),
                    0
                );
                """);

            migrationBuilder.CreateTable(
                name: "RoomMembers",
                columns: table => new
                {
                    RoomId = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    JoinedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "NOW()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RoomMembers", x => new { x.RoomId, x.UserId });
                    table.ForeignKey(
                        name: "FK_RoomMembers_Rooms_RoomId",
                        column: x => x.RoomId,
                        principalTable: "Rooms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_RoomMembers_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Seed members: creator + everyone who sent a message
            migrationBuilder.Sql("""
                INSERT INTO "RoomMembers" ("RoomId", "UserId", "JoinedAt")
                SELECT r."Id", r."CreatedByUserId", NOW()
                FROM "Rooms" r
                ON CONFLICT DO NOTHING;

                INSERT INTO "RoomMembers" ("RoomId", "UserId", "JoinedAt")
                SELECT DISTINCT m."RoomId", m."UserId", NOW()
                FROM "Messages" m
                ON CONFLICT DO NOTHING;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_Rooms_CreatedByUserId",
                table: "Rooms",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_Messages_RoomId_SequenceNumber",
                table: "Messages",
                columns: new[] { "RoomId", "SequenceNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Messages_UserId_ClientMessageId",
                table: "Messages",
                columns: new[] { "UserId", "ClientMessageId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RoomMembers_UserId",
                table: "RoomMembers",
                column: "UserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Rooms_Users_CreatedByUserId",
                table: "Rooms",
                column: "CreatedByUserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Rooms_Users_CreatedByUserId",
                table: "Rooms");

            migrationBuilder.DropTable(
                name: "RoomMembers");

            migrationBuilder.DropIndex(
                name: "IX_Rooms_CreatedByUserId",
                table: "Rooms");

            migrationBuilder.DropIndex(
                name: "IX_Messages_RoomId_SequenceNumber",
                table: "Messages");

            migrationBuilder.DropIndex(
                name: "IX_Messages_UserId_ClientMessageId",
                table: "Messages");

            migrationBuilder.DropColumn(
                name: "CreatedAt",
                table: "Rooms");

            migrationBuilder.DropColumn(
                name: "CreatedByUserId",
                table: "Rooms");

            migrationBuilder.DropColumn(
                name: "LastSequenceNumber",
                table: "Rooms");

            migrationBuilder.DropColumn(
                name: "Type",
                table: "Rooms");

            migrationBuilder.DropColumn(
                name: "ClientMessageId",
                table: "Messages");

            migrationBuilder.DropColumn(
                name: "SequenceNumber",
                table: "Messages");

            migrationBuilder.CreateIndex(
                name: "IX_Messages_UserId",
                table: "Messages",
                column: "UserId");
        }
    }
}
