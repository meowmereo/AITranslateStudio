# 10-export-system.md

# Export System

## Overview

The Export System is responsible for generating deliverables from completed projects.

MVP exports:

* TXT
* EPUB

The export system should focus on:

* Correctness
* Simplicity
* Compatibility
* Reliability

The goal is to generate clean output that can be consumed by readers and editing tools.

---

# Design Goals

Required:

```text
Correct Chapter Order
Clean Metadata
Valid EPUB
Reliable TXT Output
```

Avoid:

```text
Complex Styling
Custom Readers
Heavy Formatting
```

---

# Export Workflow

```text
Approved Chapters
↓
Validation
↓
Build Output
↓
Export
```

---

# Export Sources

Users may choose:

```text
Approved Chapters Only
```

or

```text
All Translated Chapters
```

Default:

```text
Approved Chapters Only
```

---

# Export Formats

Supported MVP formats:

```text
TXT
EPUB
```

---

# TXT Export

Purpose:

Simple text output.

---

## TXT Export Modes

### Per Chapter

Example:

```text
Chapter001.txt
Chapter002.txt
Chapter003.txt
```

---

### Full Novel

Example:

```text
FullNovel.txt
```

Contains:

```text
Chapter 1

Content

Chapter 2

Content
```

---

# TXT Encoding

Use:

```text
UTF-8
```

without compatibility issues.

---

# EPUB Export

Purpose:

Create reader-friendly ebook output.

---

# EPUB Philosophy

Generate EPUB that works well with:

* Calibre
* Sigil
* Apple Books
* Moon+ Reader
* KOReader
* Kindle conversion tools

---

# EPUB Compatibility Goal

Output should be:

```text
Simple
Valid
Editable
Portable
```

---

# EPUB Metadata

Required:

```text
Title
Author
Translator
Language
Description
```

Optional:

```text
Series
Volume
Tags
Publisher
```

Not required for MVP.

---

# Cover Support

Users may provide:

```text
JPG
PNG
```

Preferred:

```text
cover.jpg
```

Stored under:

```text
assets/
```

---

# Cover Rules

Only one cover image per project.

Export should validate:

```text
File Exists
Valid Image
```

before generation.

---

# Introduction Page

Optional.

Can contain:

```text
Title
Author
Translator
Description
```

This page should appear before Chapter 1.

---

# Chapter Sources

EPUB chapters are generated from:

```text
translations/final
```

or

```text
approved content
```

depending on implementation.

---

# XHTML Generation

Use clean XHTML.

Example:

```html
<h1>Chapter Title</h1>

<p>Paragraph</p>
```

Avoid:

```html
Inline Styles
Heavy CSS
Complex Layout
```

---

# Styling

Use minimal CSS.

Goals:

```text
Readable
Portable
Editable
```

---

# Table Of Contents

Required.

Every EPUB must generate a valid TOC.

---

# TOC Modes

Supported:

---

## Automatic Numbering

Example:

```text
Chapter 1
Chapter 2
Chapter 3
```

---

## First Line As Title

Example:

```text
Chapter 1: The Beginning
Chapter 2: The Arrival
```

---

## Filename Based

Example:

```text
0001
0002
0003
```

---

## Manual Titles

Future support.

Not required for MVP.

---

# Chapter Ordering

Order must follow chapter metadata.

Never rely solely on file names.

---

# Export Validation

Before export:

Check:

```text
Missing Chapters
Duplicate Chapters
Empty Chapters
Invalid Order
```

Show warnings.

---

# Export Preview

Provide preview information:

```text
Title

Cover

Chapter Count

TOC Preview
```

before export.

---

# Export Profiles

Future feature.

Potential examples:

```text
Standard EPUB
Kindle EPUB
Compact TXT
```

Not required for MVP.

---

# EPUB Structure

Recommended:

```text
EPUB/
├─ mimetype
├─ META-INF/
├─ OEBPS/
│  ├─ content.opf
│  ├─ toc.xhtml
│  ├─ intro.xhtml
│  ├─ cover.xhtml
│  ├─ cover.jpg
│  ├─ chapter001.xhtml
│  ├─ chapter002.xhtml
│  └─ ...
```

---

# EPUB Version

Preferred:

```text
EPUB 3
```

---

# Calibre Compatibility

Exported EPUB should:

```text
Open Correctly
Edit Correctly
Convert Correctly
```

inside Calibre.

---

# Sigil Compatibility

Exported EPUB should:

```text
Validate
Open
Edit
```

inside Sigil without manual repair.

---

# Export Logging

Record:

```text
Export Started
Export Completed
Export Failed
```

Store in project logs.

---

# Error Handling

Examples:

```text
Missing Cover
Missing Chapter
Invalid Metadata
Write Failure
```

Must produce user-friendly messages.

---

# Future Formats

Potential future support:

```text
PDF
DOCX
HTML
AZW3
MOBI
```

Not part of MVP.

---

# Performance Goals

The export system should handle:

```text
Thousands Of Chapters
Large Novels
Large EPUB Files
```

without excessive memory usage.

Generate incrementally where practical.

---

# Design Goal

Users should be able to:

* Approve chapters
* Click Export
* Receive a valid TXT or EPUB

without needing external repair tools.

The generated EPUB should be immediately usable and editable in standard ebook software.
