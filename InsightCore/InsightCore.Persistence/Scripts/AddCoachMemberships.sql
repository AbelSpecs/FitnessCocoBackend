-- ============================================================================
-- Script: AddCoachMemberships.sql
-- Proyecto: PyrosFit / InsightCore
-- Descripción:
--   Fase 1 + Fase 2 del sistema de membresías exclusivas para entrenadores:
--   1. Crea la tabla "Plans" y siembra los planes iniciales (free, founder_t1).
--   2. Crea la tabla "CoachSubscriptions" con índice único parcial para
--      garantizar una sola membresía vigente (Active / GracePeriod) por coach.
--   3. Extiende "Payments" con columnas nullable (PlanId, BillingCycle,
--      CoachSubscriptionId) manteniendo 100% retrocompatibilidad.
-- ============================================================================

BEGIN;

-- ── 1. Tabla catálogo de planes ("Plans") ───────────────────────────────────
CREATE TABLE IF NOT EXISTS "Plans" (
    "Id"                 SERIAL          PRIMARY KEY,
    "Code"               VARCHAR(50)     NOT NULL UNIQUE,
    "Name"               VARCHAR(100)    NOT NULL,
    "Description"        TEXT            NULL,
    "MonthlyPriceUsd"    NUMERIC(10, 2)  NOT NULL DEFAULT 0,
    "QuarterlyPriceUsd"  NUMERIC(10, 2)  NOT NULL DEFAULT 0,
    "YearlyPriceUsd"     NUMERIC(10, 2)  NOT NULL DEFAULT 0,
    "MaxActiveStudents"  INTEGER         NOT NULL DEFAULT 5,
    "MaxCustomVideos"    INTEGER         NOT NULL DEFAULT 0,
    "CanAccessHdLibrary" BOOLEAN         NOT NULL DEFAULT FALSE,
    "IsFounderOffer"     BOOLEAN         NOT NULL DEFAULT FALSE,
    "IsActive"           BOOLEAN         NOT NULL DEFAULT TRUE,
    "CreatedAt"          TIMESTAMPTZ     NOT NULL DEFAULT NOW(),
    "UpdatedAt"          TIMESTAMPTZ     NULL,

    CONSTRAINT CHK_Plans_Prices CHECK (
        "MonthlyPriceUsd" >= 0
        AND "QuarterlyPriceUsd" >= 0
        AND "YearlyPriceUsd" >= 0
    ),
    CONSTRAINT CHK_Plans_Limits CHECK (
        "MaxActiveStudents" >= 0
        AND "MaxCustomVideos" >= 0
    )
);

CREATE INDEX IF NOT EXISTS "IX_Plans_IsActive"
    ON "Plans" ("IsActive");

COMMENT ON TABLE "Plans" IS 'Catálogo de planes de membresía exclusivos para entrenadores en PyrosFit.';

-- Seed idempotente de planes iniciales
INSERT INTO "Plans" (
    "Code",
    "Name",
    "Description",
    "MonthlyPriceUsd",
    "QuarterlyPriceUsd",
    "YearlyPriceUsd",
    "MaxActiveStudents",
    "MaxCustomVideos",
    "CanAccessHdLibrary",
    "IsFounderOffer",
    "IsActive"
)
VALUES
    (
        'free',
        'Gratis',
        'Plan base gratuito para entrenadores: hasta 5 alumnos activos e instrucciones en texto.',
        0.00,
        0.00,
        0.00,
        5,
        0,
        FALSE,
        FALSE,
        TRUE
    ),
    (
        'founder_t1',
        'Founder',
        'Oferta Fundador Nivel 1 con precio de por vida: biblioteca HD de videos, carga de hasta 15 videos propios y hasta 12 alumnos activos.',
        10.00,
        27.00,
        96.00,
        12,
        15,
        TRUE,
        TRUE,
        TRUE
    )
ON CONFLICT ("Code") DO NOTHING;

