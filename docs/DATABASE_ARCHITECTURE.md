# Data model and recovery

Alfred is a single-user modular desktop application. SQLite comes from Windows winsqlite3.dll. No remote database, administrator login or migration daemon is needed. The UI manages one project at a time.

- data/profile.v1 holds DPAPI-protected, versioned preferences, credentials, skills and explicit facts. Save writes a protected temporary file before atomic replacement. An unreadable profile is left untouched. Do not copy a Windows-bound profile between accounts.
- data/journal.db stores user-saved conversations and coded events. v1 creates chats(id, scope, created, title) and messages(chat, seq, value). Scope is a digest of the case-sensitive project name, not an authentication barrier. Titles and message bodies are encrypted for the current Windows user. seq ranges from 0 to 15 and determines alternating roles. The composite primary key prevents duplicate positions. A foreign key cascades on deletion. The project and timestamp index supports recent-first pages of 80 titles.
- v2 creates events(id, stamp, kind). Only compact event codes are written, capped at 250. IDs, timestamps, sizes, project digests and event categories remain observable. DPAPI does not protect data against processes running as the same user.
- Each connection enables foreign keys, secure deletion, memory temp tables, a bounded busy timeout and disabled trusted schema. Statements bind values. Version transitions use BEGIN IMMEDIATE with a quick check and foreign-key validation. Unknown future versions and failed writes leave prior state intact. No automatic down-migration.
- Conversation turns remain in RAM until Saved chats → Save chat. The command transcript is not saved as model history. Previous exchanges roll out of the eight-pair context. A snapshot deliberately stores only the latest complete model pairs, including any included text extracts. Open provides context but never replays commands. Search checks decrypted titles on the current page. Retrieval matches terms within a project and returns up to four facts. No semantic-vector or full-document claim.
- Settings and facts are separate from the journal. Notes, timer settings, screenshots and deliberately exported JSON remain ordinary local files. A snapshot is not an export of those files. Use the Memory export button only when you want a readable copy. Protect the whole install directory.

## Recovery

The explicit Back up journal action uses SQLite VACUUM INTO under F:\AI-Workspace\Backups\Alfred. No automatic schedule. A new file is checked for integrity and foreign-key consistency. The action fails if F is unavailable. Backups are retained until deliberately removed. Do not delete them because a live record was deleted.

Recover chats accepts a matching local archive from that folder. It validates a separate recovered database, then imports the active project's conversations as new snapshots. Existing data stays untouched. Choose the same Windows user and project name. Repeated imports can create duplicate conversations. Each snapshot is atomic but a multi-chat import interrupted during writes may be partly completed. A recovery copy remains under the backup root. Never accept untrusted SQLite archives. Keep enough free space for both copies.

Automated checks cover v1 to v2 migration with existing Unicode records, unsupported newer versions, insert rollback, referential constraints, a real snapshot and reopening its recovery copy. No enterprise concurrency or large-scale indexing benchmark has been performed.
