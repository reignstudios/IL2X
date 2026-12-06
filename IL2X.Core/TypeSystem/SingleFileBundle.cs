using System.IO.Compression;
using System.Text;

namespace IL2X.Core.TypeSystem;

/// <summary>What a file inside a single-file app is (the numbers are the ones of the bundle format).</summary>
public enum BundleFileKind
{
	Unknown,
	Assembly,
	NativeBinary,
	DepsJson,
	RuntimeConfigJson,
	Symbols
}

/// <summary>One file inside a single-file app: where its bytes are.</summary>
/// <param name="RelativePath">The path the file would have next to the app, with '/' between directories.</param>
/// <param name="CompressedSize">The number of bytes in the bundle when the file is compressed, otherwise 0.</param>
public sealed record BundleFile(string RelativePath, BundleFileKind Kind, long Offset, long Size, long CompressedSize);

/// <summary>
/// The files inside a .NET single-file app (PublishSingleFile): the launcher of such an app is followed by the
/// assemblies and other files of the program, and by a list of them.
///
/// The launcher contains a fixed sequence of 32 bytes, the signature of the bundle format, and the 8 bytes in
/// front of it are the offset of that list in the file (0 in a launcher that has no bundle). The list is, in
/// the format of BinaryWriter:
///
///     uint32 major version, uint32 minor version, int32 number of files, string bundle id
///     version 2 and later: int64 offset and size of the deps.json, int64 offset and size of the
///                          runtimeconfig.json, uint64 flags
///     for every file:      int64 offset, int64 size, (version 6 and later) int64 compressed size,
///                          byte kind, string relative path
///
/// Version 1 is .NET Core 3, version 2 is .NET 5 and version 6 is .NET 6 and later. A compressed file
/// (EnableCompressionInSingleFile) is a raw deflate stream.
/// </summary>
public sealed class SingleFileBundle
{
	/// <summary>The signature every launcher of .NET Core 3 and later contains (bundle_marker.cpp of the .NET host).</summary>
	private static readonly byte[] marker =
	[
		0x8b, 0x12, 0x02, 0xb9, 0x6a, 0x61, 0x20, 0x38, 0x72, 0x7b, 0x93, 0x02, 0x14, 0xd7, 0xa0, 0x32,
		0x13, 0xf5, 0xb9, 0xe6, 0xef, 0xae, 0x33, 0x18, 0xee, 0x3b, 0x2d, 0xce, 0x24, 0xb3, 0x6a, 0xae
	];

	private readonly Dictionary<string, BundleFile> filesByPath = new(StringComparer.OrdinalIgnoreCase);

	private SingleFileBundle(string path, Version version, List<BundleFile> files, long hostSize)
	{
		Path = path;
		Version = version;
		Files = files;
		HostSize = hostSize;
		foreach (var file in files) filesByPath.TryAdd(file.RelativePath, file);
	}

	/// <summary>The single-file app.</summary>
	public string Path { get; }

	/// <summary>The version of the bundle format.</summary>
	public Version Version { get; }

	public IReadOnlyList<BundleFile> Files { get; }

	/// <summary>The size of the launcher in front of the first file.</summary>
	public long HostSize { get; }

	public IEnumerable<BundleFile> Assemblies => Files.Where(file => file.Kind == BundleFileKind.Assembly);

	/// <summary>The file with the given relative path, or null.</summary>
	public BundleFile? Find(string relativePath) => filesByPath.GetValueOrDefault(relativePath.Replace('\\', '/'));

	/// <summary>The assembly with the given simple name that is at the top of the bundle (not a satellite assembly of a culture), or null.</summary>
	public BundleFile? FindAssembly(string name)
	{
		var file = Find(name + ".dll");
		return file != null && file.Kind == BundleFileKind.Assembly ? file : null;
	}

