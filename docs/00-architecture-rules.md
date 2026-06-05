# AGENTS.md

## Project

App name: **AI Translate Studio**

AI Translate Studio is a Windows desktop app for AI-assisted long-form text translation, focused on novels and chapter-based content.

The app is not a crawler, OCR tool, manga editor, or general-purpose document converter. Keep the core focused on project-based translation workflow.

## Tech Stack

Use:

* C# / .NET 9
* WPF
* MaterialDesignInXaml
* MVVM with CommunityToolkit.Mvvm
* SQLite for project state, metadata, jobs, indexes, and cache
* Newtonsoft.Json for JSON config and flexible provider/plugin settings
* AvalonEdit for editor features
* WebView2 for EPUB/chapter preview
* SharpCompress for ZIP/7Z import
* DocumentFormat.OpenXml for DOCX import
* Polly for retry/failover policies
* Serilog for logging

## Solution Structure

Expected projects:

```text
AITranslateStudio.App
AITranslateStudio.Core
AITranslateStudio.Application
AITranslateStudio.Infrastructure
AITranslateStudio.Providers
AITranslateStudio.Editor
AITranslateStudio.Plugins
AITranslateStudio.Tests
```

## Dependency Rules

* `Core` must stay clean.
* `Core` must not depend on WPF, EF Core, provider SDKs, file system APIs, or UI packages.
* `Application` orchestrates workflows and depends on `Core`.
* `Infrastructure` implements persistence, file system, archives, settings, EPUB, and security.
* `Providers` implements AI and machine translation providers.
* `App` contains WPF UI, Views, ViewModels, themes, and app shell.
* `Editor` contains editor/diff/patch review integration.
* `Plugins` is reserved for future QT/Web/OCR/plugin support.

## Architecture Principles

* Use MVVM.
* Keep business logic out of Views and code-behind.
* Use dependency injection.
* Use async/await for IO, API calls, import, export, and job execution.
* Avoid hardcoded AI model names.
* Providers should support custom model IDs where possible.
* Separate AI providers from machine translation providers.
* Use interfaces for providers, importers, exporters, storage, and job runners.

## Project Data Rules

Each novel is a separate project workspace.

Project data should be isolated. Do not let dictionaries, jobs, translation memory, or settings from one project pollute another project.

Global dictionaries/settings may exist, but project-level data always has higher priority.

Recommended project folder:

```text
NovelName.ntproj/
├─ project.json
├─ project.db
├─ source/
├─ work/
├─ translations/
├─ dictionaries/
├─ reviews/
├─ exports/
├─ assets/
└─ logs/
```

## SQLite Rules

SQLite stores:

* project metadata
* chapter metadata
* segment metadata
* job queue state
* dictionary index/cache
* provider usage
* review patches
* version history
* progress/checkpoints

Do not use SQLite as the primary storage for editable novel text unless there is a clear reason.

Source and translated chapters should remain accessible as normal files where practical.

## Dictionary Rules

Dictionary/glossary data should be user-editable outside the app.

Prefer open formats:

* TSV for large editable dictionaries
* JSON for structured metadata

SQLite may index dictionaries for fast lookup, but dictionary files should remain the source of truth where possible.

Support project dictionary and global dictionary.

Priority:

```text
Project Dictionary
> Global Dictionary
> Imported QT Dictionary
> AI Suggestions
```

## Translation Workflow

Main workflow:

```text
Import
→ Project
→ Chapter Manager
→ Segment Engine
→ Dictionary / Name Lock
→ Translation Queue
→ Merge
→ Review Queue
→ Editor
→ Approve
→ Export TXT / EPUB
```

## Supported Inputs

MVP input:

* `.txt`
* `.md`
* `.docx`
* `.epub`
* `.zip`
* `.7z`
* folder import

ZIP/7Z should only import supported text formats.

Do not implement PDF/OCR/HTML crawler in core MVP.

## Export Rules

MVP output:

* TXT
* EPUB

EPUB must be simple, standards-friendly, and editable in Calibre/Sigil.

Use clean XHTML, simple CSS, proper metadata, cover support, and valid TOC.

Do not add complex layout, embedded fonts, animations, or unnecessary styling in MVP.

## Queue Rules

Default execution should be safe:

```text
Concurrent jobs: 1
Concurrent segments: 1
```

Advanced users may increase concurrency later.

Queue must support:

* pause
* resume
* retry
* checkpoint
* failover key
* failed segment retry
* no accidental overwrite of approved/final text

## Prompt Rules

Separate prompts into:

* locked core prompt
* user-editable style prompt

Core prompt should be short and optimized for token cost.

Use validation and patching instead of extremely long prompts where possible.

## Review/Edit Rules

AI review should prefer patch-based edits.

Preferred patch format:

```json
{
  "chapterId": "ch001",
  "segmentId": "seg003",
  "find": "old text",
  "replace": "new text",
  "reason": "brief reason"
}
```

App should show diff before applying non-trivial patches.

Manual edits should be autosaved and versioned.

Approved chapters should not be changed by later jobs unless user explicitly allows it.

## Localization

Support localization from the beginning.

Required languages:

* Vietnamese
* English

Do not hardcode user-facing strings in Views or ViewModels if avoidable.

## Testing Expectations

Add or update tests for:

* chapter detection
* segment splitting
* dictionary matching
* token lock/restore
* job queue state transitions
* patch application
* export validation helpers

Prefer tests for `Core` and `Application` logic.

## Coding Style

* Use clear names.
* Prefer small classes with focused responsibility.
* Prefer immutable value objects where useful.
* Avoid static global state.
* Avoid blocking UI thread.
* Log errors with enough context.
* Never swallow exceptions silently.
* Do not commit API keys or secrets.

## Out of Scope for MVP

Do not implement unless explicitly requested:

* PDF import
* OCR
* web crawler
* manga editor
* cloud sync
* plugin marketplace
* complex EPUB styling
* mobile app
