# 01-architecture.md

# AI Translate Studio Architecture

## Overview

AI Translate Studio is a Windows desktop application designed for project-based AI-assisted translation of long-form text content, especially novels and chapter-based works.

The architecture prioritizes:

* Stability
* Maintainability
* Clear separation of responsibilities
* Long-term scalability
* Minimal coupling between UI and business logic

The application follows a layered architecture built around MVVM and dependency injection.

---

# High Level Architecture

```text
UI Layer
    ↓
Application Layer
    ↓
Core Layer
    ↓
Infrastructure / Providers
```

Responsibilities flow downward.

Dependencies should never flow upward.

---

# Solution Structure

```text
AITranslateStudio.App
AITranslateStudio.Core
AITranslateStudio.Application
AITranslateStudio.Infrastructure
AITranslateStudio.Providers
AITranslateStudio.Editor
AITranslateStudio.Plugins
AITranslateStudio.Tests
```

---

# Layer Responsibilities

## AITranslateStudio.App

Purpose:

User interface.

Contains:

* Views
* ViewModels
* Navigation
* Theme management
* Localization
* Dialogs
* App shell

Must not contain:

* Translation logic
* Queue logic
* Dictionary logic
* Database logic

The UI should only coordinate user interaction and call application services.

---

## AITranslateStudio.Core

Purpose:

Pure domain layer.

Contains:

* Domain models
* Domain rules
* Value objects
* Core algorithms

Examples:

* Chapter
* Segment
* Project
* TranslationJob
* DictionaryEntry
* ReviewPatch

Core must remain independent.

Core must not depend on:

* WPF
* EF Core
* SQLite
* HttpClient
* Provider SDKs
* File system APIs

Core should be testable without UI or database.

---

## AITranslateStudio.Application

Purpose:

Use-case layer.

Contains application workflows.

Examples:

* CreateProject
* ImportNovel
* BuildSegments
* StartTranslationJob
* ExportNovel
* ApplyReviewPatch

Application coordinates Core objects and external services.

Application should depend on Core.

Application should not depend on WPF.

---

## AITranslateStudio.Infrastructure

Purpose:

Technical implementation layer.

Contains:

* SQLite
* File system
* Project storage
* Settings
* Logging
* Archive extraction
* EPUB generation
* DOCX reading

Infrastructure implements interfaces defined by Application/Core.

---

## AITranslateStudio.Providers

Purpose:

Translation providers.

Contains:

### AI Providers

Examples:

* OpenAI
* Gemini
* Grok
* Ollama

### Machine Translation Providers

Examples:

* Google Translate
* Baidu Translate
* DeepL

AI providers and machine translation providers must remain separated.

Providers should be replaceable.

Providers must support custom model names whenever possible.

---

## AITranslateStudio.Editor

Purpose:

Editing and review features.

Contains:

* AvalonEdit integration
* Diff engine
* Patch preview
* Review UI helpers
* Editor utilities

Editor-specific code should not leak into Core.

---

## AITranslateStudio.Plugins

Purpose:

Future expansion.

Examples:

* QT integration
* Hybrid translation mode
* Web import
* OCR support

MVP does not require plugin implementation.

Only extension points should be prepared.

---

## AITranslateStudio.Tests

Purpose:

Unit and integration tests.

Priority test targets:

* Core
* Application

Infrastructure and UI should only receive targeted testing.

---

# Dependency Rules

Allowed:

```text
App
 ├─ Application
 ├─ Infrastructure
 ├─ Providers
 └─ Editor

Application
 └─ Core

Infrastructure
 ├─ Core
 └─ Application

Providers
 ├─ Core
 └─ Application

Editor
 ├─ Core
 └─ Application
```

Not allowed:

```text
Core → WPF
Core → Infrastructure
Core → Providers

Application → WPF

Providers → App
```

---

# Dependency Injection

All services should be registered through dependency injection.

Avoid manual singleton patterns.

Prefer:

```text
Interfaces
+
Dependency Injection
```

over:

```text
Static Global Services
```

---

# Data Ownership

Projects own their own data.

Each project is isolated.

Project data includes:

* Chapters
* Segments
* Jobs
* Dictionaries
* Translation memory
* Reviews
* Outputs

Global settings may exist, but project-level data has priority.

---

# Translation Pipeline

Standard workflow:

```text
Import
↓
Chapter Detection
↓
Segment Generation
↓
Dictionary Protection
↓
Translation
↓
Validation
↓
Merge
↓
Review
↓
Approval
↓
Export
```

Each stage should be independently testable.

---

# UI Philosophy

The application should behave as a productivity tool.

Design goals:

* Fast
* Clean
* Predictable
* Keyboard-friendly

Avoid unnecessary visual complexity.

Prioritize workflow efficiency over animations.

---

# MVP Scope

Required:

* Project system
* Import system
* Chapter manager
* Segment engine
* Provider system
* Job queue
* Dictionary engine
* Review/editor
* TXT export
* EPUB export

Not required:

* OCR
* PDF processing
* Manga editor
* Cloud sync
* Web crawler
* Mobile application

---

# Architecture Goal

The system should be able to translate and manage:

* Thousands of chapters
* Hundreds of thousands of segments
* Large dictionaries
* Multiple AI providers

without requiring architectural redesign.
