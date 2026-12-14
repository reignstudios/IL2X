// Property and event descriptors (System.ComponentModel): a class that offers values as properties by
// deriving from PropertyDescriptor, the lists of descriptors, the attributes that describe members, and
// what TypeDescriptor finds for the types a program is published with as reflectable (--reflect).
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;

namespace Model
{
	[AttributeUsage(AttributeTargets.All)]
	public sealed class UnitAttribute : Attribute
	{
		public UnitAttribute(string name) { Name = name; }
		public string Name { get; }
		public override bool Equals(object? obj) => obj is UnitAttribute other && other.Name == Name;
		public override int GetHashCode() => Name.GetHashCode();
	}

	public class Device
	{
		private int resets;

		[Description("what it is called"), Category("Identity")]
		public string Name { get; set; } = "device";

		[DisplayName("Serial number"), ReadOnly(true)]
		public int Serial { get; set; } = 7;

		[Browsable(false)]
		public string Secret { get; set; } = "hidden";

		public string Kind => "plain";

		[DefaultValue(3)]
		public int Retries { get; set; } = 3;

		public int Level { get; set; } = 1;
		public void ResetLevel() { Level = 1; ++resets; }
		private bool ShouldSerializeLevel() => Level != 1;
		public int Resets => resets;

		public string this[int index] => "item " + index;
		public static int Count { get; set; }
		protected int Hidden { get; set; }
		public int WriteOnly { set { } }

		public virtual string Label { get; set; } = "base label";

		public event EventHandler? Started;
		public void Start() => Started?.Invoke(this, EventArgs.Empty);
	}

	public class Meter : Device, INotifyPropertyChanged
	{
		private double reading;

		[Unit("volt"), Category("Data")]
		public double Reading
		{
			get => reading;
			set
			{
				reading = value;
				PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Reading)));
			}
		}

		[Description("the label of a meter")]
		public override string Label { get; set; } = "meter label";

		public DayOfWeek Day { get; set; }

		public int Failing
		{
			get => throw new InvalidOperationException("no value");
			set => throw new ArgumentException("no such value");
		}

		public event PropertyChangedEventHandler? PropertyChanged;

		[Description("when the meter was read")]
		public event EventHandler<int>? Measured;
		public void Measure(int value) => Measured?.Invoke(this, value);
	}

	public class Switch
	{
		private bool on;

		public bool On
		{
			get => on;
			set
			{
				if (on == value) return;
				on = value;
				OnChanged?.Invoke(this, EventArgs.Empty);
			}
		}

		public event EventHandler? OnChanged;
	}
}

namespace PropertyDescriptors
{
	using Model;

	// a property that is an entry of a dictionary
	public sealed class EntryDescriptor : PropertyDescriptor
	{
		public EntryDescriptor(string name, params Attribute[] attributes) : base(name, attributes) { }
		public EntryDescriptor(MemberDescriptor other, params Attribute[] attributes) : base(other, attributes) { }

		public override Type ComponentType => typeof(Dictionary<string, object>);
		public override bool IsReadOnly => false;
		public override Type PropertyType => typeof(object);
		public override bool CanResetValue(object component) => ((Dictionary<string, object>)component).ContainsKey(Name);
		public override object? GetValue(object? component) => ((Dictionary<string, object>)component!).TryGetValue(Name, out object? value) ? value : null;
		public override void ResetValue(object component) => ((Dictionary<string, object>)component).Remove(Name);
		public override bool ShouldSerializeValue(object component) => true;

		public override void SetValue(object? component, object? value)
		{
			((Dictionary<string, object>)component!)[Name] = value!;
			OnValueChanged(component, EventArgs.Empty);
		}

		public int Hash => NameHashCode;
	}

	public sealed class ByLength : IComparer
	{
		public int Compare(object? x, object? y) => ((MemberDescriptor)x!).Name.Length.CompareTo(((MemberDescriptor)y!).Name.Length);
	}

