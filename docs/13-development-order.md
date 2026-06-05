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

Segment preview.

Acceptance:

```text
Segment plans generated correctly
```

---

# Phase 5 — Provider System

### Task 037

Provider abstractions.

### Task 038

Provider profiles.

### Task 039

API key pool.

### Task 040

Connection test.

### Task 041

Mock provider.

Acceptance:

```text
Mock translation works
```

---

# Phase 6 — Queue System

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

Acceptance:

```text
Translation queue runs reliably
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

Acceptance:

```text
End-to-end translation works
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