	/// <summary>
	/// Opens the bundle inside a file. Returns null when the file is not a single-file app: no launcher of
	/// .NET at all, or the launcher of a program whose files are next to it.
	/// </summary>
	public static SingleFileBundle? TryOpen(string path)
	{
		using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
		long markerPosition = FindMarker(stream);
		if (markerPosition < 8) return null;

		using var reader = new BinaryReader(stream, Encoding.UTF8, leaveOpen: true);
		stream.Position = markerPosition - 8;
		long headerOffset = reader.ReadInt64();
		if (headerOffset == 0) return null;

		try
		{
			if (headerOffset < 0 || headerOffset >= stream.Length) throw new InvalidDataException();
			stream.Position = headerOffset;

			uint major = reader.ReadUInt32();
			uint minor = reader.ReadUInt32();
			int count = reader.ReadInt32();
			if (major == 0 || major > 1000 || minor > 1000 || count < 0 || count > 1000000) throw new InvalidDataException();
			reader.ReadString(); // the id of the bundle: names the directory files are extracted to
			if (major >= 2) stream.Position += 4 * sizeof(long) + sizeof(ulong);

			var files = new List<BundleFile>(count);
			long hostSize = headerOffset;
			for (int i = 0; i != count; ++i)
			{
				long offset = reader.ReadInt64();
				long size = reader.ReadInt64();
				long compressedSize = major >= 6 ? reader.ReadInt64() : 0;
				byte kind = reader.ReadByte();
				string relativePath = reader.ReadString().Replace('\\', '/');

				long stored = compressedSize != 0 ? compressedSize : size;
				if (offset <= 0 || size < 0 || compressedSize < 0 || size > int.MaxValue || offset > stream.Length - stored) throw new InvalidDataException();
				files.Add(new BundleFile(relativePath, kind <= (byte)BundleFileKind.Symbols ? (BundleFileKind)kind : BundleFileKind.Unknown, offset, size, compressedSize));
				hostSize = Math.Min(hostSize, offset);
			}
			return new SingleFileBundle(path, new Version((int)major, (int)minor), files, hostSize);
		}
		catch (Exception exception) when (exception is InvalidDataException or EndOfStreamException or DecoderFallbackException or FormatException)
		{
			throw new CompilationException($"'{path}' is a single-file app, but the list of the files in it cannot be read: the file is damaged or of an unknown format");
		}
	}

	/// <summary>The bytes of a file of the bundle.</summary>
	public byte[] Read(BundleFile file)
	{
		try
		{
			using var stream = new FileStream(Path, FileMode.Open, FileAccess.Read, FileShare.Read);
			stream.Position = file.Offset;
			var data = new byte[file.Size];
			if (file.CompressedSize == 0)
			{
				stream.ReadExactly(data);
			}
			else
			{
				var compressed = new byte[file.CompressedSize];
				stream.ReadExactly(compressed);
				using var inflater = new DeflateStream(new MemoryStream(compressed), CompressionMode.Decompress);
				inflater.ReadExactly(data);
			}
			return data;
		}
		catch (Exception exception) when (exception is InvalidDataException or EndOfStreamException)
		{
			throw new CompilationException($"'{file.RelativePath}' inside the single-file app '{Path}' cannot be read: the file is damaged");
		}
	}

	/// <summary>The launcher in front of the files.</summary>
	public byte[] ReadHost()
	{
		using var stream = new FileStream(Path, FileMode.Open, FileAccess.Read, FileShare.Read);
		var data = new byte[HostSize];
		stream.ReadExactly(data);
		return data;
	}

	/// <summary>The position of the signature of the bundle format in a file, or -1.</summary>
	private static long FindMarker(Stream stream)
	{
		// in pieces, each starting with the end of the one before so a marker across two of them is found
		var buffer = new byte[1 << 20];
		int kept = 0;
		long position = 0; // of the start of the buffer in the file
		while (true)
		{
			int read = stream.Read(buffer, kept, buffer.Length - kept);
			if (read == 0) return -1;
			int length = kept + read;

			int index = buffer.AsSpan(0, length).IndexOf(marker);
			if (index >= 0) return position + index;

			int keep = Math.Min(length, marker.Length - 1);
			Buffer.BlockCopy(buffer, length - keep, buffer, 0, keep);
			position += length - keep;
			kept = keep;
		}
	}
}
