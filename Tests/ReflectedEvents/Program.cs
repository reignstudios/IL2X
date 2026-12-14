// The events of the types a program is published with as reflectable (--reflect): a type can be asked for
// them by flags and by name, they tell the type of their handlers, and handlers can be added and removed.
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Reflection;

namespace Model
{
	public delegate void Notify(string text);

	[AttributeUsage(AttributeTargets.Event)]
	public sealed class NoteAttribute : Attribute
	{
		public NoteAttribute(string text) { Text = text; }
		public string Text { get; }
	}

	public class Sensor
	{
		private readonly List<EventHandler> custom = new List<EventHandler>();

		public event EventHandler? Changed;
		[Note("with data")] public event EventHandler<int>? Measured;
		public event Notify? Notified;
		public static event Action? Reset;
		protected event EventHandler? Calibrated;
		private event Action<string>? Logged;
		internal event EventHandler? Checked;
		public virtual event EventHandler? Closed;

		[Note("kept in a list")]
		public event EventHandler Custom
		{
			add { custom.Add(value); Console.WriteLine("  added to the list"); }
			remove { custom.Remove(value); Console.WriteLine("  removed from the list"); }
		}

		public int CustomCount => custom.Count;

		public virtual void Raise(int value)
		{
			Changed?.Invoke(this, EventArgs.Empty);
			Measured?.Invoke(this, value);
			Notified?.Invoke("value " + value);
			Calibrated?.Invoke(this, EventArgs.Empty);
			Logged?.Invoke("logged " + value);
			Checked?.Invoke(this, EventArgs.Empty);
			Closed?.Invoke(this, EventArgs.Empty);
		}

		public static void RaiseReset() => Reset?.Invoke();
	}

	public sealed class Thermometer : Sensor, INotifyPropertyChanged
	{
		public event PropertyChangedEventHandler? PropertyChanged;
		public override event EventHandler? Closed;
		public new event Notify? Notified;
		private event Action? Hidden;

		public override void Raise(int value)
		{
			base.Raise(value);
			PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Value"));
			Closed?.Invoke(this, EventArgs.Empty);
			Notified?.Invoke("thermometer " + value);
			Hidden?.Invoke();
		}
	}

	public interface IAlarm
	{
		event EventHandler Rang;
	}

	public struct Bell : IAlarm
	{
		public event EventHandler? Rang;

		public void Ring() => Rang?.Invoke(this, EventArgs.Empty);
	}
}

internal static class Program
{
	private const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

	private static void Main()
	{
		Found();
		Described();
		ByName();
		Handlers();
		Members();
		Attributes();
	}

	// .NET gives no order
	private static string Names(EventInfo[] events)
	{
		var names = new List<string>();
		foreach (EventInfo found in events) names.Add(found.DeclaringType!.Name + "." + found.Name);
		names.Sort(string.CompareOrdinal);
		return names.Count == 0 ? "none" : string.Join(", ", names);
	}

	private static void Found()
	{
		Console.WriteLine("-- found");
		Type sensor = typeof(Model.Sensor), thermometer = typeof(Model.Thermometer);
		Console.WriteLine("Sensor: " + Names(sensor.GetEvents()));
		Console.WriteLine("Sensor, all: " + Names(sensor.GetEvents(All)));
		Console.WriteLine("Sensor, not public: " + Names(sensor.GetEvents(BindingFlags.NonPublic | BindingFlags.Instance)));
		Console.WriteLine("Sensor, static: " + Names(sensor.GetEvents(BindingFlags.Public | BindingFlags.Static)));
		Console.WriteLine("Sensor, no flags: " + Names(sensor.GetEvents(BindingFlags.Instance)));
		Console.WriteLine("Thermometer: " + Names(thermometer.GetEvents()));
		Console.WriteLine("Thermometer, all: " + Names(thermometer.GetEvents(All)));
		Console.WriteLine("Thermometer, flattened: " + Names(thermometer.GetEvents(All | BindingFlags.FlattenHierarchy)));
		Console.WriteLine("Thermometer, declared: " + Names(thermometer.GetEvents(All | BindingFlags.DeclaredOnly)));
		Console.WriteLine("IAlarm: " + Names(typeof(Model.IAlarm).GetEvents()));
		Console.WriteLine("Bell: " + Names(typeof(Model.Bell).GetEvents()));
		Console.WriteLine("Notify: " + Names(typeof(Model.Notify).GetEvents()) + ", NoteAttribute: " + Names(typeof(Model.NoteAttribute).GetEvents(All)));
	}

	private static string Method(MethodInfo? method) => method is null ? "null" : method.Name + (method.IsPublic ? "" : " (not public)") + (method.IsStatic ? " (static)" : "");

