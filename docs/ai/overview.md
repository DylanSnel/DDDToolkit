---
title: AI
sidebar_label: Overview
slug: /ai
---

# AI

`IAi` sends a question to a language model and returns the answer. `IAi` also reads the text of a document. The package is `DylansTechStack.Pro.Ai`, and its
namespace is `DTS.Ai`. The package has a provider for Azure AI Foundry. The package has no table and references no supporting
domain.

A handler takes `IAi` and never the SDK of a vendor. The host registers the provider. A host with another AI
service changes only the registration of the provider.

The diagram shows the path of one question. Purple: the package; green: the code of the application; grey: outside the
application.

```mermaid
flowchart LR
    handler["<b>Handler</b><br/><small>a finding</small>"] --> ai["<b>IAi</b><br/><small>checks the call</small>"]
    ai --> ledger["<b>IAiLedger</b><br/><small>turns and allowance</small>"]
    ai --> outbound["<b>IOutboundPolicy</b><br/><small>channel Ai</small>"]
    ai --> provider["<b>IAiProvider</b><br/><small>Azure AI Foundry</small>"]
    provider --> model["<b>Model</b><br/><small>in the account</small>"]
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
    classDef muted fill:none,stroke:#9a9ab5,stroke-dasharray:4 3,color:#9a9ab5
    class ai,provider,outbound strong
    class handler,ledger good
    class model muted
```

- `IAi` is the interface that a handler takes.
- `IAiLedger` holds the allowance and the turns of the application. A turn is one call to the model.
- [`IOutboundPolicy`](../outbound/overview.md) allows or refuses a call to a system outside the application, based on the environment.
- `IAiProvider` calls the service that runs the model.

## Register the provider

**Program.cs**

```csharp
builder.Services.AddAi();
if (builder.Configuration.GetSection("Ai:AzureFoundry").Get<AzureFoundryOptions>() is { Endpoint: not null } foundry)
{
    builder.Services.AddAzureFoundryAi(foundry, key: builder.Configuration["Ai:AzureFoundry:Key"]!);
}
```

- A host without the setting has no provider. Every call then returns `Ai.Provider.NotConfigured`, and `IAi.IsConfigured` is
  `false`.
- `AddAzureFoundryAi` checks the settings at start-up.
- An application with another AI service registers its `IAiProvider` after `AddAi`.
- Outside production, `IOutboundPolicy` allows a call only when `Outbound:CatchAll:Ai` holds the host of the provider, such as
  `harbor.services.ai.azure.com`. A refused call returns `Ai.Provider.NotConfigured`.

| Option | Default | What it does |
|---|---|---|
| `AiOptions.MaxDocumentBytes` | 9 MB | The largest document. A larger document is not sent. |
| `AzureFoundryOptions.Endpoint` | none | The https address of the account. |
| `AzureFoundryOptions.Chat.Deployment` | none | The deployment of the language model. |
| `AzureFoundryOptions.Chat.ReasoningEffort` | none | How much the model reasons before it answers, such as `low`. |
| `AzureFoundryOptions.Purposes` | empty | Another deployment for one purpose. |
| `AzureFoundryOptions.DocumentDeployment` | none | The deployment of the Mistral OCR model that reads documents. |

### Choose a model

The deployment in Azure holds the name and the version of the model, so a new model needs no change in the code. `Purposes` gives
one purpose another deployment, such as a cheaper model for translations:

**appsettings.json**

```json
{
  "Ai": {
    "AzureFoundry": {
      "Endpoint": "https://harbor.services.ai.azure.com",
      "Chat": { "Deployment": "chat", "ReasoningEffort": "low" },
      "DocumentDeployment": "documents",
      "Purposes": { "translation": { "Deployment": "small" } }
    }
  }
}
```

Mistral Large 4 always reasons. The model takes `low`, `medium` and `high`, and uses `high` without a value. The tokens of the
reasoning count for `MaxTokens` and for the price. Leave `ReasoningEffort` out for a model that does not reason.

## Ask a question

The Tenancy sample of DTS Pro proposes an inspection for a finding, with `POST /projects/{id}/inspections/proposal`. The answer is
a C# record. The descriptions of its properties go to the model.

**Inspections.Application/Proposals/InspectionProposal.cs**

```csharp
public sealed record InspectionProposal(
    [property: Description("What was found, in at most 80 characters.")] string Title,
    [property: Description("What to check on the site, at most five items.")] IReadOnlyList<string> Checks);
```

