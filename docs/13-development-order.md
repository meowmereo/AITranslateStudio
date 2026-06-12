# 13-development-order.md

# Development Order

## Purpose

This document defines the recommended implementation order.

Follow this order unless there is a compelling reason not to.

The goal is to:

* Reduce rework
* Reduce architecture drift
* Keep milestones small
* Keep the application runnable at all times

---

# Phase 0 — Foundation

## Goal

Create a working application skeleton.

---

### Task 001

Create solution.

Acceptance:

```text
AITranslateStudio.sln exists
```

---

### Task 002

Create all projects.

Acceptance:

```text
All projects build
```

---

### Task 003

Configure project references.

Acceptance:

```text
Architecture rules respected
```

---

### Task 004

Install required NuGet packages.

Acceptance:

```text
Restore succeeds
```

---

### Task 005

Configure Host Builder.

Acceptance:

```text
DI container available
```

---

### Task 006

Configure Serilog.

Acceptance:

```text
Application logs generated
```

---

### Task 007

Create application shell.

Acceptance:

```text
Window opens
```

---

### Task 008

Create sidebar.

Acceptance:

```text
Collapse / Expand works
```

---

### Task 009

Create page navigation.

Acceptance:

```text
Page switching works
```

---

### Task 010

Create settings infrastructure.

Acceptance:

```text
Settings load and save
```

---

# Phase 1 — Project System

## Goal

Users can create and open projects.

---

### Task 011

Create project models.

### Task 012

Create project folder builder.

### Task 013

Create project.json support.

### Task 014

Create project database bootstrap.

### Task 015

Create recent projects system.

### Task 016

Create project dashboard.

Acceptance:

```text
Create Project
Open Project
Save Project
Recent Projects
```

all work.

---

# Phase 2 — Import System

## Goal

Import source content.

---

### Task 017

TXT importer.

### Task 018

MD importer.

### Task 019

DOCX importer.

### Task 020

EPUB importer.

### Task 021

Folder importer.

### Task 022

ZIP importer.

### Task 023

7Z importer.

### Task 024

Normalization pipeline.

Acceptance:

```text
Supported files import successfully
```

---

# Phase 3 — Chapter System

Scope:

```text
Chapter = content unit
```

The Chapter Manager owns chapter list, order, title, source file, optional split from merged files, add/remove, rename, and reorder. It must not require users to create or manage segment plans.

### Task 025

Chapter entity.

### Task 026

Chapter manager UI.

### Task 027

Filename detection.

### Task 028

Title detection.

### Task 029

Merged chapter detection.

### Task 030

TOC preview.

Acceptance:

```text
Chapters detected and ordered
```

---

# Phase 4 — Segment Engine

Scope:

```text
Segment = internal job execution unit
```

The Segment Engine provides token-aware chunking for jobs. Segment generation belongs to Job setup/execution, not Chapter Manager.

### Task 031

Segment entity.

### Task 032

Token estimation.

### Task 033

Paragraph splitting.

### Task 034

Sentence splitting.

### Task 035

Segment persistence.

### Task 036

Advanced segment preview for Job setup.

Acceptance:

```text
Segment plans generated correctly by job setup/execution
Chapter Manager does not expose normal segment management
```

---

# Phase 5 — Provider System

### Task 037

Provider abstractions.

### Task 038

Provider profiles.

Acceptance:

```text
OpenAI-compatible profiles can be created from OpenAI API, Ollama Local,
LM Studio Local, and Custom Compatible presets.
Local OpenAI-compatible profiles can run without a protected API key.
```

### Task 039

API key pool.

### Task 040

Connection test.

### Task 041

Production provider registry cleanup.

Acceptance:

```text
Runtime provider registry exposes only real providers.
Test doubles remain isolated under tests.
```

---

# Phase 6 — Queue System

Scope:

```text
Job = workflow / processing unit
```

### Task 042

Job entities.

### Task 043

Job persistence.

### Task 044

Queue runner.

### Task 045

Pause / Resume.

### Task 046

Retry support.

### Task 047

