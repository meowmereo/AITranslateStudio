# Current Milestone

## Status

Active

---

# Milestone 4 — Chapter Manager

## Goal

Implement chapter discovery and preview for imported source content.

At the end of this milestone:

* Imported source files become ordered chapters
* Chapter order is detected from filename numbers when possible
* Chapter titles are detected from the first meaningful line
* Merged chapter patterns can be detected and split
* Duplicate chapter numbers are reported
* Missing chapter numbers are reported
* Users can preview the table of contents before confirming
* Manual rename/reorder basics exist

No translation, dictionary engine, segment engine, queue execution, review, or export features should be implemented yet.

---

# Scope

Allowed:

```text
Chapter Model

Chapter Discovery

Filename Number Detection

First Line Title Detection

Merged Chapter Pattern Detection

TOC Preview

Duplicate Chapter Detection

Missing Chapter Warning

Manual Rename Basics

Manual Reorder Basics
```

Not Allowed:

```text
Translation Logic

Segment Engine

Dictionary Engine

Provider Implementation

Queue Execution

Review System

Export System
```

Infrastructure and placeholders may be created where necessary.

---

# Source Input

Chapter manager reads normalized source files from:

```text
NovelName.ntproj/
└─ source/
   └─ chapters/
      ├─ 0001.txt
      ├─ 0002.txt
      └─ 0003.txt
```

---

# Definition of Done

Milestone 4 is complete when:

```text
Solution Builds

Tests Execute Successfully

Imported Files Become Ordered Chapters

Chapter Titles Are Detected

Duplicate Chapter Numbers Are Reported

Missing Chapter Numbers Are Reported

Merged Text Can Be Split Into Chapters

User Can Preview Chapters Before Confirming

Manual Rename/Reorder Basics Exist
```

---

# Next Milestone

After Milestone 4:

```text
Milestone 5
Segment Engine
```

Do not begin Milestone 5 until Milestone 4 is fully complete and stable.
