# Atomic checkpoint register

Execution order is 14 → 15 → 13 → 07 → 01 → 04 → 02 → 03 → 05 → 06 → 08 → 09 → 10 → 11 → 12 → 16. Each numbered cell is a separate acceptance check. PENDING means the new cycle has no sign-off. It does not discard the earlier [test results](TESTING_REPORT.md). For gate evidence see [feature status](FEATURE_STATUS.md).

## 01 · System, type, audio and motion

| Area | 1 | 2 | 3 | 4 | 5 | Cycle status |
| --- | --- | --- | --- | --- | --- | --- |
| Graphite canvas | 1. Measure canvas tone | 2. Check primary ink | 3. Check muted ink | 4. Separate raised surface | 5. Test dark preference | PENDING |
| Champagne accent | 6. Define OKLCH hue | 7. Convert to sRGB | 8. Verify accent contrast | 9. Validate pressed tint | 10. Check warning distinction | PENDING |
| Daylight surface | 11. Switch to daylight | 12. Repaint inputs | 13. Repaint transcript | 14. Restore on restart | 15. Check inactive text | PENDING |
| Bengali glyphs | 16. Measure vowel signs | 17. Inspect conjuncts | 18. Measure baseline | 19. Check fallback family | 20. Review mixed input | PENDING |
| Numeric telemetry | 21. Use fixed-width digits | 22. Align timestamps | 23. Align latency | 24. Label MiB units | 25. Prevent number clipping | PENDING |
| Keyboard focus | 26. Draw 2px outline | 27. Tab into form | 28. Reverse Tab | 29. Remove on blur | 30. Show selected state independently | PENDING |
| Button feedback | 31. Expose accessible name | 32. Lift on hover | 33. Compress on press | 34. Reset after drag-out | 35. Explain disabled state | PENDING |
| Motion reduction | 36. Persist reduced mode | 37. Stop orbit spin | 38. Retain meter response | 39. Eliminate button tween | 40. Respect OS motion setting | PENDING |
| Optional earcons | 41. Mute by default | 42. Enable cues | 43. Test listen cue | 44. Test error cue | 45. Stop on exit | PENDING |
| Hairline separators | 46. Separate rail | 47. Frame composer | 48. Separate headings | 49. Check 125% scaling | 50. Avoid doubled edges | PENDING |

## 02 · Window and tray

| Area | 1 | 2 | 3 | 4 | 5 | Cycle status |
| --- | --- | --- | --- | --- | --- | --- |
| Native caption | 1. Preserve drag area | 2. Draw title | 3. Expose close | 4. Maximize on double-click | 5. Retain system menu | PENDING |
| Minimize and restore | 6. Minimize to tray | 7. Restore once | 8. Return prior size | 9. Keep active project | 10. Restore caret | PENDING |
| Multi-monitor placement | 11. Clamp to work area | 12. Test negative X | 13. Test monitor removal | 14. Avoid taskbar | 15. Reopen after change | PENDING |
| Scale changes | 16. Run 100% | 17. Run 125% | 18. Run 150% | 19. Run 200% | 20. Switch DPI mid-session | PENDING |
| Tray activation | 21. Open panel | 22. Open quick view | 23. Reach Activity | 24. Toggle wake | 25. Show status tooltip | PENDING |
| Exit behavior | 26. Close to tray | 27. Exit by preference | 28. Cancel workers | 29. Release native surfaces | 30. Remove tray icon | PENDING |
| Single instance | 31. Scope instance name | 32. Forward launch | 33. Handle second talk | 34. Avoid duplicate listener | 35. Handle abandoned owner | PENDING |
| Hotkey registration | 36. Register talk | 37. Register mute | 38. Detect conflict | 39. Keep button fallback | 40. Unregister on exit | PENDING |

## 03 · Navigation and palette

