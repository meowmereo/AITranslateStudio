# PLANS.md

# AI Translate Studio Development Plan

## Goal

Build a stable Windows desktop app for project-based AI-assisted novel translation.

The MVP should allow users to:

1. Create/open a project.
2. Import TXT/MD/DOCX/EPUB/folder/archive.
3. Detect and manage chapters.
4. Split chapters into segments.
5. Configure providers and API keys.
6. Run translation jobs safely.
7. Review/edit translated chapters.
8. Export TXT and EPUB.

## Milestone 0 — Solution Bootstrap

### Tasks

* Create solution `AITranslateStudio.sln`.
* Create projects:

  * `AITranslateStudio.App`
  * `AITranslateStudio.Core`
  * `AITranslateStudio.Application`
  * `AITranslateStudio.Infrastructure`
  * `AITranslateStudio.Providers`
  * `AITranslateStudio.Editor`
  * `AITranslateStudio.Plugins`
  * `AITranslateStudio.Tests`
* Add project references according to architecture.
* Install required NuGet packages.
* Add basic DI setup.
* Add Serilog file logging.
* Add placeholder app shell.

### Done When

* Solution builds.
* App launches.
* Empty shell window appears.
* Tests project runs.

---

## Milestone 1 — App Shell & Settings

### Tasks

* Create custom WPF shell.
* Add custom title bar:

  * sidebar toggle
  * app title/project title
  * settings button
  * minimize/maximize/close
* Add collapsible left sidebar.
* Add main content host.
* Add settings page:

  * language
  * theme placeholder
  * app info
  * reset to default
  * open app data folder
* Add localization structure:

  * `vi-VN`
  * `en-US`

### Done When

* Sidebar toggles.
* Settings opens.
* Language resources can be loaded.
* App window controls work.

---

## Milestone 2 — Project System

### Tasks

* Define project folder structure.
* Implement project creation.
* Implement project open/save.
* Add `project.json`.
* Add `project.db`.
* Add recent projects.
* Add project dashboard.
* Add project metadata:

  * title
  * author
  * source language
  * target language
  * description
  * cover path

### Done When

* User can create a project.
* User can reopen recent project.
* Project folder is generated correctly.
* Project metadata persists.

---

## Milestone 3 — Import System

### Tasks

* Implement import interfaces.
* Implement TXT importer.
* Implement MD importer.
* Implement DOCX importer.
* Implement EPUB importer.
* Implement folder importer.
* Implement ZIP/7Z importer.
* Only import supported files from archives.
* Add encoding detection/basic handling.
* Normalize newline and BOM.
* Freeze imported source chapters.

### Done When

* User can import supported formats.
* Source chapters are stored under project.
* Import summary is shown.
* Unsupported files are skipped safely.

---

## Milestone 4 — Chapter Manager

### Tasks

* Define chapter model.
* Detect chapter order by filename number.
* Detect chapter order by first line.
* Detect merged chapter patterns:

  * `Chương 1`
  * `Chapter 1`
  * `第1章`
* Add TOC preview.
* Add duplicate chapter detection.
* Add missing chapter warning.
* Add manual rename/reorder basics.

### Done When

* Imported files become ordered chapters.
* Merged text can be split into chapters.
* User can preview chapters before confirming.

---

## Milestone 5 — Segment Engine

### Tasks

* Define segment model.
* Implement token-aware split.
* Respect paragraph/c sentence boundaries where practical.
* Add configurable target/max token settings.
* Add optional overlap context.
* Store segment plan.
* Merge translated segments back into chapter.
* Add tests for segment splitting.

### Done When

* Chapter can be split into segments.
* Segment preview works.
* Translated segments can be merged back.
* Segment splitting is deterministic and tested.

---

## Milestone 6 — Provider System

### Tasks

* Define AI provider interface.
* Define machine translation provider interface.
* Separate AI providers from machine translation providers.
* Add provider profile model.
* Add custom model string support.
* Add API key pool model.
* Add key failover logic.
* Add test connection command.
* Add placeholder/mock provider for local testing.

### Done When

* Provider settings UI exists.
* API keys can be added safely.
* Mock provider can translate test text.
* Provider interface supports custom model IDs.

---

## Milestone 7 — Translation Queue / Job System

### Tasks

* Define job types:

  * Translate
  * Retry Failed
  * Retranslate
  * Polish
  * Review
  * Merge Chapter
* Define job state:

  * Pending
  * Running
  * Paused
  * Completed
  * Failed
  * Cancelled
* Implement sequential execution by default.
* Add pause/resume.
* Add checkpoint.
* Add retry policy.
* Add failure logging.
* Add no-overwrite safety.

### Done When

* User can create a translate job.
* Job runs sequentially.
* App can pause/resume.
* Failed segments can be retried.
* Progress is persisted.

---