-- ── 2. Tabla de suscripciones de entrenadores ("CoachSubscriptions") ────────
CREATE TABLE IF NOT EXISTS "CoachSubscriptions" (
    "Id"                   SERIAL          PRIMARY KEY,
    "CoachId"              INTEGER         NOT NULL
                           REFERENCES "Coaches"("Id")
                           ON DELETE CASCADE,
    "PlanId"               INTEGER         NOT NULL
                           REFERENCES "Plans"("Id")
                           ON DELETE RESTRICT,
    "BillingCycle"         VARCHAR(20)     NOT NULL DEFAULT 'Monthly',
    "Status"               VARCHAR(20)     NOT NULL DEFAULT 'Active',
    "StartsAt"             TIMESTAMPTZ     NOT NULL,
    "EndsAt"               TIMESTAMPTZ     NOT NULL,
    "GraceEndsAt"          TIMESTAMPTZ     NULL,
    "IsFounderLocked"      BOOLEAN         NOT NULL DEFAULT FALSE,
    "LockedPriceUsd"       NUMERIC(10, 2)  NULL,
    "LastPaymentId"        INTEGER         NULL
                           REFERENCES "Payments"("Id")
                           ON DELETE SET NULL,
    "GrantedByAdminUserId" INTEGER         NULL
                           REFERENCES "Users"("Id")
                           ON DELETE SET NULL,
    "Notes"                TEXT            NULL,
    "CreatedAt"            TIMESTAMPTZ     NOT NULL DEFAULT NOW(),
    "UpdatedAt"            TIMESTAMPTZ     NULL,

    CONSTRAINT CHK_CoachSubscriptions_BillingCycle
        CHECK ("BillingCycle" IN ('Monthly', 'Quarterly', 'Yearly')),
    CONSTRAINT CHK_CoachSubscriptions_Status
        CHECK ("Status" IN ('Pending', 'Active', 'GracePeriod', 'Expired', 'Cancelled')),
    CONSTRAINT CHK_CoachSubscriptions_Dates
        CHECK ("EndsAt" >= "StartsAt")
);

CREATE INDEX IF NOT EXISTS "IX_CoachSubscriptions_CoachId"
    ON "CoachSubscriptions" ("CoachId");

CREATE INDEX IF NOT EXISTS "IX_CoachSubscriptions_Status_EndsAt"
    ON "CoachSubscriptions" ("Status", "EndsAt");

CREATE INDEX IF NOT EXISTS "IX_CoachSubscriptions_PlanId"
    ON "CoachSubscriptions" ("PlanId");

-- Garantiza a nivel de BD que un entrenador solo tenga una suscripción vigente a la vez
CREATE UNIQUE INDEX IF NOT EXISTS "UX_CoachSubscriptions_SingleActive"
    ON "CoachSubscriptions" ("CoachId")
    WHERE "Status" IN ('Active', 'GracePeriod');

COMMENT ON TABLE "CoachSubscriptions" IS 'Membresías activas e históricas por entrenador (incluye precio Founder congelado y período de gracia).';

-- ── 3. Extensión retrocompatible en "Payments" ──────────────────────────────
ALTER TABLE "Payments"
    ADD COLUMN IF NOT EXISTS "PlanId" INTEGER NULL;

ALTER TABLE "Payments"
    ADD COLUMN IF NOT EXISTS "BillingCycle" VARCHAR(20) NULL;

ALTER TABLE "Payments"
    ADD COLUMN IF NOT EXISTS "CoachSubscriptionId" INTEGER NULL;

DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint WHERE conname = 'FK_Payments_Plans_PlanId'
    ) THEN
        ALTER TABLE "Payments"
            ADD CONSTRAINT "FK_Payments_Plans_PlanId"
            FOREIGN KEY ("PlanId") REFERENCES "Plans"("Id") ON DELETE SET NULL;
    END IF;

    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint WHERE conname = 'FK_Payments_CoachSubscriptions_CoachSubscriptionId'
    ) THEN
        ALTER TABLE "Payments"
            ADD CONSTRAINT "FK_Payments_CoachSubscriptions_CoachSubscriptionId"
            FOREIGN KEY ("CoachSubscriptionId") REFERENCES "CoachSubscriptions"("Id") ON DELETE SET NULL;
    END IF;

    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint WHERE conname = 'CHK_Payments_BillingCycle'
    ) THEN
        ALTER TABLE "Payments"
            ADD CONSTRAINT "CHK_Payments_BillingCycle"
            CHECK ("BillingCycle" IS NULL OR "BillingCycle" IN ('Monthly', 'Quarterly', 'Yearly'));
    END IF;
END $$;

CREATE INDEX IF NOT EXISTS "IX_Payments_PlanId"
    ON "Payments" ("PlanId");

CREATE INDEX IF NOT EXISTS "IX_Payments_CoachSubscriptionId"
    ON "Payments" ("CoachSubscriptionId");

COMMIT;