	private static void Described()
	{
		Console.WriteLine("-- described");
		var events = new List<EventInfo>(typeof(Model.Thermometer).GetEvents(All | BindingFlags.FlattenHierarchy));
		events.AddRange(typeof(Model.Sensor).GetEvents(BindingFlags.NonPublic | BindingFlags.Instance));
		events.Add(typeof(Model.IAlarm).GetEvents()[0]);
		events.Sort((left, right) => string.CompareOrdinal(left.DeclaringType!.Name + "." + left.Name, right.DeclaringType!.Name + "." + right.Name));
		string? last = null;
		foreach (EventInfo found in events)
		{
			string name = found.DeclaringType!.Name + "." + found.Name;
			if (name == last) continue;
			last = name;
			Console.WriteLine(name + ": " + found + " | " + found.MemberType + " | handler " + found.EventHandlerType + " | multicast " + found.IsMulticast
				+ " | special " + found.IsSpecialName + " | " + found.Attributes);
			Console.WriteLine("  add " + Method(found.AddMethod) + ", public add " + Method(found.GetAddMethod()) + ", remove " + Method(found.RemoveMethod) + ", public remove " + Method(found.GetRemoveMethod())
				+ ", raise " + Method(found.RaiseMethod) + ", others " + found.GetOtherMethods(true).Length);
		}
	}

	private static void ByName()
	{
		Console.WriteLine("-- by name");
		Type sensor = typeof(Model.Sensor), thermometer = typeof(Model.Thermometer);
		Console.WriteLine("Changed: " + sensor.GetEvent("Changed") + ", changed: " + (sensor.GetEvent("changed") is null ? "null" : "?") + ", Missing: " + (sensor.GetEvent("Missing") is null ? "null" : "?"));
		Console.WriteLine("Calibrated: " + (sensor.GetEvent("Calibrated") is null ? "null" : "?") + ", with all flags: " + sensor.GetEvent("Calibrated", All)
			+ ", Reset: " + sensor.GetEvent("Reset") + ", Reset of instances: " + (sensor.GetEvent("Reset", BindingFlags.Public | BindingFlags.Instance) is null ? "null" : "?"));
		Console.WriteLine("of the base class: " + thermometer.GetEvent("Changed")!.DeclaringType!.Name + ", hidden: " + thermometer.GetEvent("Notified")!.DeclaringType!.Name
			+ ", overridden: " + thermometer.GetEvent("Closed")!.DeclaringType!.Name + ", private of the base class: " + (thermometer.GetEvent("Logged", All) is null ? "null" : "?")
			+ ", static of the base class: " + (thermometer.GetEvent("Reset") is null ? "null" : "?") + " " + (thermometer.GetEvent("Reset", All | BindingFlags.FlattenHierarchy) is null ? "null" : "found"));
		Console.WriteLine("same: " + (sensor.GetEvent("Changed") == sensor.GetEvent("Changed")) + " " + sensor.GetEvent("Changed")!.Equals(sensor.GetEvent("Changed")) + " " + (sensor.GetEvent("Changed") == sensor.GetEvent("Closed"))
			+ " " + (sensor.GetEvent("Changed")!.GetHashCode() == sensor.GetEvent("Changed")!.GetHashCode()) + ", module: " + (sensor.GetEvent("Changed")!.Module == sensor.Module));
		try
		{
			sensor.GetEvent(null!);
		}
		catch (ArgumentNullException exception)
		{
			Console.WriteLine("no name: " + exception.GetType().Name + " " + exception.ParamName);
		}
	}

