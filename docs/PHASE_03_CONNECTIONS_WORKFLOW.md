# Connections UI workflow correction
Open Connections from top navigation. Left: searchable list of saved profiles, Add, Duplicate, Delete. Right: selected profile and its referencing tabs, Edit, Save changes, Cancel edit. Footer: Apply all, Close.

- Editing an existing profile preserves its immutable ID, so tab references stay intact.
- Cancel edit discards changes to the selected profile's form. Closing without Apply all discards all pending edits.
- Duplicate creates a new ID and copies non-secret fields only.
- Delete requires confirmation and refuses profiles referenced by tabs.
- No Test Connection in Phase 3; no Oracle operations.
- Password input is intentionally not persisted or retained by this UI. Persistent secret handling requires a separate approved security design. Do not enter real passwords for this preview.
- UI and build remain Windows-unverified. Phase 3 is not approved.
