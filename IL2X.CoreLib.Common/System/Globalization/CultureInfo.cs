namespace System.Globalization
{
	/// <summary>
	/// A culture.
	///
	/// Deviation from .NET: there is no culture data. Only the invariant culture exists: the current culture
	/// is the invariant culture, and a culture created with a name keeps that name but formats, parses,
	/// compares and changes case exactly like the invariant culture.
	/// </summary>
	public class CultureInfo : IFormatProvider
	{
		private static CultureInfo? s_invariantCulture;
		private static CultureInfo? s_currentCulture;
		private static CultureInfo? s_currentUICulture;
		private static CultureInfo? s_defaultThreadCurrentCulture;
		private static CultureInfo? s_defaultThreadCurrentUICulture;

		private readonly string _name;

		public CultureInfo(string name)
		{
			if (name == null) throw new ArgumentNullException("name");
			_name = name;
		}

		public CultureInfo(string name, bool useUserOverride) : this(name)
		{
		}

		// Created on first use. Two threads may both create one; the instances have no state, so either will do.
		public static CultureInfo InvariantCulture => s_invariantCulture ??= new CultureInfo("");

		/// <summary>The invariant culture, unless a program stored another culture object here (which behaves the same).</summary>
		public static CultureInfo CurrentCulture
		{
			get => s_currentCulture ?? InvariantCulture;
			set
			{
				if (value == null) throw new ArgumentNullException("value");
				s_currentCulture = value;
			}
		}

		public static CultureInfo CurrentUICulture
		{
			get => s_currentUICulture ?? InvariantCulture;
			set
			{
				if (value == null) throw new ArgumentNullException("value");
				s_currentUICulture = value;
			}
		}

		public static CultureInfo? DefaultThreadCurrentCulture
		{
			get => s_defaultThreadCurrentCulture;
			set => s_defaultThreadCurrentCulture = value;
		}

		public static CultureInfo? DefaultThreadCurrentUICulture
		{
			get => s_defaultThreadCurrentUICulture;
			set => s_defaultThreadCurrentUICulture = value;
		}

		public static CultureInfo InstalledUICulture => InvariantCulture;

		public static CultureInfo GetCultureInfo(string name)
		{
			if (name == null) throw new ArgumentNullException("name");
			return name.Length == 0 ? InvariantCulture : new CultureInfo(name);
		}

		/// <summary>
		/// The culture of a culture identifier of Windows (LCID).
		/// Deviation from .NET: only the invariant culture (127) is known by its identifier; every other one
		/// is reported as not found, because there is no culture data to look its name up in.
		/// </summary>
		public static CultureInfo GetCultureInfo(int culture)
		{
			if (culture < 0) throw new ArgumentOutOfRangeException("culture", "Positive number required.");
			if (culture == 127) return InvariantCulture;
			throw new CultureNotFoundException("culture", culture, "Culture is not supported.");
		}

		public static CultureInfo CreateSpecificCulture(string name) => GetCultureInfo(name);

		public static CultureInfo ReadOnly(CultureInfo ci)
		{
			if (ci == null) throw new ArgumentNullException("ci");
			return ci;
		}

		public virtual string Name => _name;
		public virtual string DisplayName => _name.Length == 0 ? "Invariant Language (Invariant Country)" : _name;
		public virtual string EnglishName => DisplayName;
		public virtual string NativeName => DisplayName;
		public virtual string TwoLetterISOLanguageName => _name.Length == 0 ? "iv" : (_name.Length > 2 ? _name.Substring(0, 2) : _name);
		public virtual int LCID => _name.Length == 0 ? 127 : 4096;
		public virtual bool IsNeutralCulture => false;
		public bool IsReadOnly => true;
		public bool UseUserOverride => false;

		public virtual CultureInfo Parent => InvariantCulture;

		public virtual NumberFormatInfo NumberFormat => NumberFormatInfo.InvariantInfo;
		public virtual TextInfo TextInfo => TextInfo.Invariant;
		public virtual DateTimeFormatInfo DateTimeFormat => DateTimeFormatInfo.InvariantInfo;

		/// <summary>The calendar of the culture: the Gregorian one, the only calendar of this library.</summary>
		public virtual Calendar Calendar => DateTimeFormatInfo.InvariantInfo.Calendar;

		public virtual Calendar[] OptionalCalendars => new Calendar[] { new GregorianCalendar() };

		/// <summary>Deviation from .NET: always null, because type objects do not exist at run time.</summary>
		public virtual object? GetFormat(Type? formatType) => null;

		public virtual object Clone() => new CultureInfo(_name);

		public override bool Equals(object? value) => ReferenceEquals(this, value) || (value is CultureInfo other && other._name == _name);
		public override int GetHashCode() => _name.GetHashCode();
		public override string ToString() => _name;
	}

	/// <summary>A culture was asked for that does not exist.</summary>
	public class CultureNotFoundException : ArgumentException
	{
		private readonly string? _invalidCultureName;
		private readonly int? _invalidCultureId;

		public CultureNotFoundException() : base("Culture is not supported.") { }
		public CultureNotFoundException(string? message) : base(message ?? "Culture is not supported.") { }
		public CultureNotFoundException(string? paramName, string? message) : base(message ?? "Culture is not supported.", paramName) { }
		public CultureNotFoundException(string? message, Exception? innerException) : base(message ?? "Culture is not supported.", innerException) { }

		public CultureNotFoundException(string? paramName, string? invalidCultureName, string? message) : base(message ?? "Culture is not supported.", paramName)
		{
			_invalidCultureName = invalidCultureName;
		}

		public CultureNotFoundException(string? paramName, int invalidCultureId, string? message) : base(message ?? "Culture is not supported.", paramName)
		{
			_invalidCultureId = invalidCultureId;
		}

		/// <summary>The identifier that was not found, when the culture was asked for by one.</summary>
		public virtual int? InvalidCultureId => _invalidCultureId;

		/// <summary>The name that was not found, when the culture was asked for by one.</summary>
		public virtual string? InvalidCultureName => _invalidCultureName;

		public override string Message
		{
			get
			{
				string message = base.Message;
				if (_invalidCultureId != null) return message + Environment.NewLine + _invalidCultureId.Value + " (0x" + _invalidCultureId.Value.ToString("X4") + ") is an invalid culture identifier.";
				if (_invalidCultureName != null) return message + Environment.NewLine + _invalidCultureName + " is an invalid culture identifier.";
				return message;
			}
		}
	}
}
