-- =====================================================================
--  ERFWeb — VISMIN reports (038_expense_report_vismin.sql)
--  expense_reports.is_vismin: the employee marked the report as VISMIN in Report details. When such a report is
--  fully approved, the accounts on Rules -> Notifications and sign-in -> VISMIN copy get a copy by SMS and email
--  (R47 attached). A copy only: the approval route does not change. False for every existing report.
--  Idempotent: safe to re-run. Run after 001..037, BEFORE deploying the API that needs it.
-- =====================================================================
BEGIN;

ALTER TABLE expense_reports ADD COLUMN IF NOT EXISTS is_vismin boolean NOT NULL DEFAULT false;

INSERT INTO schema_versions (version, name) VALUES (38, '038_expense_report_vismin')
ON CONFLICT (version) DO NOTHING;

COMMIT;

-- =====================================================================
--  Rollback (manual; deploy the API without this change first).
--  BEGIN;
--  ALTER TABLE expense_reports DROP COLUMN IF EXISTS is_vismin;
--  DELETE FROM app_settings WHERE key = 'Notifications.VisminCopy';
--  DELETE FROM schema_versions WHERE version = 38;
--  COMMIT;
-- =====================================================================
