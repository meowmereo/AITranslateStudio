# 02-project-structure.md

# Project Structure

## Overview

AI Translate Studio uses a project-based workspace model.

Each novel or translation project is stored in its own isolated project folder.

A project should be portable.

Users must be able to:

* Copy a project folder
* Backup a project folder
* Move a project folder
* Open a project folder on another machine

without requiring additional migration steps.

---

# Project Root

Example:

```text
MyNovel.ntproj/
```

Project folder contents:

```text
MyNovel.ntproj/
├─ project.json
├─ project.db
│
├─ source/
├─ work/
├─ translations/
├─ dictionaries/
├─ reviews/
├─ exports/
├─ assets/
└─ logs/
```

---

# project.json

Purpose:

Human-readable project metadata.

Contains:

```json
{
  "title": "Novel Title",
  "author": "Unknown",
  "translator": "",
  "sourceLanguage": "zh-CN",
  "targetLanguage": "vi-VN",
  "description": "",
  "coverImage": "assets/cover.jpg",
  "createdAt": "",
  "lastModifiedAt": ""
}
```

Used for:

* UI display
* Export metadata
* Project identification

Must remain human-readable.

---

# project.db

Purpose:

SQLite database.

Stores:

* chapter metadata
* segment metadata
* job state
* queue state
* dictionary index
* review data
* version history
* progress tracking

Does not need to store full editable chapter text.

---

# source/

Purpose:

Original imported content.

Structure:

```text
source/
├─ chapters/
└─ original_import/
```

---

## source/chapters

Contains normalized chapter files.

Example:

```text
source/chapters/
├─ 0001.txt
├─ 0002.txt
├─ 0003.txt
```

These files become the canonical source chapters.

---

## source/original_import

Contains original imported files.

Examples:

```text
source/original_import/
├─ novel.epub
├─ archive.7z
├─ chapter01.docx
```

Optional but recommended.

Useful for recovery and auditing.

---

# work/

Purpose:

Temporary and intermediate data.

Can be rebuilt if necessary.

Structure:

```text
work/
├─ segments/
├─ protected/
└─ cache/
```

---

## work/segments

Stores generated segment plans.

Example:

```text
work/segments/
├─ chapter0001.json
├─ chapter0002.json
```

Contains:

* segment boundaries
* token counts
* overlap information

---

## work/protected

Stores dictionary-protected intermediate text.

Used during translation pipeline.

May be regenerated.

---

## work/cache

Stores temporary provider responses and cache data.

Safe to delete.

---

# translations/

Purpose:

Translated content.

Structure:

```text
translations/
├─ raw/
├─ polished/
└─ final/
```

---

## translations/raw

First-pass translation output.

Example:

```text
translations/raw/
├─ 0001.txt
├─ 0002.txt
```

---

## translations/polished

Optional AI-polished output.

Example:

```text
translations/polished/
├─ 0001.txt
├─ 0002.txt
```

---

## translations/final

Approved translation output.

Used for export.

Example:

```text
translations/final/
├─ 0001.txt
├─ 0002.txt
```

Only approved chapters should appear here.

---

# dictionaries/

Purpose:

Editable glossary and terminology data.

Structure:

```text
dictionaries/
├─ names.tsv
├─ terms.tsv
├─ titles.tsv
├─ places.tsv
├─ factions.tsv
└─ pronouns.tsv
```

---

# Dictionary Philosophy

Dictionary files are user-owned data.

Users should be able to:

* edit manually
* edit in Excel
* edit in Notepad
* edit in external tools

The application may build indexes in SQLite but should not lock users into proprietary formats.

---

# reviews/

Purpose:

Review and patch data.

Structure:

```text
reviews/
├─ patches/
└─ reports/
```

---

## reviews/patches

Contains AI review patches.

Examples:

```text
reviews/patches/
├─ chapter0001.json
├─ chapter0002.json
```

---

## reviews/reports

Contains review reports.

Examples:

```text
reviews/reports/
├─ consistency_report.json
├─ terminology_report.json
```

---

# exports/

Purpose:

Generated deliverables.

Structure:

```text
exports/
├─ txt/
└─ epub/
```

---

## exports/txt

Contains exported text files.

Examples:

```text
exports/txt/
├─ chapter001.txt
├─ chapter002.txt
└─ full_novel.txt
```

---

## exports/epub

Contains EPUB exports.

Examples:

```text
exports/epub/
├─ novel.epub
```

---

# assets/

Purpose:

Project assets.

Examples:

```text
assets/
├─ cover.jpg
├─ cover.png
```

May contain:

* cover images
* future project-specific assets

---

# logs/

Purpose:

Project-specific logs.

Examples:

```text
logs/
├─ translation.log
├─ review.log
├─ export.log
├─ error.log
```

Useful for debugging failed jobs.

---

# File Naming Rules

Chapter files should use zero-padded numbering.

Preferred:

```text
0001.txt
0002.txt
0003.txt
```

Avoid:

```text
1.txt
2.txt
10.txt
```

because lexical sorting becomes unreliable.

---

# Project Isolation Rules

Projects must not share:

* chapters
* segments
* review data
* jobs
* outputs

Only explicitly global resources may be shared.

Examples:

```text
Global Dictionary
Provider Profiles
Application Settings
```

---

# Backup Strategy

A project folder should be self-contained.

Creating a backup should be as simple as:

```text
Copy Folder
```

No export process should be required.

---

# Future Compatibility

New folders may be added in future versions.

Existing folder meanings must remain stable whenever possible.

Project migrations should be versioned and automated.

---

# Design Goal

A project should remain:

* Portable
* Recoverable
* Human-readable
* Easy to backup
* Independent from application installation
