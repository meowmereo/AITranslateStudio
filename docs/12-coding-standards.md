# 12-coding-standards.md

# Coding Standards

## Overview

This document defines coding standards for AI Translate Studio.

Goals:

* Consistency
* Maintainability
* Readability
* Predictability

Code should remain understandable after years of development.

---

# General Principles

Prefer:

```text id="8s4r1y"
Simple
Explicit
Maintainable
```

Avoid:

```text id="2l8u3p"
Clever
Overengineered
Magic Behavior
```

---

# Language Version

Use:

```text id="l7w1kg"
C#
Latest Stable
```

Target:

```text id="b2x0ro"
.NET 9
```

---

# Project Structure

Respect architecture boundaries.

Never place code in the wrong layer.

Example:

```text id="1m7k2q"
UI Logic
→ App

Business Logic
→ Core/Application

Database Logic
→ Infrastructure
```

---

# Naming Conventions

## Classes

Use:

```csharp id="4h8s1q"
ProjectService
TranslationJob
ChapterVersion
```

Avoid:

```csharp id="9p1f6v"
ProjSvc
JobMgr
DataThing
```

---

## Interfaces

Prefix:

```csharp id="8r3x4d"
IProjectService
ITranslationProvider
IJobRunner
```

---

## Private Fields

Use:

```csharp id="7n0t5j"
_logger
_projectRepository
```

---

## Local Variables

Use descriptive names.

Example:

```csharp id="6m4j8x"
chapter
segment
providerProfile
```

Avoid:

```csharp id="2q3n9k"
x
tmp
data
```

unless context is obvious.

---

# File Organization

One public type per file.

Preferred:

```text id="1w5v0z"
Project.cs
ProjectService.cs
ProjectRepository.cs
```

Avoid:

```text id="3c8k2b"
Utils.cs
Helpers.cs
Misc.cs
```

---

# Folder Organization

Organize by feature.

Preferred:

```text id="7v6q4r"
Projects/
Chapters/
Translation/
Exporting/
```

Avoid:

```text id="5d9m1p"
Models/
Managers/
Stuff/
```

when the project grows.

---

# Dependency Injection

Use constructor injection.

Example:

```csharp id="0r6t2n"
public ProjectService(
    IProjectRepository repository,
    ILogger<ProjectService> logger)
```

Avoid:

```csharp id="9y4k8m"
ServiceLocator
GlobalContainer
```

---

# Async Rules

Use async/await for:

```text id="8h3v7j"
IO
Database
Network
File Operations
```

---

# Avoid Blocking

Avoid:

```csharp id="1f2m6w"
.Result
.Wait()
```

Use:

```csharp id="4z8n5s"
await
```

instead.

---

# Cancellation

Long-running operations should support:

```csharp id="7q1r4v"
CancellationToken
```

Examples:

```text id="2n6k8x"
Import
Translation
Review
Export
```

---

# Error Handling

Handle expected failures.

Examples:

```text id="6b0p7j"
Network Failure
Missing File
Invalid Configuration
```

---

# Never Swallow Exceptions

Avoid:

```csharp id="3m8r1x"
catch
{
}
```

---

# Logging

Use:

```text id="5v2k7q"
Serilog
```

for application logging.

---

# Log Important Events

Examples:

```text id="7h4j2m"
Project Created
Import Started
Translation Started
Translation Failed
Export Completed
```

---

# Never Log Secrets

Do not log:

```text id="1z8x6v"
API Keys
Access Tokens
Passwords
```

---

# Configuration

Use strongly typed settings classes.

Avoid:

```csharp id="6t4m9p"
Magic Strings Everywhere
```

---

# Constants

Prefer:

```csharp id="8k5n2r"
static readonly
const
```

over repeated literals.

---

# Magic Numbers

Avoid:

```csharp id="9r1k7v"
2500
3500
3
```

scattered throughout code.

Create named constants.

---

# ViewModels

ViewModels should:

```text id="2p7m4x"
Expose State
Expose Commands
```

They should not:

```text id="5v8n1q"
Contain Business Logic
```

---

# Commands

Use:

```text id="1n3q7v"
CommunityToolkit.Mvvm
```

command attributes and patterns.

---

# Views

Views should remain thin.

Code-behind should be minimal.

Prefer:

```text id="9x2m6r"
Binding
Commands
```

over direct event logic.

---

# Core Layer Rules

Core must not reference:

```text id="3h8q1k"
WPF
EF Core
SQLite
HttpClient
Material Design
```

---

# Provider Rules

Providers should:

```text id="8v5m2j"
Translate Requests
Handle Responses
```

They should not:

```text id="6q1n9r"
Contain Queue Logic
Contain UI Logic
```

---

# Repository Rules

Repositories manage persistence.

Repositories should not contain:

```text id="4p8m2v"
Business Rules
Translation Logic
```

---

# Validation

Use:

```text id="1k7v3x"
FluentValidation
```

for complex validation.

Keep validation separate from UI.

---

# Testing

Priority:

```text id="9q4m1r"
Core
Application
```

before UI.

---

# Unit Test Targets

Examples:

```text id="5h8v2n"
Segment Engine
Dictionary Engine
Queue Logic
Patch Application
```

---

# Test Naming

Preferred:

```text id="7m2v5q"
MethodName_Should_DoSomething_WhenCondition
```

Example:

```csharp id="2r8m4v"
Split_Should_CreateThreeSegments_WhenChapterIsLarge
```

---

# Comments

Write comments only when useful.

Prefer:

```text id="6n1v9q"
Clear Code
```

over:

```text id="3v7m2k"
Many Comments
```

---

# Documentation

Public APIs should have:

```text id="8m4q1v"
XML Documentation
```

when appropriate.

---

# Refactoring

Prefer:

```text id="4v9m2q"
Small Continuous Refactoring
```

over:

```text id="7k1v8m"
Large Rewrite
```

---

# Performance

Optimize when necessary.

Do not optimize prematurely.

Measure first.

---

# Security

Never commit:

```text id="5n2q8v"
Secrets
API Keys
Credentials
```

to source control.

---

# Source Control

Commits should be:

```text id="1m8v4q"
Small
Focused
Descriptive
```

Example:

```text id="9v2q7m"
Add project creation workflow

Implement chapter status tracking

Fix segment merge ordering
```

---

# Design Goal

Code should remain understandable by:

* Humans
* Future Contributors
* AI Coding Agents

The project should be able to grow to tens of thousands of lines of code without becoming difficult to maintain.