**Inspections.Application/Proposals/Queries/GetInspectionProposal.cs**

```csharp
var question = new AiQuestion(new AiPurpose("inspection_proposal"), query.RequestId)
{
    System = "You prepare inspections of quays and piers. Use only what the finding says.",
    Messages = [AiMessage.User(query.Finding)],
};
return (await ai.AskAsync<InspectionProposal>(question, cancellationToken)).Map(static answer => answer.Value);
```

- `AskAsync<T>` sends the JSON schema of `T` with the question and reads the answer as `T`. `AskAsync` without a type returns text.
- `AiPurpose` names the purpose of the call, such as `inspection_proposal`. The key is the same in every environment.
- `MaxTokens` limits the answer, with the reasoning included. The default is 4000.
- `Timeout` of `AiQuestion` and of `AiDocument` limits the time of one call. The default is 2 minutes.
- `RequestId` is an id that the client makes for one click. The ledger counts one served turn per id.
- A model can be wrong. Show the proposal to the person, and save only what the person confirms.
- To let a tenant switch a purpose off, put [`[RequiresFeature]`](../features/using-features.md) on the request.

`ReadDocumentAsync` returns the text of a PDF or an image as markdown, one string per page:

```csharp
var read = await ai.ReadDocumentAsync(new AiDocument(purpose, requestId, "application/pdf", bytes), cancellationToken);
```

## Limit the turns

A host that registers no `IAiLedger` has no limit and stores no turn. An application with an allowance registers its ledger as a
scoped service, before or after `AddAi`. The ledger of the Tenancy sample gives every tenant 20 proposals per calendar month.

**Inspections.Infrastructure/Proposals/ProposalLedger.cs**

```csharp
internal sealed class ProposalLedger(ProposalTurns turns, TenancyAccessManager tenancy, TimeProvider clock) : IAiLedger
{
    public const int Allowance = 20;

    public Task<Result<AiStanding>> ReadAsync(AiPurpose purpose, CancellationToken cancellationToken)
    {
        var tenant = tenancy.CurrentTenant.Id;
        return Task.FromResult<Result<AiStanding>>(new AiStanding(Allowance, turns.Count(tenant, clock.GetUtcNow()), tenant.ToString()));
    }

    public Task RecordAsync(AiTurn turn)
    {
        if (turn.Outcome == AiOutcome.Served)
        {
            turns.Add(tenancy.CurrentTenant.Id, clock.GetUtcNow(), turn.RequestId);
        }

        return Task.CompletedTask;
    }
}
```

**Inspections.Infrastructure/InspectionsInfrastructure.cs**

```csharp
services.AddSingleton<ProposalTurns>();
services.AddScoped<IAiLedger, ProposalLedger>();
```

The generator of Tenancy writes `TenancyAccessManager`, which gives the tenant of the request. `ProposalTurns` of the sample keeps the request ids in memory, so a restart clears the turns. An application that bills or limits
its tenants stores the turns in a table.

- `IAi` calls `ReadAsync` before each call. With no turns left, `IAi` returns `Ai.Allowance.UsedUp` and sends the model no request.
- `ReadAsync` can return an error of the application, such as a missing permission. `IAi` returns that error.
- `IAi` calls `RecordAsync` after each call. Only a turn with `AiOutcome.Served` counts. A failed call costs no turn.
- `AiTurn` holds the purpose, the model, the tokens and the pages. The turn holds no text of the question or the answer.
- Two calls at the same time read the same standing, so together they can use one turn more than the allowance.

## Errors

| Error | Kind | Cause |
|---|---|---|
| `Ai.Provider.NotConfigured` | Conflict | The host has no provider, or the outbound policy refuses the call. |
| `Ai.Provider.Unavailable` | Unexpected | The provider refused the call or failed. |
| `Ai.Provider.TimedOut` | Unexpected | The model did not answer within `Timeout` of the question or the document. |
| `Ai.Answer.Truncated` | Conflict | The answer is longer than `MaxTokens`. |
| `Ai.Answer.Unreadable` | Unexpected | The answer does not have the shape of `T`. |
| `Ai.Allowance.UsedUp` | Conflict | No turns are left in this period. |
| `Ai.Document.TooLarge` | Invalid | The document is larger than `MaxDocumentBytes`. |
| `Ai.Document.WithoutText` | Invalid | The model found no text in the document. |
