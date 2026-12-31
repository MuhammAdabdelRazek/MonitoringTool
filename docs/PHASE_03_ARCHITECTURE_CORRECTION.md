# Phase 3 architecture correction (Master Prompt v3.1 + user feedback)

## Ownership
- Connections: reusable host, port, service, username; password is never serialized. No Windows Credential Manager. Session-only secret handling is not a permanent remember-password solution.
- Query definitions: reusable SQL text and arbitrary result column mapping (source name, label, type, role, visibility). No assumed VALUE/THRESHOLD column.
- Tabs: reference one connection and one query; own group, execution mode, interval, visualization and **optional** alarm rules and sound.
- Settings: general appearance. Top navigation retains distinct Queries / Connections / Reports / Logs / Settings / Help.

## Supported configuration shapes (no Oracle operations)
- Table-only: text/detail columns, alarm disabled, no numeric mapping required.
- Chart-only: mapped X/Y columns, numeric Y, alarm disabled.
- Alarm: numeric mapped column and one or more comparison rules, only when explicitly enabled.
- Separate connection IDs per tab; no credentials in tab configuration.

## Deliberate boundaries
This iteration corrects the **configuration schema and validation** while retaining the existing WPF preview. The legacy Query Reference and single-threshold controls in the older Settings window are **not** the complete query wizard; do not treat them as production configuration. A full query editor, SQL preview and live schema discovery belong to the Query Engine phase. Oracle execution, scheduling, audio playback, history and reporting are not implemented here. Never run SQL during configuration load or UI navigation.

## Compatibility
SchemaVersion remains 1 for existing Phase 3 JSON; added properties default safely. Old QueryReference / AlarmThreshold values remain for reading legacy settings but are not automatically converted to an alarm rule, since guessing the target column is unsafe. Explicit migration is required before live monitoring.
