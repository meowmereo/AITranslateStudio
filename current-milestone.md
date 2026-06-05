# Current Milestone

## Status

Active

---

# Milestone 0 — Solution Bootstrap

## Goal

Create the initial application foundation and establish the architecture required for future development.

At the end of this milestone:

* Solution builds successfully
* Application launches successfully
* Dependency injection is configured
* Logging is configured
* Navigation shell exists
* Project structure is ready for future implementation

No business features should be implemented yet.

---

# Scope

Allowed:

```text
Solution Structure

Project References

Dependency Injection

Serilog

Application Shell

Navigation Framework

Theme Infrastructure

Localization Infrastructure

Basic Settings Infrastructure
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

Database Schema Implementation
```

Infrastructure and placeholders may be created where necessary.

---

# Required Projects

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

All projects must build successfully.

---

# Required NuGet Packages

## App

```text
MaterialDesignThemes
MaterialDesignColors
CommunityToolkit.Mvvm
Microsoft.Extensions.Hosting
Microsoft.Extensions.DependencyInjection
Serilog
Serilog.Extensions.Hosting
Serilog.Sinks.File
Microsoft.Web.WebView2
```

---

## Infrastructure

```text
Microsoft.EntityFrameworkCore
Microsoft.EntityFrameworkCore.Sqlite
Microsoft.EntityFrameworkCore.Design
Newtonsoft.Json
SharpCompress
DocumentFormat.OpenXml
Polly
```

---

## Providers

```text
Microsoft.Extensions.Http
Newtonsoft.Json
Polly
```

---

## Editor

```text
AvalonEdit
DiffPlex
```

---

## Tests

```text
xUnit
FluentAssertions
Moq
```

---

# Application Shell Requirements

Build the shell described in:

```text
docs/04-ui-guidelines.md
```

Required:

```text
Custom Title Bar

Sidebar Toggle

Settings Button

Window Controls

Main Content Host

Navigation Infrastructure
```

The shell does not need real pages yet.

Placeholders are acceptable.

---

# Navigation Pages

Create placeholders only:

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

No business functionality required.

---

# Theme Infrastructure

Implement:

```text
Light Theme
Dark Theme
System Theme Placeholder
```

Theme switching implementation is optional.

Theme architecture is required.

---

# Localization Infrastructure

Prepare:

```text
Resources/Locales/vi-VN.json
Resources/Locales/en-US.json
```

Only sample keys are required.

No full translation work needed.

---

# Logging

Configure:

```text
Serilog
```

Output location:

```text
logs/
```

Required:

```text
Application Start

Application Shutdown

Unhandled Exception
```

---

# Dependency Injection

Configure:

```text
Host Builder
Service Registration
ViewModel Registration
```

The application should not rely on manual service creation.

---

# Definition of Done

Milestone 0 is complete when:

```text
Solution Builds

No Critical Warnings

Application Starts

Application Shell Appears

Navigation Works

DI Works

Logging Works

Tests Execute Successfully
```

---

# Next Milestone

After Milestone 0:

```text
Milestone 1
Project System
```

Do not begin Milestone 1 until Milestone 0 is fully complete and stable.
