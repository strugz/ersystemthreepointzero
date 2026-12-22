-- =====================================================================
--  ERFWeb — VISMIN copy recipients (042_expense_report_vismin_recipients.sql)
--  expense_reports.vismin_recipient_user_ids: the accounts the employee picked in Report details to get a copy of a
--  VISMIN report (SMS and email, R47 attached) when it is fully approved. Replaces the common recipient list of the
--  Rules page, which now lists the employees who may send a copy. Empty for every existing report: no copy is sent.
--  Idempotent: safe to re-run. Run after 001..041, BEFORE deploying the API that needs it.
-- =====================================================================
BEGIN;

ALTER TABLE expense_reports ADD COLUMN IF NOT EXISTS vismin_recipient_user_ids bigint[] NOT NULL DEFAULT '{}';

INSERT INTO schema_versions (version, name) VALUES (42, '042_expense_report_vismin_recipients')
ON CONFLICT (version) DO NOTHING;

COMMIT;

-- =====================================================================
--  Rollback (manual; deploy the API without this change first, then set the VISMIN copy again on the Rules page).
--  BEGIN;
--  ALTER TABLE expense_reports DROP COLUMN IF EXISTS vismin_recipient_user_ids;
--  DELETE FROM schema_versions WHERE version = 42;
--  COMMIT;
-- =====================================================================
