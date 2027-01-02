# Alfred interaction specification

## 3.1.1 desktop decisions

The home view puts the wake switch and speaker configuration next to the first question. The navigation rail uses a focusable current item and shortcut labels. A single keyboard search accepts English and Bengali aliases. Activity samples the two working sets while that view is visible. Model release controls are disabled during work.

Design references include [shadcn sidebar](https://ui.shadcn.com/docs/components/sidebar), [command search](https://ui.shadcn.com/docs/components/command), [Flowbite](https://flowbite.com/docs/components/sidebar/) and [Mobbin](https://mobbin.com/explore/web/ui-elements/search-bar) for navigation and discovery. [Lucide](https://lucide.dev/guide/design/icon-design-guide) informed the icon spacing. [SaaSFrame](https://www.saasframe.io/categories/dashboard), [Uiverse](https://uiverse.io/buttons), [HyperUI](https://www.hyperui.dev/) and [Aceternity](https://ui.aceternity.com/components/cards) provided examples of resource status, buttons, keyboard access and grouping. Alfred draws the controls and emblem locally in WinForms. No web framework, remote font, analytics service or copied design asset is required.

## Evidence and scope

The first integrated build already has six destinations, a native tray, a movable layered window and a streaming conversation. It needs a compact surface that shares state, persistent appearance settings, better discovery and a way to revisit successful work. This is a design decision record. The verification report tracks what actually ships.

- [Nielsen's heuristics](https://www.nngroup.com/articles/ten-usability-heuristics/) motivate visible microphone state, plain recovery paths, reversible choices and recognition through examples.
- [Microsoft navigation](https://learn.microsoft.com/en-us/windows/apps/design/basics/navigation-basics) and [Geist](https://vercel.com/geist/introduction) inform shallow navigation and typography. Keep a narrow, fixed rail, a single content column and a clear primary action.
- [Raycast](https://manual.raycast.com/action-panel), [Notion](https://www.notion.com/help/keyboard-shortcuts) and [Figma](https://help.figma.com/hc/en-us/articles/360040328653-Use-quick-actions) inform shortcut hints and search. Unfamiliar users also need named buttons. [Stripe](https://docs.stripe.com/stripe-apps/design) informs contextual actions.
- [Fluent motion](https://fluent2.microsoft.design/motion), [Apple accessibility](https://developer.apple.com/design/human-interface-guidelines/accessibility) and [WCAG 2.2](https://www.w3.org/TR/WCAG22/) inform motion reduction, readable contrast, focus order and alternatives to color. WCAG is a design reference here. This is not a conformance certification.
- ChatGPT, Gemini, Claude and Copilot informed the voice and tool review in RESEARCH_FINDINGS. No visual assets were copied. Linear, Arc and Material pages could not be verified at the attempted URLs. They are not treated as evidence.

## Component contract

3.1 graphite canvas #181817, rail #0E0F0F, controls #2C2C2A, foreground #F7F3EA, subdued #BFBCB3, champagne action #EDC785 and information sage #BFD3C6. Daylight replaces these with #F9F7F2, #EAE6DD, #DEDAD1, #21201D, #524F49, #7C4911 and #2F5446. Georgia is reserved for the wordmark and English greeting. Consolas distinguishes shortcut hints. Native buttons use vector symbols and a drawn focus outline. State text accompanies motion. Use Nirmala UI for Bengali and English, 10–11 pt body, 14 pt groups, 18 pt titles and 10–16 pt conversation text. Layout uses a 4 px base, 8–16 px internal gaps and roughly 24 px margins. Native controls share a focus path. Buttons are at least 36 px high. No decorative activity, fake loading bars or unimplemented tabs.

Conversation is the home surface. Provide quick prompts, a live level meter, current project, local capability and microphone controls. Keep documents local. Offer settings and onboarding without requiring an account. Keep advanced permissions and credentials away from everyday input. Test keyboard, overflow, 100% and scaled displays separately.

## Orb and overlay contract

Preserve the existing orbiting woven bands. Add a distinct central glyph and state ring. Amplitude must come from actual captured frames or rendered sound buffers. User drag takes priority over click. A click opens a compact input with the latest status and reply. Right click opens actions. Escape hides the compact view. Users may pin, hide, resize, attenuate, reduce animation, or recover the orb from the tray. Default start is manual. No silent OS registration. Primary window close behavior is explicit. Model activity, tool review and voice controls share the same coordinator on both surfaces.
