# Desktop design

WinForms stays in the foreground process. A single UI thread owns the orb, consent and task state. Bounded jobs run away from it. The app coordinates one microphone, one active answer and at most one managed inference child. Interrupting a turn invalidates pending output and cancels playback. Audio goes to the existing VAD, wake recognizer and offline Whisper path. Typed input bypasses capture.

The command gate receives user input exclusively. It distinguishes questions from explicit actions. A language model only emits text. A workflow is a finite list of reviewed operations. A broker can discover and call a separate packaged read-only MCP process. No external script, arbitrary URL, process name or command line is accepted from a generated answer.

The local chat engine starts on demand with a private loopback endpoint. Conversation context has a bounded window. Long-term memory is explicit and scoped by project, stored with user-bound Windows protection. Conversation history is transient unless the user explicitly saves a snapshot to the protected journal. Network providers require an explicit selection. Data is never silently retried against a cloud model. No analytics.

Delivery order is a buildable native baseline, storage and permissions, a model stream, speech interruption, a visible control surface, safe composition and integration, then real-device verification and distribution. See TESTING_REPORT and SECURITY_REVIEW for limits.
