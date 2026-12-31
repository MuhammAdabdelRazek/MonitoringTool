# One Tab / One Query correction

- Monitoring Designer left navigation now lists **Monitoring Tabs**, not a separate collection of Queries.
- Selecting a tab loads its own QueryDefinition and ResultColumnMapping. An unconfigured tab gets its own draft query ID. Save persists that tab's mapping and display/alarm settings.
- Configuration validation rejects the same QueryDefinitionId assigned to two tabs. Existing legacy references are not automatically migrated.
- Connections advanced limits are in a collapsed Advanced connection safety expander. This reduces vertical scrolling; limits are saved but NOT Oracle-enforced in Phase 3.
- Result mapping grid uses dark row backgrounds. The native WPF combo popup and header may still need Windows-specific theme work.

Known limitations: unsaved form edits can be lost when switching tabs; only one numeric alarm rule is editable; the actual query engine, Oracle safety enforcement, SQL schema discovery and automatic visual output are not implemented. Windows build and runtime are unverified. No passwords saved or Oracle calls made.
