using System.Text;

namespace IL2X.Core.Toolchains;

/// <summary>
/// The text of the file a run writes next to code it does not build (<c>--output-type exe-source</c>,
/// <c>library-source</c>): how a build of IL2X compiles and links that code, for someone who builds it with
/// tools of their own. It is for people to read and to copy from; IL2X never reads it. Each emitter fills it
/// from the functions its toolchains put their command lines together with, so that the file cannot say
/// something a build does not do.
/// </summary>
public sealed class BuildSettingsFile
{
	/// <summary>The name of the file, in the directory of the code.</summary>
	public const string FileName = "il2x_build_settings.txt";

	private readonly StringBuilder text = new();

	public BuildSettingsFile()
	{
		text.Append("IL2X build settings\n");
		text.Append("===================\n");
		text.Append("How the code in this folder is built: what a build of IL2X compiles and links it with.\n");
		text.Append("This file is for people to read and to copy from. IL2X does not read it.\n");
		text.Append("File names are relative to this folder. A name in <...> stands for what its line says.\n");
	}

	/// <summary>Begins a section.</summary>
	public void Section(string title)
	{
		text.Append('\n').Append(title).Append('\n').Append('-', title.Length).Append('\n');
	}

	/// <summary>A line of text.</summary>
	public void Line(string line = "") => text.Append(line).Append('\n');

	/// <summary>A name and its value, the values of a section in one column.</summary>
	public void Value(string name, string value) => text.Append((name + ":").PadRight(16)).Append(value).Append('\n');

	/// <summary>Something to copy as it stands (a command line, a name), indented, each on its own line.</summary>
	public void Items(IEnumerable<string> items)
	{
		foreach (string item in items) text.Append("  ").Append(item).Append('\n');
	}

	/// <summary>One thing to copy as it stands.</summary>
	public void Item(string item) => Items([item]);

	/// <summary>
	/// Options as a build puts them together, which is with a space in front of each part: one line to copy,
	/// with single spaces.
	/// </summary>
	public static string Flags(string options) => string.Join(' ', options.Split(' ', StringSplitOptions.RemoveEmptyEntries));

	public override string ToString() => text.ToString();
}
