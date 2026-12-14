// Objects that describe themselves and lists that are bound to something (System.ComponentModel):
// ICustomTypeDescriptor with CustomTypeDescriptor, what TypeDescriptor makes of such an object, IBindingList,
// ITypedList and the data of the ListChanged event that names a property.
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;

namespace Model
{
	// a value of a record as a property
	public sealed class FieldDescriptor : PropertyDescriptor
	{
		public FieldDescriptor(string name, params Attribute[] attributes) : base(name, attributes) { }

		public override Type ComponentType => typeof(Record);
		public override bool IsReadOnly => false;
		public override Type PropertyType => typeof(object);
		public override bool CanResetValue(object component) => false;
		public override object? GetValue(object? component) => ((Record)component!).Get(Name);
		public override void ResetValue(object component) { }
		public override void SetValue(object? component, object? value) => ((Record)component!).Set(Name, value);
		public override bool ShouldSerializeValue(object component) => false;
	}

	public sealed class RecordConverter : TypeConverter
	{
	}

	// a record whose values are its properties: it describes itself
	public class Record : ICustomTypeDescriptor
	{
		private readonly List<string> names = new List<string>();
		private readonly List<object?> values = new List<object?>();
		private PropertyDescriptorCollection? properties;

		public int Count => names.Count;
		public string Title { get; set; } = "untitled";

		public Record Set(string name, object? value)
		{
			int index = names.IndexOf(name);
			if (index >= 0)
			{
				values[index] = value;
			}
			else
			{
				names.Add(name);
				values.Add(value);
				properties = null;
			}
			return this;
		}

		public object? Get(string name)
		{
			int index = names.IndexOf(name);
			return index >= 0 ? values[index] : null;
		}

		AttributeCollection ICustomTypeDescriptor.GetAttributes() => new AttributeCollection(new DescriptionAttribute("a record of " + names.Count));
		string? ICustomTypeDescriptor.GetClassName() => names.Count == 0 ? null : "Record of " + names.Count;
		string? ICustomTypeDescriptor.GetComponentName() => Title;
		TypeConverter? ICustomTypeDescriptor.GetConverter() => new RecordConverter();
		EventDescriptor? ICustomTypeDescriptor.GetDefaultEvent() => null;
		PropertyDescriptor? ICustomTypeDescriptor.GetDefaultProperty() => names.Count == 0 ? null : ((ICustomTypeDescriptor)this).GetProperties()[0];
		object? ICustomTypeDescriptor.GetEditor(Type editorBaseType) => null;
		EventDescriptorCollection ICustomTypeDescriptor.GetEvents() => EventDescriptorCollection.Empty;
		EventDescriptorCollection ICustomTypeDescriptor.GetEvents(Attribute[]? attributes) => EventDescriptorCollection.Empty;

		PropertyDescriptorCollection ICustomTypeDescriptor.GetProperties()
		{
			if (properties == null)
			{
				properties = new PropertyDescriptorCollection(null);
				foreach (string name in names)
				{
					properties.Add(name.StartsWith("_") ? new FieldDescriptor(name, BrowsableAttribute.No) : new FieldDescriptor(name));
				}
			}
			return properties;
		}

		PropertyDescriptorCollection ICustomTypeDescriptor.GetProperties(Attribute[]? attributes) => ((ICustomTypeDescriptor)this).GetProperties();
		object? ICustomTypeDescriptor.GetPropertyOwner(PropertyDescriptor? pd) => this;
	}

	// a list of records that tells what changes and can be sorted and searched by a value
	public class Table : IBindingList, ITypedList
	{
		private readonly List<Record> rows = new List<Record>();
		private PropertyDescriptor? sortProperty;
		private ListSortDirection sortDirection;

		public event ListChangedEventHandler? ListChanged;

		private void Tell(ListChangedEventArgs e) => ListChanged?.Invoke(this, e);

		public bool AllowNew => true;
		public bool AllowEdit => true;
		public bool AllowRemove => false;
		public bool SupportsChangeNotification => true;
		public bool SupportsSearching => true;
		public bool SupportsSorting => true;
		public bool IsSorted => sortProperty != null;
		public PropertyDescriptor? SortProperty => sortProperty;
		public ListSortDirection SortDirection => sortDirection;

		public object? AddNew()
		{
			var row = new Record();
			rows.Add(row);
			Tell(new ListChangedEventArgs(ListChangedType.ItemAdded, rows.Count - 1));
			return row;
		}