| Area | 1 | 2 | 3 | 4 | 5 | Cycle status |
| --- | --- | --- | --- | --- | --- | --- |
| Expanded rail | 1. 248px default | 2. Draw mark | 3. Group destinations | 4. 36px targets | 5. Separate by 1px | PENDING |
| Compact rail | 6. 64px icon mode | 7. Hide labels | 8. Preserve names | 9. Delay first tooltip | 10. Show active icon | PENDING |
| Drag sizing | 11. Expose drag target | 12. Clamp minimum | 13. Clamp maximum | 14. Double-click reset | 15. Snap to compact | PENDING |
| Active item | 16. Highlight selection | 17. Move indicator | 18. Maintain text contrast | 19. Announce page | 20. Avoid unnecessary repaints | PENDING |
| Arrow navigation | 21. Focus one tab stop | 22. Move down | 23. Move up | 24. Jump Home | 25. Jump End | PENDING |
| Command palette | 26. Open Ctrl+K | 27. Filter results | 28. Display shortcut | 29. Execute with Enter | 30. Cancel without losing text | PENDING |
| Direct shortcuts | 31. Toggle Ctrl+B | 32. Switch Ctrl+1 to 8 | 33. Reset Ctrl+N | 34. Talk Ctrl+Shift+V | 35. Preserve paste | PENDING |
| Localized labels | 36. Switch EN to BN | 37. Fit longest title | 38. Translate toggle | 39. Translate tooltips | 40. Restore English | PENDING |
| Persistent selection | 41. Save width | 42. Save collapse | 43. Save last view | 44. Load before paint | 45. Recover invalid width | PENDING |
| Narrow windows | 46. Shrink near 960 | 47. Retain composer | 48. Keep exit accessible | 49. Recover expanded state | 50. Test 1024x680 | PENDING |

## 04 · Acoustic orb

| Area | 1 | 2 | 3 | 4 | 5 | Cycle status |
| --- | --- | --- | --- | --- | --- | --- |
| Voice RMS | 1. Read microphone samples | 2. Compute rolling RMS | 3. Reject silence | 4. Clamp peaks | 5. Reset pause | PENDING |
| Frequency bands | 6. Window the PCM | 7. Separate bass | 8. Separate mid | 9. Separate treble | 10. Test known sine | PENDING |
| Idle and paused | 11. Map ready | 12. Map muted | 13. Freeze paused geometry | 14. Contrast inactive | 15. Prevent fake activity | PENDING |
| Listen and record | 16. Show wake listening | 17. Show recording | 18. Respond to speech | 19. Stop at endpoint | 20. Clear input ring | PENDING |
| Process and think | 21. Enter processing | 22. Show model wait | 23. Distinguish decode | 24. Exit on first token | 25. Cancel promptly | PENDING |
| Tool and approval | 26. Enter tool state | 27. Enter confirmation | 28. Suspend wake | 29. Show deny state | 30. Restore previous phase | PENDING |
| Speech and background | 31. Respond to playback | 32. Fade on silence | 33. Show actual job | 34. Remove on completion | 35. Handle concurrent state | PENDING |
| Error and offline | 36. Show missing model | 37. Show provider error | 38. Expose retry text | 39. Recover on success | 40. Preserve stop | PENDING |
| Edge docking | 41. Drag threshold | 42. Snap left | 43. Snap bottom | 44. Clamp corners | 45. Persist position | PENDING |
| Transparency | 46. Use alpha layer | 47. Avoid square corners | 48. Prevent focus steal | 49. Check pin toggle | 50. Hide and restore | PENDING |

## 05 · Companion

