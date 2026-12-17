-- =====================================================================
--  ERFWeb: create ONE test expense report that was filed by an employee and fully approved by Level 1 and
--  Level 2, so it waits in the Finance queue (Finance tracking Pending). Made for the accounts of
--  create_test_users.sql (test.employee, test.l1, test.l2); any other three accounts work too.
--  What it writes, the same rows the app writes when the report is filed and approved:
--  * expense_reports  Reimbursement, status Approved, cycle 1, the next ERF reference no. of this year
--                     (reference_series, as on filing), department_id = the employee's department
--  * expense_lines    two lines on period_from: Parking and Toll (no document rules apply to them)
--  * approval_steps   step 1 Level 1, step 2 Level 2, both Approved (with the approver's signature, if any)
--  * finance_tracking Pending
--  * workflow_audit   ReportFiled (employee), ReportStepApproved (Level 1), ReportApproved (Level 2), plus one
--                     Reports.TestReportCreatedByScript event
--  Times: filed 2 hours ago, Level 1 approved 1 hour ago, Level 2 now.
--  Not done by the script (the app's rules are skipped): routing from scope, filing checks (cooling period,
--  meals, Work With, documents), SMS and email (nothing is sent), automatic verification requests.
--  The approvers are taken as given; they only need an active SignatoryLevel1 / SignatoryLevel2 role.
--
--  Usage: set the values in the DECLARE block, then run the whole script
--  (pgAdmin Query Tool, or psql -d erms_db -f ...). Each run makes one more report. The reference no. is
--  shown as a NOTICE.
--  Rollback: delete the report with delete_user_reports.sql (target_username = the employee,
--    statuses = '{Approved}'), which also removes its audit rows. The reference no. stays used.
-- =====================================================================
DO $$
DECLARE
  employee_username text    := 'test.employee';
  level1_username   text    := 'test.l1';
  level2_username   text    := 'test.l2';
  period_from       date    := current_date - 6;
  period_to         date    := current_date;
  report_purpose    text    := 'Test report (maintenance/create_approved_test_report)';
  parking_amount    numeric := 150.00;
  toll_amount       numeric := 245.00;
  reference_prefix  text    := 'ERF';   -- ReferenceNumbers:Prefix in appsettings.json
  reference_digits  int     := 6;       -- ReferenceNumbers:Digits

  employee_id   bigint;
  employee_dept bigint;
  l1_id         bigint;
  l2_id         bigint;
  v_report_id   uuid := gen_random_uuid();
  v_series_key  text;
  seq           int;
  ref_no        text;
  v_filed_at    timestamptz := now() - interval '2 hours';
  l1_at         timestamptz := now() - interval '1 hour';
  l2_at         timestamptz := now();
BEGIN
  SELECT id, department_id INTO employee_id, employee_dept FROM users WHERE username = employee_username AND is_active;
  IF employee_id IS NULL THEN
    RAISE EXCEPTION 'No active user "%". Nothing changed.', employee_username;
  END IF;

  SELECT u.id INTO l1_id FROM users u
  WHERE u.username = level1_username AND u.is_active
    AND EXISTS (SELECT 1 FROM user_roles r WHERE r.user_id = u.id AND r.role = 'SignatoryLevel1' AND r.status = 'Active');
  IF l1_id IS NULL THEN
    RAISE EXCEPTION '"%" is not an active Signatory Level 1. Nothing changed.', level1_username;
  END IF;

  SELECT u.id INTO l2_id FROM users u
  WHERE u.username = level2_username AND u.is_active
    AND EXISTS (SELECT 1 FROM user_roles r WHERE r.user_id = u.id AND r.role = 'SignatoryLevel2' AND r.status = 'Active');
  IF l2_id IS NULL THEN
    RAISE EXCEPTION '"%" is not an active Signatory Level 2. Nothing changed.', level2_username;
  END IF;

  IF employee_id IN (l1_id, l2_id) THEN
    RAISE EXCEPTION 'An employee cannot approve their own report. Nothing changed.';
  END IF;
  IF period_from IS NULL OR period_to IS NULL OR period_from > period_to THEN
    RAISE EXCEPTION 'Set period_from and period_to (from on or before to). Nothing changed.';
  END IF;

  -- Next reference no., as ReferenceNumberGenerator does on first filing (year in Philippine time).
  v_series_key := upper(trim(reference_prefix)) || '-' || extract(year FROM v_filed_at AT TIME ZONE 'Asia/Manila')::int;
  INSERT INTO reference_series (series_key, next_value, updated_at) VALUES (v_series_key, 1, v_filed_at)
  ON CONFLICT (series_key) DO NOTHING;
  UPDATE reference_series SET next_value = next_value + 1, updated_at = v_filed_at
  WHERE reference_series.series_key = v_series_key
  RETURNING next_value - 1 INTO seq;
  ref_no := v_series_key || '-' || lpad(seq::text, reference_digits, '0');

  INSERT INTO expense_reports (id, reference_no, employee_user_id, report_type, purpose, date_from, date_to, status,
                               current_cycle, filed_at, approved_at, department_id, filed_late, created_at, updated_at)
  VALUES (v_report_id, ref_no, employee_id, 'Reimbursement', report_purpose, period_from, period_to, 'Approved',
          1, v_filed_at, l2_at, employee_dept, false, v_filed_at - interval '1 hour', l2_at);

  INSERT INTO expense_lines (report_id, transaction_date, particulars, invoice_or_no, expense_type, category,
                             amount, vat_amount, total_amount, location, sort_order, created_at, updated_at)
  VALUES (v_report_id, period_from, 'Parking - test', 'TEST-001', 'Local', 'Parking',
          parking_amount, 0, parking_amount, 'Hospital A', 1, v_filed_at - interval '1 hour', v_filed_at - interval '1 hour'),
         (v_report_id, period_from, 'Toll - test', 'TEST-002', 'Local', 'Toll',
          toll_amount, 0, toll_amount, 'Hospital A', 2, v_filed_at - interval '1 hour', v_filed_at - interval '1 hour');

  INSERT INTO approval_steps (report_id, cycle, step_order, signatory_level, approver_user_id, status, acted_at,
                              acted_by_user_id, signature, note)
  VALUES (v_report_id, 1, 1, 1, l1_id, 'Approved', l1_at, l1_id, (SELECT signature FROM users WHERE id = l1_id), NULL);
  INSERT INTO approval_steps (report_id, cycle, step_order, signatory_level, approver_user_id, status, acted_at,
                              acted_by_user_id, signature, note)
  VALUES (v_report_id, 1, 2, 2, l2_id, 'Approved', l2_at, l2_id, (SELECT signature FROM users WHERE id = l2_id), NULL);

  INSERT INTO finance_tracking (report_id, status, created_at, updated_at) VALUES (v_report_id, 'Pending', l2_at, l2_at);

  INSERT INTO workflow_audit (report_id, event, actor_user_id, occurred_at, detail) VALUES
    (v_report_id, 'ReportFiled', employee_id, v_filed_at,
     jsonb_build_object('cycle', 1, 'referenceNo', ref_no, 'refile', false,
                        'approvers', jsonb_build_array(jsonb_build_object('UserId', l1_id, 'Level', 1),
                                                       jsonb_build_object('UserId', l2_id, 'Level', 2)))),
    (v_report_id, 'ReportStepApproved', l1_id, l1_at,
     jsonb_build_object('cycle', 1, 'step', 1, 'level', 1, 'onBehalfOfUserId', NULL, 'delegationId', NULL,
                        'action', 'Approve', 'reason', NULL, 'changes', jsonb_build_object('1', 'Approved'),
                        'reportStatus', 'ForApproval')),
    (v_report_id, 'ReportApproved', l2_id, l2_at,
     jsonb_build_object('cycle', 1, 'step', 2, 'level', 2, 'onBehalfOfUserId', NULL, 'delegationId', NULL,
                        'action', 'Approve', 'reason', NULL, 'changes', jsonb_build_object('2', 'Approved'),
                        'reportStatus', 'Approved')),
    (v_report_id, 'Reports.TestReportCreatedByScript', NULL, l2_at,
     jsonb_build_object('referenceNo', ref_no, 'lines', 2, 'script', 'maintenance/create_approved_test_report'));

  RAISE NOTICE 'Created % for % (total %), approved by % and %; waiting in the Finance queue.',
    ref_no, employee_username, parking_amount + toll_amount, level1_username, level2_username;
END $$;

-- Check afterwards:
-- SELECT r.reference_no, r.status, f.status AS finance, s.step_order, s.signatory_level, u.username, s.status, s.acted_at
-- FROM expense_reports r
-- JOIN finance_tracking f ON f.report_id = r.id
-- JOIN approval_steps s ON s.report_id = r.id
-- JOIN users u ON u.id = s.approver_user_id
-- WHERE r.purpose = 'Test report (maintenance/create_approved_test_report)'
-- ORDER BY r.filed_at DESC, s.step_order;