		public void AddIndex(PropertyDescriptor property) { }
		public void RemoveIndex(PropertyDescriptor property) { }

		public void ApplySort(PropertyDescriptor property, ListSortDirection direction)
		{
			sortProperty = property;
			sortDirection = direction;
			for (int i = 1; i < rows.Count; ++i)
			{
				Record row = rows[i];
				int position = i - 1;
				while (position >= 0 && Order(property.GetValue(rows[position]), property.GetValue(row), direction) > 0)
				{
					rows[position + 1] = rows[position];
					--position;
				}
				rows[position + 1] = row;
			}
			Tell(new ListChangedEventArgs(ListChangedType.Reset, -1));
		}

		private static int Order(object? left, object? right, ListSortDirection direction)
		{
			int order = Comparer<object>.Default.Compare(left, right);
			return direction == ListSortDirection.Ascending ? order : -order;
		}

		public int Find(PropertyDescriptor property, object key)
		{
			for (int i = 0; i != rows.Count; ++i)
			{
				if (Equals(property.GetValue(rows[i]), key)) return i;
			}
			return -1;
		}

		public void RemoveSort()
		{
			sortProperty = null;
			Tell(new ListChangedEventArgs(ListChangedType.Reset, -1));
		}

		public void Change(int index, string name, object? value)
		{
			bool added = rows[index].Get(name) == null;
			rows[index].Set(name, value);
			PropertyDescriptor? property = GetItemProperties(null)[name];
			if (added && index == 0) Tell(new ListChangedEventArgs(ListChangedType.PropertyDescriptorAdded, property));
			Tell(new ListChangedEventArgs(ListChangedType.ItemChanged, index, property));
		}

		public void Move(int from, int to)
		{
			Record row = rows[from];
			rows.RemoveAt(from);
			rows.Insert(to, row);
			Tell(new ListChangedEventArgs(ListChangedType.ItemMoved, to, from));
		}

		public string GetListName(PropertyDescriptor[]? listAccessors) => listAccessors == null || listAccessors.Length == 0 ? "Table" : "Table." + listAccessors[listAccessors.Length - 1].Name;

		public PropertyDescriptorCollection GetItemProperties(PropertyDescriptor[]? listAccessors) => rows.Count == 0 ? PropertyDescriptorCollection.Empty : TypeDescriptor.GetProperties(rows[0]);

		public int Add(object? value)
		{
			rows.Add((Record)value!);
			Tell(new ListChangedEventArgs(ListChangedType.ItemAdded, rows.Count - 1));
			return rows.Count - 1;
		}

		public void Clear()
		{
			rows.Clear();
			Tell(new ListChangedEventArgs(ListChangedType.Reset, -1));
		}

		public bool Contains(object? value) => rows.Contains((Record)value!);
		public int IndexOf(object? value) => rows.IndexOf((Record)value!);

		public void Insert(int index, object? value)
		{
			rows.Insert(index, (Record)value!);
			Tell(new ListChangedEventArgs(ListChangedType.ItemAdded, index));
		}

		public void Remove(object? value) => throw new NotSupportedException();
		public void RemoveAt(int index) => throw new NotSupportedException();
		public bool IsFixedSize => false;
		public bool IsReadOnly => false;

		public object? this[int index]
		{
			get => rows[index];
			set
			{
				rows[index] = (Record)value!;
				Tell(new ListChangedEventArgs(ListChangedType.ItemChanged, index));
			}
		}

		public int Count => rows.Count;
		public bool IsSynchronized => false;
		public object SyncRoot => this;
		public void CopyTo(Array array, int index) => ((ICollection)rows).CopyTo(array, index);
		public IEnumerator GetEnumerator() => rows.GetEnumerator();
	}

	public sealed class Plain : CustomTypeDescriptor
	{
		public Plain() { }
		public Plain(ICustomTypeDescriptor parent) : base(parent) { }
	}

	public sealed class Named : CustomTypeDescriptor
	{
		public Named(ICustomTypeDescriptor parent) : base(parent) { }
		public override string? GetClassName() => "Named";
		public override PropertyDescriptorCollection GetProperties() => new PropertyDescriptorCollection(new PropertyDescriptor[] { new FieldDescriptor("only") }, true);
	}
}

namespace BindingLists
{
	using Model;

