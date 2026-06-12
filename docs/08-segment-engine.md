# 08-segment-engine.md

# Segment Engine

## Overview

The Segment Engine is responsible for splitting chapters into translation units (segments).

Definitions:

```text
Chapter = content unit
Segment = internal job execution unit
Job = workflow / processing unit
```

Segments are the smallest unit processed by:

* Translation
* Review
* Retry
* Validation
* Queue execution

The engine exists to:

* stay within model limits
* reduce failures
* improve recovery
* optimize token usage

Segments are not part of normal Chapter Manager work. The Chapter Manager should manage chapter-level content only. Segment plans are generated from Job setup or Job execution.

---

# Design Goals

Required:

* Deterministic
* Repeatable
* Recoverable
* Provider Independent
* Token Aware

The same chapter should generate the same segment plan unless settings change.

---

# Philosophy

Never send an entire chapter directly to a provider.

Always:

```text
Chapter
↓
Job Setup / Execution
↓
Segments
↓
Translation
↓
Merge
```

This improves:

```text
Reliability
Resume Support
Retry Handling
Cost Tracking
```

---

# Processing Pipeline

```text
Chapter
↓
Normalize
↓
Estimate Tokens
↓
Split
↓
Create Segment Plan
↓
Store Metadata
```

---

# Normalization

Before segmentation:

Normalize:

```text
Line Endings
Whitespace
BOM
```

Avoid modifying actual content meaning.

---

# Segment Settings

Configured by Translation Job setup:

```text
Target Tokens
Maximum Tokens
Overlap Context
Speed / Concurrency Mode
```

Recommended defaults:

```text
Target Tokens: 2500

Maximum Tokens: 3500

Overlap Context: Disabled
```

---

# Why Not Maximum Only

Bad:

```text
Split only at 3500
```

Produces unstable segment sizes.

Preferred:

```text
Target 2500
Hard Limit 3500
```

This creates more predictable jobs.

---

# Splitting Strategy

Priority:

```text
Paragraph
↓
Sentence
↓
Forced Split
```

Never split randomly if a cleaner boundary exists.

---

# Paragraph Boundary

Preferred split point.

Example:

```text
Paragraph 1

Paragraph 2

Paragraph 3
```

Split between paragraphs when possible.

---

# Sentence Boundary

Used when paragraph is too large.

Example:

```text
Sentence.
Sentence.
Sentence.
```

Split between sentences.

---

# Forced Split

Only used when necessary.

Example:

```text
Very large paragraph
```

Split near token limit.

---

# Segment Metadata

Each segment stores:

```text
Segment Id

Chapter Id

Segment Index

Token Count

Start Position

End Position

Hash
```

---

# Segment Ordering

Segments must preserve chapter order.

Example:

```text
Chapter 1

Segment 1
Segment 2
Segment 3
```

Translation order must match segment order.

---

# Segment Status

Supported:

```text
Pending
Translating
Completed
Failed
```

---

# Hashing

Each segment should have a content hash.

Purpose:

```text
Change Detection
Cache Validation
Translation Memory
```

Recommended:

```text
SHA256
```

---

# Overlap Context

Optional feature.

Example:

```text
Segment 1
...
Last Paragraph

Segment 2
First Paragraph
```

Add overlap:

```text
Previous Context
```

to improve continuity.

---

# MVP

Default:

```text
Disabled
```

---

# Segment Preview

Users should be able to preview generated segments from advanced Job setup.

Display:

```text
Segment Number

Token Count

Word Count

Preview Text
```

before translation.

Segment Preview should not live on the Chapter page. It is an advanced job planning view for checking how selected chapters will be chunked before spending provider credits.

---

# Segment Validation

Check:

```text
Empty Segment
Too Large
Invalid Range
Duplicate Segment
```

Invalid plans should not enter queue.

---

# Token Estimation

Use estimation only.

Avoid provider-specific tokenizers in MVP.

Goals:

```text
Fast
Provider Independent
```

---

# Future Tokenizers

May support:

```text
OpenAI Tokenizer
Gemini Tokenizer
Provider Specific Estimation
```

later.

---

# Segment Persistence

Segment plans should be stored.

Purpose:

```text
Resume
Retry
Review
Progress Tracking
```

Store:

```text
Database
+
work/segments
```

Persistence is for job resume, retry, progress tracking, and auditability. Users should not need to manually create, load, or manage persisted segment plans in the normal workflow.

---

# Retry Behavior

When retrying:

```text
Retry Segment
```

not:

```text
Retry Chapter
```

unless explicitly requested.

---

# Translation Pipeline Integration

Each segment follows:

```text
Segment
↓
Dictionary Protection
↓
Prompt Build
↓
Translation
↓
Validation
↓
Restore Tokens
↓
Save Result
```

---

# Merge Rules

Segments should merge back into the original chapter order.

Example:

```text
Segment 1
+
Segment 2
+
Segment 3
↓
Chapter
```

No content reordering.

---

# Version Safety

If a chapter changes:

```text
Source Updated
```

Existing segment plans become invalid.

The system should regenerate segments.

---

# Performance Goals

The engine should handle:

```text
Thousands of Chapters
Hundreds of Thousands of Segments
```

without excessive memory usage.

Process incrementally where possible.

---

# Future Features

Potential additions:

```text
Semantic Splitting
Character-Aware Splitting
Dialogue-Aware Splitting
Provider-Specific Splitting
```

Not required for MVP.

---

# Design Goal

A segment should be:

* Small enough to translate safely
* Large enough to preserve context
* Easy to retry
* Easy to validate
* Easy to merge

The Segment Engine should provide the foundation for reliable large-scale translation workflows.
