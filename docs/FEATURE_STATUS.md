# Engineering cycle status

06afc9e is the previous tested package. [Test evidence](TESTING_REPORT.md) describes the 3.0.0 desktop candidate. The new cycle starts with the [checkpoint register](MICRO_ENGINEERING_CHECKLISTS.md) and [baseline audit](REDESIGN_AND_SKILL_UPGRADE_LOG.md). Only fresh observations count toward the new cycle. Unverified items remain pending. The dependency order starts with the journal, security and backend.

## Sector 14 · VERIFIED on the development host

1. Framework build, native speech check and 44 PASS lines. Journal proofs run with tests/journal.ps1, which compiles the production sources into an isolated runner.
2. The 45 numbered journal assertions align with the checkpoint IDs. Additional 46–48 cover rollback of an interrupted import, project-only import and refusal to import a file into itself.
3. The saved chat view was rendered, inspected and exercised with an immediate query change from English to সভা and navigation away during a pending search. The fixture passed on both views. No claim of a full screen-reader or display matrix.
4. Scope, malformed schema, gap, orphan, cancelled lookup, unsupported version, duplicate destination and transaction failure cases exercised. SQLite 3.53.4 on this host supports memory-only FTS5. User-selected data stays DPAPI-protected. An in-memory index cannot defend against a process running as the current user.
5. Changes and limits are in [storage](DATABASE_ARCHITECTURE.md). The next dependency is sector 15. See [the audit](REDESIGN_AND_SKILL_UPGRADE_LOG.md).
