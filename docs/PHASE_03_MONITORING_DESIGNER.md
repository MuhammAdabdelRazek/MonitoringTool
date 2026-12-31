# Monitoring Designer, Phase 3 review

Top Queries and selected Tab settings now open Monitoring Designer (Tab settings preselects the current tab). This is a configuration-only editor: SQL, manually mapped columns, display, interval and one optional numeric alarm rule. It does not execute SQL.

Connection editor now exposes an Advanced safety limits section with validated Connection Timeout (1-60 s), Command Timeout (1-300 s), and Maximum Rows (1-100000). Defaults 10 s, 30 s and 1000 rows are provisional configuration values, NOT provider-enforced limits in Phase 3. Mandatory pooling disabled, no automatic retry, read-only credentials, disposal and server-side cleanup evidence remain non-configurable requirements for Phase 4.

Important pending: full rule builder (text, dates, row counts, empty results), multiple alarms, safe SQL preview and automatic schema discovery, query/tab unsaved-change protection, provider enforcement, and Windows build/runtime review. No passwords are persisted. No Oracle connections are opened.
