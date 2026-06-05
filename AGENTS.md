# AGENTS.md

## Project

AI Translate Studio

Windows desktop application for project-based AI-assisted novel translation.

## Tech Stack

* C# / .NET 9
* WPF
* MaterialDesignInXaml
* SQLite
* Newtonsoft.Json
* CommunityToolkit.Mvvm
* AvalonEdit
* WebView2

## Architecture

Projects:

* AITranslateStudio.App
* AITranslateStudio.Core
* AITranslateStudio.Application
* AITranslateStudio.Infrastructure
* AITranslateStudio.Providers
* AITranslateStudio.Editor
* AITranslateStudio.Plugins
* AITranslateStudio.Tests

Rules:

* Core must remain framework-independent.
* Business logic belongs in Core/Application.
* Views must stay thin.
* Use MVVM.
* Use dependency injection.
* Prefer async/await.
* Do not hardcode AI model names.
* Do not store secrets in source code.

## Translation Principles

* Separate AI providers and machine translation providers.
* Keep project data isolated.
* Prefer patch-based review over full rewrite.
* Dictionary and terminology consistency are higher priority than prompt complexity.
* EPUB output must remain Calibre/Sigil friendly.

## Before Making Large Changes

Read:

* docs/architecture.md
* docs/current-plan.md
* docs/project-structure.md
