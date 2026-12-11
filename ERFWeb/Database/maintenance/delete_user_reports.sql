-- =====================================================================
--  ERFWeb: delete the expense reports of ONE employee (expense_reports.employee_user_id), with everything tied
--  to them, e.g. after testing with that account. The account itself, its roles, scope, rates, password and
--  lockout are not touched (unlock_user.sql does those).
--  username is matched exactly first, else ignoring case (stops if that matches more than one account).
--  Optional filters in the DECLARE block (all must match):
--  * statuses:    empty = any status; else a list of New, ForApproval, Returned, Approved, Rejected
--  * period_from / period_to: reports whose period (date_from to date_to) overlaps these dates; NULL = no limit.
--    A report without period dates is left out once a period is set.
--  dry_run = true (default) only shows the counts as a NOTICE and changes nothing. Set it to false to delete.
--
--  What goes with each report (same tables as reset_reports.sql and delete_department_reports.sql):
--  * expense_lines -> expense_meal_items, expense_transport_items (fare legs)   deleted
--  * verification_requests, receipt_attachments (receipts and documents)       deleted
--  * approval_steps, finance_tracking, cash_advance_lines                       deleted
--  * reminder_deliveries, email_deliveries, sms_deliveries of these reports     deleted
--  * workflow_audit rows with these report_ids                                  deleted
--  Kept: other people's reports (Work With tags naming this user stay), record_history, ERF numbers already used
--  (reference_series is not reset), cost centers and budgets (their spent amounts drop, since they are counted
--  from reports), Contact IMS concerns that named a report (their report link becomes empty). One
--  Reports.DeletedByUserScript event with the counts is added when something is deleted.
--
--  Usage: set the values, run the whole script (pgAdmin Query Tool, or psql -d erms_db -f ...) with
--  dry_run = true, check the counts, take a pg_dump, then run again with dry_run = false. Safe to re-run.
--  NO ROLLBACK: deleted reports come back only from the backup.
--  To see the employee's reports first (replace the username):
--    SELECT r.reference_no, r.status, r.date_from, r.date_to
--    FROM expense_reports r JOIN users u ON u.id = r.employee_user_id
--    WHERE lower(u.username) = lower('CHANGE_ME') ORDER BY r.status, r.date_from;
-- =====================================================================
DO $$
DECLARE
  target_username text    := 'CHANGE_ME';  -- username as on the Users page
  statuses        text[]  := '{}';         -- '{}' = any; e.g. '{New,Returned}'
  period_from     date    := NULL;         -- e.g. '2026-11-01'
  period_to       date    := NULL;         -- e.g. '2026-11-30'
  dry_run         boolean := true;         -- true: counts only; false: delete

  target_user_id  bigint;
  target_name     text;
  target_matches  bigint;
  report_ids      uuid[];
  by_status       text;
  line_count      bigint;
  file_count      bigint;
BEGIN
  SELECT count(*), min(id), min(username) INTO target_matches, target_user_id, target_name
  FROM users WHERE username = target_username;
  IF target_matches = 0 THEN
    SELECT count(*), min(id), min(username) INTO target_matches, target_user_id, target_name
    FROM users WHERE lower(username) = lower(target_username);
  END IF;
  IF target_matches = 0 THEN
    RAISE EXCEPTION 'No user with username "%". Nothing changed.', target_username;
  ELSIF target_matches > 1 THEN
    RAISE EXCEPTION 'More than one user matches "%" ignoring case; type the username exactly. Nothing changed.', target_username;
  END IF;

  IF EXISTS (SELECT 1 FROM unnest(statuses) s
             WHERE s NOT IN ('New', 'ForApproval', 'Returned', 'Approved', 'Rejected')) THEN
    RAISE EXCEPTION 'statuses may only hold New, ForApproval, Returned, Approved, Rejected. Nothing changed.';
  END IF;
  IF period_from IS NOT NULL AND period_to IS NOT NULL AND period_from > period_to THEN
    RAISE EXCEPTION 'period_from is after period_to. Nothing changed.';
  END IF;

  SELECT coalesce(array_agg(r.id), '{}') INTO report_ids
  FROM expense_reports r
  WHERE r.employee_user_id = target_user_id
    AND (cardinality(statuses) = 0 OR r.status = ANY (statuses))
    AND (period_from IS NULL OR r.date_to >= period_from)
    AND (period_to IS NULL OR r.date_from <= period_to);

  SELECT count(*) INTO line_count FROM expense_lines WHERE report_id = ANY (report_ids);
  SELECT count(*) INTO file_count FROM receipt_attachments WHERE report_id = ANY (report_ids);
  SELECT string_agg(status || ' ' || n, ', ' ORDER BY status) INTO by_status
  FROM (SELECT status, count(*) AS n FROM expense_reports WHERE id = ANY (report_ids) GROUP BY status) s;

  IF dry_run OR cardinality(report_ids) = 0 THEN
    RAISE NOTICE 'User %: % report(s) match (%), lines %, attachments %. %',
      target_name, cardinality(report_ids), coalesce(by_status, 'none'), line_count, file_count,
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
  VALUES ('Reports.DeletedByUserScript', NULL,
          jsonb_build_object('userId', target_user_id,
                             'statuses', to_jsonb(statuses), 'periodFrom', period_from, 'periodTo', period_to,
                             'reportsDeleted', cardinality(report_ids), 'linesDeleted', line_count,
                             'attachmentsDeleted', file_count,
                             'script', 'maintenance/delete_user_reports'));

  RAISE NOTICE 'User %: % report(s) deleted (%), lines %, attachments %.',
    target_name, cardinality(report_ids), by_status, line_count, file_count;
END $$;

-- Check afterwards (replace the username; 0 when no filters were set):
-- SELECT count(*) FROM expense_reports r JOIN users u ON u.id = r.employee_user_id
-- WHERE lower(u.username) = lower('CHANGE_ME');
