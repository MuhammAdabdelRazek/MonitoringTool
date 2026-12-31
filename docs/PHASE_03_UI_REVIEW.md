# UI review: Connections and Queries

Connections: improved search contrast and label, button spacing, stable ID caption, existing profile edit/save/cancel, duplicate/delete with usage protection. Other application layout unchanged.

Queries: top Queries button opens a new configuration editor. Select or create a query; enter SQL and explicit result columns as SOURCE|TYPE|LABEL (one per line), e.g. SAMPLE_TIME|DateTime|Sample time and TOTAL|Number|Total. Select a monitoring tab and its connection, choose Table/Line/Bar/Both, chart X/Y fields, interval, and optionally enable an alarm mapped to a numeric column. Save validates and persists JSON. No SQL execution, schema discovery, live preview, chart rendering, alarm playback or Oracle connection in Phase 3.

Important limitations: this is a first functional configuration editor, not the final mapping wizard. Query selection and tab editing share one Save action; unsaved edits are not preserved when switching queries or tabs. Multiple alarm rules exist in the model but this UI edits only one rule. Full editing workflows and Windows build/runtime need review before Phase 3 approval.

Password is not persisted. Do not use real database credentials in this UI preview.