## Milestone 8 — Dictionary / Name Lock Engine

### Tasks

* Add project dictionary files:

  * `names.tsv`
  * `terms.tsv`
  * `titles.tsv`
  * `places.tsv`
  * `factions.tsv`
  * `pronouns.tsv`
* Add global dictionary support.
* Add dictionary import/export.
* Add matching engine.
* Match longer terms first.
* Implement lock modes:

  * token lock
  * direct replace
  * hint only
* Implement token restore.
* Add validator for broken tokens.
* Add dictionary UI.

### Done When

* Dictionary entries can be edited.
* Terms are protected before translation.
* Tokens restore correctly after translation.
* Project dictionary overrides global dictionary.

---

## Milestone 9 — Prompt & Translation Pipeline

### Tasks

* Add locked core prompt.
* Add editable style prompt.
* Add prompt template system.
* Add dynamic glossary injection.
* Add output validation:

  * remove assistant preamble
  * detect missing/broken tokens
  * detect empty output
* Connect prompt builder with provider system.

### Done When

* Segment translation uses prompt builder.
* Core prompt remains locked.
* Style prompt can be edited.
* Bad output can be detected/retried.

---

## Milestone 10 — Review Queue & Editor

### Tasks

* Add review queue.
* Add chapter statuses:

  * Pending Translation
  * Translating
  * Translated
  * Reviewing
  * Approved
  * Exported
* Integrate AvalonEdit.
* Add reader mode.
* Add editor mode.
* Add patch review mode.
* Add autosave.
* Add version history.
* Add lock approved paragraph/chapter option.

### Done When

* Translated chapters appear in review queue.
* User can edit and approve chapters.
* Autosave works.
* Approved chapters can be exported.

---

## Milestone 11 — AI Review / Patch System

### Tasks

* Define review patch model.
* Support patch format:

  * find
  * replace
  * reason
  * chapterId
  * segmentId
* Add diff preview.
* Add accept/reject/edit patch.
* Add safe auto-apply for dictionary-level fixes.
* Add patch history.

### Done When

* AI review can produce patches.
* Patches can be previewed.
* Accepted patches modify text safely.
* Rejected patches are recorded.

---

## Milestone 12 — TXT Export

### Tasks

* Export approved chapters to TXT.
* Export all translated chapters option.
* Export per-chapter files.
* Export merged full novel TXT.
* Preserve clean chapter titles.
* Add export folder selection.

### Done When

* User can export TXT.
* Exported files are readable and ordered.

---

## Milestone 13 — EPUB Export

### Tasks

* Build basic EPUB 3.
* Add metadata:

  * title
  * author
  * translator
  * language
  * description
* Add cover image.
* Generate clean XHTML chapters.
* Generate TOC.
* TOC options:

  * automatic chapter number
  * first line of chapter
  * filename
  * manual title
* Add EPUB preview.
* Keep output Calibre/Sigil friendly.

### Done When

* EPUB opens in common readers.
* EPUB can be edited in Calibre/Sigil.
* TOC is correct.
* Chapters are ordered.

---

## Milestone 14 — Polish & Stabilization

### Tasks

* Improve error messages.
* Add backup/snapshot.
* Add crash recovery.
* Add app logs viewer.
* Add settings reset.
* Add performance checks for large projects.
* Add tests for critical workflows.

### Done When

* App can handle large projects reliably.
* Common failures are recoverable.
* User data is not lost on crash.

---

## Milestone 15 — Quick Start Workflow

### Tasks

* Treat Quick Start as a real user workflow, not a future idea.
* Add a Quick Translate Folder entry point.
* Add folder selection and automatic project creation.
* Import supported files from the selected folder.
* Auto-process chapters and generate segment plans.
* Resolve provider profile, prompt profile, translation preset, and segment settings.
* Block start when no real provider profile is configured.
* Show a confirmation screen before translation starts:

  * chapter count
  * estimated segment count
  * provider
  * model
  * prompt profile
  * dictionary setting
  * output mode

* Create and run translation jobs sequentially.
* Move completed translated chapters into the review queue.
* Open the Review Queue or first translated chapter after completion.
* Show progress and failure summary.
* Add regression coverage for the full workflow.

### Done When

* User can select a folder and start translation from a single workflow.
* App creates a project automatically.
* App imports and processes chapters automatically.
* App generates segment plans automatically.
* App creates and runs jobs with the selected real provider profile.
* App does not silently use mock or simulation providers.
* Completed chapters appear in Review Queue.
* User can open translated chapters in the Editor.
* Failed files, chapters, jobs, or segments are reported without losing completed work.

---

## Deferred Features

Do not implement during MVP unless explicitly requested:

* QT support
* hybrid QT + AI mode
* web import
* OCR
* PDF
* cloud sync
* plugin marketplace
* advanced knowledge graph
* complex EPUB themes
