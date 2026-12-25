using System.IO.Compression;
using System.Text;

namespace IL2X.Emitter.Java.ClassFile;

/// <summary>
/// Writes a jar: a zip archive with the class files of a program and a manifest that names the class
/// <c>java -jar</c> starts. The same classes give the same file, byte for byte: the entries are in the
/// order of their names and carry no time of the run.
/// </summary>
public sealed class JarWriter
{
	/// <summary>The oldest time an entry of a zip archive can have.</summary>
	private static readonly DateTimeOffset entryTime = new(1980, 1, 1, 0, 0, 0, TimeSpan.Zero);

	private readonly SortedDictionary<string, byte[]> entries = new(StringComparer.Ordinal);

	/// <summary>The class with <c>main</c>, with '.' between the parts of its name. Without one the jar is a library.</summary>
	public string? MainClass { get; set; }

	/// <summary>Adds a file under its path in the jar, with '/' between the parts.</summary>
	public void Add(string path, byte[] content)
	{
		if (!entries.TryAdd(path, content)) throw new ArgumentException($"the jar has '{path}' twice");
	}

	/// <summary>Adds a class under the path its internal name gives it.</summary>
	public void AddClass(ClassWriter writer) => Add(writer.Name + ".class", writer.ToArray());

	public int Count => entries.Count;

	public void Write(string file)
	{
		using var stream = new FileStream(file, FileMode.Create, FileAccess.ReadWrite, FileShare.None);
		using var archive = new ZipArchive(stream, ZipArchiveMode.Create);

		// tools that read a jar as a stream expect the manifest in front of everything else
		WriteEntry(archive, "META-INF/MANIFEST.MF", Manifest());
		foreach (var entry in entries) WriteEntry(archive, entry.Key, entry.Value);
	}

	private static void WriteEntry(ZipArchive archive, string path, byte[] content)
	{
		var entry = archive.CreateEntry(path, CompressionLevel.Optimal);
		entry.LastWriteTime = entryTime;
		using var output = entry.Open();
		output.Write(content);
	}

	private byte[] Manifest()
	{
		var text = new StringBuilder();
		AppendLine(text, "Manifest-Version: 1.0");
		AppendLine(text, "Created-By: IL2X");
		if (MainClass != null) AppendLine(text, "Main-Class: " + MainClass);
		return Encoding.UTF8.GetBytes(text.ToString());
	}

	/// <summary>
	/// A line of a manifest has room for 72 bytes, the line end included. A longer one goes on in the next
	/// line, which begins with a space.
	/// </summary>
	private static void AppendLine(StringBuilder text, string line)
	{
		const int most = 70;
		byte[] bytes = Encoding.UTF8.GetBytes(line);
		int position = 0;
		bool first = true;
		while (true)
		{
			int room = first ? most : most - 1;
			int take = Math.Min(room, bytes.Length - position);
			// never between the bytes of one character
			while (take > 0 && position + take < bytes.Length && (bytes[position + take] & 0xC0) == 0x80) --take;
			if (!first) text.Append(' ');
			text.Append(Encoding.UTF8.GetString(bytes, position, take)).Append("\r\n");
			position += take;
			first = false;
			if (position >= bytes.Length) break;
		}
	}
}