	public static class Program
	{
		private static string Names(IEnumerable descriptors)
		{
			var text = new System.Text.StringBuilder();
			foreach (MemberDescriptor descriptor in descriptors) text.Append(text.Length == 0 ? "" : " ").Append(descriptor.Name);
			return text.Length == 0 ? "(none)" : text.ToString();
		}

		private static void Try(string what, Action action)
		{
			try
			{
				action();
				Console.WriteLine("  " + what + ": done");
			}
			catch (Exception e)
			{
				Console.WriteLine("  " + what + ": " + e.GetType().Name);
			}
		}

		private static void Attributes()
		{
			Console.WriteLine("attributes:");
			Console.WriteLine("  " + BrowsableAttribute.Default.Browsable + " " + BrowsableAttribute.No.IsDefaultAttribute() + " " + new BrowsableAttribute(true).Equals(BrowsableAttribute.Yes));
			Console.WriteLine("  " + ReadOnlyAttribute.Default.IsReadOnly + " " + ReadOnlyAttribute.Yes.IsDefaultAttribute() + " " + new ReadOnlyAttribute(false).Equals(ReadOnlyAttribute.No));
			Console.WriteLine("  '" + DisplayNameAttribute.Default.DisplayName + "' " + new DisplayNameAttribute("x").IsDefaultAttribute() + " " + new DisplayNameAttribute().IsDefaultAttribute());
			Console.WriteLine("  '" + DescriptionAttribute.Default.Description + "' " + new DescriptionAttribute("d").Equals(new DescriptionAttribute("d")));
			Console.WriteLine("  " + new CategoryAttribute().Category + ", " + CategoryAttribute.DragDrop.Category + ", " + CategoryAttribute.Appearance.Category + ", " + new CategoryAttribute("Own").Category
				+ " " + CategoryAttribute.Default.IsDefaultAttribute() + " " + new CategoryAttribute("Misc").Equals(CategoryAttribute.Default));
			Console.WriteLine("  " + DesignOnlyAttribute.Default.IsDesignOnly + " " + LocalizableAttribute.Yes.IsLocalizable + " " + DesignerSerializationVisibilityAttribute.Default.Visibility
				+ " " + DesignerSerializationVisibilityAttribute.Content.IsDefaultAttribute());

			var list = new AttributeCollection(new DescriptionAttribute("first"), new UnitAttribute("meter"), BrowsableAttribute.No);
			Console.WriteLine("  count " + list.Count + ", first " + list[0].GetType().Name);
			Console.WriteLine("  description '" + ((DescriptionAttribute)list[typeof(DescriptionAttribute)]!).Description + "', unit " + ((UnitAttribute)list[typeof(UnitAttribute)]!).Name);
			Console.WriteLine("  read only " + ((ReadOnlyAttribute)list[typeof(ReadOnlyAttribute)]!).IsReadOnly + ", category " + ((CategoryAttribute)list[typeof(CategoryAttribute)]!).Category
				+ ", by base type " + (list[typeof(Attribute)] == list[0]));
			Console.WriteLine("  contains " + list.Contains(new UnitAttribute("meter")) + " " + list.Contains(new UnitAttribute("foot")) + " " + list.Contains(ReadOnlyAttribute.No) + " " + list.Contains(ReadOnlyAttribute.Yes)
				+ ", matches " + list.Matches(BrowsableAttribute.No) + " " + list.Matches(new Attribute[] { BrowsableAttribute.No, ReadOnlyAttribute.Yes }));

			AttributeCollection merged = AttributeCollection.FromExisting(list, new DescriptionAttribute("second"), ReadOnlyAttribute.Yes);
			Console.WriteLine("  merged " + merged.Count + ": '" + ((DescriptionAttribute)merged[0]).Description + "' " + merged[3].GetType().Name);
			var copy = new Attribute[merged.Count];
			merged.CopyTo(copy, 0);
			int seen = 0;
			foreach (Attribute attribute in merged) if (attribute == copy[seen]) ++seen;
			Console.WriteLine("  listed " + seen + ", empty " + AttributeCollection.Empty.Count + " " + (AttributeCollection.Empty[typeof(UnitAttribute)] == null));
			Try("a null attribute", () => new AttributeCollection(new Attribute[] { null! }));
		}

