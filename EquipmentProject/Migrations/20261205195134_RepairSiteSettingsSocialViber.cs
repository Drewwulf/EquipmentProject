using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EquipmentProject.Migrations
{
    /// <inheritdoc />
    public partial class RepairSiteSettingsSocialViber : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF COL_LENGTH(N'SiteSettings', N'SocialViber') IS NULL
                BEGIN
                    ALTER TABLE [SiteSettings] ADD [SocialViber] nvarchar(max) NULL;
                END;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // The previous model already expects this column. Keep it and preserve its data.
        }
    }
}
