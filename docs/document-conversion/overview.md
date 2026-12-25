---
title: Document conversion
sidebar_label: Overview
slug: /document-conversion
---

# Document conversion

`IDocumentConverter` converts a Word document to a PDF. The package is `DylansTechStack.Pro.DocumentConversion`, and its
namespace is `DTS.DocumentConversion`. The provider is [Gotenberg](https://gotenberg.dev), a container with LibreOffice. The
package has no table and references no supporting domain.

The diagram shows one conversion. Purple: the package; green: the code of the application; grey: outside the application.

```mermaid
flowchart LR
    handler["<b>Handler</b><br/><small>report.docx</small>"] --> converter["<b>IDocumentConverter</b><br/><small>checks the size</small>"]
    converter --> gotenberg["<b>Gotenberg</b><br/><small>LibreOffice</small>"]
    gotenberg --> pdf["<b>ConvertedDocument</b><br/><small>PDF</small>"]
    classDef strong fill:#5b2ec933,stroke:#5b2ec9,stroke-width:2px
    classDef good fill:#1f8a5b26,stroke:#1f8a5b
    classDef muted fill:none,stroke:#9a9ab5,stroke-dasharray:4 3,color:#9a9ab5
    class converter,pdf strong
    class handler good
    class gotenberg muted
```

## Register the converter

**Program.cs**

```csharp
services.AddDocumentConversion();
if (configuration["Gotenberg:Url"] is { Length: > 0 } url)
{
    services.AddGotenbergConversion(
        new GotenbergOptions { Url = url, Username = configuration["Gotenberg:Username"] },
        password: configuration["Gotenberg:Password"]);
}
```

- A host without the setting has no provider. Every call then returns `DocumentConversion.Converter.NotConfigured`.
- `AddGotenbergConversion` checks the address, the time and the credentials at start-up.
- An application with another converter registers its `IDocumentConverter` before `AddDocumentConversion`.

| Option | Default | What it does |
|---|---|---|
| `DocumentConversionOptions.MaxBytes` | 20 MB | The largest document. A larger document is not sent. |
| `GotenbergOptions.Url` | none | The address of Gotenberg, such as `http://gotenberg:3000`. |
| `GotenbergOptions.Username` | none | The user name when Gotenberg runs with `--api-enable-basic-auth`. |
| `GotenbergOptions.Timeout` | 2 minutes | How long one conversion may take. |

Gotenberg converts every document that reaches it. Run the container on the private network of the application, or with a user
name and a password. Use https for an address outside the private network, because the document and the password go over that
connection.

## Convert a document

A handler of the application sends the Word document and gets the PDF or an error. This snippet is an example. The Tenancy
sample converts no documents.

```csharp
var pdf = await converter.ConvertToPdfAsync(
    new DocumentToConvert("report.docx", docx) { ExportBookmarks = true },
    cancellationToken);
```

- The provider reads the format from the extension of the file name. The package sends Gotenberg the name `document.docx`, so the
  name of the file stays out of the log of Gotenberg.
- `ExportBookmarks` gives the PDF a named destination for each bookmark of the document.
- A Word content control keeps its text in the PDF, because the package switches the export of form fields off.

| Error | Kind | Cause |
|---|---|---|
| `DocumentConversion.Converter.NotConfigured` | Conflict | The host has no provider. |
| `DocumentConversion.Converter.Unavailable` | Unexpected | Gotenberg did not answer in time, refused the credentials or failed. |
| `DocumentConversion.Document.TooLarge` | Invalid | The document is larger than `MaxBytes`. |
| `DocumentConversion.Document.NotConvertible` | Invalid | Gotenberg cannot read the document. |

A conversion takes seconds, so run it in a [job](../jobs/overview.md). A job gets another attempt after `Converter.Unavailable`,
because that error is an `UnexpectedError`. The other three errors fail the job at once.
