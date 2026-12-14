// What <IsAotCompatible>true</IsAotCompatible> in a project makes the .NET SDK write, which these projects
// switch off with the rest of the generated assembly information: the IL2X libraries are written to be
// compiled ahead of time.
[assembly: System.Reflection.AssemblyMetadata("IsAotCompatible", "True")]