| Area | 1 | 2 | 3 | 4 | 5 | Cycle status |
| --- | --- | --- | --- | --- | --- | --- |
| Quick input | 1. Focus quick editor | 2. Enforce length | 3. Send with Enter | 4. Reject empty input | 5. Clear on context switch | PENDING |
| Partial reply | 6. Display initial text | 7. Append in order | 8. Wrap long response | 9. Limit preview | 10. Preserve full answer | PENDING |
| Voice toggle | 11. Start talk | 12. Show device state | 13. Block double start | 14. Handle no mic | 15. Resume prior mode | PENDING |
| Stop action | 16. Cancel generation | 17. Stop playback | 18. Stop capture | 19. Suppress late tokens | 20. Keep completed history | PENDING |
| Permission surface | 21. Show actor | 22. Show destination | 23. Default to denial | 24. Handle dismissal | 25. Restore listening policy | PENDING |
| Expand action | 26. Open main window | 27. Close quick surface | 28. Preserve turns | 29. Preserve active stream | 30. Avoid second request | PENDING |
| Escape dismissal | 31. Close on Escape | 32. Keep app running | 33. Clear draft on reopen | 34. Check global shortcuts | 35. Handle pending approval | PENDING |
| Focus return | 36. Remember active app | 37. Focus on explicit trigger | 38. Tab through actions | 39. Restore on dismissal | 40. Avoid focus loop | PENDING |
| Monitor bounds | 41. Place below orb | 42. Flip above taskbar | 43. Clamp horizontal | 44. Test secondary screen | 45. Check enlarged text | PENDING |

## 06 · Conversation

| Area | 1 | 2 | 3 | 4 | 5 | Cycle status |
| --- | --- | --- | --- | --- | --- | --- |
| Home starter | 1. Guide missing weights | 2. Expose local readiness | 3. Reach setup | 4. Open saved chats | 5. Show BN starter | PENDING |
| Question mode | 6. Recognize leading ? | 7. Skip command parser | 8. Preserve edited mode | 9. Drop bare question | 10. Test command-shaped text | PENDING |
| Stream order | 11. Render first delta | 12. Join partial text | 13. Check Bengali characters | 14. Handle disconnect | 15. Exclude cancelled turn | PENDING |
| Code rendering | 16. Recognize fences | 17. Use mono type | 18. Preserve tabs | 19. Copy literal code | 20. Never execute | PENDING |
| Diff display | 21. Recognize diff marker | 22. Distinguish additions | 23. Distinguish removal | 24. Keep line order | 25. Offer text fallback | PENDING |
| Attachment preview | 26. Restrict extensions | 27. Check size | 28. Show file name | 29. Remove before send | 30. Block outside local mode | PENDING |
| Tool timeline | 31. Show tool identity | 32. Show requested input | 33. Show approval | 34. Show result | 35. Report failure | PENDING |
| Citations | 36. Associate source | 37. Label excerpt | 38. Exclude invented sources | 39. Keep links inert | 40. Copy source text | PENDING |
| Copy and edit | 41. Copy last answer | 42. Edit last prompt | 43. Select text | 44. Search next | 45. Handle no match | PENDING |
| Conversation reset | 46. Clear turns | 47. Clear visible transcript | 48. Clear pending file | 49. Clear quick preview | 50. Keep saved copies | PENDING |

## 07 · Voice pipeline

| Area | 1 | 2 | 3 | 4 | 5 | Cycle status |
| --- | --- | --- | --- | --- | --- | --- |
| Capture device | 1. Enumerate default | 2. Check permission failure | 3. Open once | 4. Release device | 5. Test device change | PENDING |
| VAD boundary | 6. Load Silero | 7. Detect start | 8. Retain preroll | 9. Hold trailing silence | 10. Cap long input | PENDING |
| Noise and echo | 11. Test fan noise | 12. Test speech leakage | 13. Test keyboard noise | 14. Compare headset | 15. Measure false activation | PENDING |
| Wake gating | 16. Recognize default | 17. Apply custom phrase | 18. Reject invalid vocabulary | 19. Suspend on approval | 20. Resume on consent | PENDING |
| Recognition language | 21. Set auto | 22. Set Bengali | 23. Set English | 24. Warn missing pack | 25. Verify saved choice | PENDING |
| Partial decode | 26. Emit first partial | 27. Replace unstable suffix | 28. Track sequence | 29. Cancel partials | 30. Commit final text once | PENDING |
| Turn endpoint | 31. Measure silence time | 32. Short pause tolerance | 33. Handle empty segment | 34. Reject overflow | 35. Report real timing | PENDING |
| Sentence synthesis | 36. Queue complete clause | 37. Keep abbreviation | 38. Bound queue | 39. Output Bengali WAV | 40. Record first buffer | PENDING |
| Interruption | 41. Interrupt via button | 42. Interrupt via voice | 43. Stop active player | 44. Discard pending audio | 45. Measure deadline | PENDING |
| Follow-up limit | 46. Allow opted-in turn | 47. Cap repeated capture | 48. Stop on refusal | 49. Stop on timeout | 50. Respect mute | PENDING |

