using Microsoft.CodeAnalysis.CSharp;

namespace DTS.DDD.Analyzers.Tests;

/// <summary>What the Roslyn version of the test run supports. The floor build of the tests uses the oldest Roslyn.</summary>
public static class CompilerFacts
{
    /// <summary>Whether the compiler knows C# 14 (<c>LanguageVersion</c> 1400), which has extension blocks.</summary>
    public static bool HasExtensionBlocks { get; } = Enum.IsDefined(typeof(LanguageVersion), 1400);
}
