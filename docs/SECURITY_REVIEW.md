# Security architecture and threat model

Scope is the Windows x64 desktop build. Assume a trusted Windows account and installation folder. File permissions on a shared computer matter. The owner of the running process has access to decrypted content. A different project name separates search results, it does not authenticate another person.

| Boundary | Threat | Implemented control | Remaining work |
| --- | --- | --- | --- |
| Microphone and commands | Misheard instruction or someone else speaking | Mic starts off, explicit listening controls, send review and stop | Verify speaker leakage, false wakes, confirmation and cancellation with real devices. A wake phrase is not a credential. |
| Prompt and attachments | Text inducing an unwanted action | User commands route separately. Generated text has no command dispatcher. Limit context, clear drafts on provider/project changes | Treat answers as untrusted. Do not paste a returned shell instruction without understanding it. |
| Skills and tools | Imported code or extra permissions | Validate declarative workflows, enable explicitly, restrict actions. MCP uses the bundled read-only child on standard I/O | Recheck every new capability. No untrusted plugin sandbox or arbitrary host support. |
| Local inference | Other local clients or server replacement | Loopback, process-specific authorization for the managed server, request cancellation | Keep runtime binaries in a private directory. Same-user processes are outside this boundary. User-managed Ollama has its own security policy. |
| Optional network | Accidental prompt disclosure | Explicit provider choice, fixed endpoints, no automatic cloud fallback | OpenAI receives submitted prompts when selected. Review provider retention. Sites and downloads expose request metadata. |
| History | Tampering, leaked files or cross-project recall | DPAPI, SQLite bound parameters, atomic upgrades, project scoping and explicit Save | Metadata and exports have different exposure. See [storage](DATABASE_ARCHITECTURE.md). Test corrupt media and low disk space. |
| Supply chain | Substituted downloads or overwrite | Pinned model assets and SHA-256 checks on download, isolated installer extraction and refusal to replace existing installations | No publisher signature. Hashes served with a file do not independently prove the publisher’s identity. Review upstream licenses, binaries and build provenance before promotion. |

## Operational controls

Use a standard account, restrict write access and keep the Windows and VC++ runtimes patched. Avoid cloud-synced or shared install directories. Never commit profile, journal, clips, memory exports, credentials or personal diagnostic logs. If credentials may have leaked, revoke them with the provider and replace them in Models. Erasure from the live app does not erase independent backups, previous Git history or provider records.

Self-tests exercise invalid inputs, protected profile failure, scoped memory, disabled access, missing credentials, message isolation, transaction rollback, tool calls and cancellation. These checks are regression coverage. Independent security review and publisher signing remain open. For a security incident stop the app, isolate the affected copy, preserve sanitized version details and report privately to the maintainer without publishing personal data.
