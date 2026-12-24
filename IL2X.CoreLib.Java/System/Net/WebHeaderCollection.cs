using System.Collections.Specialized;
using System.Text;

namespace System.Net
{
	/// <summary>
	/// The headers of an HTTP request or response.
	///
	/// Deviations from .NET: no indexers and methods for the HttpRequestHeader and HttpResponseHeader
	/// enumerations, no restricted headers (every header can be set), GetValues does not split a value at
	/// its commas, and a value with a line break is refused (.NET takes one that goes on with a space or a
	/// tab, the folded lines of old HTTP).
	/// </summary>
	public class WebHeaderCollection : NameValueCollection
	{
		public WebHeaderCollection()
		{
		}

		/// <summary>Whether a text can be the name of a header: a token of visible ASCII characters without separators.</summary>
		internal static bool IsValidName(string? name)
		{
			if (string.IsNullOrEmpty(name)) return false;
			for (int i = 0; i != name!.Length; ++i)
			{
				char c = name[i];
				if (c <= ' ' || c >= (char)127) return false;
				switch (c)
				{
					case '(': case ')': case '<': case '>': case '@': case ',': case ';': case ':': case '\\':
					case '"': case '/': case '[': case ']': case '?': case '=': case '{': case '}':
						return false;
				}
			}
			return true;
		}

		private static string CheckName(string? name)
		{
			if (string.IsNullOrEmpty(name)) throw new ArgumentNullException("name");
			name = name!.Trim();
			if (!IsValidName(name)) throw new ArgumentException("Specified value has invalid HTTP Header characters.", "name");
			return name;
		}

		private static string CheckValue(string? value)
		{
			if (value == null) return string.Empty;
			value = value.Trim();
			for (int i = 0; i != value.Length; ++i)
			{
				// like .NET, which looks at the low byte of every character: U+2019 is refused for its 0x19
				char c = (char)(value[i] & 0xFF);
				if (c == '\r' || c == '\n' || c == (char)127 || (c < ' ' && c != '\t'))
				{
					throw new ArgumentException("Specified value has invalid Control characters.", "value");
				}
			}
			return value;
		}

		/// <summary>Adds a value to the ones a header has.</summary>
		public override void Add(string? name, string? value)
		{
			base.Add(CheckName(name), CheckValue(value));
		}

		/// <summary>Adds a header given as "name: value".</summary>
		public void Add(string header)
		{
			if (string.IsNullOrEmpty(header)) throw new ArgumentNullException("header");
			int colon = header.IndexOf(':');
			if (colon < 0) throw new ArgumentException("Specified value does not have a ':' separator.", "header");
			Add(header.Substring(0, colon), header.Substring(colon + 1));
		}

		/// <summary>Gives a header one value in place of the ones it has.</summary>
		public override void Set(string? name, string? value)
		{
			base.Set(CheckName(name), CheckValue(value));
		}

		/// <summary>Sets a header without looking at what it is: for what was received.</summary>
		internal void SetInternal(string name, string? value)
		{
			if (value == null) base.Remove(name);
			else base.Set(name, value);
		}

		internal void AddInternal(string name, string value)
		{
			base.Add(name, value);
		}

		public override void Remove(string? name)
		{
			if (string.IsNullOrEmpty(name)) throw new ArgumentNullException("name");
			base.Remove(name);
		}

		/// <summary>Whether a header can only be set through a property. Never, see the deviations of this class.</summary>
		public static bool IsRestricted(string headerName) => false;

		public static bool IsRestricted(string headerName, bool response) => false;

		/// <summary>The headers the way they are sent: a line for each, and an empty line.</summary>
		public override string ToString()
		{
			var text = new StringBuilder();
			for (int i = 0; i != Count; ++i)
			{
				text.Append(GetKey(i)).Append(": ").Append(Get(i)).Append("\r\n");
			}
			text.Append("\r\n");
			return text.ToString();
		}

		public byte[] ToByteArray() => Encoding.ASCII.GetBytes(ToString());
	}
}