		private static void Descriptors()
		{
			Console.WriteLine("descriptors:");
			var plain = new EntryDescriptor("size");
			Console.WriteLine("  " + plain.Name + " / " + plain.DisplayName + " / '" + plain.Description + "' / " + plain.Category + " / " + plain.IsBrowsable + " " + plain.DesignTimeOnly + " " + plain.IsLocalizable
				+ " " + plain.SerializationVisibility + " " + plain.Attributes.Count + " " + plain.SupportsChangeEvents);

			var described = new EntryDescriptor("weight", new DescriptionAttribute("how heavy"), new DisplayNameAttribute("Weight (kg)"), new CategoryAttribute("Data"), BrowsableAttribute.No,
				new DescriptionAttribute("how heavy it is"));
			Console.WriteLine("  " + described.Name + " / " + described.DisplayName + " / '" + described.Description + "' / " + described.Category + " / " + described.IsBrowsable + " " + described.Attributes.Count);

			var derived = new EntryDescriptor(described, new CategoryAttribute("Layout"), new UnitAttribute("kg"));
			Console.WriteLine("  " + derived.Name + " / " + derived.DisplayName + " / " + derived.Category + " / " + derived.Attributes.Count + " " + ((UnitAttribute)derived.Attributes[typeof(UnitAttribute)]!).Name);

			Console.WriteLine("  equal " + plain.Equals(new EntryDescriptor("size")) + " " + plain.Equals(described) + " " + (plain.GetHashCode() == new EntryDescriptor("size").GetHashCode()) + " " + (plain.Hash == "size".GetHashCode()));
			Console.WriteLine("  converter " + plain.Converter.GetType().Name + ", editor " + (plain.GetEditor(typeof(object)) == null));
			Try("no name", () => new EntryDescriptor(""));
			Try("a null name", () => new EntryDescriptor((string)null!));

			var values = new Dictionary<string, object>();
			int changes = 0;
			EventHandler handler = (sender, e) => ++changes;
			plain.AddValueChanged(values, handler);
			plain.AddValueChanged(values, handler);
			plain.SetValue(values, 12);
			Console.WriteLine("  value " + plain.GetValue(values) + ", changes " + changes + ", can reset " + plain.CanResetValue(values));
			plain.RemoveValueChanged(values, handler);
			plain.ResetValue(values);
			plain.SetValue(values, 13);
			plain.RemoveValueChanged(values, handler);
			plain.SetValue(values, 14);
			Console.WriteLine("  value " + plain.GetValue(values) + ", changes " + changes);
		}