## 08 · Home and activity

| Area | 1 | 2 | 3 | 4 | 5 | Cycle status |
| --- | --- | --- | --- | --- | --- | --- |
| Setup shortcut | 1. Show local setup | 2. Hide after install | 3. Enter Models | 4. Return to Home | 5. Recover incomplete install | PENDING |
| Provider status | 6. Display provider | 7. Distinguish unavailable | 8. Show local state | 9. Report failed request | 10. Clear after success | PENDING |
| Task queue | 11. Name active work | 12. Track pending item | 13. Enforce capacity | 14. Cancel queued item | 15. Display terminal outcome | PENDING |
| Cancellation state | 16. Disable duplicate cancel | 17. Acknowledge stop | 18. Restore input | 19. Avoid history write | 20. Clear current job | PENDING |
| Progress units | 21. Report downloaded bytes | 22. Describe hash check | 23. Handle unknown total | 24. Show resume state | 25. Avoid invented percentages | PENDING |
| Microphone state | 26. Display muted | 27. Display listening | 28. Display recording | 29. Reflect device error | 30. Clear idle levels | PENDING |
| Event history | 31. Show latest events | 32. Sort descending | 33. Exclude message body | 34. Bound list | 35. Refresh on entry | PENDING |
| Resource view | 36. Show measured host RAM | 37. Show latency units | 38. Identify model | 39. Avoid fake GPU figures | 40. Handle unavailable data | PENDING |

## 09 · Memory

| Area | 1 | 2 | 3 | 4 | 5 | Cycle status |
| --- | --- | --- | --- | --- | --- | --- |
| Project scope | 1. Scope list | 2. Scope add | 3. Scope edit | 4. Scope recall | 5. Switch without residue | PENDING |
| Opt-in recall | 6. Disable recall | 7. Check local answer context | 8. Exclude hosted context | 9. Re-enable recall | 10. Persist choice | PENDING |
| Add fact | 11. Reject blank | 12. Reject secret | 13. Accept Bengali | 14. Bound fact length | 15. Suppress duplicate | PENDING |
| Edit fact | 16. Select existing fact | 17. Cancel edit | 18. Validate change | 19. Persist change | 20. Clear old context | PENDING |
| Forget selected | 21. Confirm removal | 22. Cancel removal | 23. Remove one | 24. Preserve other projects | 25. Check restart | PENDING |
| Erase all | 26. Warn across scopes | 27. Default deny | 28. Purge facts | 29. Close handles | 30. Check empty state | PENDING |
| Bilingual search | 31. Find exact word | 32. Match related concept | 33. Test mixed language | 34. Ignore common noise | 35. Cap recall | PENDING |
| Source provenance | 36. Show active project | 37. Show source record | 38. Separate inferred text | 39. Trace ranking | 40. Hide off-scope data | PENDING |
| Export | 41. Choose explicit action | 42. Warn plaintext | 43. Exclude key | 44. Open output safely | 45. Test denied write | PENDING |

## 10 · Skills and integrations

