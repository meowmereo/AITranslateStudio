# Current Milestone

## Status

Complete

Production readiness audit complete: runtime mock providers, mock profile creation, mock job fallback, placeholder navigation copy, and plugin placeholder code have been removed or replaced with real implementations. Completion is based on build/test/smoke validation and production runtime behavior, not architecture alone.

---

# Milestone 14 — Polish & Stabilization

## Goal

Stabilize the MVP so common failures are recoverable and user data is protected.

At the end of this milestone:

* Error messages are clearer
* Backup/snapshot support exists
* Crash recovery is available
* App logs can be viewed from the app
* Settings can be reset
* Large-project performance is checked
* Critical workflows have regression coverage

No deferred features such as QT support, OCR, cloud sync, plugin marketplace, or advanced EPUB themes should be implemented yet.

---

# Scope

Allowed:

```text
Error Message Improvements

Backup Snapshot

Crash Recovery

App Logs Viewer

Settings Reset

Large Project Performance Checks

Critical Workflow Tests
```

Not Allowed:

```text
QT Support

Hybrid QT AI Mode

Web Import

OCR

PDF Import

Cloud Sync

Plugin Marketplace

Advanced Knowledge Graph

Complex EPUB Themes
```

---

# Definition of Done

Milestone 14 is complete when:

```text
Solution Builds

Tests Execute Successfully

App Can Handle Large Projects Reliably

Common Failures Are Recoverable

User Data Is Not Lost On Crash
```

---

# Next

After Milestone 14:

```text
Milestone 15 - Quick Start Workflow
```

Quick Start is now treated as the next real user workflow, not a deferred feature.

Current readiness:

```text
Existing building blocks are available: project creation, folder import, chapter auto-processing, segment plan generation, provider profiles, prompt profiles, translation presets, jobs, review queue, and editor handoff.

Missing before it is usable end-to-end: Quick Translate Folder command, automatic project creation flow from a selected folder, confirmation screen, application-layer orchestration service, workflow progress model, failure summary, approved-content guard, and full regression coverage.
```

Do not begin deferred features unless explicitly requested.

---

# Milestone 15 — Quick Start Workflow

## Status

Planned

## Goal

Let a user select a novel folder and run the real translation workflow with minimal manual setup.

The workflow must orchestrate existing production services instead of adding duplicate import, chapter, segment, job, provider, or review logic.

## Scope

Allowed:

```text
Quick Translate Folder Entry Point
Automatic Project Creation From Selected Folder
Folder Import Orchestration
Chapter Auto-Processing Orchestration
Segment Plan Generation
Provider / Prompt / Preset Resolution
Confirmation Screen
Sequential Job Creation And Execution
Review Queue Handoff
Progress And Failure Summary
Regression Tests
```

Not Allowed:

```text
Mock Provider Fallback
Silent Simulation Profile Creation
Approved Content Overwrite
Cloud Sync
Web Import
OCR
PDF Import
Plugin Marketplace
Advanced Knowledge Graph
Complex EPUB Themes
```

## Definition Of Done

```text
User Can Select A Folder
Project Is Created Automatically
Supported Files Are Imported Automatically
Chapters Are Processed Automatically
Segment Plans Are Generated Automatically
Translation Jobs Are Created Automatically
Jobs Run With Selected Real Provider Profile
No Mock Or Simulation Provider Is Used Silently
Completed Chapters Appear In Review Queue
Translated Chapter Opens In Editor
Failures Are Summarized Without Losing Completed Work
Regression Tests Cover The Full Workflow
```
