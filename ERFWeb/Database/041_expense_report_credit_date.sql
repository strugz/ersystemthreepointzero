-- =====================================================================
--  ERFWeb — Finance credit schedule (041_expense_report_credit_date.sql)
--  expense_reports.credit_date: the credit day a report was put in when it was fully approved, from Finance's
--  credit schedule (Finance -> Credit schedule, app_settings row 'Finance.CreditSchedule'): approved before the
--  week's cutoff (default Wednesday 12:00) = that week's credit day (default Friday), otherwise the next week's.
--  Null for reports approved before this script, not yet approved, or while the schedule is off.
--  expense_reports.filed_late stays for older reports; new filings no longer set it.
--  Idempotent: safe to re-run. Run after 001..040, BEFORE deploying the API that needs it.
-- =====================================================================
BEGIN;

ALTER TABLE expense_reports ADD COLUMN IF NOT EXISTS credit_date date NULL;

INSERT INTO schema_versions (version, name) VALUES (41, '041_expense_report_credit_date')
ON CONFLICT (version) DO NOTHING;

COMMIT;

-- =====================================================================
--  Rollback (manual; deploy the API without this change first).
--  BEGIN;
--  ALTER TABLE expense_reports DROP COLUMN IF EXISTS credit_date;
--  DELETE FROM app_settings WHERE key = 'Finance.CreditSchedule';
--  DELETE FROM schema_versions WHERE version = 41;
--  COMMIT;
-- =====================================================================
