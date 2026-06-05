# 11-settings-localization.md

# Settings & Localization

## Overview

The Settings System is responsible for application-wide configuration.

Settings should remain separate from project data.

Projects contain project-specific configuration.

The application contains global configuration.

---

# Design Goals

Required:

* Simple
* Predictable
* Human-readable
* Easy to reset
* Easy to extend

Settings should survive application updates.

---

# Settings Scope

Two levels exist:

```text id="w9m2jc"
Application Settings
Project Settings
```

---

# Application Settings

Shared across all projects.

Examples:

```text id="l0c1sy"
Language
Theme
Provider Profiles
Default Paths
Backup Settings
```

---

# Project Settings

Stored inside project.

Examples:

```text id="ymc7xk"
Source Language
Target Language
Export Preferences
Segment Settings
Project Dictionary
```

---

# Settings Storage

Recommended:

```text id="v36qmd"
JSON
```

Example:

```text id="s4zy5x"
settings.json
```

Application settings should not require SQLite.

---

# App Data Location

Recommended:

```text id="8z4sny"
%AppData%/AITranslateStudio/
```

Contains:

```text id="7u5p2f"
settings.json
provider-profiles.json
global-dictionaries/
logs/
```

---

# Settings Page

Access:

```text id="xw6l1p"
Title Bar
↓
Settings Button
```

---

# Settings Categories

Recommended categories:

```text id="bx0h8x"
General
Appearance
Language
Providers
Paths
Backup
Advanced
About
```

---

# General Settings

Examples:

```text id="pj5tvy"
Open Last Project

Check For Updates

Confirm Before Exit
```

---

# Appearance

Supported themes:

```text id="58q9zj"
Light
Dark
System
```

---

# Theme Switching

Theme changes should apply:

```text id="zlx0eo"
Immediately
```

No restart required.

---

# Accent Color

Future support.

Examples:

```text id="v2r7o5"
Blue
Purple
Green
Custom
```

Not required for MVP.

---

# Language Settings

Required languages:

```text id="3w0jsv"
Vietnamese
English
```

---

# Language Selection

Examples:

```text id="5a3xvv"
vi-VN
en-US
```

---

# Localization Strategy

All user-facing text should use localization resources.

Avoid:

```text id="b3l8yd"
Hardcoded Strings
```

inside:

```text id="5d5ykt"
Views
ViewModels
```

---

# Resource Structure

Recommended:

```text id="vv6gcz"
Resources/
└─ Locales/
   ├─ vi-VN.json
   └─ en-US.json
```

---

# Localization Keys

Example:

```json id="jlwm2w"
{
  "Menu.NewProject": "New Project",
  "Menu.OpenProject": "Open Project"
}
```

---

# Missing Keys

Fallback:

```text id="10jj9q"
Current Language
↓
English
↓
Key Name
```

---

# Provider Settings

Purpose:

Manage provider profiles.

---

# Provider Configuration

Users should be able to:

```text id="wq2h1o"
Add Provider
Edit Provider
Delete Provider
Enable Provider
Disable Provider
```

---

# Provider Profiles

Each profile contains:

```text id="kx0flx"
Name
Provider
Model
Key Pool
Priority
Settings
```

---

# API Keys

Users should be able to:

```text id="jlwm4v"
Add Key
Disable Key
Test Key
Reorder Key
```

---

# Model Configuration

Models should remain:

```text id="bj2ozw"
User Editable
```

Never hardcode supported models.

---

# Paths Settings

Examples:

```text id="1aljdb"
Default Project Folder

Export Folder

Backup Folder
```

---

# Backup Settings

Purpose:

Prevent project loss.

---

# Backup Options

Examples:

```text id="w7zb2k"
Disabled

Daily

Weekly

Before Major Jobs
```

---

# Snapshot Support

Users should be able to create:

```text id="t0dgt9"
Project Snapshot
```

manually.

---

# Advanced Settings

Examples:

```text id="hl4ryy"
Worker Count

Retry Count

Timeouts

Developer Mode
```

---

# Developer Mode

Optional.

May expose:

```text id="mh6dhy"
Logs
Debug Information
Provider Responses
```

---

# About Page

Contains:

```text id="7y2h0m"
Application Name

Version

License

Third Party Libraries
```

---

# Reset Settings

Support:

```text id="3pl0t4"
Reset To Default
```

for application settings.

Project data must not be affected.

---

# Import / Export Settings

Future support.

Examples:

```text id="7wx6ib"
Export Settings
Import Settings
Provider Profiles
```

Not required for MVP.

---

# Global Dictionaries

Application-level dictionaries should live under:

```text id="wbjb0s"
global-dictionaries/
```

Examples:

```text id="f1d0vh"
names.tsv
terms.tsv
titles.tsv
```

---

# Logging Settings

Examples:

```text id="s7k28r"
Log Level

Log Retention

Open Log Folder
```

---

# Security

Do not store:

```text id="9m0j1k"
API Keys
Secrets
```

in plain text settings.

Use encrypted storage.

---

# Settings Migration

Future versions may add new settings.

The application should:

```text id="v8v7gq"
Detect Missing Values
Apply Defaults
```

without breaking old installations.

---

# Performance Goals

Settings should:

```text id="5h9rjv"
Load Quickly
Save Quickly
Remain Human Readable
```

---

# Design Goal

A user should be able to:

* Install the application
* Configure language
* Configure providers
* Configure paths
* Configure backups

without editing files manually.

Advanced users should still be able to inspect and modify configuration files when needed.
