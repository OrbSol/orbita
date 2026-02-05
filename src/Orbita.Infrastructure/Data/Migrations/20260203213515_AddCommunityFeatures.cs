using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Orbita.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddCommunityFeatures : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "AutoModEnabled",
                table: "GuildSettings",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "CommandPrefix",
                table: "GuildSettings",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "!");

            migrationBuilder.AddColumn<bool>(
                name: "CustomCommandsEnabled",
                table: "GuildSettings",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "LeaveMessage",
                table: "GuildSettings",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "LevelUpChannelId",
                table: "GuildSettings",
                type: "decimal(20,0)",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "LevelingEnabled",
                table: "GuildSettings",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<decimal>(
                name: "StarboardChannelId",
                table: "GuildSettings",
                type: "decimal(20,0)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "StarboardEmoji",
                table: "GuildSettings",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "⭐");

            migrationBuilder.AddColumn<int>(
                name: "StarboardThreshold",
                table: "GuildSettings",
                type: "int",
                nullable: false,
                defaultValue: 3);

            migrationBuilder.AddColumn<bool>(
                name: "UseEmbedMode",
                table: "GuildSettings",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "UseThreadReplies",
                table: "GuildSettings",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<decimal>(
                name: "WelcomeChannelId",
                table: "GuildSettings",
                type: "decimal(20,0)",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "WelcomeEmbedEnabled",
                table: "GuildSettings",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "WelcomeMessage",
                table: "GuildSettings",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "XpCooldownSeconds",
                table: "GuildSettings",
                type: "int",
                nullable: false,
                defaultValue: 60);

            migrationBuilder.AddColumn<int>(
                name: "XpPerMessage",
                table: "GuildSettings",
                type: "int",
                nullable: false,
                defaultValue: 20);

            migrationBuilder.CreateTable(
                name: "AutoModRules",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    GuildSettingsId = table.Column<int>(type: "int", nullable: false),
                    Pattern = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    IsRegex = table.Column<bool>(type: "bit", nullable: false),
                    Action = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsEnabled = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AutoModRules", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AutoModRules_GuildSettings_GuildSettingsId",
                        column: x => x.GuildSettingsId,
                        principalTable: "GuildSettings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CustomCommands",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    GuildSettingsId = table.Column<int>(type: "int", nullable: false),
                    Trigger = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Response = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    IsEmbed = table.Column<bool>(type: "bit", nullable: false),
                    RequiredRoleId = table.Column<decimal>(type: "decimal(20,0)", nullable: true),
                    UsageCount = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CustomCommands", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CustomCommands_GuildSettings_GuildSettingsId",
                        column: x => x.GuildSettingsId,
                        principalTable: "GuildSettings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "GlossaryTerms",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    GuildSettingsId = table.Column<int>(type: "int", nullable: false),
                    SourceTerm = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    TargetTerm = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    TargetLanguage = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GlossaryTerms", x => x.Id);
                    table.ForeignKey(
                        name: "FK_GlossaryTerms_GuildSettings_GuildSettingsId",
                        column: x => x.GuildSettingsId,
                        principalTable: "GuildSettings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "LevelRewards",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    GuildSettingsId = table.Column<int>(type: "int", nullable: false),
                    Level = table.Column<int>(type: "int", nullable: false),
                    RoleId = table.Column<decimal>(type: "decimal(20,0)", nullable: false),
                    RoleName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LevelRewards", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LevelRewards_GuildSettings_GuildSettingsId",
                        column: x => x.GuildSettingsId,
                        principalTable: "GuildSettings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "StarboardEntries",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    GuildSettingsId = table.Column<int>(type: "int", nullable: false),
                    OriginalMessageId = table.Column<decimal>(type: "decimal(20,0)", nullable: false),
                    StarboardMessageId = table.Column<decimal>(type: "decimal(20,0)", nullable: false),
                    StarCount = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StarboardEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StarboardEntries_GuildSettings_GuildSettingsId",
                        column: x => x.GuildSettingsId,
                        principalTable: "GuildSettings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TranslationVotes",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TranslationLogId = table.Column<long>(type: "bigint", nullable: false),
                    DiscordUserId = table.Column<decimal>(type: "decimal(20,0)", nullable: false),
                    IsPositive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TranslationVotes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TranslationVotes_TranslationLogs_TranslationLogId",
                        column: x => x.TranslationLogId,
                        principalTable: "TranslationLogs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "UserLevels",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<int>(type: "int", nullable: false),
                    DiscordUserId = table.Column<decimal>(type: "decimal(20,0)", nullable: false),
                    Username = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    XP = table.Column<long>(type: "bigint", nullable: false),
                    Level = table.Column<int>(type: "int", nullable: false),
                    LastXpGrant = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserLevels", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UserLevels_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AutoModRules_GuildSettingsId",
                table: "AutoModRules",
                column: "GuildSettingsId");

            migrationBuilder.CreateIndex(
                name: "IX_CustomCommands_GuildSettingsId_Trigger",
                table: "CustomCommands",
                columns: new[] { "GuildSettingsId", "Trigger" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GlossaryTerms_GuildSettingsId_SourceTerm_TargetLanguage",
                table: "GlossaryTerms",
                columns: new[] { "GuildSettingsId", "SourceTerm", "TargetLanguage" });

            migrationBuilder.CreateIndex(
                name: "IX_LevelRewards_GuildSettingsId_Level",
                table: "LevelRewards",
                columns: new[] { "GuildSettingsId", "Level" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StarboardEntries_GuildSettingsId_OriginalMessageId",
                table: "StarboardEntries",
                columns: new[] { "GuildSettingsId", "OriginalMessageId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TranslationVotes_TranslationLogId_DiscordUserId",
                table: "TranslationVotes",
                columns: new[] { "TranslationLogId", "DiscordUserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UserLevels_TenantId_DiscordUserId",
                table: "UserLevels",
                columns: new[] { "TenantId", "DiscordUserId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AutoModRules");

            migrationBuilder.DropTable(
                name: "CustomCommands");

            migrationBuilder.DropTable(
                name: "GlossaryTerms");

            migrationBuilder.DropTable(
                name: "LevelRewards");

            migrationBuilder.DropTable(
                name: "StarboardEntries");

            migrationBuilder.DropTable(
                name: "TranslationVotes");

            migrationBuilder.DropTable(
                name: "UserLevels");

            migrationBuilder.DropColumn(
                name: "AutoModEnabled",
                table: "GuildSettings");

            migrationBuilder.DropColumn(
                name: "CommandPrefix",
                table: "GuildSettings");

            migrationBuilder.DropColumn(
                name: "CustomCommandsEnabled",
                table: "GuildSettings");

            migrationBuilder.DropColumn(
                name: "LeaveMessage",
                table: "GuildSettings");

            migrationBuilder.DropColumn(
                name: "LevelUpChannelId",
                table: "GuildSettings");

            migrationBuilder.DropColumn(
                name: "LevelingEnabled",
                table: "GuildSettings");

            migrationBuilder.DropColumn(
                name: "StarboardChannelId",
                table: "GuildSettings");

            migrationBuilder.DropColumn(
                name: "StarboardEmoji",
                table: "GuildSettings");

            migrationBuilder.DropColumn(
                name: "StarboardThreshold",
                table: "GuildSettings");

            migrationBuilder.DropColumn(
                name: "UseEmbedMode",
                table: "GuildSettings");

            migrationBuilder.DropColumn(
                name: "UseThreadReplies",
                table: "GuildSettings");

            migrationBuilder.DropColumn(
                name: "WelcomeChannelId",
                table: "GuildSettings");

            migrationBuilder.DropColumn(
                name: "WelcomeEmbedEnabled",
                table: "GuildSettings");

            migrationBuilder.DropColumn(
                name: "WelcomeMessage",
                table: "GuildSettings");

            migrationBuilder.DropColumn(
                name: "XpCooldownSeconds",
                table: "GuildSettings");

            migrationBuilder.DropColumn(
                name: "XpPerMessage",
                table: "GuildSettings");
        }
    }
}
