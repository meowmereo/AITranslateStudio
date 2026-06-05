# 03-database-schema.md

# Database Schema

## Overview

AI Translate Studio uses SQLite as the project database.

Database responsibilities:

* Metadata
* Progress tracking
* Queue state
* Dictionary index
* Review data
* Version history

The database is not intended to be the primary storage location for novel text files.

Text files remain stored in the project folder.

---

# Design Principles

## Rule 1

Database stores state.

Files store content.

---

## Rule 2

Every major object must have a stable ID.

IDs must not depend on filenames.

---

## Rule 3

Deleted records should be soft-deleted whenever possible.

---

## Rule 4

All timestamps should use UTC.

---

# Projects

Represents a translation project.

```sql id="m8hsyj"
Projects
```

| Column         | Type     |
| -------------- | -------- |
| Id             | Guid     |
| Title          | Text     |
| Author         | Text     |
| Translator     | Text     |
| SourceLanguage | Text     |
| TargetLanguage | Text     |
| Description    | Text     |
| CoverPath      | Text     |
| CreatedAtUtc   | DateTime |
| UpdatedAtUtc   | DateTime |

---

# Chapters

Represents a logical chapter.

```sql id="66wh9t"
Chapters
```

| Column                  | Type     |
| ----------------------- | -------- |
| Id                      | Guid     |
| ProjectId               | Guid     |
| ChapterNumber           | Integer  |
| Title                   | Text     |
| SourceFilePath          | Text     |
| RawTranslationPath      | Text     |
| PolishedTranslationPath | Text     |
| FinalTranslationPath    | Text     |
| WordCount               | Integer  |
| Status                  | Integer  |
| CreatedAtUtc            | DateTime |
| UpdatedAtUtc            | DateTime |

---

# Chapter Status

```text id="xv84pz"
0 PendingTranslation
1 Translating
2 Translated
3 Reviewing
4 Approved
5 Exported
```

---

# Segments

Represents chapter segments.

```sql id="a4l1zm"
Segments
```

| Column         | Type     |
| -------------- | -------- |
| Id             | Guid     |
| ChapterId      | Guid     |
| SegmentIndex   | Integer  |
| SourceTextHash | Text     |
| TokenCount     | Integer  |
| StartPosition  | Integer  |
| EndPosition    | Integer  |
| Status         | Integer  |
| CreatedAtUtc   | DateTime |

---

# Segment Status

```text id="r66dzg"
0 Pending
1 Translating
2 Completed
3 Failed
```

---

# TranslationJobs

Represents queue jobs.

```sql id="9tvmn2"
TranslationJobs
```

| Column        | Type     |
| ------------- | -------- |
| Id            | Guid     |
| ProjectId     | Guid     |
| JobType       | Integer  |
| Status        | Integer  |
| ProviderId    | Guid     |
| StartedAtUtc  | DateTime |
| FinishedAtUtc | DateTime |
| ErrorMessage  | Text     |

---

# Job Types

```text id="b0i5qe"
0 Translate
1 RetryFailed
2 Retranslate
3 Polish
4 Review
5 MergeChapter
```

---

# Job Status

```text id="xzj7c9"
0 Pending
1 Running
2 Paused
3 Completed
4 Failed
5 Cancelled
```

---

# JobItems

Tracks work units inside a job.

```sql id="4p7q8q"
JobItems
```

| Column       | Type    |
| ------------ | ------- |
| Id           | Guid    |
| JobId        | Guid    |
| SegmentId    | Guid    |
| Status       | Integer |
| RetryCount   | Integer |
| ErrorMessage | Text    |

---

# ProviderProfiles

Stores provider configuration.

```sql id="3y06nm"
ProviderProfiles
```

| Column       | Type     |
| ------------ | -------- |
| Id           | Guid     |
| Name         | Text     |
| ProviderType | Text     |
| ModelId      | Text     |
| IsEnabled    | Boolean  |
| Priority     | Integer  |
| CreatedAtUtc | DateTime |

---

# ApiKeys

Stores provider key references.

Actual secrets should remain encrypted.

```sql id="yxm2je"
ApiKeys
```

| Column            | Type     |
| ----------------- | -------- |
| Id                | Guid     |
| ProviderProfileId | Guid     |
| DisplayName       | Text     |
| EncryptedValue    | Text     |
| IsEnabled         | Boolean  |
| Priority          | Integer  |
| LastUsedAtUtc     | DateTime |

---

# DictionaryEntries

Unified dictionary table.

```sql id="4nj4ko"
DictionaryEntries
```

| Column    | Type    |
| --------- | ------- |
| Id        | Guid    |
| ProjectId | Guid?   |
| Type      | Integer |
| Source    | Text    |
| Target    | Text    |
| LockMode  | Integer |
| Priority  | Integer |
| IsEnabled | Boolean |
| Notes     | Text    |

ProjectId NULL means global dictionary.

---

# Dictionary Types

```text id="l8sk1w"
0 Character
1 Place
2 Faction
3 Skill
4 Cultivation
5 Title
6 Pronoun
7 GeneralTerm
```

---

# Lock Modes

```text id="vif9ek"
0 TokenLock
1 DirectReplace
2 HintOnly
```

---

# ReviewPatches

Stores AI review patches.

```sql id="6kww7h"
ReviewPatches
```

| Column       | Type     |
| ------------ | -------- |
| Id           | Guid     |
| ChapterId    | Guid     |
| SegmentId    | Guid     |
| FindText     | Text     |
| ReplaceText  | Text     |
| Reason       | Text     |
| IsApplied    | Boolean  |
| CreatedAtUtc | DateTime |

---

# ChapterVersions

Version history.

```sql id="b4ym11"
ChapterVersions
```

| Column        | Type     |
| ------------- | -------- |
| Id            | Guid     |
| ChapterId     | Guid     |
| VersionNumber | Integer  |
| VersionType   | Integer  |
| FilePath      | Text     |
| CreatedAtUtc  | DateTime |

---

# Version Types

```text id="h0n8h4"
0 RawTranslation
1 Polished
2 ManualEdit
3 Final
```

---

# TranslationMemory

Future feature.

Do not implement in MVP.

Reserve schema.

```sql id="2kpv2n"
TranslationMemory
```

| Column        | Type     |
| ------------- | -------- |
| Id            | Guid     |
| SourceHash    | Text     |
| SourceText    | Text     |
| TargetText    | Text     |
| UsageCount    | Integer  |
| LastUsedAtUtc | DateTime |

---

# ApplicationSettings

Stores project-specific settings.

```sql id="6bj1gf"
ApplicationSettings
```

| Column | Type |
| ------ | ---- |
| Id     | Guid |
| Key    | Text |
| Value  | Text |

---

# Indexing Recommendations

Create indexes for:

```text id="x80t5r"
Chapters(ProjectId)

Segments(ChapterId)

TranslationJobs(ProjectId)

DictionaryEntries(ProjectId)

DictionaryEntries(Source)

ReviewPatches(ChapterId)

JobItems(JobId)
```

---

# Migration Policy

Database schema changes must use EF Core migrations.

Never modify production databases manually.

---

# Future Tables

Potential future additions:

```text id="n1e9k4"
Characters
Relationships
KnowledgeGraph
ExportProfiles
PromptProfiles
PluginData
```

These should not be added until required.

---

# MVP Goal

The schema should comfortably support:

* thousands of chapters
* hundreds of thousands of segments
* multiple providers
* multiple API keys
* multiple review passes

without redesigning the database structure.
