-- =====================================================================
--  ERFWeb — named-people scope for one department (036_scope_named_department.sql)
--  A Named people (Individual) scope assignment may name a department: it then signs only for
--  reports charged to that department (for an employee who files for more than one). Without a
--  department it works as before. Department and Exclusion assignments still need a department.
--  Loosens ck_scope_department only; no rows change.
--  Idempotent: safe to re-run. Run after 001..035, BEFORE deploying the API that needs it.
-- =====================================================================
BEGIN;

ALTER TABLE scope_assignments DROP CONSTRAINT IF EXISTS ck_scope_department;
ALTER TABLE scope_assignments ADD CONSTRAINT ck_scope_department
  CHECK (assignment_type = 'Individual' OR department_id IS NOT NULL);

INSERT INTO schema_versions (version, name) VALUES (36, '036_scope_named_department')
ON CONFLICT (version) DO NOTHING;

COMMIT;

-- =====================================================================
--  Rollback (manual; deploy the API without this change first, and clear the department of every
--  Named people row: UPDATE scope_assignments SET department_id = NULL WHERE assignment_type = 'Individual';).
--  BEGIN;
--  ALTER TABLE scope_assignments DROP CONSTRAINT IF EXISTS ck_scope_department;
--  ALTER TABLE scope_assignments ADD CONSTRAINT ck_scope_department
--    CHECK ((assignment_type = 'Individual') = (department_id IS NULL));
--  DELETE FROM schema_versions WHERE version = 36;
--  COMMIT;
-- =====================================================================
