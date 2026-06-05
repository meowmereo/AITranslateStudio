# 04-ui-guidelines.md

# UI Guidelines

## Overview

AI Translate Studio is a productivity application.

The UI should prioritize:

* Clarity
* Speed
* Consistency
* Low visual noise
* Long-session usability

The application is expected to be used for hours at a time.

Avoid unnecessary visual complexity.

---

# Design Philosophy

Preferred:

```text
Simple
Clean
Predictable
Efficient
```

Avoid:

```text
Excessive animation
Glass effects everywhere
Complex gradients
Decorative UI
```

The application should feel closer to:

```text
Visual Studio
GitHub Desktop
Azure Data Studio
```

than:

```text
Mobile applications
Marketing websites
```

---

# Layout Structure

The application uses a two-region layout.

```text
┌────────────────────────────────────────────┐
│ Title Bar                                 │
├──────────────┬─────────────────────────────┤
│ Sidebar      │ Main Content Area           │
│              │                             │
│              │                             │
└──────────────┴─────────────────────────────┘
```

---

# Title Bar

The application uses a custom title bar.

Do not use the default Windows title bar.

---

## Current Bootstrap Shell

```text
☰  File              AI Translate Studio              ─  □  ✕
```

Milestone 0 uses a custom dark shell by default.

Current title bar rules:

* The app name is centered across the full window, not just centered between left and right controls.
* The left side contains the sidebar toggle and a `File` menu.
* The right side contains only window controls: minimize, maximize, close.
* Settings is inside the `File` menu, not a separate title-bar icon.
* The `File` dropdown should use MaterialDesign menu styles: `MaterialDesignMenu` and `MaterialDesignMenuItem`.
* Do not use default WPF menu popup colors; menu popup/background/highlight/text colors must stay synchronized with the app dark palette.
* Do not place a separator between `Open Project Folder` and `Settings` in the `File` menu.

Current `File` menu contents:

```text
New Project
Open Project
Save Project
Open Project Folder
Settings
```

Current theme:

```text
Default:
Dark

Palette:
Black / gray surfaces
Muted gray borders
Light text
Blue accent
```

Light and System theme infrastructure still exists, but the bootstrap UI starts in dark mode.

---

## Left Side

Contains:

```text
Sidebar Toggle
File menu
```

Icon:

```text
☰
```

Purpose:

Collapse and expand sidebar.

---

## Center

Contains:

```text
Application Name
```

or

```text
Application Name - Project Name
```

Examples:

```text
AI Translate Studio

AI Translate Studio - My Novel
```

---

## Right Side

Contains:

```text
Minimize
Maximize
Close
```

Layout:

```text
─  □  ✕
```

---

## Window Buttons

Close button should use standard destructive hover behavior.

Example:

```text
Hover Close
→ Red
```

Other buttons should follow theme colors.

---

# Sidebar

Sidebar contains application-level actions.

Not chapter-specific actions.

---

## Expanded Sidebar

Contains:

```text
Dashboard
Projects
Chapters
Dictionary
Jobs
Review
Editor
Export
Settings
```

---

## Collapsed Sidebar

The sidebar collapses completely to `0px`.

No icons or labels remain visible inside the sidebar when collapsed. The title-bar toggle remains visible and reopens it.

Use a short width animation when opening or closing. The current bootstrap animation is approximately `180ms` with ease-in/ease-out timing.

---

## Sidebar Width

Recommended:

```text
Expanded:
240px

Collapsed:
0px
```

---

# Settings Access

Settings should be accessible from the title bar through:

```text
File
↓
Settings
```

Settings should open:

Preferred:

```text
Dedicated Settings Page
```

Avoid:

```text
Complex popup windows
```

---

# Main Content Area

The main content area hosts all pages.

Examples:

```text
Dashboard
Chapters
Dictionary
Jobs
Review
Editor
Export
Settings
```

Only one page should be active at a time.

---

# Navigation

Preferred navigation:

```text
Page-based navigation
```

Avoid:

```text
Multiple floating windows
```

The application should remain a single-window experience.

---

# Theme Support

Required:

```text
Light
Dark
System
```

Theme switching should not require restart.

---

# Accent Colors

Support future customization.

MVP should use a single consistent accent color.

Do not hardcode colors throughout the application.

Use theme resources.

---

# Localization

Required languages:

```text
Vietnamese
English
```

All user-facing strings should support localization.

Avoid hardcoded UI text.

---

# Dashboard Page

Purpose:

Project overview.

Contains:

```text
Project Information

Translation Progress

Recent Jobs

Recent Activity

Quick Actions
```

This is the first page after opening a project.

---

# Chapters Page

Purpose:

Chapter management.

Contains:

```text
Chapter List

Status

Word Count

Actions
```

Supported actions:

```text
Rename
Reorder
Open
Review
Approve
```

---

# Dictionary Page

Purpose:

Dictionary management.

Contains:

```text
Names
Terms
Titles
Places
Factions
Pronouns
```

Support:

```text
Add
Edit
Delete
Import
Export
```

---

# Jobs Page

Purpose:

Queue management.

Contains:

```text
Pending Jobs
Running Jobs
Completed Jobs
Failed Jobs
```

Support:

```text
Pause
Resume
Retry
Cancel
```

---

# Review Page

Purpose:

Review workflow.

Contains:

```text
Review Queue

Status

Patch Suggestions

Approval Actions
```

---

# Editor Page

Purpose:

Chapter editing.

---

## Modes

Support:

```text
Reader Mode
Editor Mode
Review Mode
```

---

## Reader Mode

Default mode.

Displays chapter as normal reading content.

Users should feel like reading a novel.

---

## Editor Mode

Editing-focused layout.

May display:

```text
Source
Translation
```

or

```text
Translation Only
```

depending on settings.

---

## Review Mode

Displays patch diffs.

Example:

```diff
- Wrong Text
+ Correct Text
```

---

# Editor Requirements

Required:

```text
Autosave

Undo

Redo

Find

Replace
```

---

# Context Actions

When text is selected:

Support:

```text
Rewrite

Polish

Review Selection

Add to Dictionary

Protect Term
```

---

# Export Page

Purpose:

Export project outputs.

Contains:

```text
TXT Export

EPUB Export

Export Settings

Preview
```

---

# Dialog Guidelines

Use dialogs for:

```text
Confirmation

Errors

Warnings

Small Forms
```

Avoid dialogs for major workflows.

Major workflows should use pages.

---

# Notifications

Use lightweight notifications.

Examples:

```text
Job Started

Job Completed

Export Finished

Dictionary Imported
```

Avoid intrusive modal dialogs.

---

# Performance Guidelines

UI must remain responsive.

Long-running operations should:

```text
Run in background

Report progress

Support cancellation
```

The UI thread must never be blocked by:

```text
Import

Translation

Export

Database Operations
```

---

# Accessibility

Support:

```text
Keyboard Navigation

Reasonable Font Scaling

Clear Focus States
```

---

# Design Goal

A user should be able to:

* create a project
* translate thousands of chapters
* review translations
* export results

without feeling overwhelmed by the interface.
