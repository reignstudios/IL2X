using System.Globalization;

namespace System.Diagnostics
{
	/// <summary>What kind of event a trace message reports.</summary>
	public enum TraceEventType
	{
		Critical = 0x01,
		Error = 0x02,
		Warning = 0x04,
		Information = 0x08,
		Verbose = 0x10,
		Start = 0x0100,
		Stop = 0x0200,
		Suspend = 0x0400,
		Resume = 0x0800,
		Transfer = 0x1000
	}

	/// <summary>Which events a <see cref="SourceSwitch"/> lets through.</summary>
	[Flags]
	public enum SourceLevels
	{
		Off = 0,
		Critical = 0x01,
		Error = 0x03,
		Warning = 0x07,
		Information = 0x0F,
		Verbose = 0x1F,
		ActivityTracing = 0xFF00,
		All = unchecked((int)0xFFFFFFFF)
	}

	/// <summary>Decides which events of a <see cref="TraceSource"/> are written.</summary>
	public class SourceSwitch
	{
		private readonly string _displayName;

		public SourceSwitch(string name) : this(name, "Off")
		{
		}

		public SourceSwitch(string displayName, string defaultSwitchValue)
		{
			_displayName = displayName ?? string.Empty;
			Level = ParseLevel(defaultSwitchValue);
		}

		public string DisplayName => _displayName;
		public string Description => string.Empty;

		public SourceLevels Level { get; set; }

		public bool ShouldTrace(TraceEventType eventType) => ((int)Level & (int)eventType) != 0;

		private static SourceLevels ParseLevel(string? value)
		{
			switch (value)
			{
				case "Critical": return SourceLevels.Critical;
				case "Error": return SourceLevels.Error;
				case "Warning": return SourceLevels.Warning;
				case "Information": return SourceLevels.Information;
				case "Verbose": return SourceLevels.Verbose;
				case "ActivityTracing": return SourceLevels.ActivityTracing;
				case "All": return SourceLevels.All;
				default: return SourceLevels.Off;
			}
		}
	}

	/// <summary>
	/// A named source of trace messages with a switch that selects which of them are written.
	///
	/// Deviations from .NET: there are no listeners and no configuration. An event the switch lets through
	/// is written to the standard error stream, in the form of the default listener of .NET
	/// ("name Kind: id : message"), which writes to the debugger instead. As in .NET the switch of a source
	/// is off unless a level is given, so a source writes nothing until its level is set.
	/// </summary>
	public class TraceSource
	{
		private readonly string _name;
		private SourceSwitch _switch;

		public TraceSource(string name) : this(name, SourceLevels.Off)
		{
		}

		public TraceSource(string name, SourceLevels defaultLevel)
		{
			if (name == null) throw new ArgumentNullException("name");
			if (name.Length == 0) throw new ArgumentException("Argument name cannot be null or zero-length.", "name");

			_name = name;
			_switch = new SourceSwitch(name);
			_switch.Level = defaultLevel;
		}

		public string Name => _name;

		public SourceSwitch Switch
		{
			get => _switch;
			set
			{
				if (value == null) throw new ArgumentNullException("Switch");
				_switch = value;
			}
		}

		public void Close() { }
		public void Flush() { }

		// The methods below do not call each other: such calls are left out where TRACE is not defined.

		[Conditional("TRACE")]
		public void TraceEvent(TraceEventType eventType, int id)
		{
			Write(eventType, id, string.Empty, null);
		}

		[Conditional("TRACE")]
		public void TraceEvent(TraceEventType eventType, int id, string? message)
		{
			Write(eventType, id, message, null);
		}

		[Conditional("TRACE")]
		public void TraceEvent(TraceEventType eventType, int id, string? format, params object?[]? args)
		{
			Write(eventType, id, format, args);
		}

		[Conditional("TRACE")]
		public void TraceInformation(string? message)
		{
			Write(TraceEventType.Information, 0, message, null);
		}

		[Conditional("TRACE")]
		public void TraceInformation(string? format, params object?[]? args)
		{
			Write(TraceEventType.Information, 0, format, args);
		}

		[Conditional("TRACE")]
		public void TraceData(TraceEventType eventType, int id, object? data)
		{
			Write(eventType, id, data == null ? string.Empty : data.ToString(), null);
		}

		private void Write(TraceEventType eventType, int id, string? format, object?[]? args)
		{
			if (!_switch.ShouldTrace(eventType)) return;

			string? message = args != null && args.Length != 0 && format != null ? string.Format(CultureInfo.InvariantCulture, format, args) : format;
			DebugOutput.WriteLine(_name + " " + eventType.ToString() + ": " + id.ToString(CultureInfo.InvariantCulture) + " : " + message);
		}
	}
}
