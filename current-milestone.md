# Current Milestone

## Status

Active

---

# Milestone 11 — AI Review / Patch System

## Goal

Add a safe patch-based AI review foundation.

At the end of this milestone:

* AI review can produce patch objects
* Patches use find/replace/reason/chapter/segment metadata
* Patches can be previewed before applying
* Accepted patches modify text safely
* Rejected patches are recorded
* Patch history is persisted

No TXT export, EPUB export, full chapter rewrite review, or unsafe auto-apply should be implemented yet.

---

# Scope

Allowed:

```text
Review Patch Model

Find Replace Reason Patch Format

Chapter And Segment Metadata

Diff Preview

Accept Patch

Reject Patch

Edit Patch

Safe Dictionary-Level Auto Apply

Patch History
```

Not Allowed:

```text
Full Chapter Rewrite

TXT Export

EPUB Export

Unsafe Bulk Apply

Changing Approved Locked Chapters Without Explicit Unlock
```

---

# Definition of Done

Milestone 11 is complete when:

```text
Solution Builds

Tests Execute Successfully

AI Review Can Produce Patches

Patches Can Be Previewed

Accepted Patches Modify Text Safely

Rejected Patches Are Recorded
```

---

# Next Milestone

After Milestone 11:

```text
Milestone 12
TXT Export
```

Do not begin Milestone 12 until Milestone 11 is fully complete and stable.
