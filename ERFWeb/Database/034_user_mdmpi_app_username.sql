-- =====================================================================
--  ERFWeb — MDMPI.App link on accounts (034_user_mdmpi_app_username.sql)
--  users.mdmpi_app_username: the collector's MDMPI.App (Firebase) username, the code MDMPI.App files their
--  Collection activity under (collectorcode in mdmpi_app_db). The System Administrator sets it on the user form;
--  the review page's Field calendar then shows that collector's visits, deposits and CWT pick-ups. Null for
--  everyone until set. One MDMPI.App username links to one account, ignoring case.
--  Idempotent: safe to re-run. Run after 001..033, BEFORE deploying the API that needs it.
-- =====================================================================
BEGIN;

ALTER TABLE users ADD COLUMN IF NOT EXISTS mdmpi_app_username character varying(50);

CREATE UNIQUE INDEX IF NOT EXISTS ix_users_mdmpi_app_username
    ON users (lower(mdmpi_app_username))
    WHERE mdmpi_app_username IS NOT NULL;

INSERT INTO schema_versions (version, name) VALUES (34, '034_user_mdmpi_app_username')
ON CONFLICT (version) DO NOTHING;

COMMIT;

-- =====================================================================
--  Rollback (manual; deploy the API without this change first).
--  BEGIN;
--  DROP INDEX IF EXISTS ix_users_mdmpi_app_username;
--  ALTER TABLE users DROP COLUMN IF EXISTS mdmpi_app_username;
--  DELETE FROM schema_versions WHERE version = 34;
--  COMMIT;
-- =====================================================================