	public static class Program
	{
		private static string Names(IEnumerable descriptors)
		{
			var text = new System.Text.StringBuilder();
			foreach (MemberDescriptor descriptor in descriptors) text.Append(text.Length == 0 ? "" : " ").Append(descriptor.Name);
			return text.Length == 0 ? "(none)" : text.ToString();
		}

		private static string Show(ListChangedEventArgs e) => e.ListChangedType + " new " + e.NewIndex + " old " + e.OldIndex + " property " + (e.PropertyDescriptor != null ? e.PropertyDescriptor.Name : "none");

		private static string Rows(Table table, string name)
		{
			var text = new System.Text.StringBuilder();
			foreach (Record row in table) text.Append(text.Length == 0 ? "" : " ").Append(row.Get(name) ?? "-");
			return text.ToString();
		}

		private static void Described()
		{
			Console.WriteLine("an object that describes itself:");
			var record = new Record { Title = "first" }.Set("name", "bolt").Set("size", 8).Set("_key", 1001);
			ICustomTypeDescriptor self = record;
			Console.WriteLine("  " + Names(self.GetProperties()) + " / " + self.GetClassName() + " / " + self.GetComponentName() + " / " + (self.GetPropertyOwner(null) == record) + " / " + self.GetDefaultProperty()!.Name);

			PropertyDescriptorCollection properties = TypeDescriptor.GetProperties(record);
			Console.WriteLine("  " + properties.Count + ": " + Names(properties) + ", the list of the object " + (properties == self.GetProperties()));
			Console.WriteLine("  browsable: " + Names(TypeDescriptor.GetProperties(record, new Attribute[] { BrowsableAttribute.Yes })) + ", not: " + Names(TypeDescriptor.GetProperties(record, new Attribute[] { BrowsableAttribute.No })));
			Console.WriteLine("  of its type: " + Names(TypeDescriptor.GetProperties(record, true)) + " / " + Names(TypeDescriptor.GetProperties(typeof(Record))) + " / " + Names(TypeDescriptor.GetProperties(record, null, true)));

			PropertyDescriptor size = properties["size"]!;
			size.SetValue(record, 10);
			Console.WriteLine("  size " + size.GetValue(record) + " " + record.Get("size") + ", " + size.ComponentType.Name + " " + size.PropertyType.Name + " " + size.Converter.GetType().Name);

			Console.WriteLine("  class " + TypeDescriptor.GetClassName(record) + " / " + TypeDescriptor.GetClassName(record, true) + " / " + TypeDescriptor.GetClassName(new Record()) + " / " + TypeDescriptor.GetClassName(typeof(Record)));
			Console.WriteLine("  name " + TypeDescriptor.GetComponentName(record) + " / " + (TypeDescriptor.GetComponentName(record, true) ?? "none") + " / " + (TypeDescriptor.GetComponentName("text") ?? "none"));
			Console.WriteLine("  converter " + TypeDescriptor.GetConverter(record).GetType().Name + " / " + TypeDescriptor.GetConverter(record, true).GetType().Name + " / " + TypeDescriptor.GetConverter((object)5).GetType().Name);
			Console.WriteLine("  attributes '" + ((DescriptionAttribute)TypeDescriptor.GetAttributes(record)[typeof(DescriptionAttribute)]!).Description + "' / '"
				+ ((DescriptionAttribute)TypeDescriptor.GetAttributes(record, true)[typeof(DescriptionAttribute)]!).Description + "'");
			Console.WriteLine("  events " + TypeDescriptor.GetEvents(record).Count + " " + (TypeDescriptor.GetEvents(record) == EventDescriptorCollection.Empty) + " " + TypeDescriptor.GetEvents(record, new Attribute[] { BrowsableAttribute.Yes }).Count);

			Console.WriteLine("descriptions that pass questions on:");
			var plain = new Plain();
			Console.WriteLine("  " + plain.GetProperties().Count + " " + plain.GetProperties(null).Count + " " + plain.GetEvents().Count + " " + plain.GetAttributes().Count + " " + (plain.GetClassName() ?? "null") + " " + (plain.GetComponentName() ?? "null")
				+ " " + plain.GetConverter()!.GetType().Name + " " + (plain.GetDefaultProperty() == null) + " " + (plain.GetDefaultEvent() == null) + " " + (plain.GetEditor(typeof(object)) == null) + " " + (plain.GetPropertyOwner(null) == null));
			var passed = new Plain(record);
			Console.WriteLine("  " + Names(passed.GetProperties()) + " / " + passed.GetClassName() + " / " + passed.GetComponentName() + " / " + passed.GetConverter()!.GetType().Name + " / " + passed.GetAttributes().Count + " / " + (passed.GetPropertyOwner(null) == record));
			var named = new Named(record);
			Console.WriteLine("  " + Names(TypeDescriptor.GetProperties(named)) + " / " + TypeDescriptor.GetClassName(named) + " / " + TypeDescriptor.GetComponentName(named) + " / " + Names(named.GetProperties(null)));
		}

