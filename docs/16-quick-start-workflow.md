# 16-quick-start-workflow.md

# Quick Start Workflow

## Goal

Allow users to translate a novel folder with minimal setup.

The user should not need to manually create chapters, create segment plans, create jobs, or manually move completed output into the review queue.

Quick Start is a real user workflow. It is not a deferred idea, but it must be implemented as an orchestration layer over existing production services rather than by duplicating import, chapter, segment, provider, job, or review logic.

---

# Current Readiness

## Existing Production Building Blocks

The app already has the core services needed by Quick Start:

* Project creation and recent project tracking.
* Folder import for supported files.
* Chapter detection, merged chapter splitting, renumbering, and auto-processing.
* Segment plan generation.
* Provider profiles, protected API keys, prompt profiles, and translation presets.
* Sequential translation jobs using the configured provider pipeline.
* Job output persistence without raw segment overwrite.
* Review queue creation from completed jobs.
* Editor handoff for translated chapters.

## Missing Workflow Pieces

Quick Start is not usable end-to-end yet because the app does not currently have:

* A Quick Translate Folder command.
* A folder picker flow that can auto-create a project without the normal New Project dialog.
* A confirmation screen showing chapter count, estimated segments, provider, model, dictionary setting, and output mode.
* A dedicated application workflow service that orchestrates project creation, import, chapter processing, segment planning, job creation, job execution, and review handoff.
* A progress model for the full multi-chapter workflow.
* A failure summary that can continue past failed chapters or segments and expose Retry Failed.
* Regression tests for the complete Quick Start path.

Because of these gaps, Quick Start should be planned as its own milestone after stabilization and should not be marked complete until the end-to-end user flow is implemented and tested.

---

# Main Flow

```text
Quick Translate Folder
↓
Select Folder
↓
Auto Create Project
↓
Import Supported Files
↓
Detect And Process Chapters
↓
Generate Segment Plans
↓
Choose Provider / Prompt / Options
↓
Confirm Summary
↓
Create Translation Jobs
↓
Translate Segments
↓
Move Completed Chapters To Review Queue
↓
Open Review Queue / Editor
```

---

# User Steps

1. User clicks `Quick Translate Folder`.
2. User selects a source folder.
3. App scans supported files:
   * `.txt`
   * `.md`
   * `.docx`
   * `.epub`
   * supported archive contents if explicitly enabled by the workflow.
4. App proposes a project name and project location.
5. App detects chapters and order.
6. App shows a short confirmation screen:
   * chapter count
   * estimated segment count
   * provider
   * model
   * prompt profile
   * translation preset
   * dictionary on/off
   * output mode
7. User clicks Start.
8. App runs the full workflow automatically.
9. Completed chapters appear in Review Queue.
10. User opens translated chapters in the Editor.

---

# Quick Start Defaults

```text
Concurrency: 1
Segment target: 2500 tokens
Segment max: 3500 tokens
Dictionary: enabled when project dictionary entries exist
Review: manual review after translation
Export: not automatic by default
```

The workflow must prefer an existing translation preset when available. If no preset is selected, it should use current UI defaults plus the first available provider profile and a default prompt profile.

---

# Provider Selection

If no provider is configured:

```text
Ask user to create a provider profile before starting.
Do not create a mock profile.
Do not silently fall back to simulation.
```

If providers exist:

```text
Use the selected provider profile when available.
Otherwise use the first real provider profile by priority.
```

User may change before starting:

* Provider profile
* Model ID
* Prompt profile
* Translation preset
* Segment settings

---

# Automation Rules

The user should not manually perform these steps during Quick Start:

* Create Project
* Import
* Detect Chapters
* Create Segment Plans
* Create Translation Jobs
* Run Translation Jobs
* Merge completed job output into review drafts
* Create Review Queue items

These are internal workflow steps.

---

# Chapter Processing

For each chapter:

```text
Validate Chapter
↓
Generate Or Refresh Segment Plan
↓
Create Translate Job
↓
Translate Segments
↓
Validate Outputs
↓
Persist Raw Segment Output
↓
Create Review Draft
↓
Set Status: Translated
↓
Add To Review Queue
```

Quick Start must not overwrite approved review output. If a chapter already has approved content, the workflow must skip it unless the user explicitly chooses a retranslate mode in a future workflow.

---

# Failure Handling

If a segment fails:

```text
Mark Segment Failed
Record Error
Continue Remaining Segments When Possible
Show Failed Count
Allow Retry Failed
```

A failed segment should not crash the entire project.

If a chapter fails before jobs are created:

```text
Record Chapter Failure
Continue Remaining Chapters
Show Chapter In Summary
```

---

# Review Handoff

After translation:

```text
Review Queue contains completed translated chapters.
User can open the first translated chapter in the Editor.
```

User can then:

* Open
* Edit
* Run AI Review
* Approve
* Export

---

# Implementation Plan

## Step 1 - Workflow Contract

Add application-layer Quick Start request/result models and an orchestration service interface.

Acceptance:

```text
Core remains framework-independent.
Application owns workflow orchestration contract.
UI does not manually stitch every service call together.
```

## Step 2 - Folder And Project Preparation

Create project automatically from a selected source folder and import supported files.

Acceptance:

```text
Selected folder creates a project folder.
Supported files import into isolated project storage.
Unsupported files are skipped with a summary.
```

## Step 3 - Chapter And Segment Preparation

Run chapter auto-processing and generate segment plans using selected/default settings.

Acceptance:

```text
Chapter count and segment estimate are available before translation starts.
Segment plans are persisted for every included chapter.
```

## Step 4 - Provider And Preset Resolution

Resolve the provider profile, prompt profile, and translation preset without simulation fallback.

Acceptance:

```text
No provider means Start is blocked with a clear setup message.
Selected provider/prompt/preset values are used.
No mock profile is created automatically.
```

## Step 5 - Job Execution And Review Handoff

Create and run jobs sequentially, then load review queue so completed chapters become editable drafts.

Acceptance:

```text
Completed chapter output appears in Review Queue.
The first completed chapter can be opened in the Editor.
Failed chapters/segments remain visible in the summary.
```

## Step 6 - UI Shell

Add Quick Translate Folder entry point and confirmation/progress UI.

Acceptance:

```text
User can start from one button.
User sees confirmation before spending API credits.
User sees progress and final summary.
```

## Step 7 - Regression Coverage

Add tests around the full workflow using test providers/pipelines only under tests.

Acceptance:

```text
Quick Start service test covers create project, import, chapter processing, segment planning, job creation, job execution, and review queue handoff.
Failure path test covers a failed segment without losing completed chapter state.
```

---

# Definition Of Done

Quick Start is complete only when:

* User can select a folder.
* App creates a project automatically.
* App imports chapters automatically.
* App processes chapters automatically.
* App creates segment plans automatically.
* App creates translation jobs automatically.
* App runs translation with the selected real provider profile.
* App does not silently use mock or simulation providers.
* App does not overwrite approved review content.
* App sends completed translated chapters to Review Queue.
* User can open translated chapter in Editor.
* Failure summary is shown for failed files, chapters, jobs, or segments.
* Regression tests cover the end-to-end workflow.
