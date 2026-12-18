namespace System
{
	/// <summary>A version number of two to four parts: major.minor[.build[.revision]]. Parts that are not given are -1.</summary>
	public sealed class Version : IComparable, IComparable<Version?>, IEquatable<Version?>, ICloneable
	{
		private readonly int _major;
		private readonly int _minor;
		private readonly int _build;
		private readonly int _revision;

		public Version()
		{
			_build = -1;
			_revision = -1;
		}

		public Version(int major, int minor)
		{
			if (major < 0) throw new ArgumentOutOfRangeException("major", "Version's parameters must be greater than or equal to zero.");
			if (minor < 0) throw new ArgumentOutOfRangeException("minor", "Version's parameters must be greater than or equal to zero.");

			_major = major;
			_minor = minor;
			_build = -1;
			_revision = -1;
		}

		public Version(int major, int minor, int build) : this(major, minor)
		{
			if (build < 0) throw new ArgumentOutOfRangeException("build", "Version's parameters must be greater than or equal to zero.");
			_build = build;
		}

		public Version(int major, int minor, int build, int revision) : this(major, minor, build)
		{
			if (revision < 0) throw new ArgumentOutOfRangeException("revision", "Version's parameters must be greater than or equal to zero.");
			_revision = revision;
		}

		public Version(string version)
		{
			if (version == null) throw new ArgumentNullException("version");
			switch (ParseParts(version, out _major, out _minor, out _build, out _revision))
			{
				case ParseCount: throw new ArgumentException("Version string portion was too short or too long.", "version");
				case ParseFormat: throw new FormatException("The input string '" + version + "' was not in a correct format.");
				case ParseNegative: throw new ArgumentOutOfRangeException("version", "Version's parameters must be greater than or equal to zero.");
				case ParseOverflow: throw new OverflowException("Value was either too large or too small for an Int32.");
			}
		}

		public int Major => _major;
		public int Minor => _minor;
		public int Build => _build;
		public int Revision => _revision;
		public short MajorRevision => (short)(_revision >> 16);
		public short MinorRevision => (short)(_revision & 0xFFFF);

		public object Clone() => _build < 0 ? new Version(_major, _minor) : _revision < 0 ? new Version(_major, _minor, _build) : new Version(_major, _minor, _build, _revision);

		public int CompareTo(object? version)
		{
			if (version == null) return 1;
			if (version is Version other) return CompareTo(other);
			throw new ArgumentException("Object must be of type Version.", "version");
		}

		public int CompareTo(Version? value)
		{
			if (ReferenceEquals(value, this)) return 0;
			if (value is null) return 1;
			if (_major != value._major) return _major > value._major ? 1 : -1;
			if (_minor != value._minor) return _minor > value._minor ? 1 : -1;
			if (_build != value._build) return _build > value._build ? 1 : -1;
			if (_revision != value._revision) return _revision > value._revision ? 1 : -1;
			return 0;
		}

		public override bool Equals(object? obj) => Equals(obj as Version);

		public bool Equals(Version? obj)
		{
			return ReferenceEquals(obj, this)
				|| (obj is not null && _major == obj._major && _minor == obj._minor && _build == obj._build && _revision == obj._revision);
		}

		public override int GetHashCode()
		{
			// the same mix as .NET
			int accumulator = 0;
			accumulator |= (_major & 0x0000000F) << 28;
			accumulator |= (_minor & 0x000000FF) << 20;
			accumulator |= (_build & 0x000000FF) << 12;
			accumulator |= _revision & 0x00000FFF;
			return accumulator;
		}

		public override string ToString() => ToString(_build < 0 ? 2 : _revision < 0 ? 3 : 4);

		/// <summary>The first fieldCount parts, separated by dots.</summary>
		public string ToString(int fieldCount)
		{
			int available = _build < 0 ? 2 : _revision < 0 ? 3 : 4;
			if (fieldCount < 0 || fieldCount > available)
			{
				throw new ArgumentException("Argument must be between 0 and " + available.ToString() + ".", "fieldCount");
			}

			switch (fieldCount)
			{
				case 0: return string.Empty;
				case 1: return _major.ToString();
				case 2: return _major.ToString() + "." + _minor.ToString();
				case 3: return _major.ToString() + "." + _minor.ToString() + "." + _build.ToString();
				default: return _major.ToString() + "." + _minor.ToString() + "." + _build.ToString() + "." + _revision.ToString();
			}
		}

		public static Version Parse(string input)
		{
			if (input == null) throw new ArgumentNullException("input");
			return new Version(input);
		}

		public static bool TryParse(string? input, out Version? result)
		{
			result = null;
			if (input == null || ParseParts(input, out int major, out int minor, out int build, out int revision) != ParseOk) return false;

			result = build < 0 ? new Version(major, minor) : revision < 0 ? new Version(major, minor, build) : new Version(major, minor, build, revision);
			return true;
		}

		// what ParseParts found; the constructor turns it into the exception .NET throws for it
		private const int ParseOk = 0;
		private const int ParseCount = 1;
		private const int ParseFormat = 2;
		private const int ParseNegative = 3;
		private const int ParseOverflow = 4;

		/// <summary>Two to four numbers separated by dots; white space around a number is allowed like in .NET.</summary>
		private static int ParseParts(string text, out int major, out int minor, out int build, out int revision)
		{
			major = 0;
			minor = 0;
			build = -1;
			revision = -1;

			// the number of parts is checked before the parts, like in .NET
			int parts = 1;
			for (int i = 0; i != text.Length; ++i)
			{
				if (text[i] == '.') ++parts;
			}
			if (parts < 2 || parts > 4) return ParseCount;

			int start = 0;
			for (int part = 0; part != parts; ++part)
			{
				int end = text.IndexOf('.', start);
				if (end < 0) end = text.Length;

				int status = ParsePart(text, start, end, out int value);
				if (status != ParseOk) return status;

				switch (part)
				{
					case 0: major = value; break;
					case 1: minor = value; break;
					case 2: build = value; break;
					default: revision = value; break;
				}
				start = end + 1;
			}
			return ParseOk;
		}

		private static int ParsePart(string text, int start, int end, out int value)
		{
			value = 0;
			while (start < end && char.IsWhiteSpace(text[start])) ++start;
			while (end > start && char.IsWhiteSpace(text[end - 1])) --end;

			bool negative = false;
			if (start < end && (text[start] == '-' || text[start] == '+'))
			{
				negative = text[start] == '-';
				++start;
			}
			if (start == end) return ParseFormat;

			long result = 0;
			bool overflow = false;
			for (int i = start; i != end; ++i)
			{
				char c = text[i];
				if (c < '0' || c > '9') return ParseFormat;
				if (!overflow) result = result * 10 + (c - '0');
				if (result > int.MaxValue) overflow = true;
			}
			if (overflow) return ParseOverflow;
			if (negative && result != 0) return ParseNegative;

			value = (int)result;
			return ParseOk;
		}

		public static bool operator ==(Version? v1, Version? v2) => v1 is null ? v2 is null : v1.Equals(v2);
		public static bool operator !=(Version? v1, Version? v2) => !(v1 == v2);
		public static bool operator <(Version? v1, Version? v2) => v1 is null ? v2 is not null : v1.CompareTo(v2) < 0;
		public static bool operator <=(Version? v1, Version? v2) => v1 is null || v1.CompareTo(v2) <= 0;
		public static bool operator >(Version? v1, Version? v2) => v2 < v1;
		public static bool operator >=(Version? v1, Version? v2) => v2 <= v1;
	}
}
