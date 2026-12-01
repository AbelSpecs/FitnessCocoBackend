-- PyrosFit Backend i18n (es/en) - PostgreSQL idempotent migration script
-- Safe to run multiple times on existing production/staging databases.

ALTER TABLE "Users"
    ADD COLUMN IF NOT EXISTS "PreferredLanguage" character varying(5) NULL;

ALTER TABLE "UserDeviceTokens"
    ADD COLUMN IF NOT EXISTS "Language" character varying(5) NULL;

ALTER TABLE "MuscleGroups"
    ADD COLUMN IF NOT EXISTS "NameEn" character varying(50) NULL;

ALTER TABLE "MuscleGroups"
    ADD COLUMN IF NOT EXISTS "DescriptionEn" text NULL;

ALTER TABLE "Countries"
    ADD COLUMN IF NOT EXISTS "NameEn" character varying(100) NULL;

