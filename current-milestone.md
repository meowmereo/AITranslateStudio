# Current Milestone

## Status

Active

---

# Milestone 3 — Import System

## Goal

Implement the source import foundation for project-based novel translation.

At the end of this milestone:

* Users can import supported source formats into an open project
* Supported source files are copied or extracted into the project workspace
* Imported text is normalized consistently
* Imported source chapters are frozen as original source data
* Import summaries are shown to the user
* Unsupported files are skipped safely
* Import code is isolated behind application interfaces

No chapter manager, translation, dictionary engine, queue execution, review, or export features should be implemented yet.

---

# Scope

Allowed:

```text
Import Interfaces

TXT Importer

Markdown Importer

DOCX Importer

EPUB Importer

Folder Import

ZIP Import

7Z Import

Encoding Detection / Basic Handling

Newline and BOM Normalization

Import Summary

Source File Freezing
```

Not Allowed:

```text
Chapter Manager

Chapter Reordering

Chapter Rename Workflow

Translation Logic

Dictionary Engine

Provider Implementation

Queue Execution

Review System

Export System
```

Infrastructure and placeholders may be created where necessary.

---

# Required Project Import Targets

Imported source material should be stored under the project workspace:

```text
NovelName.ntproj/
├─ source/
│  ├─ chapters/
│  └─ original_import/
└─ work/
   └─ cache/
```

`source/original_import/` preserves the imported originals.

`source/chapters/` stores normalized source text for later chapter management and segmentation.

---

# Definition of Done

Milestone 3 is complete when:

```text
Solution Builds

Tests Execute Successfully

User Can Import TXT

User Can Import Markdown

User Can Import DOCX

User Can Import EPUB

User Can Import A Folder

User Can Import ZIP Archives

User Can Import 7Z Archives

Unsupported Files Are Skipped Safely

Imported Text Is Normalized

Import Summary Is Shown

Source Originals Are Preserved
```

---

# Next Milestone

After Milestone 3:

```text
Milestone 4
Chapter Manager
```

Do not begin Milestone 4 until Milestone 3 is fully complete and stable.
