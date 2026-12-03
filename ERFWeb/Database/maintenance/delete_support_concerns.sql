-- =====================================================================
--  ERFWeb: delete Contact IMS test concerns (script 033), e.g. after trying the feature.
--  Pick what to delete in the DECLARE block:
--  * target = 'reference': one concern by its reference, e.g. SUP-2026-000012 (reference_no below).
--  * target = 'username':  every concern that account sent (username below).
--  * target = 'all':       every concern.
--  What goes with each concern:
--  * support_concern_replies, support_concern_deliveries                       deleted (they also cascade)
--  * workflow_audit Support.* rows of these concerns (detail ->> 'concernId')  deleted when delete_audit = true
--  Kept: the Rules page setting (Support.ConcernRouting) unless turn_off = true, which deletes that row so
--  Contact IMS is off with no recipients again; its Admin.SettingsChanged audit rows stay. SMS and emails already
--  sent cannot be called back. One Support.ConcernsDeletedByScript event with the counts is added.
--
--  Usage: set the values, then run the whole script (pgAdmin Query Tool, or psql -d erms_db -f ...).
--  Safe to re-run. The result is shown as a NOTICE. NO ROLLBACK: take a pg_dump first for real data.
--  To see what is there first:
--    SELECT c.id, 'SUP-' || to_char(c.created_at AT TIME ZONE 'Asia/Manila', 'YYYY') || '-' || lpad(c.id::text, 6, '0') AS reference,
--           u.username, c.category, c.subject, c.status, c.created_at
--    FROM support_concerns c JOIN users u ON u.id = c.user_id ORDER BY c.id;
-- =====================================================================
DO $$
DECLARE
  target        text    := 'reference';        -- 'reference' | 'username' | 'all'
  reference_no  text    := 'SUP-2026-000001';  -- for target = 'reference'
  username_in   text    := 'CHANGE_ME';        -- for target = 'username'
  delete_audit  boolean := true;               -- also delete the Support.* audit rows of these concerns
  turn_off      boolean := false;              -- also delete the Contact IMS setting (off, no recipients)

  concern_ids   bigint[];
  reply_count   bigint;
  sent_count    bigint;
  audit_count   bigint := 0;
  setting_count bigint := 0;
BEGIN
  IF target = 'reference' THEN
    IF reference_no !~ '^SUP-\d{4}-\d+$' THEN
      RAISE EXCEPTION 'reference_no must look like SUP-2026-000012. Nothing changed.';
    END IF;
    -- The reference is the row id under the year it was sent; the id alone identifies it.
    SELECT array_agg(id) INTO concern_ids
    FROM support_concerns WHERE id = substring(reference_no FROM '^SUP-\d{4}-(\d+)$')::bigint;
  ELSIF target = 'username' THEN
    IF NOT EXISTS (SELECT 1 FROM users WHERE username = username_in) THEN
      RAISE EXCEPTION 'No user with username "%". Nothing changed.', username_in;
    END IF;
    SELECT array_agg(c.id) INTO concern_ids
    FROM support_concerns c JOIN users u ON u.id = c.user_id WHERE u.username = username_in;
  ELSIF target = 'all' THEN
    SELECT array_agg(id) INTO concern_ids FROM support_concerns;
  ELSE
    RAISE EXCEPTION 'target must be reference, username or all. Nothing changed.';
  END IF;

  concern_ids := coalesce(concern_ids, '{}');

  DELETE FROM support_concern_replies WHERE concern_id = ANY (concern_ids);
  GET DIAGNOSTICS reply_count = ROW_COUNT;
  DELETE FROM support_concern_deliveries WHERE concern_id = ANY (concern_ids);
  GET DIAGNOSTICS sent_count = ROW_COUNT;
  DELETE FROM support_concerns WHERE id = ANY (concern_ids);

  IF delete_audit AND cardinality(concern_ids) > 0 THEN
    -- Script 021 makes workflow_audit append-only; this maintenance script deletes audit rows on purpose.
    PERFORM set_config('erfweb.allow_audit_purge', 'on', true);
    DELETE FROM workflow_audit
    WHERE event LIKE 'Support.%'
      AND event <> 'Support.ConcernsDeletedByScript'
      AND (detail ->> 'concernId')::bigint = ANY (concern_ids);
    GET DIAGNOSTICS audit_count = ROW_COUNT;
  END IF;

  IF turn_off THEN
    DELETE FROM app_settings WHERE key = 'Support.ConcernRouting';
    GET DIAGNOSTICS setting_count = ROW_COUNT;
  END IF;

  IF cardinality(concern_ids) > 0 OR setting_count > 0 THEN
    INSERT INTO workflow_audit (event, actor_user_id, detail)
    VALUES ('Support.ConcernsDeletedByScript', NULL,
            jsonb_build_object('target', target, 'concerns', cardinality(concern_ids), 'replies', reply_count,
                               'messagesSent', sent_count, 'auditRows', audit_count, 'settingRemoved', setting_count > 0,
                               'script', 'maintenance/delete_support_concerns'));
  END IF;

  RAISE NOTICE 'Concerns deleted = % (replies %, sent messages %), audit rows deleted = %, Contact IMS setting removed = %.',
    cardinality(concern_ids), reply_count, sent_count, audit_count, setting_count > 0;
END $$;
