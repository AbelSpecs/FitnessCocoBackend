-- PyrosFit - Agregar rol IsSupervisor en la tabla Users
-- Idempotente y seguro para PostgreSQL.

ALTER TABLE "Users"
    ADD COLUMN IF NOT EXISTS "IsSupervisor" boolean NOT NULL DEFAULT false;

-- Asignar rol Supervisor al usuario 20 y quitarle el rol Admin
UPDATE "Users"
SET "IsSupervisor" = true,
    "IsAdmin" = false
WHERE "Id" = 20;

