-- =====================================================================
--  ERFWeb: delete the expense reports of ONE department, with everything tied to them, e.g. after testing
--  with that department. Other departments are not touched.
--  Which reports belong to the department (the report's department):
--  * filed reports: the department saved at filing (expense_reports.department_id, the one Budgets counts)
--  * drafts:        the department picked on the report (charged_department_id), else the employee's main
--                   department (users.department_id)
--  Optional filters in the DECLARE block (all must match):
--  * statuses:    empty = any status; else a list of New, ForApproval, Returned, Approved, Rejected
--  * period_from / period_to: reports whose period (date_from to date_to) overlaps these dates; NULL = no limit.
--    A report without period dates is left out once a period is set.
--  dry_run = true (default) only shows the counts as a NOTICE and changes nothing. Set it to false to delete.
--
--  What goes with each report (same tables as reset_reports.sql and unlock_user.sql delete_reports):
--  * expense_lines -> expense_meal_items, expense_transport_items (fare legs)   deleted
--  * verification_requests, receipt_attachments (receipts and documents)       deleted
--  * approval_steps, finance_tracking, cash_advance_lines                       deleted
--  * reminder_deliveries, email_deliveries, sms_deliveries of these reports     deleted
--  * workflow_audit rows with these report_ids                                  deleted
--  Kept: other departments' reports, record_history, ERF numbers already used (reference_series is not reset),
--  cost centers and budgets (their spent amounts drop, since they are counted from reports), Contact IMS
--  concerns that named a report (their report link becomes empty). One Reports.DeletedByDepartmentScript event
--  with the counts is added when something is deleted.
--
--  Usage: set the values, run the whole script (pgAdmin Query Tool, or psql -d erms_db -f ...) with
--  dry_run = true, check the counts, take a pg_dump, then run again with dry_run = false. Safe to re-run.
--  NO ROLLBACK: deleted reports come back only from the backup.
--  To see the department's reports first (replace IMS):
--    SELECT r.reference_no, r.status, r.date_from, r.date_to, u.username
--    FROM expense_reports r JOIN users u ON u.id = r.employee_user_id
--    JOIN departments d ON d.id = coalesce(r.department_id, r.charged_department_id, u.department_id)
--    WHERE lower(d.code) = lower('IMS') ORDER BY r.status, r.date_from;
-- =====================================================================
DO $$
DECLARE
  department_code text    := 'CHANGE_ME';  -- departments.code as on Master data, e.g. IMS
  statuses        text[]  := '{}';         -- '{}' = any; e.g. '{New,Returned}'
  period_from     date    := NULL;         -- e.g. '2026-11-01'
  period_to       date    := NULL;         -- e.g. '2026-11-30'
  dry_run         boolean := true;         -- true: counts only; false: delete

  dept_id       bigint;
  dept_code     text;
  dept_matches  bigint;
  report_ids    uuid[];
  by_status     text;
  line_count    bigint;
  file_count    bigint;
BEGIN
  SELECT count(*), min(id), min(code) INTO dept_matches, dept_id, dept_code
  FROM departments WHERE lower(code) = lower(department_code);
  IF dept_matches = 0 THEN
    RAISE EXCEPTION 'No department with code "%". Nothing changed.', department_code;
  ELSIF dept_matches > 1 THEN
    RAISE EXCEPTION 'More than one department has code "%". Nothing changed.', department_code;
  END IF;

  IF EXISTS (SELECT 1 FROM unnest(statuses) s
             WHERE s NOT IN ('New', 'ForApproval', 'Returned', 'Approved', 'Rejected')) THEN
    RAISE EXCEPTION 'statuses may only hold New, ForApproval, Returned, Approved, Rejected. Nothing changed.';
  END IF;
  IF period_from IS NOT NULL AND period_to IS NOT NULL AND period_from > period_to THEN
    RAISE EXCEPTION 'period_from is after period_to. Nothing changed.';
  END IF;

  SELECT coalesce(array_agg(r.id), '{}') INTO report_ids
  FROM expense_reports r JOIN users u ON u.id = r.employee_user_id
  WHERE coalesce(r.department_id, r.charged_department_id, u.department_id) = dept_id
    AND (cardinality(statuses) = 0 OR r.status = ANY (statuses))
    AND (period_from IS NULL OR r.date_to >= period_from)
    AND (period_to IS NULL OR r.date_from <= period_to);

  SELECT count(*) INTO line_count FROM expense_lines WHERE report_id = ANY (report_ids);
  SELECT count(*) INTO file_count FROM receipt_attachments WHERE report_id = ANY (report_ids);
  SELECT string_agg(status || ' ' || n, ', ' ORDER BY status) INTO by_status
  FROM (SELECT status, count(*) AS n FROM expense_reports WHERE id = ANY (report_ids) GROUP BY status) s;

  IF dry_run OR cardinality(report_ids) = 0 THEN
    RAISE NOTICE 'Department %: % report(s) match (%), lines %, attachments %. %',
      dept_code, cardinality(report_ids), coalesce(by_status, 'none'), line_count, file_count,
      CASE WHEN dry_run THEN 'Preview only, nothing deleted: set dry_run = false to delete.' ELSE 'Nothing to delete.' END;
    RETURN;
  END IF;

  -- Script 021 makes workflow_audit append-only; the reports' own audit rows are deleted on purpose.
  PERFORM set_config('erfweb.allow_audit_purge', 'on', true);

  DELETE FROM verification_requests WHERE report_id = ANY (report_ids);
  DELETE FROM expense_meal_items
    WHERE expense_line_id IN (SELECT id FROM expense_lines WHERE report_id = ANY (report_ids));
  DELETE FROM expense_transport_items
    WHERE expense_line_id IN (SELECT id FROM expense_lines WHERE report_id = ANY (report_ids));
  DELETE FROM expense_lines        WHERE report_id = ANY (report_ids);
  DELETE FROM receipt_attachments  WHERE report_id = ANY (report_ids);
  DELETE FROM reminder_deliveries  WHERE report_id = ANY (report_ids);
  DELETE FROM email_deliveries     WHERE report_id = ANY (report_ids);
  DELETE FROM sms_deliveries       WHERE report_id = ANY (report_ids);
  DELETE FROM cash_advance_lines   WHERE report_id = ANY (report_ids);
  DELETE FROM finance_tracking     WHERE report_id = ANY (report_ids);
  DELETE FROM approval_steps       WHERE report_id = ANY (report_ids);
  DELETE FROM workflow_audit       WHERE report_id = ANY (report_ids);
  DELETE FROM expense_reports      WHERE id = ANY (report_ids);

  INSERT INTO workflow_audit (event, actor_user_id, detail)
  VALUES ('Reports.DeletedByDepartmentScript', NULL,
          jsonb_build_object('departmentId', dept_id, 'departmentCode', dept_code,
                             'statuses', to_jsonb(statuses), 'periodFrom', period_from, 'periodTo', period_to,
                             'reportsDeleted', cardinality(report_ids), 'linesDeleted', line_count,
                             'attachmentsDeleted', file_count,
                             'script', 'maintenance/delete_department_reports'));

  RAISE NOTICE 'Department %: % report(s) deleted (%), lines %, attachments %.',
    dept_code, cardinality(report_ids), by_status, line_count, file_count;
END $$;

-- Check afterwards (replace IMS; 0 when no filters were set):
-- SELECT count(*) FROM expense_reports r JOIN users u ON u.id = r.employee_user_id
-- JOIN departments d ON d.id = coalesce(r.department_id, r.charged_department_id, u.department_id)
-- WHERE lower(d.code) = lower('IMS');
