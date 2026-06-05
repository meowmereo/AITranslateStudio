# Current Milestone

## Status

Active

---

# Milestone 1 — Project System

## Goal

Implement the project workspace foundation for portable `.ntproj` translation projects.

At the end of this milestone:

* Users can create a project workspace
* Users can open an existing project workspace
* Users can save project metadata
* Recent projects are tracked
* Project folder structure matches `docs/02-project-structure.md`
* `project.json` persists project metadata
* `project.db` is bootstrapped

No import, translation, dictionary, queue, review, or export features should be implemented yet.

---

# Scope

Allowed:

```text
Project Metadata

Project Folder Creation

Project Open/Save

project.json Persistence

project.db Bootstrap

Recent Projects

Project Dashboard Summary
```

Not Allowed:

```text
Translation Logic

Dictionary Engine

Provider Implementation

Queue Execution

Import System

Export System

Review System

Full Database Schema Implementation
```

Infrastructure and placeholders may be created where necessary.

---

# Required Project Folder

```text
NovelName.ntproj/
├─ project.json
├─ project.db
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

# Definition of Done

Milestone 1 is complete when:

```text
Solution Builds

Tests Execute Successfully

User Can Create Project

User Can Open Project

User Can Save Project Metadata

User Can Reopen Recent Project

Project Folder Is Generated Correctly

Project Metadata Persists
```

---

# Next Milestone

After Milestone 1:

```text
Milestone 2
Import System
```

Do not begin Milestone 2 until Milestone 1 is fully complete and stable.