Progress tracking.

### Task 047A

Job setup owns chapter selection, segment/chunk plan generation, and speed/concurrency mode selection.

Acceptance:

```text
Translation queue runs reliably
Selected chapters can become one translation job
Missing segment plans are generated automatically by job execution
```

---

# Phase 7 — Dictionary Engine

### Task 048

Dictionary entities.

### Task 049

TSV loader.

### Task 050

Dictionary UI.

### Task 051

Longest match engine.

### Task 052

Token lock.

### Task 053

Token restore.

Acceptance:

```text
Dictionary protection works
```

---

# Phase 8 — Translation Pipeline

### Task 054

Prompt builder.

### Task 055

Validation pipeline.

### Task 056

Translation orchestration.

### Task 057

Segment translation.

### Task 058

Merge pipeline.

### Task 058A

Completed chapter handoff to Review Queue.

Acceptance:

```text
End-to-end translation works
Translated segments merge into chapter output
Completed chapters appear in Review Queue
```

---

# Phase 9 — Review System

### Task 059

Review queue.

### Task 060

Patch model.

### Task 061

Patch application.

### Task 062

Diff viewer.

Acceptance:

```text
Review patches work
```

---

# Phase 10 — Editor

### Task 063

AvalonEdit integration.

### Task 064

Reader mode.

### Task 065

Editor mode.

### Task 066

Autosave.

### Task 067

Version history.

Acceptance:

```text
Chapters can be edited safely
```

---

# Phase 11 — Export

### Task 068

TXT export.

### Task 069

EPUB builder.

### Task 070

TOC generation.

### Task 071

Cover support.

Acceptance:

```text
TXT and EPUB export works
```

---

# Phase 12 — Stabilization

### Task 072

Crash recovery.

### Task 073

Backups.

### Task 074

Logging improvements.

### Task 075

Performance pass.

### Task 076

Testing pass.

Acceptance:

```text
Application ready for MVP release
```

---

# Phase 13 — Quick Start Workflow

## Goal

Add the real user workflow for translating a folder with minimal manual setup.

This phase should orchestrate existing production services and must not duplicate import, chapter, segment, provider, job, or review logic.

---

### Task 077

Define Quick Start request, result, progress, and failure summary models.

Acceptance:

```text
Application layer exposes a workflow contract
Core remains framework-independent
UI does not contain the full orchestration logic
```

---

### Task 078

Create Quick Start orchestration service.

Acceptance:

```text
Service can create a project
Service can import a selected folder
Service can auto-process chapters
Translation jobs can generate segment plans
```

---

### Task 079

Resolve provider, prompt, preset, and segment settings.

Acceptance:

```text
Selected provider profile is used when available
First real provider profile is used by priority when no selection exists
No mock profile or simulation fallback is created silently
Start is blocked when no real provider profile exists
```

---

### Task 080

Add confirmation data for the Quick Start screen.

Acceptance:

```text
Chapter count shown
Estimated segment count shown from Job setup preview/estimation
Provider and model shown
Prompt profile shown
Dictionary setting shown
Output mode shown
```

---

### Task 081

Run jobs sequentially and hand completed chapters to Review Queue.

Acceptance:

```text
Jobs are created for included chapters
Jobs run through the real translation pipeline
Jobs generate segment/chunk plans internally
Completed chapters appear in Review Queue
The first completed chapter can be opened in Editor
```

---

### Task 082

Add workflow failure handling.

Acceptance:

```text
Failed files are reported
Failed chapters are reported
Failed segments are reported
Completed work remains persisted
Retry Failed remains available through the job system
```

---

### Task 083

Add Quick Translate Folder UI entry point, confirmation screen, progress view, and final summary.

Acceptance:

```text
User can start from one command
User confirms before spending API credits
Progress is visible during import, processing, translation, and review handoff
Summary appears after completion
```

---

### Task 084

Add Quick Start regression tests.

Acceptance:

```text
End-to-end workflow test covers project creation through review queue handoff
Failure test covers failed segment without losing completed output
Approved-content guard is tested
```
