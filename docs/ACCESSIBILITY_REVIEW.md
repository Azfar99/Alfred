# Interaction and accessibility review

Home supports text without a microphone. The toolbar and setup choices have text labels. Navigation uses native buttons and controls. The orb has a tray alternative. Status text accompanies color and audio. Users can reduce motion, change chat size, hide or resize the orb and adjust opacity. Windows accessibility APIs and screen readers still require hands-on verification.

| Interaction | Implemented route | Coverage |
| --- | --- | --- |
| Ask and stop | Enter, Send, Escape, Stop | Bengali input and working-state button checks, live model cancellation via the coordinator |
| Move around | Ctrl+1 through Ctrl+8, sidebar, keyboard focus | Eight offscreen renders plus minimum conversation size, no full keyboard-only audit |
| Recover context | Ctrl+F in transcript, Saved chats, edit last, copy reply | History/edit test with a command-shaped question. Native clipboard and search dialogs need user testing. |
| Voice alternatives | Talk, Ctrl+Alt+A, enable wake, Ctrl+Alt+M, tray | Microphone-off startup and synthetic clips. Hotkey conflict reporting needs a device pass. |
| Language | Desktop interface choice and Voice recognition language | Navigation switches between English and বাংলা during desktop test. Translation is partial. |

## Manual acceptance script

1. Without a mouse navigate from first-run guide to a local command, setup, chat, memory deletion and exit. Ensure no focus trap, invisible focus or unintended activation.
2. Use Narrator to check name, role, state and focus at prompts, errors and confirmations. Test cancellation and keyboard return from dialogs. Streamed answers must remain readable without repeated announcements.
3. Repeat at 100%, 125%, 150% and 200% scaling with monitors of different scale factors. Check scrolling, high-contrast themes and Bengali glyphs. The current fixed-pixel forms and dark palette need explicit checks.
4. Test reduced motion while listening and speaking. Confirm intelligible state text, a recoverable tray icon and predictable compact-view placement.

A passing automated run covers only the checks in the table. No claim of WCAG or platform conformance.
