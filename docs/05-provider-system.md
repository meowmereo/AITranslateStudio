# 05-provider-system.md

# Provider System

## Overview

The provider system is responsible for all translation-related external services.

The architecture must support:

* AI providers
* Machine translation providers
* Multiple API keys
* Multiple models
* Failover
* Future providers

Providers must be replaceable.

The application should never depend on a specific vendor.

---

# Design Goals

Required:

```text
Provider Independence
Model Independence
Key Pool Support
Extensibility
Reliability
```

Avoid:

```text
Vendor Lock-in
Hardcoded Models
Hardcoded Endpoints
```

---

# Provider Categories

The system separates providers into two groups.

---

## AI Providers

Large language models.

Examples:

```text
OpenAI
Gemini
Grok
Ollama
OpenRouter
Anthropic
```

Characteristics:

```text
Higher Quality
Higher Cost
Prompt Driven
Context Aware
```

---

## Machine Translation Providers

Traditional translation services.

Examples:

```text
Google Translate
Baidu Translate
DeepL
```

Characteristics:

```text
Cheaper
Faster
Less Context Aware
```

---

# Provider Architecture

Application communicates through interfaces.

```text
Application
↓
ITranslationProvider
↓
Concrete Provider
```

Example:

```text
ITranslationProvider

├─ OpenAIProvider
├─ GeminiProvider
├─ GrokProvider
├─ GoogleTranslateProvider
└─ BaiduTranslateProvider
```

---

# Provider Profile

Users configure provider profiles.

A profile represents:

```text
Provider
Model
Key Pool
Prompt Settings
```

Example:

```text
Profile Name:
Gemini Flash VN

Provider:
Gemini

Model:
gemini-2.5-flash

Keys:
3

Enabled:
Yes
```

---

# Model Handling

Models must not be hardcoded.

Users should be able to enter:

```text
gpt-5
gpt-5-mini
gemini-2.5-pro
gemini-2.5-flash
custom-model
```

Application should store model IDs as strings.

---

# API Key Pool

Each provider profile may contain multiple keys.

Example:

```text
Gemini

Key A
Key B
Key C
```

---

# Key Priority

Default order:

```text
Priority 1
Priority 2
Priority 3
```

---

# Failover

When:

```text
Rate Limited
Quota Exceeded
Temporary Failure
```

The system may automatically switch:

```text
Key A
↓
Key B
↓
Key C
```

without user intervention.

---

# Key Rotation

Future support:

```text
Round Robin
Priority Based
Least Recently Used
```

MVP should use:

```text
Priority Based
```

---

# Provider Capabilities

Providers may support different features.

Examples:

```text
Streaming
Reasoning
JSON Output
Large Context
```

Capabilities should be discoverable.

Avoid provider-specific logic in UI.

---

# Translation Request

All providers should receive a common request model.

Example:

```text
Source Text

Prompt

Model

Temperature

Metadata
```

---

# Translation Response

All providers should return a common response model.

Example:

```text
Translated Text

Usage

Errors

Warnings
```

---

# Usage Tracking

Track:

```text
Input Tokens

Output Tokens

Estimated Cost

Duration
```

Store usage history for reporting.

---

# Connection Test

Each provider must support:

```text
Test Connection
```

without requiring a translation job.

---

# Retry Policy

Retry should be handled centrally.

Examples:

```text
429
503
Timeout
```

Providers should not implement custom retry logic unless necessary.

---

# Timeouts

Every request should have a timeout.

Never allow infinite waiting.

---

# Cancellation

Users must be able to cancel:

```text
Translation Jobs
Review Jobs
Polish Jobs
```

Cancellation should propagate to providers.

---

# Provider Settings

Examples:

```text
Temperature

Top P

Reasoning Budget

Custom Parameters
```

Provider-specific settings should remain flexible.

Store them as JSON.

Avoid schema changes whenever possible.

---

# Security

API keys must not be stored in plain text.

Use encrypted local storage.

Preferred:

```text
Windows DPAPI
```

---

# Logging

Do not log:

```text
API Keys
Secrets
Authentication Tokens
```

Allowed:

```text
Provider Name
Model
Duration
Token Usage
Error Codes
```

---

# Mock Provider

The system must support a local mock provider.

Purpose:

```text
UI Development
Queue Testing
Integration Testing
```

without consuming real API credits.

---

# Future Providers

Expected future support:

```text
OpenRouter
Anthropic
Azure OpenAI
Local Models
Custom REST Providers
```

The architecture should not require redesign.

---

# Design Goal

Adding a new provider should require:

```text
New Provider Class

Minimal Registration

No Changes To Core Logic
```

The application should treat all providers through common interfaces whenever possible.
