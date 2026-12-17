# ER System 3.0

This repository holds **ERFWeb** (ERS, Expense Report System): an ASP.NET Core API on PostgreSQL and a Vue 3 SPA.
Setup, configuration, database scripts, features and deployment are in [`ERFWeb/README.md`](ERFWeb/README.md).

The legacy VB.NET WinForms desktop app, its installer and SQL Server scripts, and the `Web/` Manager and Finance
portal were removed on 2026-12-17. Their last state is the git tag `legacy-final`:

```powershell
git switch --detach legacy-final
```

Agent and developer rules are in [`AGENTS.md`](AGENTS.md).
