# 09-review-editor.md

# Review & Editor System

## Overview

The Review & Editor System is responsible for:

* Reading translated chapters
* Editing translations
* Reviewing AI output
* Applying patches
* Managing approvals
* Maintaining version history

This system represents the final quality-control stage before export.

---

# Design Philosophy

The application is primarily a novel translation tool.

Users spend most of their time:

```text id="qt6b8x"
Reading
Reviewing
Fixing
Approving
```

not comparing source text line-by-line.

The editor should feel closer to a novel reader than a technical CAT tool.

---

# Workflow

Standard workflow:

```text id="klsr4g"
Translation
↓
Review Queue
↓
Reader
↓
Edit
↓
Approve
↓
Export
```

---

# Chapter Status Flow

```text id="vh1mjh"
Pending Translation
↓
Translating
↓
Translated
↓
Reviewing
↓
Approved
↓
Exported
```

---

# Review Queue

Purpose:

Track chapters awaiting review.

Display:

```text id="2p1zjx"
Chapter

Status

Last Modified

Word Count
```

Users should be able to:

```text id="0zujph"
Open

Approve

Reject

Review
```

from the queue.

---

# Editor Modes

The editor supports three primary modes.

---

# Reader Mode

Default mode.

Purpose:

Read translated content naturally.

Layout:

```text id="x9md7u"
Chapter Title

Translated Content
```

Focus:

```text id="4p7md6"
Reading Experience
```

not source comparison.

---

# Reader Actions

Users may:

```text id="gnl9v8"
Edit Paragraph

Review Paragraph

Open Original Segment

Open Translation Segment
```

---

# Editor Mode

Purpose:

Direct editing.

Layout options:

```text id="w2ay4g"
Translation Only
```

or

```text id="34p4tl"
Source + Translation
```

depending on user preference.

---

# Editing Features

Required:

```text id="nkgwq7"
Undo
Redo
Autosave
Find
Replace
```

---

# Review Mode

Purpose:

Review AI-generated changes.

Shows:

```text id="2d3kh9"
Before

After

Reason
```

Example:

```diff id="7hkh5w"
- Tiêu Nham
+ Tiêu Viêm
```

---

# Patch-Based Review

Preferred review method.

AI should not rewrite entire chapters.

Instead:

```text id="6xibj8"
Find
Replace
Reason
```

Example:

```json id="d8gukj"
{
  "find": "Tiêu Nham",
  "replace": "Tiêu Viêm",
  "reason": "Character name correction"
}
```

---

# Why Patch-Based Review

Benefits:

```text id="lrfv31"
Lower Token Usage
Less Risk
Smaller Changes
Better Control
```

Avoid:

```text id="j5d09v"
Rewrite Entire Chapter
```

whenever possible.

---

# Patch Workflow

```text id="8xjl79"
Review Job
↓
Generate Patches
↓
Preview Diff
↓
Accept / Reject
↓
Apply Patch
```

---

# Patch States

```text id="6cbnys"
Pending
Accepted
Rejected
Applied
```

---

# Safe Apply Rules

Patch application should verify:

```text id="d8dmsm"
Find Text Exists
Target Chapter Exists
Target Segment Exists
```

If validation fails:

```text id="j4ejj3"
Do Not Apply
```

and show warning.

---

# Fuzzy Matching

Future feature.

MVP:

```text id="c6m4rx"
Exact Match Only
```

---

# Autosave

Autosave is mandatory.

Preferred behavior:

```text id="b3jsiu"
Save After Edit
```

or

```text id="1nukxe"
Save Every Few Seconds
```

No manual save workflow required.

---

# Version History

Every meaningful change should create a version.

Examples:

```text id="hy8nhx"
Raw Translation
Polished
Manual Edit
Approved
```

---

# Version Types

Supported:

```text id="nzcx7s"
RawTranslation
Polished
ManualEdit
Final
```

---

# Rollback

Users should be able to:

```text id="0pj8k8"
View Versions
Restore Version
```

at chapter level.

---

# Approval System

Approval marks a chapter as ready.

Example:

```text id="lmw3qo"
Translated
↓
Approved
```

Approved chapters become eligible for export.

---

# Approved Content Protection

Approved content should not be modified by:

```text id="ld9z0z"
Translation Jobs
Polish Jobs
Review Jobs
```

unless explicitly allowed.

---

# Locked Content

Future support:

```text id="khj3i8"
Locked Paragraph
Locked Chapter
```

Purpose:

Prevent AI from changing manually finalized text.

---

# Context Menu Actions

Text selection should support:

```text id="e7x8ah"
Rewrite
Polish
Review Selection
Add To Dictionary
Protect Term
```

---

# Dictionary Integration

Users should be able to:

```text id="65a61m"
Select Text
↓
Add To Project Dictionary
```

or

```text id="bdfv4j"
Add To Global Dictionary
```

without opening dictionary pages.

---

# AI Review Integration

Users may run:

```text id="3s4t7i"
Review Chapter
Review Selection
Review Project
```

Results should become patches.

Not direct modifications.

---

# Source Visibility

Reader Mode:

```text id="8aqm1g"
Source Hidden
```

by default.

Editor Mode:

```text id="ngs0pv"
Source Optional
```

Review Mode:

```text id="09pjx2"
Source Available
```

when necessary.

---

# Search Features

Required:

```text id="0uvj7m"
Find
Replace
Case Sensitive Search
```

---

# Future Search Features

Potential:

```text id="wn1nhm"
Search Entire Project
Search Dictionary
Search Character Names
```

---

# Performance Goals

The editor should remain responsive with:

```text id="g0hvw3"
Very Large Chapters
Large Projects
Thousands Of Files
```

Avoid loading excessive content unnecessarily.

---

# Reader Experience

The editor should optimize for:

```text id="7fx0tr"
Reading Flow
```

not:

```text id="9vn24f"
Source Comparison
```

Users should feel like they are reviewing a novel, not editing a spreadsheet.

---

# Design Goal

The Review & Editor System should provide:

* Comfortable reading
* Fast editing
* Safe review
* Reliable approval workflow

while minimizing the risk of AI introducing new mistakes during revision.
