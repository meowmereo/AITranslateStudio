# Current Milestone

## Status

Active

---

# Milestone 6 — Provider System

## Goal

Implement provider abstractions and a safe local mock provider foundation.

At the end of this milestone:

* AI providers and machine translation providers are separated
* Provider interfaces support custom model IDs
* Provider profiles can describe provider type, model, settings, and key pool references
* API key pool models support priority-based failover
* Provider capabilities are discoverable
* A connection test contract exists
* A local mock provider can translate test text without external services
* Provider settings UI exists at a basic level

No real provider API integration, translation queue execution, dictionary engine, review, or export features should be implemented yet.

---

# Scope

Allowed:

```text
AI Provider Interface

Machine Translation Provider Interface

Translation Request/Response Models

Provider Profile Model

Custom Model String Support

API Key Pool Model

Priority Failover Model

Connection Test Contract

Mock Provider

Basic Provider Settings UI
```

Not Allowed:

```text
Real API Calls

Provider SDK Integration

Queue Execution

Secret Logging

Plaintext Secret Persistence

Dictionary Engine

Review System

Export System
```

Infrastructure and placeholders may be created where necessary.

---

# Definition of Done

Milestone 6 is complete when:

```text
Solution Builds

Tests Execute Successfully

Provider Settings UI Exists

API Key References Can Be Modeled Safely

Mock Provider Can Translate Test Text

Provider Interface Supports Custom Model IDs

Provider Key Failover Is Deterministic
```

---

# Next Milestone

After Milestone 6:

```text
Milestone 7
Translation Queue / Job System
```

Do not begin Milestone 7 until Milestone 6 is fully complete and stable.
