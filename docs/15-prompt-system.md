# 15-prompt-system.md

# Prompt System

## Overview

Prompt construction must remain predictable, token-efficient, and provider-independent.

---

# Prompt Layers

The system contains:

```text
Core Prompt
Style Prompt
Dynamic Context
Segment Content
```

---

# Core Prompt

Purpose:

Prevent bad AI behavior.

Core prompt is locked.

Users cannot modify it.

Examples:

```text
Return only translated content.

Do not explain.

Do not summarize.

Do not add notes.

Do not add introductions.

Do not add conclusions.

Preserve formatting.
```

---

# Style Prompt

Purpose:

User preference.

Editable.

Examples:

```text
Use modern Vietnamese.

Use formal tone.

Use light novel style.

Use wuxia terminology.
```

---

# Dynamic Context

Generated automatically.

Examples:

```text
Glossary

Character Names

Protected Terms
```

Only include relevant entries.

---

# Segment Content

Contains:

```text
Source Text
```

or

```text
Source Text
+
QT Conversion
```

for future hybrid mode.

---

# Validation Rules

Reject responses that:

```text
Are empty

Contain assistant introductions

Contain explanations

Contain notes

Contain broken tokens
```

---

# Review Prompt

Purpose:

Generate patches.

Output:

```json
{
  "find": "",
  "replace": "",
  "reason": ""
}
```

Avoid full rewrites.

---

# Polish Prompt

Purpose:

Improve style.

Rules:

```text
Do not change names.

Do not change glossary terms.

Do not remove content.

Do not summarize.
```

---

# Future Prompt Types

```text
Translate
Review
Polish
Consistency Check
Terminology Check
```

Each should remain independent.

---

# Design Goal

Prompt complexity should remain low.

Dictionary quality and workflow quality should provide most of the consistency, not excessively large prompts.
