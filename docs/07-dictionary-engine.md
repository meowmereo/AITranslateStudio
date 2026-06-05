# 07-dictionary-engine.md

# Dictionary Engine

## Overview

The Dictionary Engine protects important names, terms, titles, and terminology before translation.

It is responsible for consistency across long projects.

The engine should reduce common translation problems such as:

* inconsistent character names
* inconsistent faction names
* inconsistent place names
* mistranslated cultivation ranks
* mistranslated titles
* broken terminology

---

# Design Goals

Required:

* Consistency
* User-editable data
* Project isolation
* Global dictionary support
* Low token cost
* Fast lookup
* Safe restore after translation

The Dictionary Engine should improve quality without requiring long prompts.

---

# Dictionary Levels

The application supports two dictionary levels.

```text
Global Dictionary
Project Dictionary
```

---

## Global Dictionary

Shared across the application.

Used for common terms.

Examples:

```text
灵气 = Linh khí
师尊 = Sư tôn
本座 = Bổn tọa
```

---

## Project Dictionary

Stored inside each project.

Used for project-specific names and terms.

Examples:

```text
萧炎 = Tiêu Viêm
药老 = Dược Lão
云岚宗 = Vân Lam Tông
```

Project dictionary must override global dictionary.

---

# Priority Order

When multiple entries match:

```text
Project Dictionary
↓
Global Dictionary
↓
Imported Dictionary
↓
AI Suggestions
```

---

# Dictionary Files

Project dictionaries should be stored as editable files.

Recommended:

```text
dictionaries/
├─ names.tsv
├─ terms.tsv
├─ titles.tsv
├─ places.tsv
├─ factions.tsv
└─ pronouns.tsv
```

SQLite may index dictionary entries for speed.

Dictionary files remain user-owned data.

---

# TSV Format

Recommended columns:

```text
source	target	type	lockMode	priority	enabled	note
```

Example:

```text
萧炎	Tiêu Viêm	character	token	100	true	Main character
药老	Dược Lão	character	token	100	true	Master
```

---

# Dictionary Entry Types

Supported types:

```text
Character
Place
Faction
Skill
Cultivation
Title
Pronoun
GeneralTerm
ForbiddenTerm
DoNotTranslate
```

---

# Lock Modes

Each entry supports one lock mode.

---

## Token Lock

Replaces source text with protected token before translation.

Example:

```text
萧炎
↓
[CHAR_001]
```

After translation:

```text
[CHAR_001]
↓
Tiêu Viêm
```

Best for:

```text
Character names
Places
Factions
Unique skills
```

---

## Direct Replace

Replaces source text with target text before translation.

Example:

```text
萧炎
↓
Tiêu Viêm
```

Best for:

```text
Very stable terms
Known names
```

Risk:

AI may rewrite the replaced term.

---

## Hint Only

Does not modify source text.

Adds term as context/hint.

Best for:

```text
Soft terminology
Pronouns
Context-sensitive titles
```

---

# Matching Rules

The matcher must use longest match first.

Example:

```text
云岚宗
云岚
```

If both exist, match:

```text
云岚宗
```

first.

---

# Matching Safety

Avoid partial bad matches.

Entries may support:

```text
Exact Match
Regex
Case Sensitive
Case Insensitive
```

MVP should start with exact matching.

Regex support may be added later.

---

# Token Format

Protected token format:

```text
[TYPE_0001]
```

Examples:

```text
[CHAR_0001]
[PLACE_0002]
[TERM_0003]
```

Tokens must be:

* stable within one request
* easy to detect
* unlikely to appear naturally in source text

---

# Protection Pipeline

Before translation:

```text
Source Segment
↓
Find Dictionary Matches
↓
Apply Lock Mode
↓
Build Protected Segment
↓
Send To Translation Pipeline
```

---

# Restore Pipeline

After translation:

```text
Translated Segment
↓
Validate Tokens
↓
Restore Tokens
↓
Save Result
```

---

# Validation

Check:

```text
Missing Tokens
Broken Tokens
Duplicated Tokens
Unexpected Token Changes
```

Broken token examples:

```text
[CHAR_001
CHAR_001]
[CHAR-001]
```

Invalid output may trigger retry.

---

# Dynamic Glossary Injection

Do not inject the whole dictionary into every prompt.

Only inject entries found in the current segment.

Example:

```text
萧炎=Tiêu Viêm
药老=Dược Lão
```

This reduces token usage.

---

# Dictionary Preview

Before running a large job, the user should be able to preview protection.

Example:

```text
Original:
萧炎望着云岚宗。

Protected:
[CHAR_0001]望着[FACTION_0001]。

Restored:
Tiêu Viêm nhìn Vân Lam Tông.
```

---

# User Actions

Dictionary UI should support:

```text
Add Entry
Edit Entry
Delete Entry
Enable/Disable Entry
Import
Export
Promote To Global
Add To Project Dictionary
```

---

# External Editing

If dictionary files are edited outside the app:

```text
Detect Change
↓
Reload
↓
Re-index
```

The app should not corrupt user-edited files.

---

# Conflict Handling

If multiple entries conflict, show warning.

Example:

```text
灵气 = Linh khí
灵气 = Linh lực
```

Project entry wins, but conflict should be visible.

---

# Integration Points

Dictionary Engine is used by:

```text
Translation Pipeline
Review System
Patch System
Editor Context Actions
Future QT Import
Future Hybrid Translation
```

---

# MVP Requirements

MVP must support:

```text
Project Dictionary
Global Dictionary
TSV Import/Export
Exact Matching
Longest Match First
Token Lock
Direct Replace
Hint Only
Token Restore
Token Validation
```

---

# Out of Scope for MVP

Do not implement initially:

```text
Full QT support
Complex regex rules
Knowledge graph
AI-generated dictionary
Automatic relationship extraction
```

These may be added later.

---

# Design Goal

The Dictionary Engine should make long-form translation stable.

The user should be able to translate thousands of chapters without character names and terminology changing randomly.
