-- =====================================================================
--  ERFWeb: create three test accounts that approve each other's work, for trying a workflow end to end.
--  * test.employee  Employee (base role only)
--  * test.l1        Employee + Signatory Level 1 (Active)
--  * test.l2        Employee + Signatory Level 2 (Active)
--  * Two by-name (Individual) scope assignments: test.l1 is Level 1 and test.l2 is Level 2 for test.employee
--    only. A by-name assignment beats a by-department one, so nobody else's routing changes.
--  * All three are in the department given by department_code, job grade Staff, active, and must choose a
--    new password at first sign-in (as when the Users page creates an account).
--  * skip_cooling_period = true dates created_at back 30 days, so the registration cooling period does not
--    stop test.employee from filing today.
--  Roles are granted and scope created by the account named admin_username (a System Administrator).
--  One Users.TestUsersCreatedByScript event with the counts is added.
--
--  Password: fill new_password_hash with a PBKDF2 hash ({iterations}.{saltB64}.{hashB64}). Get one from an
--    account whose password you know:
--      SELECT password_hash FROM users WHERE username = '<account whose password you know>';
--    Never put a plain password or a hash in this file in git (the repository is public).
--
--  Usage: set the values in the DECLARE block, then run the whole script
--  (pgAdmin Query Tool, or psql -d erms_db -f ...). Safe to re-run: existing accounts, roles and scope are
--  left as they are (the password of an existing account is not changed). The result is shown as a NOTICE.
--  Rollback (only before any report was filed by these accounts; otherwise delete their reports first with
--    unlock_user.sql delete_reports = true):
--    DELETE FROM scope_assignments WHERE holder_user_id IN (SELECT id FROM users WHERE username IN ('test.l1','test.l2'));
--    DELETE FROM user_roles   WHERE user_id IN (SELECT id FROM users WHERE username IN ('test.employee','test.l1','test.l2'));
--    DELETE FROM login_security WHERE username IN ('test.employee','test.l1','test.l2');
--    DELETE FROM users WHERE username IN ('test.employee','test.l1','test.l2');
-- =====================================================================
DO $$
DECLARE
  new_password_hash   text    := '';       -- required: PBKDF2 hash (see the header)
  department_code     text    := 'IMS';    -- departments.code the three accounts belong to
  admin_username      text    := 'admin';  -- System Administrator recorded as granting the roles and scope
  skip_cooling_period boolean := true;

  admin_id      bigint;
  dept_id       bigint;
  employee_id   bigint;
  l1_id         bigint;
  l2_id         bigint;
  users_added   int := 0;
  roles_added   int := 0;
  scopes_added  int := 0;
  n             int;
  scope_id      bigint;
  lvl           int;
  holder        bigint;
BEGIN
  IF new_password_hash !~ '^[0-9]+\.[A-Za-z0-9+/=]+\.[A-Za-z0-9+/=]+$' THEN
    RAISE EXCEPTION 'new_password_hash is empty or not a PBKDF2 hash. Nothing changed.';
  END IF;

  SELECT u.id INTO admin_id FROM users u
  WHERE u.username = admin_username
    AND EXISTS (SELECT 1 FROM user_roles r WHERE r.user_id = u.id AND r.role = 'SystemAdministrator' AND r.status = 'Active');
  IF admin_id IS NULL THEN
    RAISE EXCEPTION '"%" is not an active System Administrator. Nothing changed.', admin_username;
  END IF;

  SELECT id INTO dept_id FROM departments WHERE code = department_code AND is_active;
  IF dept_id IS NULL THEN
    RAISE EXCEPTION 'No active department with code "%". Nothing changed.', department_code;
  END IF;

  INSERT INTO users (username, password_hash, full_name, position, job_grade, department_id,
                     is_active, must_change_password, created_at)
  SELECT v.username, new_password_hash, v.full_name, 'Test account', 'Staff', dept_id,
         true, true, CASE WHEN skip_cooling_period THEN now() - interval '30 days' ELSE now() END
  FROM (VALUES ('test.employee', 'Test Employee'),
               ('test.l1',       'Test Signatory L1'),
               ('test.l2',       'Test Signatory L2')) AS v (username, full_name)
  WHERE NOT EXISTS (SELECT 1 FROM users u WHERE u.username = v.username);
  GET DIAGNOSTICS users_added = ROW_COUNT;

  SELECT id INTO employee_id FROM users WHERE username = 'test.employee';
  SELECT id INTO l1_id       FROM users WHERE username = 'test.l1';
  SELECT id INTO l2_id       FROM users WHERE username = 'test.l2';

  INSERT INTO user_roles (user_id, role, status, granted_by_user_id, granted_at, note)
  SELECT v.user_id, v.role, 'Active', admin_id, now(), 'Test account (maintenance/create_test_users)'
  FROM (VALUES (l1_id, 'SignatoryLevel1'), (l2_id, 'SignatoryLevel2')) AS v (user_id, role)
  ON CONFLICT (user_id, role) DO UPDATE
    SET status = 'Active', granted_by_user_id = EXCLUDED.granted_by_user_id, granted_at = EXCLUDED.granted_at,
        countersigned_by_user_id = NULL, countersigned_at = NULL, revoked_by_user_id = NULL, revoked_at = NULL,
        is_bootstrap = false, note = EXCLUDED.note
    WHERE user_roles.status <> 'Active';
  GET DIAGNOSTICS roles_added = ROW_COUNT;

  FOR lvl, holder IN SELECT * FROM (VALUES (1, l1_id), (2, l2_id)) AS v (lvl, holder) LOOP
    IF NOT EXISTS (
      SELECT 1 FROM scope_assignments s
      JOIN scope_assignment_members m ON m.scope_assignment_id = s.id
      WHERE s.holder_user_id = holder AND s.signatory_level = lvl AND s.assignment_type = 'Individual'
        AND s.is_active AND (s.effective_to IS NULL OR s.effective_to >= current_date)
        AND m.user_id = employee_id)
    THEN
      INSERT INTO scope_assignments (holder_user_id, signatory_level, assignment_type, department_id,
                                     effective_from, is_active, note, created_by_user_id, created_at)
      VALUES (holder, lvl, 'Individual', NULL, current_date, true,
              'Test account (maintenance/create_test_users)', admin_id, now())
      RETURNING id INTO scope_id;
      INSERT INTO scope_assignment_members (scope_assignment_id, user_id) VALUES (scope_id, employee_id);
      scopes_added := scopes_added + 1;
    END IF;
  END LOOP;

  INSERT INTO workflow_audit (event, actor_user_id, detail)
  VALUES ('Users.TestUsersCreatedByScript', NULL,
          jsonb_build_object('usersAdded', users_added, 'rolesGranted', roles_added, 'scopesAdded', scopes_added,
                             'departmentId', dept_id, 'script', 'maintenance/create_test_users'));

  RAISE NOTICE 'Test accounts: % added, % role(s) granted, % scope assignment(s) added (department %).',
    users_added, roles_added, scopes_added, department_code;
END $$;

-- Check afterwards:
-- SELECT u.username, u.full_name, u.is_active, u.must_change_password,
--        (SELECT string_agg(r.role || ' ' || r.status, ', ') FROM user_roles r WHERE r.user_id = u.id) AS roles,
--        (SELECT string_agg('L' || s.signatory_level || ' for test.employee', ', ')
--           FROM scope_assignments s WHERE s.holder_user_id = u.id AND s.is_active) AS scope
-- FROM users u WHERE u.username IN ('test.employee', 'test.l1', 'test.l2') ORDER BY 1;
