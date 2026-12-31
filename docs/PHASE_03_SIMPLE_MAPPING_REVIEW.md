# Phase 3 simplified configuration review

## What changed
- Query result mapping no longer requires typing SOURCE|TYPE|LABEL syntax. Use a table: SQL column, Type dropdown, Display label; add/delete rows directly.
- Optional alarm settings remain hidden unless enabled. Table-only queries do not require numeric columns.
- Appearance form controls now use the dark surface rather than white textboxes.
- Connections retains search, existing profile edit, duplicate, delete guard and stable IDs.

## Known limitations (not approved)
- This is manual mapping, not automatic SQL result discovery. Preview requires the later Query Engine and safe Oracle execution phase.
- Switching query/tab while editing can lose uncommitted form edits; save before switching. A final dirty-state prompt is still required.
- UI edits one alarm rule; multiple-rule editor is not yet implemented.
- Windows build and runtime have not been executed here. ZIP integrity is checked only.
- Password is not persisted and no Oracle connection is opened.
