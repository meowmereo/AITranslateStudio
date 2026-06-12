# Project State

| Feature | Status |
| --- | --- |
| Project system | Production-ready: creates, opens, saves metadata, tracks recent projects, and persists project files on disk. |
| Import system | Production-ready: imports TXT, Markdown, DOCX, EPUB, ZIP, and 7Z sources into isolated project folders. |
| Chapter system | Production-ready: detects, renames, renumbers, splits merged chapters, bulk auto-processes imported chapter folders, and persists normalized chapter files. |
| Segment engine | Production-ready: generates and saves segment plans from real chapter text; chapter auto-process can generate plans for all chapters in one workflow. |
| Provider system | Production-ready for OpenAI-compatible APIs: provider catalog is separated from connection-only provider profiles and key pools, profiles persist in app settings, keys are protected, key cooldown/error state is persisted, and runtime provider calls real chat completions endpoints. OpenAI-compatible profiles include OpenAI API, Ollama Local, LM Studio Local, and Custom Compatible presets; local presets can run without a protected API key. Legacy `openai.compat` profiles resolve to `openai`. Runtime mock providers are not registered in the app. |
| Prompt profiles | Basic production-ready storage/UI: reusable prompt profiles persist in settings, keep style/review/polish/terminology/output rules separate from provider profiles, and seed common defaults such as Chinese Xianxia Vietnamese and Japanese Light Novel. |
| Translation presets | Basic production-ready storage/UI: presets combine provider profile, prompt profile, segment settings, dictionary settings, and review settings for job creation. |
| Job queue | Production-ready sequential runner: creates, runs, pauses, resumes, cancels, retries, logs failures, and writes segment outputs. |
| Dictionary engine | Production-ready: persists TSV dictionaries, performs longest-match protection, restores locked tokens, and is wired into translation. |
| Translation pipeline | Production-ready when a real provider profile is selected: builds prompts, protects terms, calls provider, validates output, and writes translated segment files. |
| Review/editor | Production-ready core workspace: completed jobs enter the review queue automatically; queue supports search, status filter, reviewing/reject/reopen/approve actions; AvalonEdit drafts autosave; manual find/replace and line lookup are wired; external editor changes are watched and reloaded; quick reader view writes a temporary HTML file and opens it in the system default app; versions carry author/notes and can be restored; patches can be previewed, edited, accepted, rejected, deleted; AI review can call the selected provider profile and create validated JSON patch suggestions; approved chapters are locked. |
| Export | Production-ready: writes TXT and EPUB deliverables from approved or translated chapters. |
| Stabilization | Production-ready: crash recovery, project snapshots, app logs, settings reset, and regression tests exist. |
| Plugin catalog | Extension-ready: scans real plugin manifests from disk. Marketplace/runtime execution remains deferred by architecture scope. |

## Production Readiness Audit

| Item | Why It Was Not Production Ready | Real Implementation | Status |
| --- | --- | --- | --- |
| Mock AI provider `mock.ai` | It is not a real translation provider and must not be treated as production translation. | Removed from production source and DI. Test-only fake providers remain isolated under `tests/`. | Implemented |
| Mock MT provider `mock.mt` | Returned prefixed input text and was registered as a provider even though no MT API integration existed. | Removed from production source and DI. MT providers should be added only when backed by real provider APIs. | Implemented |
| Mock profile creation | UI and application service could create a `mock.ai` profile, allowing users to run simulated translation jobs. | Removed `EnsureMockProfileAsync`; UI creates OpenAI-compatible profiles only. | Implemented |
| Job fallback to mock | Creating a translate job silently fell back to `mock.ai` when no profile was selected. | Job creation now requires an existing selected real provider profile and reports a clear error otherwise. | Implemented |
| Provider test buttons | Provider Settings tested and translated through mock commands. | Buttons now test/translate with the selected real provider profile and protected key. | Implemented |
| Placeholder navigation copy | Several pages described themselves as placeholders even after implementation. | Navigation copy now describes active production workflows. | Implemented |
| Plugin placeholder class | `PluginHostPlaceholder` existed only to satisfy project structure. | Replaced with `FileSystemPluginCatalog`, `IPluginCatalog`, and `PluginDescriptor`; tests verify manifest loading. | Implemented |
| Fake repositories | No fake repositories remain in production source. Test-only fakes/in-memory services remain isolated under `tests/` for deterministic unit tests. | Production storage uses file-system services; test doubles are not registered in runtime DI. | Implemented |
| Simulated jobs | Production jobs now call the configured translation pipeline and provider. Test-only echo/failure pipelines remain under `tests/` to verify queue behavior. | Runtime job service writes real segment outputs from provider responses and persists job state/logs. | Implemented |
| TODO implementations | No `TODO`, `NotImplementedException`, or production stub implementation remains in `src/`. | Future/deferred features are documented as out of runtime scope instead of represented by placeholder code. | Implemented |