		private static void Bound()
		{
			Console.WriteLine("a list that is bound:");
			var table = new Table();
			IBindingList list = table;
			ITypedList typed = table;
			var heard = new List<string>();
			ListChangedEventHandler listener = (sender, e) => heard.Add(Show(e));
			list.ListChanged += listener;

			Console.WriteLine("  " + list.AllowNew + " " + list.AllowEdit + " " + list.AllowRemove + " " + list.SupportsChangeNotification + " " + list.SupportsSearching + " " + list.SupportsSorting + " " + list.IsSorted
				+ " " + (list.SortProperty == null) + " " + list.SortDirection + ", properties " + typed.GetItemProperties(null).Count + ", name " + typed.GetListName(null));

			var first = (Record)list.AddNew()!;
			table.Change(0, "name", "nut");
			table.Change(0, "size", 6);
			list.Add(new Record().Set("name", "bolt").Set("size", 12));
			list.Insert(1, new Record().Set("name", "washer").Set("size", 3));
			table.Change(2, "size", 10);
			table.Move(2, 0);
			foreach (string line in heard) Console.WriteLine("  " + line);
			heard.Clear();

			PropertyDescriptorCollection columns = typed.GetItemProperties(null);
			Console.WriteLine("  " + list.Count + " rows, columns " + Names(columns) + ", names " + Rows(table, "name") + ", list name " + typed.GetListName(new[] { columns["size"]! }));

			PropertyDescriptor size = columns["size"]!;
			list.AddIndex(size);
			Console.WriteLine("  found " + list.Find(size, 3) + " " + list.Find(size, 99) + " " + list.Find(columns["name"]!, "nut"));
			list.ApplySort(size, ListSortDirection.Ascending);
			Console.WriteLine("  sorted " + Rows(table, "size") + " " + list.IsSorted + " " + list.SortProperty!.Name + " " + list.SortDirection);
			list.ApplySort(columns["name"]!, ListSortDirection.Descending);
			Console.WriteLine("  sorted " + Rows(table, "name") + " " + list.SortProperty!.Name + " " + list.SortDirection);
			list.RemoveSort();
			list.RemoveIndex(size);
			list[0] = first;
			Console.WriteLine("  " + list.IsSorted + " " + list.Contains(first) + " " + list.IndexOf(first) + " " + ((IList)table).IsReadOnly);
			foreach (string line in heard) Console.WriteLine("  " + line);
			heard.Clear();

			try
			{
				list.RemoveAt(0);
			}
			catch (NotSupportedException)
			{
				Console.WriteLine("  rows cannot be removed");
			}
			list.ListChanged -= listener;
			list.Clear();
			Console.WriteLine("  " + list.Count + " rows, heard " + heard.Count + ", properties " + typed.GetItemProperties(null).Count);

			Console.WriteLine("the data of the event:");
			var field = new FieldDescriptor("field");
			Console.WriteLine("  " + Show(new ListChangedEventArgs(ListChangedType.ItemAdded, 4)));
			Console.WriteLine("  " + Show(new ListChangedEventArgs(ListChangedType.ItemMoved, 4, 2)));
			Console.WriteLine("  " + Show(new ListChangedEventArgs(ListChangedType.ItemChanged, 4, field)));
			Console.WriteLine("  " + Show(new ListChangedEventArgs(ListChangedType.ItemChanged, 4, (PropertyDescriptor?)null)));
			Console.WriteLine("  " + Show(new ListChangedEventArgs(ListChangedType.PropertyDescriptorDeleted, field)));
			Console.WriteLine("  " + Show(new ListChangedEventArgs(ListChangedType.PropertyDescriptorChanged, (PropertyDescriptor?)null)));
			Console.WriteLine("  " + (int)ListSortDirection.Ascending + " " + (int)ListSortDirection.Descending + " " + ListSortDirection.Descending);
		}

		public static void Main()
		{
			Described();
			Bound();
		}
	}
}