		private static void Lists()
		{
			Console.WriteLine("lists:");
			var width = new EntryDescriptor("width");
			var height = new EntryDescriptor("Height");
			var depth = new EntryDescriptor("depth");
			var list = new PropertyDescriptorCollection(new PropertyDescriptor[] { width, height });
			Console.WriteLine("  " + list.Count + ": " + Names(list) + ", added at " + list.Add(depth));
			Console.WriteLine("  by name " + (list["width"] == width) + " " + (list["WIDTH"] == null) + " " + (list.Find("WIDTH", true) == width) + " " + (list.Find("height", false) == null) + ", by index " + list[2].Name
				+ ", index of " + list.IndexOf(height) + " " + list.Contains(depth));

			list.Insert(0, new EntryDescriptor("area"));
			list.Remove(height);
			Console.WriteLine("  " + list.Count + ": " + Names(list));
			list.RemoveAt(0);
			list.Add(height);
			list.Add(new EntryDescriptor("Zone"));
			list.Add(new EntryDescriptor("angle"));
			Console.WriteLine("  " + list.Count + ": " + Names(list));

			Console.WriteLine("  sorted: " + Names(list.Sort()));
			Console.WriteLine("  sorted by names: " + Names(list.Sort(new[] { "Zone", "missing", "depth" })));
			Console.WriteLine("  sorted by length: " + Names(list.Sort(new ByLength())));
			Console.WriteLine("  as it was: " + Names(list));

			var copy = new PropertyDescriptor[list.Count];
			list.CopyTo(copy, 0);
			Console.WriteLine("  copied " + copy.Length + " " + copy[0].Name);

			IDictionary dictionary = list;
			Console.WriteLine("  dictionary " + dictionary.Contains("depth") + " " + dictionary.Contains("none") + " " + dictionary.Contains(3) + " " + (dictionary["Zone"] != null) + " " + dictionary.Keys.Count + " " + dictionary.Values.Count
				+ " " + dictionary.IsReadOnly);
			dictionary["width"] = new EntryDescriptor("width", new DescriptionAttribute("replaced"));
			dictionary["extra"] = new EntryDescriptor("extra");
			dictionary.Remove("angle");
			Console.WriteLine("  " + list.Count + ": " + Names(list) + " '" + list["width"]!.Description + "'");
			IDictionaryEnumerator entries = dictionary.GetEnumerator();
			entries.MoveNext();
			Console.WriteLine("  first entry " + entries.Key + " " + ((PropertyDescriptor)entries.Entry.Value!).Name);

			IList items = list;
			items[0] = depth;
			Console.WriteLine("  list " + items.IndexOf(depth) + " " + items.Contains(width) + " " + items.IsFixedSize + " " + ((PropertyDescriptor)items[1]!).Name);
			Try("an index past the end", () => { PropertyDescriptor none = list[list.Count]; });
			list.Clear();
			Console.WriteLine("  cleared " + list.Count + " " + (list["depth"] == null));

			var fixedList = new PropertyDescriptorCollection(new PropertyDescriptor[] { width }, true);
			Try("adding to a read-only list", () => fixedList.Add(height));
			Try("clearing a read-only list", () => fixedList.Clear());
			Console.WriteLine("  empty " + PropertyDescriptorCollection.Empty.Count + " " + ((IList)PropertyDescriptorCollection.Empty).IsReadOnly + ", of nothing " + new PropertyDescriptorCollection(null).Count);

			EventDescriptorCollection events = TypeDescriptor.GetEvents(typeof(Meter));
			var own = new EventDescriptorCollection(null);
			foreach (EventDescriptor descriptor in events) own.Add(descriptor);
			own.Insert(0, own[own.Count - 1]);
			own.RemoveAt(own.Count - 1);
			EventDescriptorCollection sorted = own.Sort();
			Console.WriteLine("  events " + own.Count + ": " + Names(own) + ", sorted: " + sorted[0]!.Name + " " + sorted[1]!.Name + " " + sorted[2]!.Name + ", found " + (own.Find("STARTED", true) != null) + " " + (own["none"] == null) + ", empty " + EventDescriptorCollection.Empty.Count);
			Try("adding to read-only events", () => events.Add(own[0]));
		}

		private static void Describe(PropertyDescriptor property)
		{
			Console.WriteLine("  " + property.Name + ": " + property.PropertyType.Name + " of " + property.ComponentType.Name + (property.IsReadOnly ? ", read only" : "") + (property.IsBrowsable ? "" : ", not browsable")
				+ (property.DisplayName != property.Name ? ", shown as '" + property.DisplayName + "'" : "") + (property.Description.Length != 0 ? ", '" + property.Description + "'" : "") + ", " + property.Category
				+ ", " + property.Converter.GetType().Name + (property.SupportsChangeEvents ? ", tells changes" : ""));
		}

