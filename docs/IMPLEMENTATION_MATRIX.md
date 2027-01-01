# Integration matrix

Baseline 95acbc6, after the first workspace integration and before the desktop and database extension. These statuses describe the inspected baseline. See TESTING_REPORT for the resulting behavior. Risk combines user impact and integration cost. P0 precedes UX changes.

| Requirement | State | Gap and implementation | Dependencies and risk | Acceptance |
| --- | --- | --- | --- | --- |
| 0–2 Continuity and research | ALREADY IMPLEMENTED | Keep original main as parent and record the design | Git history, low | Reviewed diff, no force push |
| 3 Unified components | IMPLEMENTED BUT NEEDS IMPROVEMENT | Extend Studio factories and spacing to the new surfaces | WinForms, P1 medium | Resize without losing primary actions |
| 4.1–4.2 State and amplitude | PARTIALLY IMPLEMENTED | Preserve renderer, bind progress, approval, input and output | DSP, UI thread, P1 high | Distinct states, meter tied to buffers |
| 4.3 Companion | NOT IMPLEMENTED | Add a small shared controller view | Coordinator, P1 high | Submit, listen, stop, expand and dismiss |
| 4.4–4.6 Position and tray | PARTIALLY IMPLEMENTED | Pin, opacity, snap, hide, reduced motion, close behavior | Layered window, P1 medium | Recover from tray and persist choices |
| 5.1–5.2 Home | PARTIALLY IMPLEMENTED | Make conversation the landing view and add first-run help | Studio, P1 low | Immediate use without login |
| 5.3 Conversation | PARTIALLY IMPLEMENTED | Opt-in persistence, search, copy, edit and retry | Protected store, P1 high | Reopen a scoped conversation, no tool replay |
| 5.4 and 6.1–6.3 Settings | PARTIALLY IMPLEMENTED | Group controls in context and link guided setup | Profile, P1 low | Preferences survive restart |
| 6.4–6.5 Access and languages | PARTIALLY IMPLEMENTED | Keyboard, reduced motion, centralized Bengali labels | Fonts and resources, P1 medium | Switch labels without rebuild, manual screen-reader pass pending |
| 7.1–7.4 Backend | IMPLEMENTED BUT NEEDS IMPROVEMENT | Keep modular monolith, bounded streams, cancellation and background work | LocalHost, high | No unintended provider fallback |
| 8.1–8.4 Data integrity | NOT IMPLEMENTED | Versioned SQLite, constraints, recovery tests | Windows SQLite and DPAPI, P0 high | Rollback invalid transactions, verify migrations |
| 8.5 Retrieval | PARTIALLY IMPLEMENTED | Rank within project, exclude irrelevant text | Profile, P1 medium | Cross-project and opt-out tests |
| 8.6–8.8 Data lifecycle | PARTIALLY IMPLEMENTED | Explicit backup, validation, retention and removal | Database, P0 high | Recover a real conversation into an empty store |
| 9.1–9.3 Identity | ALREADY IMPLEMENTED | Reuse current Windows user and encrypted profile | DPAPI, P0 high | Unreadable profile preserved |
| 9.4–9.7 Input and audit | PARTIALLY IMPLEMENTED | Constrain schemas and redact event records | Consent service, P0 high | Refuse malformed input and omit payloads |
| 10–11 Integrations | PARTIALLY IMPLEMENTED | Keep declarative skills and pinned stdio server | Explicit consent, P1 high | Unknown skills fail closed |
| 12–14 Performance and UI | PARTIALLY IMPLEMENTED | Measure voice, SQLite, model and surface behavior | Benchmark harness, P1 medium | Reproducible test runs |
| 15–18 Evolution | PARTIALLY IMPLEMENTED | Maintain dependency, design and test documents | Low | Fresh developer can build and resume |
| 19–20 Product release | BLOCKED | Verify packaging and track external launch gates | Signing, licensing, user testing, P0 | No claim of commercial clearance without evidence |

Defer cloud databases, remote MCP providers, user-account federation and automatic third-party installs. They add consent, cost, network and maintenance obligations without a demonstrated need for this single-user build. Prioritize protected storage, explicit actions and voice reliability first.