	private static void Handlers()
	{
		Console.WriteLine("-- handlers");
		var thermometer = new Model.Thermometer();
		Type type = thermometer.GetType();
		EventHandler changed = (sender, e) => Console.WriteLine("  changed, from a " + sender!.GetType().Name);
		EventHandler<int> measured = (sender, value) => Console.WriteLine("  measured " + value);
		Model.Notify notified = text => Console.WriteLine("  notified: " + text);
		PropertyChangedEventHandler property = (sender, e) => Console.WriteLine("  property " + e.PropertyName);
		Action reset = () => Console.WriteLine("  reset");
		Action<string> logged = text => Console.WriteLine("  " + text);

		type.GetEvent("Changed")!.AddEventHandler(thermometer, changed);
		type.GetEvent("Measured")!.AddEventHandler(thermometer, measured);
		type.GetEvent("Notified")!.AddEventHandler(thermometer, notified);
		typeof(Model.Sensor).GetEvent("Notified")!.AddEventHandler(thermometer, notified);
		type.GetEvent("PropertyChanged")!.AddEventHandler(thermometer, property);
		type.GetEvent("Closed")!.AddEventHandler(thermometer, changed);
		typeof(Model.Sensor).GetEvent("Reset")!.AddEventHandler(null, reset);
		Console.WriteLine("raised:");
		thermometer.Raise(21);
		Model.Sensor.RaiseReset();

		type.GetEvent("Changed")!.RemoveEventHandler(thermometer, changed);
		type.GetEvent("Measured")!.RemoveEventHandler(thermometer, measured);
		typeof(Model.Sensor).GetEvent("Notified")!.RemoveEventHandler(thermometer, notified);
		typeof(Model.Sensor).GetEvent("Reset")!.RemoveEventHandler(null, reset);
		type.GetEvent("Changed")!.RemoveEventHandler(thermometer, changed);
		Console.WriteLine("raised after removing:");
		thermometer.Raise(22);
		Model.Sensor.RaiseReset();

		// an event that is not public has no public method to add a handler with
		EventInfo calibrated = typeof(Model.Sensor).GetEvent("Calibrated", All)!;
		try
		{
			calibrated.AddEventHandler(thermometer, changed);
		}
		catch (InvalidOperationException exception)
		{
			Console.WriteLine("not public: " + exception.Message);
		}
		try
		{
			calibrated.RemoveEventHandler(thermometer, changed);
		}
		catch (InvalidOperationException exception)
		{
			Console.WriteLine("not public: " + exception.Message);
		}
		calibrated.AddMethod!.Invoke(thermometer, new object[] { changed });
		typeof(Model.Sensor).GetEvent("Logged", All)!.AddMethod!.Invoke(thermometer, new object[] { logged });
		Console.WriteLine("raised with the methods that are not public:");
		thermometer.Raise(23);

		// the methods the type wrote itself
		EventInfo custom = type.GetEvent("Custom")!;
		custom.AddEventHandler(thermometer, changed);
		Console.WriteLine("in the list: " + thermometer.CustomCount);
		custom.RemoveEventHandler(thermometer, changed);
		Console.WriteLine("in the list: " + thermometer.CustomCount);

		// a handler of another type
		try
		{
			type.GetEvent("Changed")!.AddEventHandler(thermometer, reset);
		}
		catch (ArgumentException exception)
		{
			Console.WriteLine("wrong handler: " + exception.GetType().Name);
		}

		// a struct is changed in its box
		object bell = new Model.Bell();
		typeof(Model.Bell).GetEvent("Rang")!.AddEventHandler(bell, changed);
		Console.WriteLine("the bell:");
		((Model.Bell)bell).Ring();
	}

	private static void Members()
	{
		Console.WriteLine("-- members");
		Type sensor = typeof(Model.Sensor);
		MemberInfo[] named = sensor.GetMember("Changed");
		Console.WriteLine("Changed: " + named.Length + " " + named[0].MemberType + " " + (named[0] is EventInfo) + ", only events: " + sensor.GetMember("Changed", MemberTypes.Event, All).Length
			+ ", only methods: " + sensor.GetMember("Changed", MemberTypes.Method, All).Length + ", not public: " + sensor.GetMember("Logged").Length + " " + sensor.GetMember("Logged", All).Length);
		int events = 0;
		foreach (MemberInfo member in sensor.GetMembers(All))
		{
			if (member.MemberType == MemberTypes.Event) ++events;
		}
		Console.WriteLine("events among all members: " + events);

		// what a serializer asks a member it found
		foreach (MemberInfo member in new MemberInfo[] { sensor.GetEvent("Measured")!, sensor.GetProperty("CustomCount")!, sensor.GetMethod("Raise")! })
		{
			Type? underlying = member.MemberType switch
			{
				MemberTypes.Event => ((EventInfo)member).EventHandlerType,
				MemberTypes.Property => ((PropertyInfo)member).PropertyType,
				MemberTypes.Method => ((MethodInfo)member).ReturnType,
				_ => null
			};
			Console.WriteLine(member.Name + " is a " + member.MemberType + " of " + underlying);
		}
	}

	private static string Notes(EventInfo found)
	{
		var texts = new List<string>();
		foreach (object attribute in found.GetCustomAttributes(false))
		{
			if (attribute is Model.NoteAttribute note) texts.Add(note.Text);
		}
		return texts.Count == 0 ? "none" : string.Join(", ", texts);
	}

	// the type that is asked for is only known at run time
	private static Type Note() => Environment.TickCount == int.MinValue ? typeof(object) : typeof(Model.NoteAttribute);

	private static void Attributes()
	{
		Console.WriteLine("-- attributes");
		Type sensor = typeof(Model.Sensor);
		Console.WriteLine("Measured: " + Notes(sensor.GetEvent("Measured")!) + ", Custom: " + Notes(sensor.GetEvent("Custom")!) + ", Changed: " + Notes(sensor.GetEvent("Changed")!));
		Console.WriteLine("defined: " + sensor.GetEvent("Measured")!.IsDefined(Note(), false) + " " + sensor.GetEvent("Changed")!.IsDefined(Note(), false)
			+ ", by type: " + sensor.GetEvent("Custom")!.GetCustomAttributes(Note(), true).Length + ", generic: " + (sensor.GetEvent("Measured")!.GetCustomAttribute<Model.NoteAttribute>()?.Text ?? "none"));
	}
}
