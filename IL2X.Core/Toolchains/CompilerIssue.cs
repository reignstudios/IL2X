namespace IL2X.Core.Toolchains;

/// <summary>
/// A confirmed bug of a compiler that a build can meet (DOCS.md has each; none is worked around).
/// <see cref="Text"/> is the warning of the build, with the compiler and its version. <see cref="Name"/>
/// says which bug it is whatever the version: a test whose output such a bug changes names it in its project
/// (a KnownCompilerBug item), and the test command then tells that output from a failure.
/// </summary>
public sealed record CompilerIssue(string Name, string Text);