| Area | 1 | 2 | 3 | 4 | 5 | Cycle status |
| --- | --- | --- | --- | --- | --- | --- |
| Import validation | 1. Parse JSON | 2. Bound file size | 3. Reject links | 4. Reject unknown steps | 5. Reject traversal | PENDING |
| Version policy | 6. Check name | 7. Check version | 8. Block downgrade | 9. Validate author | 10. Show license | PENDING |
| Capability list | 11. Describe actions | 12. Display steps | 13. Flag sensitive access | 14. Explain local-only | 15. Review removal | PENDING |
| Read-only steps | 16. Read clock | 17. Report storage | 18. Reject process launch | 19. Bound repetitions | 20. Handle failed step | PENDING |
| Tool enablement | 21. Default off | 22. Confirm enable | 23. Record change | 24. Disable immediately | 25. Persist decision | PENDING |
| MCP initialization | 26. Use pinned process | 27. Negotiate protocol | 28. Check request ID | 29. Enforce initialization | 30. Handle unavailable host | PENDING |
| Response envelope | 31. Validate response type | 32. Validate result | 33. Limit output | 34. Handle malformed JSON | 35. Suppress unexpected fields | PENDING |
| Process timeout | 36. Set deadline | 37. Cancel wait | 38. Stop child | 39. Drain stderr | 40. Dispose stream | PENDING |
| Approval revocation | 41. Revoke permission | 42. Reject stale request | 43. Audit denial | 44. Handle second caller | 45. Check restart | PENDING |

## 11 · Computer use

| Area | 1 | 2 | 3 | 4 | 5 | Cycle status |
| --- | --- | --- | --- | --- | --- | --- |
| Question routing | 1. Parse natural question | 2. Check negation | 3. Check quotes | 4. Handle explicit intent | 5. Ignore assistant output | PENDING |
| Command allowlist | 6. Known app match | 7. Known folder match | 8. Reject unknown app | 9. Reject shell text | 10. Check argument quoting | PENDING |
| File selection | 11. Reject UNC | 12. Reject junction parent | 13. Reject oversized file | 14. Verify extension | 15. Use strict UTF-8 | PENDING |
| Document excerpts | 16. Rank local lines | 17. Cap text budget | 18. Mark untrusted | 19. Require local model | 20. Discard on provider change | PENDING |
| Screenshot target | 21. Choose monitor | 22. Check relative bounds | 23. Test negative coordinates | 24. Validate target root | 25. Explain capture | PENDING |
| Draft preview | 26. Preview recipient | 27. Preview body | 28. Edit text | 29. Cancel safely | 30. Avoid background send | PENDING |
| Recipient match | 31. Exact contact | 32. Reject ambiguity | 33. Check target window | 34. Detect changed focus | 35. Reject stale selection | PENDING |
| Send confirmation | 36. Require clear send | 37. Reject negation | 38. Block duplicate | 39. Handle uncertainty | 40. Remove draft | PENDING |
| Power cancellation | 41. Show action | 42. Default decline | 43. Countdown visibility | 44. Cancel from tray | 45. Cancel on exit | PENDING |

## 12 · Settings and onboarding

