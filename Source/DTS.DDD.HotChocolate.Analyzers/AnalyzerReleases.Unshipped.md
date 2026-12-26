; Unshipped analyzer release
; https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
DDD00123 | DTS.DDD.GraphQL | Disabled | A root field is a static method with [Query], [Mutation] or [Subscription]
DDD00130 | DTS.DDD.GraphQL | Warning | A member of an entity leaves the schema through an attribute on the member
DDD00132 | DTS.DDD.GraphQL | Warning | A node id is written from an identifier of the toolkit
