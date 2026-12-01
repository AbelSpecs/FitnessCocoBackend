using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InsightCore.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddLocalizationSupport : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Migración idempotente (PostgreSQL) para soporte de internacionalización (es/en).
            // Solo añade las 5 columnas de localización sin alterar tablas previas aplicadas manualmente.
            migrationBuilder.Sql(@"
                ALTER TABLE ""Users"" ADD COLUMN IF NOT EXISTS ""PreferredLanguage"" character varying(5) NULL;
                ALTER TABLE ""UserDeviceTokens"" ADD COLUMN IF NOT EXISTS ""Language"" character varying(5) NULL;
                ALTER TABLE ""MuscleGroups"" ADD COLUMN IF NOT EXISTS ""NameEn"" character varying(50) NULL;
                ALTER TABLE ""MuscleGroups"" ADD COLUMN IF NOT EXISTS ""DescriptionEn"" text NULL;
                ALTER TABLE ""Countries"" ADD COLUMN IF NOT EXISTS ""NameEn"" character varying(100) NULL;
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                ALTER TABLE ""Users"" DROP COLUMN IF EXISTS ""PreferredLanguage"";
                ALTER TABLE ""UserDeviceTokens"" DROP COLUMN IF EXISTS ""Language"";
                ALTER TABLE ""MuscleGroups"" DROP COLUMN IF EXISTS ""NameEn"";
                ALTER TABLE ""MuscleGroups"" DROP COLUMN IF EXISTS ""DescriptionEn"";
                ALTER TABLE ""Countries"" DROP COLUMN IF EXISTS ""NameEn"";
            ");
        }
    }
}
