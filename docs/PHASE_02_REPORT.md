# Phase 2 UI rebuild report

- **Status:** IMPLEMENTED IN SOURCE / UNVERIFIED.
- **Reason:** Previous WPF patch series produced inconsistent styling, nonfunctional tabs and unreadable Light theme.
- **Approach:** Rebuilt WPF UI shell in independent small solution without external UI libraries or copying Chromium/Arke code. Edge/Arke are interaction references only.
- **Includes:** four layout presets, narrow vertical tab rail, expanded colored groups, split resize, Light/Dark theme, table-first display, sample per-tab results, search, alarm filter, row details.
- **Safety:** no Oracle package, query, monitoring scheduler or Bluetooth. UI changes never access DB.
- **Limitations:** sample charts and data only; production grid sorting/virtualization and saved preferences remain future-phase tasks. WPF runtime and compiler not available in authoring environment.
- **Tests:** XML parsing and archive integrity PASS; dotnet build/test/runtime UNVERIFIED; visual match UNVERIFIED.
- **Gate:** Windows build + screenshot review of all four modes in both themes, then user approval before Phase 3.

## UI bugfix 08: screenshot-driven
- Replaced white Windows ComboBox dropdown with themed WPF ContextMenu selector.
- Fixed unreadable black group names on blue/orange backgrounds using explicit white foreground and template propagation.
- Added visible search placeholder, preserving local search behavior.
- Kept all four layouts and Oracle-free Phase 2.
- XML parsed; Windows build and runtime UNVERIFIED.

## UI refinement 09: per-tab configuration concept
- Each monitoring tab has its own `Tab settings` entry, showing a UI-only assigned query, connection profile, execution mode and alarm mode.
- Multiple tabs may share one connection profile without sharing a live database connection.
- The sample mappings are illustrative only and must NOT be shipped as actual SQL or DB credentials.
- Replaced the native menu with a themed Popup of ordinary buttons to remove the Windows icon gutter.
- No query editing or connection execution in Phase 2. Windows build/runtime remain UNVERIFIED.

## Navigation fix 10: single tab model
- Compact and expanded tab views are generated from the **same** `TabEntry` collection (name, icon, group, color).
- When expanded, compact tab icons are hidden rather than duplicated; only the hamburger remains in the narrow rail.
- Selected tab highlight and order synchronize in both modes. Group collapse affects expanded view only.
- Future tab add/delete/reorder must update the shared collection and call RenderTabs; no duplicated hard-coded XAML lists.
- No Oracle, scheduler or query behavior added. Build/runtime remain UNVERIFIED until Windows test.

## Edge-style navigation fix 11
- Corrected the underlying layout mistake: expanded mode now **replaces** the compact rail instead of appearing next to it.
- Both modes have a hamburger in the same top position and group headers occupy matching 40px slots.
- Selected tab, icon, group color and ordering come from one TabEntry model; no second independent tab list.
- Collapsed mode uses a thin group color indicator; expanded mode shows the group title and child rows.
- Theme changes regenerate the nav elements for contrast.
- No Oracle or monitoring code introduced. XML parsed; Windows build and runtime UNVERIFIED.

- Group collapse now hides child tabs in BOTH compact and expanded modes, keeping the same navigation state.