| Area | 1 | 2 | 3 | 4 | 5 | Cycle status |
| --- | --- | --- | --- | --- | --- | --- |
| First run and language | 1. Show on first use | 2. Offer keyboard path | 3. Choose language | 4. Persist completion | 5. Reopen help | PENDING |
| Appearance and scale | 6. Select palette | 7. Check sizing | 8. Adjust text | 9. Apply motion | 10. Reset preferences | PENDING |
| Microphone and speech | 11. Select locale | 12. Select voice | 13. Save speech rate | 14. Toggle wake | 15. Disable follow-up | PENDING |
| Local packs and providers | 16. Choose provider | 17. Display costs | 18. Install model | 19. Pause download | 20. Repair incomplete pack | PENDING |
| Project and retention | 21. Set project | 22. Confirm save | 23. Explain limits | 24. Delete saved copy | 25. Preserve original backup | PENDING |
| Privacy and exports | 26. Describe retention | 27. Export facts | 28. Warn unencrypted | 29. Revoke credential | 30. Inspect audit | PENDING |
| Skills and permissions | 31. Toggle skill | 32. Show access | 33. Review plan | 34. Disable MCP | 35. Reset permission | PENDING |
| Tray and overlay | 36. Choose close behavior | 37. Pin overlay | 38. Set opacity | 39. Hide orb | 40. Restore via tray | PENDING |
| Keyboard help | 41. List shortcuts | 42. View active binding | 43. Warn conflict | 44. Avoid browser focus | 45. Restore focus | PENDING |
| Backup and diagnostics | 46. Verify backup | 47. Choose restore | 48. Report failure | 49. Show device details | 50. Show latency | PENDING |

## 13 · Backend contracts

| Area | 1 | 2 | 3 | 4 | 5 | Cycle status |
| --- | --- | --- | --- | --- | --- | --- |
| Turn contract | 1. Validate role | 2. Reject null | 3. Bound text | 4. Preserve pairs | 5. Keep UTF-8 | VERIFIED |
| Provider choice | 6. Choose local | 7. Choose external | 8. Reject unknown | 9. Gate cloud | 10. Reject missing key | VERIFIED |
| History bounds | 11. Trim oldest pairs | 12. Exclude unmatched turn | 13. Cap memory | 14. Keep latest | 15. Reset on project change | VERIFIED |
| Streaming parser | 16. Consume data | 17. Handle comments | 18. Deliver Unicode | 19. Check done | 20. Reject malformed packet | VERIFIED |
| Partial failure | 21. Detect truncation | 22. Reject empty stream | 23. Discard partial state | 24. Preserve valid history | 25. Explain failure | VERIFIED |
| UI dispatch pressure | 26. Bound pending work | 27. Coalesce deltas | 28. Keep token order | 29. Drop late token | 30. Avoid UI deadlock | VERIFIED |
| Local host lifecycle | 31. Bind loopback | 32. Authorize request | 33. Wait for model | 34. Reap after idle | 35. Release on exit | VERIFIED |
| Job cancellation | 36. Cancel before worker | 37. Cancel active request | 38. Abort read | 39. Dispose token | 40. Keep next job usable | VERIFIED |
| Circuit breaker | 41. Count transient failures | 42. Open after threshold | 43. Allow cooldown | 44. Reset on success | 45. Separate providers | VERIFIED |
| Cloud isolation | 46. Clear stored context | 47. Obtain consent | 48. No silent reroute | 49. Restrict endpoint | 50. Protect credentials | VERIFIED |

## 14 · Journal and recovery

| Area | 1 | 2 | 3 | 4 | 5 | Cycle status |
| --- | --- | --- | --- | --- | --- | --- |
| WAL | 1. WAL active on local file | 2. Memory-only temporary storage | 3. Lock timeout bounded | 4. Foreign keys enabled | 5. Secure delete enabled | VERIFIED |
| Version | 6. Create v3 schema | 7. Migrate v1 through v2 | 8. Preserve v2 conversations | 9. Reject future schema | 10. Reject missing table or column | VERIFIED |
| Bindings | 11. Bind punctuation literally | 12. Round-trip Bengali UTF-8 | 13. Read empty value | 14. Reject orphan reference | 15. Keep quoted project scoped | VERIFIED |
| Writes | 16. Save a pair | 17. Reject odd length | 18. Reject invalid role sequence | 19. Rollback incomplete save | 20. Reject gaps in sequence | VERIFIED |
| Scope | 21. Exclude another project from list | 22. Reject wrong-project open | 23. Ignore wrong-project delete | 24. Cascade message deletion | 25. Return exact saved assistant text | VERIFIED |
| Search | 26. Create memory FTS5 index | 27. Rank lexical match | 28. Retrieve English concept by Bengali query | 29. Treat operators as data | 30. Keep unsealed title out of main file | VERIFIED |
| Paging | 31. Cap page at 80 | 32. Skip first 80 rows | 33. Apply stable ID tie break | 34. Return no stale results after cancellation | 35. Limit query term count | VERIFIED |
| Events | 36. Log valid code | 37. Reject private event text | 38. Enforce 250-event cap | 39. Limit visible rows to 60 | 40. Confirm project plan uses index | VERIFIED |
| Recovery | 41. Write verified F archive | 42. Restore in separate directory | 43. Open original after restore | 44. Reject reuse of recovery destination | 45. Verify integrity and foreign keys | VERIFIED |

