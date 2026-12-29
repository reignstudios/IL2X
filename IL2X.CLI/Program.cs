namespace IL2X.CLI;

internal static class Program
{
	private const string Help = """
		IL2X - ahead-of-time compiler from .NET IL to portable C89 (and later other targets).

		Commands:
		  publish <program> [options]        Compile a program (.dll, .exe, single-file app or .csproj) with one compiler.
		  test [options]                     Compile and run the validation test programs.
		  help [command]                     Show help for a command.
		""";

	private static int Main(string[] args)
	{
		if (args.Length == 0)
		{
			Console.WriteLine(Help);
			return 1;
		}

		try
		{
			switch (args[0].ToLowerInvariant())
			{
				case "publish": return PublishCommand.Run(args);
				case "test": return TestCommand.Run(args);

				case "help" or "-h" or "--help" or "-?" or "/?":
					Console.WriteLine(args.Length > 1 ? HelpFor(args[1]) : Help);
					return 0;

				default: throw new UsageException($"Unknown command '{args[0]}'");
			}
		}
		catch (UsageException exception)
		{
			Console.Error.WriteLine($"error: {exception.Message}");
			Console.Error.WriteLine("Run 'help' for the list of commands and options.");
			return 2;
		}
	}

	private static string HelpFor(string command) => command.ToLowerInvariant() switch
	{
		"publish" => PublishCommand.Help,
		"test" => TestCommand.Help,
		_ => throw new UsageException($"Unknown command '{command}'")
	};
}
