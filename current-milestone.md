# Current Milestone

## Status

Active

---

# Milestone 5 — Segment Engine

## Goal

Implement deterministic source chapter segmentation for reliable translation jobs.

At the end of this milestone:

* Chapters can be split into ordered segments
* Segment splitting is token-aware using provider-independent estimation
* Paragraph boundaries are preferred
* Sentence boundaries are used for large paragraphs
* Forced splitting is used only when necessary
* Segment settings support target tokens, maximum tokens, and optional overlap context
* Segment plans are stored under `work/segments`
* Segment preview is available in the app
* Translated segment files can be merged back in order

No provider implementation, translation queue execution, dictionary engine, AI review, or export features should be implemented yet.

---

# Scope

Allowed:

```text
Segment Model

Segment Settings

Token Estimation

Paragraph Split

Sentence Split

Forced Split

Optional Overlap Context

Segment Plan Storage

Segment Preview

Translated Segment Merge
```

Not Allowed:

```text
Provider Implementation

AI Translation Calls

Queue Execution

Dictionary Engine

Review System

Export System
```

Infrastructure and placeholders may be created where necessary.

---

# Required Segment Targets

Segment plans should be stored under the project workspace:

```text
NovelName.ntproj/
└─ work/
   └─ segments/
      ├─ chapter-0001.json
      ├─ chapter-0002.json
      └─ chapter-0003.json
```

---

# Definition of Done

Milestone 5 is complete when:

```text
Solution Builds

Tests Execute Successfully

Chapter Can Be Split Into Segments

Segment Preview Works

Segment Plans Are Stored

Segment Splitting Is Deterministic

Translated Segments Can Be Merged Back
```

---

# Next Milestone

After Milestone 5:

```text
Milestone 6
Provider System
```

Do not begin Milestone 6 until Milestone 5 is fully complete and stable.
