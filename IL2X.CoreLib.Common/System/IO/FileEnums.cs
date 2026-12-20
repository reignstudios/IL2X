namespace System.IO
{
	// The native runtime knows the values of FileMode, FileAccess and SeekOrigin (il2x_file.h).

	public enum FileMode
	{
		/// <summary>Creates a new file; fails when it exists already.</summary>
		CreateNew = 1,

		/// <summary>Creates a new file; an existing one is emptied.</summary>
		Create = 2,

		/// <summary>Opens an existing file.</summary>
		Open = 3,

		/// <summary>Opens the file, creating it when it does not exist.</summary>
		OpenOrCreate = 4,

		/// <summary>Opens an existing file and empties it.</summary>
		Truncate = 5,

		/// <summary>Opens or creates the file and positions it at its end. Requires write-only access.</summary>
		Append = 6
	}

	[Flags]
	public enum FileAccess
	{
		Read = 1,
		Write = 2,
		ReadWrite = 3
	}

	/// <summary>
	/// What others may do with the file while it is open.
	/// Deviation from .NET: the value is validated but has no effect; the C library cannot express it.
	/// </summary>
	[Flags]
	public enum FileShare
	{
		None = 0,
		Read = 1,
		Write = 2,
		ReadWrite = 3,
		Delete = 4,
		Inheritable = 0x10
	}

	public enum SeekOrigin
	{
		Begin = 0,
		Current = 1,
		End = 2
	}
}