## 15 · Trust boundaries

| Area | 1 | 2 | 3 | 4 | 5 | Cycle status |
| --- | --- | --- | --- | --- | --- | --- |
| DPAPI profile | 1. Protect profile | 2. Read as user | 3. Refuse corruption | 4. Preserve corrupt file | 5. Block overwrite | VERIFIED |
| Credential removal | 6. Clear input | 7. Remove saved key | 8. Reload persisted state | 9. Reject empty token | 10. Avoid logging | VERIFIED |
| Export isolation | 11. Export only facts | 12. Exclude credentials | 13. Exclude prompts | 14. Check permissions warning | 15. Delete test export | VERIFIED |
| Draft clearance | 16. Clear main draft | 17. Clear quick draft | 18. Clear attachment | 19. Clear reply | 20. Forget pending question | VERIFIED |
| Model text boundary | 21. Keep reply inert | 22. Reject tool markup | 23. Do not execute excerpts | 24. Retain question prefix | 25. Check edited prompt | VERIFIED |
| Provider consent | 26. Default denial | 27. Show destination | 28. Show cost risk | 29. Reject missing consent | 30. Prevent fallback | VERIFIED |
| Tool restrictions | 31. Block disabled tools | 32. Reject shell step | 33. Reject traversal | 34. Limit steps | 35. Pin child identity | VERIFIED |
| Input file policy | 36. Restrict roots | 37. Bound bytes | 38. Reject malformed content | 39. Reject reparse paths | 40. Avoid cloud transfer | VERIFIED |
| Audit privacy | 41. Exclude prompt text | 42. Exclude access token | 43. Limit event length | 44. Reject free-form message | 45. Prune history | VERIFIED |

## 16 · Release QA

| Area | 1 | 2 | 3 | 4 | 5 | Cycle status |
| --- | --- | --- | --- | --- | --- | --- |
| Build staging | 1. Compile to stage | 2. Check compiler status | 3. Check architecture | 4. Avoid forced exit | 5. Preserve good binary | PENDING |
| Native ABI | 6. Load ONNX | 7. Load wake model | 8. Load Silero | 9. Check missing assets | 10. Leave mic closed | PENDING |
| UI harness | 11. Render eight pages | 12. Inspect EN | 13. Inspect BN | 14. Check min size | 15. Verify failure state | PENDING |
| Desktop journey | 16. Start overlay | 17. Use local model | 18. Save chat | 19. Restore conversation | 20. Cancel request | PENDING |
| Resource measurements | 21. Measure cold start | 22. Measure warm latency | 23. Check RAM peak | 24. Check VRAM | 25. Record host | PENDING |
| Installer isolation | 26. Verify embedded hash | 27. Choose empty directory | 28. Compare payload | 29. Reject overwrite | 30. Handle failed install | PENDING |
| Integrity manifest | 31. Validate file count | 32. Exclude private files | 33. Match binary digest | 34. Normalize metadata | 35. Check signature status | PENDING |
| Public retrieval | 36. Check remote head | 37. Verify Git tree | 38. Verify LFS bytes | 39. Compare SHA-256 | 40. Check author attribution | PENDING |
