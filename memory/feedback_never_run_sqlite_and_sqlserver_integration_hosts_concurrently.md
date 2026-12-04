---
name: feedback_never_run_sqlite_and_sqlserver_integration_hosts_concurrently
description: Two integration test hosts (e.g. a SQLite run and a SQL Server run) started at the same time fail random tests with an IOException on tests/Umbraco.Tests.Integration/Views/defaultTemplate.cshtml; run them one after the other
metadata:
  node_type: memory
  type: feedback
  originSessionId: 1d62f47f-f4cd-4020-bc2d-5258c53ab109
  modified: 2026-12-03T10:48:25.562Z
---

Never run two `dotnet test` hosts of `Umbraco.Tests.Integration` at the same time, whatever their database provider. Both write the same physical view file (`tests/Umbraco.Tests.Integration/Views/defaultTemplate.cshtml`) during fixture setup (`TemplateService.CreateAsync` through `ViewHelper.CreateView`), and whichever host loses the race fails with `System.IO.IOException: The process cannot access the file ... because it is being used by another process` in `SetUp`, on tests that have nothing to do with the change (seen 03-12-2026: 2 of 507 on the SQLite run while the SQL Server run of the same filter was going).

**Why:** the failure looks like a regression in whatever fixture happened to lose the race, and the test names give no hint that it is a file lock.

**How to apply:** run SQLite and SQL Server fixture runs sequentially (background one, wait for its notification, then start the next). Running unit tests alongside an integration run is fine. If an integration run shows an `IOException` on `defaultTemplate.cshtml`, check for a second test host before treating it as a regression, then rerun only the failed tests. See also [[project_running_integration_tests_on_sql_server]].
