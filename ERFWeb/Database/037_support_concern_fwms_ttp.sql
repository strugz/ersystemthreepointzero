-- =====================================================================
--  ERFWeb — closed concerns recorded in FWMS (037_support_concern_fwms_ttp.sql)
--  When IMS closes a Contact IMS concern, the API sends it to FWMS, which records it as an IMS Internal
--  Support TTP. support_concerns.fwms_ttp_no keeps the TTP no. FWMS answers ("Recorded as TTP #..." for IMS).
--  The send itself is a support_concern_deliveries row: event closed, channel FWMS, audience Recipients.
--  Adds one nullable column; no rows change.
--  Idempotent: safe to re-run. Run after 001..036, BEFORE deploying the API that needs it.
-- =====================================================================
BEGIN;

ALTER TABLE support_concerns ADD COLUMN IF NOT EXISTS fwms_ttp_no varchar(40) NULL;

INSERT INTO schema_versions (version, name) VALUES (37, '037_support_concern_fwms_ttp')
ON CONFLICT (version) DO NOTHING;

COMMIT;

-- =====================================================================
--  Rollback (manual; deploy the API without this change first).
--  BEGIN;
--  ALTER TABLE support_concerns DROP COLUMN IF EXISTS fwms_ttp_no;
--  DELETE FROM support_concern_deliveries WHERE channel = 'FWMS';
--  DELETE FROM schema_versions WHERE version = 37;
--  COMMIT;
-- =====================================================================
