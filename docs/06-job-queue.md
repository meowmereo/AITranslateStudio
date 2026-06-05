# 06-job-queue.md

# Job Queue System

## Overview

The Job Queue System is responsible for executing long-running operations safely.

Examples:

* Translation
* Retry Failed
* Retranslation
* Review
* Polish
* Chapter Merge
* Export

The queue is one of the most critical systems in the application.

---

# Design Goals

Required:

* Reliability
* Recoverability
* Progress Tracking
* Resume Support
* Low Resource Usage

The queue must support very large projects.

Examples:

```text
100 chapters
1000 chapters
5000 chapters
```

without architectural changes.

---

# Philosophy

Default behavior:

```text
Safe
Predictable
Sequential
```

Preferred over:

```text
Aggressive
Highly Parallel
Risky
```

---

# Queue Structure

Hierarchy:

```text
Project
↓
Job
↓
Chapter
↓
Segment
```

Example:

```text
Translation Job
 ├─ Chapter 1
 │   ├─ Segment 1
 │   ├─ Segment 2
 │   └─ Segment 3
 │
 ├─ Chapter 2
 │   ├─ Segment 1
 │   └─ Segment 2
 │
 └─ Chapter 3
```

---

# Job Types

Supported MVP jobs:

```text
Translate
RetryFailed
Retranslate
Polish
Review
MergeChapter
```

---

# Translate Job

Purpose:

Generate first-pass translation.

Pipeline:

```text
Source
↓
Dictionary Protection
↓
Translation
↓
Validation
↓
Merge
↓
Raw Translation
```

---

# RetryFailed Job

Purpose:

Retry failed segments only.

Avoid retranslating successful segments.

---

# Retranslate Job

Purpose:

Generate a new translation version.

Must not overwrite existing approved content.

---

# Polish Job

Purpose:

Improve style and readability.

Input:

```text
Existing Translation
```

Output:

```text
Polished Translation
```

---

# Review Job

Purpose:

Analyze translation quality.

Produces:

```text
Review Patches
Warnings
Reports
```

Does not directly modify content.

---

# MergeChapter Job

Purpose:

Combine translated segments into chapter output.

---

# Job States

Supported states:

```text
Pending
Running
Paused
Completed
Failed
Cancelled
```

---

# State Transitions

Allowed:

```text
Pending
↓
Running
↓
Completed
```

```text
Pending
↓
Running
↓
Paused
↓
Running
```

```text
Running
↓
Failed
```

```text
Running
↓
Cancelled
```

---

# Queue Execution Model

Default:

```text
Concurrent Jobs = 1
Concurrent Segments = 1
```

This is intentional.

Reliability is preferred over maximum speed.

---

# Future Concurrency

May allow:

```text
2
3
5
```

concurrent segments.

Not required for MVP.

---

# Progress Tracking

Track:

```text
Total Chapters
Completed Chapters

Total Segments
Completed Segments

Current Chapter
Current Segment
```

Display progress continuously.

---

# Checkpoints

Jobs must create checkpoints.

Example:

```text
Completed:
Chapter 1
Chapter 2

Current:
Chapter 3 Segment 5
```

---

# Resume Support

After restart:

```text
Open Project
↓
Restore Queue
↓
Resume
```

The user should not lose progress.

---

# Failure Handling

A single failed segment must not terminate the entire job.

Preferred:

```text
Segment Failed
↓
Mark Failed
↓
Continue
```

---

# Retry Policy

Segment retry count:

```text
Default = 3
```

After limit:

```text
Mark Failed
```

and continue.

---

# Provider Failover

When a provider fails:

```text
Current Key
↓
Next Key
```

according to provider configuration.

---

# Segment Processing Pipeline

Each segment follows:

```text
Segment
↓
Protect Terms
↓
Build Prompt
↓
Translate
↓
Validate
↓
Restore Terms
↓
Store Result
```

---

# Validation

Validate:

```text
Empty Output
Broken Tokens
Missing Protected Terms
Invalid Response
```

Invalid output may trigger retry.

---

# Queue Persistence

Queue state must be stored.

Do not keep queue state only in memory.

Required persistence:

```text
Job Status
Progress
Retries
Failures
Checkpoint
```

---

# Cancellation

User may cancel:

```text
Current Job
```

Cancellation should:

```text
Finish Current Operation
↓
Stop Safely
```

Avoid corrupting state.

---

# Logging

Log:

```text
Job Started
Job Completed
Job Failed
Provider Error
Retry Events
```

---

# Notifications

Recommended notifications:

```text
Translation Started

Translation Completed

Job Failed

Export Completed
```

Avoid excessive notifications.

---

# Queue UI

The Jobs page should display:

```text
Pending Jobs

Running Jobs

Completed Jobs

Failed Jobs
```

Each job should show:

```text
Status
Progress
Duration
Provider
```

---

# Job History

Store historical jobs.

Users should be able to review:

```text
What Ran

When

Duration

Result
```

---

# Safety Rules

Never overwrite:

```text
Approved Translation
Final Translation
```

without explicit user confirmation.

---

# Performance Goals

The queue should support:

```text
Thousands of Chapters

Hundreds of Thousands of Segments
```

without redesign.

---

# Design Goal

The queue should behave like a production job system.

A user should be able to:

* Start a translation
* Close the application
* Reopen the application
* Resume translation

without losing progress.
