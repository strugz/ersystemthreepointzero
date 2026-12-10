-- =====================================================================
--  MDMPI.App database — ERFWeb read-only access (mdmpi_app/001_erfweb_reader.sql)
--  Runs on mdmpi_app_db (MDMPI.App's database), NOT on erms_db, as a superuser (postgres). Not a numbered
--  erms_db script and not recorded in schema_versions.
--
--  Creates the login role erfweb_reader that ERFWeb uses (ConnectionStrings:MdmpiApp) to show a collector's
--  Collection activity on the review page's Field calendar. It may read only the columns below: no GPS
--  (latitude, longitude, location*), no remarks, no client contacts, no other table. It can change nothing.
--  Also adds one index per activity table on (collector, date), which the Field calendar searches by.
--
--  The role is created WITHOUT a password. Set one yourself afterwards and put it only in the server's
--  appsettings.json (never in this file or in git):
--      ALTER ROLE erfweb_reader PASSWORD '<a strong password>';
--  If ERFWeb connects from another machine, pg_hba.conf must also allow erfweb_reader to mdmpi_app_db.
--
--  Idempotent: safe to re-run (also after MDMPI.App adds columns; the grants stay column by column).
-- =====================================================================
BEGIN;

DO $$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'erfweb_reader') THEN
        CREATE ROLE erfweb_reader LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE NOINHERIT;
    END IF;
END
$$;

GRANT CONNECT ON DATABASE mdmpi_app_db TO erfweb_reader;
GRANT USAGE ON SCHEMA public TO erfweb_reader;

GRANT SELECT (engagementid, engagementdate, collectorcode, collectorname, activitytype, status,
              purposeofvisit, amountcollected, clientcode)
    ON public.a_tblcollectionengagement TO erfweb_reader;

GRANT SELECT (depositid, depositdate, collectorcode, bankname, totalamount, clientcode)
    ON public.a_tblcollectiondeposit TO erfweb_reader;

GRANT SELECT (activityid, activitydate, collectorcode, activitytype, clientcode)
    ON public.a_tblcollectionactivity TO erfweb_reader;

GRANT SELECT (clientcode, clientname, area)
    ON public.a_tblcollectionclient TO erfweb_reader;

CREATE INDEX IF NOT EXISTS idx_a_tblcollectionengagement_collector_date
    ON public.a_tblcollectionengagement (lower(collectorcode), engagementdate);
CREATE INDEX IF NOT EXISTS idx_a_tblcollectiondeposit_collector_date
    ON public.a_tblcollectiondeposit (lower(collectorcode), depositdate);
CREATE INDEX IF NOT EXISTS idx_a_tblcollectionactivity_collector_date
    ON public.a_tblcollectionactivity (lower(collectorcode), activitydate);

COMMIT;

-- =====================================================================
--  Rollback (manual; remove ConnectionStrings:MdmpiApp from ERFWeb first, so it stops connecting).
--  BEGIN;
--  DROP INDEX IF EXISTS public.idx_a_tblcollectionengagement_collector_date;
--  DROP INDEX IF EXISTS public.idx_a_tblcollectiondeposit_collector_date;
--  DROP INDEX IF EXISTS public.idx_a_tblcollectionactivity_collector_date;
--  REVOKE ALL ON public.a_tblcollectionengagement, public.a_tblcollectiondeposit,
--                public.a_tblcollectionactivity, public.a_tblcollectionclient FROM erfweb_reader;
--  REVOKE USAGE ON SCHEMA public FROM erfweb_reader;
--  REVOKE CONNECT ON DATABASE mdmpi_app_db FROM erfweb_reader;
--  DROP ROLE IF EXISTS erfweb_reader;
--  COMMIT;
-- =====================================================================