		private static void Reflected()
		{
			Console.WriteLine("properties of a type:");
			PropertyDescriptorCollection device = TypeDescriptor.GetProperties(typeof(Device));
			foreach (PropertyDescriptor property in device) Describe(property);
			Console.WriteLine("  the same list " + (device == TypeDescriptor.GetProperties(typeof(Device))) + ", read only " + ((IList)device).IsReadOnly);

			Console.WriteLine("properties of a derived type:");
			PropertyDescriptorCollection meter = TypeDescriptor.GetProperties(typeof(Meter));
			foreach (PropertyDescriptor property in meter) Describe(property);
			Console.WriteLine("  unit " + ((UnitAttribute)meter["Reading"]!.Attributes[typeof(UnitAttribute)]!).Name + ", the same descriptor " + (meter["Name"] == device["Name"]) + " " + meter["Name"]!.Equals(device["Name"])
				+ " " + (meter["Label"] == device["Label"]));

			Console.WriteLine("filtered:");
			Console.WriteLine("  browsable: " + Names(TypeDescriptor.GetProperties(typeof(Device), new Attribute[] { BrowsableAttribute.Yes })));
			Console.WriteLine("  not browsable: " + Names(TypeDescriptor.GetProperties(typeof(Device), new Attribute[] { BrowsableAttribute.No })));
			Console.WriteLine("  read only: " + Names(TypeDescriptor.GetProperties(typeof(Device), new Attribute[] { ReadOnlyAttribute.Yes })));
			Console.WriteLine("  in a category: " + Names(TypeDescriptor.GetProperties(typeof(Meter), new Attribute[] { new CategoryAttribute("Data") })));
			Console.WriteLine("  with a unit: " + Names(TypeDescriptor.GetProperties(typeof(Meter), new Attribute[] { new UnitAttribute("volt") })) + " / " + Names(TypeDescriptor.GetProperties(typeof(Meter), new Attribute[] { new UnitAttribute("ohm") })));
			Console.WriteLine("  none ruled out: " + (TypeDescriptor.GetProperties(typeof(Device), new Attribute[0]) == device));

			Console.WriteLine("properties of an object:");
			object subject = new Meter { Name = "m1" };
			PropertyDescriptorCollection found = TypeDescriptor.GetProperties(subject);
			Console.WriteLine("  " + found.Count + ": " + Names(found) + ", a new list " + (found != meter) + ", the same descriptors " + (found[0] == meter[0]));
			Console.WriteLine("  of null " + TypeDescriptor.GetProperties((object)null!).Count + " " + TypeDescriptor.GetProperties((Type)null!).Count
				+ ", browsable " + TypeDescriptor.GetProperties(subject, new Attribute[] { BrowsableAttribute.Yes }).Count);

			Console.WriteLine("values:");
			PropertyDescriptor name = found["Name"]!;
			name.SetValue(subject, "renamed");
			Console.WriteLine("  " + name.GetValue(subject) + " / " + ((Meter)subject).Name + " / " + (name.GetValue(null) == null));
			PropertyDescriptor serial = found["Serial"]!;
			serial.SetValue(subject, 99);
			Console.WriteLine("  read only stays " + serial.GetValue(subject));
			PropertyDescriptor kind = found["Kind"]!;
			kind.SetValue(subject, "other");
			Console.WriteLine("  without a setter stays " + kind.GetValue(subject) + " " + (kind.Attributes[typeof(ReadOnlyAttribute)] == ReadOnlyAttribute.Yes));
			PropertyDescriptor day = found["Day"]!;
			day.SetValue(subject, DayOfWeek.Friday);
			Console.WriteLine("  " + day.GetValue(subject) + " as " + day.Converter.ConvertToString(day.GetValue(subject)) + ", from text " + day.Converter.ConvertFromString("Monday"));

			try
			{
				found["Failing"]!.GetValue(subject);
			}
			catch (Exception e)
			{
				Console.WriteLine("  reading throws " + e.GetType().Name + " of " + e.InnerException?.GetType().Name + ": " + e.Message);
			}
			Try("writing", () => found["Failing"]!.SetValue(subject, 1));

			Console.WriteLine("defaults:");
			PropertyDescriptor retries = found["Retries"]!;
			Console.WriteLine("  " + retries.CanResetValue(subject) + " " + retries.ShouldSerializeValue(subject));
			retries.SetValue(subject, 5);
			Console.WriteLine("  " + retries.CanResetValue(subject) + " " + retries.ShouldSerializeValue(subject));
			retries.ResetValue(subject);
			Console.WriteLine("  " + retries.GetValue(subject));
			PropertyDescriptor level = found["Level"]!;
			Console.WriteLine("  " + level.CanResetValue(subject) + " " + level.ShouldSerializeValue(subject));
			level.SetValue(subject, 4);
			Console.WriteLine("  " + level.CanResetValue(subject) + " " + level.ShouldSerializeValue(subject));
			level.ResetValue(subject);
			Console.WriteLine("  " + level.GetValue(subject) + " after " + ((Meter)subject).Resets + " reset");
			Console.WriteLine("  " + name.CanResetValue(subject) + " " + name.ShouldSerializeValue(subject) + " " + kind.CanResetValue(subject) + " " + kind.ShouldSerializeValue(subject));

			Console.WriteLine("changes:");
			int told = 0;
			EventHandler listener = (sender, e) => { ++told; Console.WriteLine("    changed: " + e.GetType().Name); };
			PropertyDescriptor reading = found["Reading"]!;
			reading.AddValueChanged(subject, listener);
			((Meter)subject).Reading = 1.5;
			Console.WriteLine("  told " + told);
			reading.SetValue(subject, 2.5);
			Console.WriteLine("  told " + told);
			((Meter)subject).Name = "again";
			reading.RemoveValueChanged(subject, listener);
			((Meter)subject).Reading = 3.5;
			Console.WriteLine("  told " + told + ", reading " + reading.GetValue(subject));

			var toggle = new Switch();
			PropertyDescriptor on = TypeDescriptor.GetProperties(toggle)["On"]!;
			Console.WriteLine("  an event of its own: " + on.SupportsChangeEvents);
			on.AddValueChanged(toggle, listener);
			on.SetValue(toggle, true);
			toggle.On = false;
			on.RemoveValueChanged(toggle, listener);
			toggle.On = true;
			Console.WriteLine("  told " + told);

			Console.WriteLine("events:");
			EventDescriptorCollection events = TypeDescriptor.GetEvents(subject);
			foreach (EventDescriptor descriptor in events)
			{
				Console.WriteLine("  " + descriptor.Name + ": " + descriptor.EventType + " of " + descriptor.ComponentType.Name + (descriptor.IsMulticast ? ", multicast" : "") + (descriptor.Description.Length != 0 ? ", '" + descriptor.Description + "'" : ""));
			}
			EventDescriptor started = events["Started"]!;
			EventHandler onStarted = (sender, e) => Console.WriteLine("    started");
			started.AddEventHandler(subject, onStarted);
			((Meter)subject).Start();
			started.RemoveEventHandler(subject, onStarted);
			((Meter)subject).Start();
			Console.WriteLine("  the same list " + (TypeDescriptor.GetEvents(typeof(Meter)) == TypeDescriptor.GetEvents(typeof(Meter))) + ", of null " + TypeDescriptor.GetEvents((object)null!).Count
				+ ", described: " + Names(TypeDescriptor.GetEvents(typeof(Meter), new Attribute[] { new DescriptionAttribute("when the meter was read") })));

			Console.WriteLine("names:");
			Console.WriteLine("  " + TypeDescriptor.GetClassName(subject) + " / " + TypeDescriptor.GetClassName(typeof(Device)) + " / " + (TypeDescriptor.GetComponentName(subject) ?? "no name")
				+ " / " + TypeDescriptor.GetConverter(subject, true).GetType().Name);

			var expandable = new ExpandableObjectConverter();
			Console.WriteLine("  expandable " + expandable.GetPropertiesSupported() + " " + expandable.GetProperties(subject)!.Count + ", plain " + new TypeConverter().GetPropertiesSupported() + " " + (new TypeConverter().GetProperties(subject) == null));
			PropertyDescriptorCollection children = found["Name"]!.GetChildProperties(subject);
			Console.WriteLine("  child properties " + children.Count);
		}

		public static void Main()
		{
			Attributes();
			Descriptors();
			Lists();
			Reflected();
		}
	}
}
