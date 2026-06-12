# Feature: Pre-Translate Glossary Build Job

## Goal

Implement a new pre-translation job that analyzes repeated source terms/phrases, asks AI to classify and translate them, then lets the user approve them into the Project Glossary.

This job runs before the main Translation Job.

It does not translate chapters. It only prepares glossary suggestions.

---

## Pipeline

```txt
Project Text / Chapters
↓
Repeated Phrase Analyzer
↓
Phrase Candidate Filter
↓
Batch candidates
↓
AI Glossary Suggestion
↓
Validate AI JSON result
↓
Show suggestions table
↓
User approves / edits / ignores
↓
Add approved entries to Project Glossary
```

---

## Job Name

Internal name:

```txt
GlossaryBuildJob
```

UI name:

```txt
AI Glossary Builder
```

---

## User Settings

Add job config:

```csharp
public sealed class GlossaryBuildJobConfig
{
    public string ProjectId { get; set; } = "";

    public int MinPhraseLength { get; set; } = 2;
    public int MaxPhraseLength { get; set; } = 8;
    public int MinOccurrences { get; set; } = 3;
    public int MaxCandidates { get; set; } = 300;

    public int BatchSize { get; set; } = 30;
    public int SampleContextsPerTerm { get; set; } = 2;
    public int MaxContextCharsPerSample { get; set; } = 120;

    public bool ExcludeExistingGlossaryEntries { get; set; } = true;
    public bool MergeNestedPhrases { get; set; } = true;
    public bool UseAiClassification { get; set; } = true;
}
```

Default values should be used if the UI has not implemented all options yet.

---

## Required Models

### PhraseCandidate

```csharp
public sealed class PhraseCandidate
{
    public string Id { get; set; } = "";
    public string ProjectId { get; set; } = "";
    public string SourceText { get; set; } = "";

    public int OccurrenceCount { get; set; }
    public int PhraseLength { get; set; }
    public double Score { get; set; }

    public List<string> SampleContexts { get; set; } = new();

    public string Status { get; set; } = "Candidate";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
```

### GlossarySuggestion

```csharp
public sealed class GlossarySuggestion
{
    public string Id { get; set; } = "";
    public string ProjectId { get; set; } = "";
    public string JobId { get; set; } = "";

    public string SourceText { get; set; } = "";
    public string TargetText { get; set; } = "";

    public GlossaryEntryType Type { get; set; }
    public GlossaryStrategy Strategy { get; set; }
    public GlossarySuggestionStatus Status { get; set; }

    public double Confidence { get; set; }
    public int OccurrenceCount { get; set; }

    public List<string> SampleContexts { get; set; } = new();
    public string? Note { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
```

### ProjectGlossaryEntry

```csharp
public sealed class ProjectGlossaryEntry
{
    public string Id { get; set; } = "";
    public string ProjectId { get; set; } = "";

    public string SourceText { get; set; } = "";
    public string TargetText { get; set; } = "";

    public GlossaryEntryType Type { get; set; }
    public GlossaryStrategy Strategy { get; set; }

    public bool Enabled { get; set; } = true;
    public bool CaseSensitive { get; set; } = true;

    public int Priority { get; set; }
    public int OccurrenceCount { get; set; }

    public string? Note { get; set; }
    public string? CreatedFromSuggestionId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
```

---

## Required Enums

```csharp
public enum GlossaryEntryType
{
    CharacterName,
    Location,
    Organization,
    SkillOrTechnique,
    ItemOrArtifact,
    CultivationTerm,
    TitleOrHonorific,
    SpeciesOrRace,
    RealmOrLevel,
    CommonPhrase,
    PronounOrAddressing,
    Unknown,
    Ignore
}
```

```csharp
public enum GlossaryStrategy
{
    ProtectThenReplace,
    ReplaceBeforeTranslate,
    PromptOnly,
    TranslateOnly,
    Ignore,
    ReviewOnly
}
```

```csharp
public enum GlossarySuggestionStatus
{
    Candidate,
    Suggested,
    Approved,
    Edited,
    Ignored,
    Conflict,
    Error
}
```

---

## Analyzer Requirements

Create a local analyzer service:

```txt
RepeatedPhraseAnalyzer
```

Responsibilities:

```txt
- Read project/chapter text.
- Extract repeated phrases.
- Count occurrences.
- Keep candidates with count >= MinOccurrences.
- Generate 1-3 short sample contexts for each candidate.
- Score candidates.
- Return top MaxCandidates candidates.
```

For Chinese text, phrase length means character count.

Example candidates:

```txt
林凡
青云宗
灵气
九转金身诀
```

---

## Candidate Filter Requirements

Create:

```txt
PhraseCandidateFilter
```

Responsibilities:

```txt
- Remove obvious noisy candidates.
- Remove existing glossary entries if ExcludeExistingGlossaryEntries = true.
- Prefer longer nested phrases when MergeNestedPhrases = true.
```

Example:

```txt
青云
青云宗
云宗
```

Prefer:

```txt
青云宗
```

---

## AI Suggestion Requirements

Create:

```txt
AiGlossarySuggestionService
```

Responsibilities:

```txt
- Split candidates into batches.
- Default batch size: 30.
- Send each batch to configured AI provider.
- Ask AI to return JSON only.
- Parse AI response into GlossarySuggestion.
```

Each AI input item should include:

```json
{
  "source": "林凡",
  "count": 126,
  "contexts": [
    "林凡缓缓睁开眼睛。",
    "青云宗弟子看向林凡。"
  ]
}
```

---

## AI Prompt Template

Use this prompt:

```txt
You are a glossary extraction assistant for Chinese-to-Vietnamese novel translation.

Classify and translate the following repeated terms.

Return valid JSON only.
Do not include explanations outside JSON.

Allowed types:
CharacterName, Location, Organization, SkillOrTechnique, ItemOrArtifact,
CultivationTerm, TitleOrHonorific, SpeciesOrRace, RealmOrLevel,
CommonPhrase, PronounOrAddressing, Unknown, Ignore

Allowed strategies:
ProtectThenReplace, ReplaceBeforeTranslate, PromptOnly, TranslateOnly, Ignore, ReviewOnly

Strategy rules:
- CharacterName: usually ProtectThenReplace
- Location: ProtectThenReplace or TranslateOnly
- Organization: usually ProtectThenReplace
- CultivationTerm: PromptOnly or ReplaceBeforeTranslate
- SkillOrTechnique: TranslateOnly
- ItemOrArtifact: TranslateOnly
- CommonPhrase: PromptOnly or Ignore
- Unknown: ReviewOnly
- Ignore: Ignore

Return JSON array:
[
  {
    "source": "...",
    "type": "CharacterName",
    "target": "...",
    "strategy": "ProtectThenReplace",
    "confidence": 0.95,
    "note": "short note"
  }
]

Terms:
{{TERMS_JSON}}
```

---

## AI Result Validation

Create:

```txt
GlossarySuggestionValidator
```

Validate:

```txt
- Response must be valid JSON array.
- source must match one of the input candidates.
- type must be a valid GlossaryEntryType.
- strategy must be a valid GlossaryStrategy.
- confidence must be between 0 and 1.
- target must not be empty unless strategy is Ignore or ReviewOnly.
```

Invalid items should be marked:

```txt
Status = Error
```

Valid items should be marked:

```txt
Status = Suggested
```

---

## UI Requirements

Add a basic screen for this job.

### Create Job Panel

Fields:

```txt
Scope: Whole Project / Selected Chapters
Min phrase length
Max phrase length
Min occurrences
Max candidates
Batch size
Sample contexts per term
Provider
Model
Mode: AI classify / Translate only
Start button
```

MVP can use default config and only expose:

```txt
Min occurrences
Max candidates
Batch size
AI classify toggle
Start
```

If `AI classify` is disabled, the builder runs in Translate Only mode:

```txt
Candidate source term
↓
AI provider or machine translate provider
↓
TargetText only
↓
Suggestion Type = Unknown
Suggestion Strategy = TranslateOnly
```

Users can then classify manually, edit type/strategy, ignore terms, or rerun AI classification later.

### Results Table

Columns:

```txt
Select
SourceText
OccurrenceCount
Type
TargetText
Strategy
Status
Confidence
Note
```

Actions:

```txt
Approve selected
Edit selected
Ignore selected
Retry selected
Suggest selected
Clear suggestions
Add approved to Project Glossary
```

Suggestions must be persisted under project work data so users can leave the Dictionary page, close the app, reopen the project, and continue approving/editing without rerunning the job.

---

## Add To Project Glossary

Only these statuses can be added by default:

```txt
Approved
Edited
```

Do not auto-add:

```txt
Suggested
Candidate
Ignored
Conflict
Error
```

When adding, create `ProjectGlossaryEntry` from the suggestion.

---

## Glossary Strategy Usage

This job only creates glossary data.

The Translation Job will later use glossary strategies:

```txt
ProtectThenReplace:
Replace source term with placeholder before translation.
After translation, replace placeholder with approved target text.

ReplaceBeforeTranslate:
Replace source term with target text before sending to AI.

PromptOnly:
Do not alter source text.
Only include entry in glossary prompt.

TranslateOnly:
Tell AI to translate the term using the approved target.

Ignore:
Do nothing.

ReviewOnly:
Do not apply automatically.
```

---

## Placeholder Rule For Later Translation Job

If strategy is `ProtectThenReplace`, placeholder should look like:

```txt
<NAME_001>
<ORG_001>
<TERM_001>
```

Translation Job must validate that placeholders are preserved in AI output before postprocessing.

---

## Suggested Folder Structure

```txt
AITranslateStudio.Core
├─ TextAnalysis
│  ├─ PhraseCandidate.cs
│  ├─ RepeatedPhraseAnalyzer.cs
│  └─ PhraseCandidateFilter.cs
│
├─ Glossary
│  ├─ ProjectGlossaryEntry.cs
│  ├─ GlossarySuggestion.cs
│  ├─ GlossaryEntryType.cs
│  ├─ GlossaryStrategy.cs
│  └─ GlossarySuggestionStatus.cs
```

```txt
AITranslateStudio.Application
├─ PreTranslation
│  ├─ GlossaryBuildJob.cs
│  ├─ GlossaryBuildJobConfig.cs
│  ├─ GlossaryBuildJobRunner.cs
│  ├─ AiGlossarySuggestionService.cs
│  └─ GlossarySuggestionValidator.cs
│
├─ Glossary
│  ├─ ProjectGlossaryService.cs
│  └─ GlossaryConflictDetector.cs
```

---

## MVP Acceptance Criteria

Feature is complete when:

```txt
- User can start a GlossaryBuildJob.
- App extracts repeated phrase candidates from project/chapter text.
- App sends candidates to AI in batches.
- AI JSON result is parsed and validated.
- Suggestions are shown in a table.
- User can approve, edit, or ignore suggestions.
- User can retry selected suggestions.
- User can run AI classification for selected translate-only suggestions.
- Approved/Edited suggestions can be added to Project Glossary.
- Existing glossary entries are not silently overwritten.
- Errors are visible and retryable.
```

---

## Important Architecture Rule

```txt
Chapter module must not own translation logic.
Chapter module only provides chapter metadata, order, source file paths, and source text.

GlossaryBuildJob owns glossary analysis.
TranslationJob owns chunking, AI translation, placeholder validation, merge, and output.
Review module owns editing and export.
```
