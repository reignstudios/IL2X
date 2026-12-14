namespace System.ComponentModel
{
	/// <summary>Says whether a member is shown where the members of an object are listed for a user.</summary>
	[AttributeUsage(AttributeTargets.All)]
	public sealed class BrowsableAttribute : Attribute
	{
		public static readonly BrowsableAttribute Yes = new BrowsableAttribute(true);
		public static readonly BrowsableAttribute No = new BrowsableAttribute(false);
		public static readonly BrowsableAttribute Default = Yes;

		public BrowsableAttribute(bool browsable)
		{
			Browsable = browsable;
		}

		public bool Browsable { get; }

		public override bool Equals(object? obj) => obj is BrowsableAttribute other && other.Browsable == Browsable;

		public override int GetHashCode() => Browsable.GetHashCode();

		public override bool IsDefaultAttribute() => Equals(Default);
	}

	/// <summary>Says whether a property can only be read where the properties of an object are edited.</summary>
	[AttributeUsage(AttributeTargets.All)]
	public sealed class ReadOnlyAttribute : Attribute
	{
		public static readonly ReadOnlyAttribute Yes = new ReadOnlyAttribute(true);
		public static readonly ReadOnlyAttribute No = new ReadOnlyAttribute(false);
		public static readonly ReadOnlyAttribute Default = No;

		public ReadOnlyAttribute(bool isReadOnly)
		{
			IsReadOnly = isReadOnly;
		}

		public bool IsReadOnly { get; }

		public override bool Equals(object? value) => value is ReadOnlyAttribute other && other.IsReadOnly == IsReadOnly;

		public override int GetHashCode() => IsReadOnly.GetHashCode();

		public override bool IsDefaultAttribute() => IsReadOnly == Default.IsReadOnly;
	}

	/// <summary>Says whether a property can only be set while a program is designed.</summary>
	[AttributeUsage(AttributeTargets.All)]
	public sealed class DesignOnlyAttribute : Attribute
	{
		public static readonly DesignOnlyAttribute Yes = new DesignOnlyAttribute(true);
		public static readonly DesignOnlyAttribute No = new DesignOnlyAttribute(false);
		public static readonly DesignOnlyAttribute Default = No;

		public DesignOnlyAttribute(bool isDesignOnly)
		{
			IsDesignOnly = isDesignOnly;
		}

		public bool IsDesignOnly { get; }

		public override bool Equals(object? obj) => obj is DesignOnlyAttribute other && other.IsDesignOnly == IsDesignOnly;

		public override int GetHashCode() => IsDesignOnly.GetHashCode();

		public override bool IsDefaultAttribute() => IsDesignOnly == Default.IsDesignOnly;
	}

	/// <summary>Says whether the value of a property is translated with the program.</summary>
	[AttributeUsage(AttributeTargets.All)]
	public sealed class LocalizableAttribute : Attribute
	{
		public static readonly LocalizableAttribute Yes = new LocalizableAttribute(true);
		public static readonly LocalizableAttribute No = new LocalizableAttribute(false);
		public static readonly LocalizableAttribute Default = No;

		public LocalizableAttribute(bool isLocalizable)
		{
			IsLocalizable = isLocalizable;
		}

		public bool IsLocalizable { get; }

		public override bool Equals(object? obj) => obj is LocalizableAttribute other && other.IsLocalizable == IsLocalizable;

		public override int GetHashCode() => IsLocalizable.GetHashCode();

		public override bool IsDefaultAttribute() => IsLocalizable == Default.IsLocalizable;
	}

	/// <summary>The name a member is shown with.</summary>
	[AttributeUsage(AttributeTargets.Property | AttributeTargets.Event | AttributeTargets.Class | AttributeTargets.Method)]
	public class DisplayNameAttribute : Attribute
	{
		public static readonly DisplayNameAttribute Default = new DisplayNameAttribute();

		public DisplayNameAttribute() : this(string.Empty)
		{
		}

		public DisplayNameAttribute(string displayName)
		{
			DisplayNameValue = displayName;
		}

		public virtual string DisplayName => DisplayNameValue;

		protected string DisplayNameValue { get; set; }

		public override bool Equals(object? obj) => obj is DisplayNameAttribute other && other.DisplayName == DisplayName;

		public override int GetHashCode() => DisplayName != null ? DisplayName.GetHashCode() : 0;

		public override bool IsDefaultAttribute() => Equals(Default);
	}

	/// <summary>The text that explains a member.</summary>
	[AttributeUsage(AttributeTargets.All)]
	public class DescriptionAttribute : Attribute
	{
		public static readonly DescriptionAttribute Default = new DescriptionAttribute();

		public DescriptionAttribute() : this(string.Empty)
		{
		}

		public DescriptionAttribute(string description)
		{
			DescriptionValue = description;
		}

		public virtual string Description => DescriptionValue;

		protected string DescriptionValue { get; set; }

		public override bool Equals(object? obj) => obj is DescriptionAttribute other && other.Description == Description;

		public override int GetHashCode() => Description != null ? Description.GetHashCode() : 0;

		public override bool IsDefaultAttribute() => Equals(Default);
	}

	/// <summary>
	/// The group a member is listed in. The names of the built-in groups are the keys .NET translates:
	/// "Default" reads as "Misc", "DragDrop" as "Drag Drop", "WindowStyle" as "Window Style", "Config" as
	/// "Configurations"; any other name is used as it is.
	/// </summary>
	[AttributeUsage(AttributeTargets.All)]
	public class CategoryAttribute : Attribute
	{
		private static CategoryAttribute? s_action, s_appearance, s_asynchronous, s_behavior, s_data, s_default, s_design, s_dragDrop, s_focus, s_format, s_key, s_layout, s_mouse, s_windowStyle;

		private bool _localized;
		private string _categoryValue;

		public CategoryAttribute() : this("Default")
		{
		}

		public CategoryAttribute(string category)
		{
			_categoryValue = category;
		}

		public static CategoryAttribute Action => s_action ??= new CategoryAttribute("Action");
		public static CategoryAttribute Appearance => s_appearance ??= new CategoryAttribute("Appearance");
		public static CategoryAttribute Asynchronous => s_asynchronous ??= new CategoryAttribute("Asynchronous");
		public static CategoryAttribute Behavior => s_behavior ??= new CategoryAttribute("Behavior");
		public static CategoryAttribute Data => s_data ??= new CategoryAttribute("Data");
		public static CategoryAttribute Default => s_default ??= new CategoryAttribute();
		public static CategoryAttribute Design => s_design ??= new CategoryAttribute("Design");
		public static CategoryAttribute DragDrop => s_dragDrop ??= new CategoryAttribute("DragDrop");
		public static CategoryAttribute Focus => s_focus ??= new CategoryAttribute("Focus");
		public static CategoryAttribute Format => s_format ??= new CategoryAttribute("Format");
		public static CategoryAttribute Key => s_key ??= new CategoryAttribute("Key");
		public static CategoryAttribute Layout => s_layout ??= new CategoryAttribute("Layout");
		public static CategoryAttribute Mouse => s_mouse ??= new CategoryAttribute("Mouse");
		public static CategoryAttribute WindowStyle => s_windowStyle ??= new CategoryAttribute("WindowStyle");

		public string Category
		{
			get
			{
				if (!_localized)
				{
					string? localized = GetLocalizedString(_categoryValue);
					if (localized != null) _categoryValue = localized;
					_localized = true;
				}
				return _categoryValue;
			}
		}

		public override bool Equals(object? obj) => obj is CategoryAttribute other && other.Category == Category;

		public override int GetHashCode() => Category != null ? Category.GetHashCode() : 0;

		/// <summary>The name a built-in group is shown with, or null for a name that is used as it is.</summary>
		protected virtual string? GetLocalizedString(string value)
		{
			switch (value)
			{
				case "Action":
				case "Appearance":
				case "Asynchronous":
				case "Behavior":
				case "Data":
				case "DDE":
				case "Design":
				case "Focus":
				case "Font":
				case "Format":
				case "Key":
				case "Layout":
				case "List":
				case "Mouse":
				case "Position":
				case "Scale":
				case "Text":
					return value;
				case "Config": return "Configurations";
				case "Default": return "Misc";
				case "DragDrop": return "Drag Drop";
				case "WindowStyle": return "Window Style";
				default: return null;
			}
		}

		public override bool IsDefaultAttribute() => Category == Default.Category;
	}

	/// <summary>How much of a property is written when an object is saved as code.</summary>
	public enum DesignerSerializationVisibility
	{
		Hidden = 0,
		Visible = 1,
		Content = 2
	}

	[AttributeUsage(AttributeTargets.Method | AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Event)]
	public sealed class DesignerSerializationVisibilityAttribute : Attribute
	{
		public static readonly DesignerSerializationVisibilityAttribute Content = new DesignerSerializationVisibilityAttribute(DesignerSerializationVisibility.Content);
		public static readonly DesignerSerializationVisibilityAttribute Hidden = new DesignerSerializationVisibilityAttribute(DesignerSerializationVisibility.Hidden);
		public static readonly DesignerSerializationVisibilityAttribute Visible = new DesignerSerializationVisibilityAttribute(DesignerSerializationVisibility.Visible);
		public static readonly DesignerSerializationVisibilityAttribute Default = Visible;

		public DesignerSerializationVisibilityAttribute(DesignerSerializationVisibility visibility)
		{
			Visibility = visibility;
		}

		public DesignerSerializationVisibility Visibility { get; }

		public override bool Equals(object? obj) => obj is DesignerSerializationVisibilityAttribute other && other.Visibility == Visibility;

		public override int GetHashCode() => (int)Visibility;

		public override bool IsDefaultAttribute() => Equals(Default);
	}
}
