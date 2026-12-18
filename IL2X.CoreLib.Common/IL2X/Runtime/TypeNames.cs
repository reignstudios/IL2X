using System;
using System.IO;
using System.Reflection;
using System.Text;

namespace IL2X.Runtime
{
	/// <summary>
	/// Finds types by a name that is only known when the program runs: what Type.GetType and Assembly.GetType
	/// do with a name that is not a constant where they are called.
	///
	/// A compiled program only contains the types it uses. What is found is a type the program has a runtime
	/// description of: one it uses in a way that needs a description (it creates objects of it, names it in a
	/// typeof or a cast, ...) or one it was published with as reflectable (--reflect). Any other name is a
	/// type that does not exist, as a name without a type is in .NET.
	///
	/// Names are written like .NET writes them: "Namespace.Name", nested types as "Outer+Inner", arrays with
	/// "[]" or "[,]" behind the element type, instantiations of generic types with their type arguments in
	/// brackets ("List`1[System.Int32]" or "List`1[[System.Int32, System.Private.CoreLib]]"), and the name of
	/// the assembly behind a comma.
	///
	/// Deviations from .NET:
	/// - An assembly that is named with a type argument has to be one of the program, but the type argument is
	///   not looked for in it: type arguments are compared by their names alone, whatever assembly defines them.
	/// - The names of the assemblies of the .NET base class library all mean the core library.
	/// - Without regard to case, only the letters A to Z are compared that way.
	/// - Pointers and by-reference types have no descriptions and are never found.
	/// </summary>
	internal static unsafe class TypeNames
	{
		/// <summary>
		/// The type of a name that may end with the name of an assembly. Without one, the type is looked for
		/// in the assembly of the caller and then in the core library, like in .NET; when the caller is not
		/// known (the method was called through a delegate), in every assembly.
		/// </summary>
		internal static Type? Find(string typeName, bool throwOnError, bool ignoreCase, Assembly? caller)
		{
			if (typeName == null) throw new ArgumentNullException("typeName");
			if (typeName.Length == 0)
			{
				if (throwOnError) throw NotFound(typeName, null);
				return null;
			}

			string? missingAssembly = null;
			if (!TryRead(typeName, out string name, out string? assemblyName, ref missingAssembly))
			{
				if (!throwOnError) return null;
				if (missingAssembly != null) throw MissingAssembly(missingAssembly);
				throw new ArgumentException("The type name '" + typeName + "' is not valid.", "typeName");
			}

			void* handle;
			if (assemblyName != null)
			{
				int assembly = AssemblyIndex(assemblyName);
				if (assembly < 0)
				{
					if (!throwOnError) return null;
					throw MissingAssembly(assemblyName);
				}
				handle = Lookup(name, assembly, ignoreCase);
			}
			else if (caller is RuntimeAssembly calling)
			{
				handle = Lookup(name, calling.Index, ignoreCase);
				if (handle == null && calling.Index != 0) handle = Lookup(name, 0, ignoreCase);
			}
			else
			{
				handle = Lookup(name, -1, ignoreCase);
			}

			if (handle != null) return RuntimeType.FromHandle(handle);
			if (throwOnError) throw NotFound(name, assemblyName);
			return null;
		}

		/// <summary>The type of a name among the types an assembly defined.</summary>
		internal static Type? FindIn(int assembly, string name, bool throwOnError, bool ignoreCase)
		{
			if (name == null) throw new ArgumentNullException("name");
			if (name.Length == 0) throw new ArgumentException("The value cannot be an empty string.", "name");

			string? missingAssembly = null;
			if (!TryRead(name, out string typeName, out string? assemblyName, ref missingAssembly))
			{
				if (!throwOnError) return null;
				if (missingAssembly != null) throw MissingAssembly(missingAssembly);
				throw new ArgumentException("The type name '" + name + "' is not valid.", "name");
			}
			if (assemblyName != null)
			{
				if (!throwOnError) return null;
				throw new ArgumentException("Type names passed to Assembly.GetType() must not specify an assembly.", "name");
			}

			void* handle = Lookup(typeName, assembly, ignoreCase);
			if (handle != null) return RuntimeType.FromHandle(handle);
			if (throwOnError) throw NotFound(typeName, String.CreateFromUtf8(AssemblyNative.Name(assembly)));
			return null;
		}

		private static TypeLoadException NotFound(string name, string? assemblyName)
		{
			string from = assemblyName != null ? " from assembly '" + assemblyName + "'" : "";
			return new TypeLoadException("Could not load type '" + name + "'" + from + ". The program has no runtime description of a type with that name: it only contains the types it uses. Publishing the program with the type as reflectable keeps it (--reflect \"" + name + "\").", name);
		}

		private static FileNotFoundException MissingAssembly(string assemblyName)
		{
			return new FileNotFoundException("Could not load file or assembly '" + assemblyName + "'. The assembly was not compiled into the program; it can be added with --reflect " + assemblyName + " when the program is published.", assemblyName);
		}

		/// <summary>The index of the assembly with a simple name, or -1. The names of the .NET base class library mean the core library, as they do where the compiler reads a name.</summary>
		private static int AssemblyIndex(string name)
		{
			int index = RuntimeAssembly.IndexOf(name);
			if (index >= 0) return index;

			if (name.StartsWith("System.", StringComparison.OrdinalIgnoreCase)
				|| string.Equals(name, "System", StringComparison.OrdinalIgnoreCase)
				|| string.Equals(name, "mscorlib", StringComparison.OrdinalIgnoreCase)
				|| string.Equals(name, "netstandard", StringComparison.OrdinalIgnoreCase)
				|| string.Equals(name, "Microsoft.Win32.Primitives", StringComparison.OrdinalIgnoreCase))
			{
				return 0;
			}
			return -1;
		}

		private static void* Lookup(string name, int assembly, bool ignoreCase)
		{
			fixed (char* chars = name)
			{
				var bytes = new byte[Utf8.ByteCount(chars, name.Length) + 1];
				int index = 0;
				int offset = 0;
				while (index != name.Length) offset += Utf8.Encode(chars, name.Length, ref index, bytes, offset);
				fixed (byte* start = bytes)
				{
					return TypeNameNative.Find(start, assembly, ignoreCase);
				}
			}
		}

		/// <summary>
		/// Reads a type name into the spelling the descriptions of types have (what Type.FullName returns: type
		/// arguments without their assemblies) and the simple name of the assembly behind it, if any. False
		/// for text that is not a type name, and for one with a type argument of an assembly that is not part
		/// of the program, which is then told.
		/// </summary>
		private static bool TryRead(string text, out string name, out string? assemblyName, ref string? missingAssembly)
		{
			var result = new StringBuilder(text.Length);
			int position = 0;
			name = "";
			assemblyName = null;
			if (!ReadType(text, ref position, result, ref missingAssembly)) return false;

			if (position != text.Length)
			{
				if (text[position] != ',') return false;
				assemblyName = SimpleName(text, position + 1, text.Length);
				if (assemblyName.Length == 0) return false;
			}
			name = result.ToString();
			return name.Length != 0;
		}

		/// <summary>The simple name of an assembly at the start of a display name ("Name, Version=...").</summary>
		private static string SimpleName(string text, int start, int end)
		{
			int comma = text.IndexOf(',', start, end - start);
			return text.Substring(start, (comma < 0 ? end : comma) - start).Trim();
		}

		/// <summary>
		/// Reads a type up to the ',' or ']' behind it, or to the end: its name, the type arguments of a generic
		/// type and what is made of it (arrays).
		/// </summary>
		private static bool ReadType(string text, ref int position, StringBuilder name, ref string? missingAssembly)
		{
			while (position != text.Length && text[position] == ' ') ++position;

			int start = name.Length;
			while (position != text.Length)
			{
				char c = text[position];
				if (c == '[' || c == ']' || c == ',') break;
				name.Append(c);
				++position;
				if (c == '\\' && position != text.Length) name.Append(text[position++]);
			}
			if (name.Length == start) return false;

			// "[" starts the type arguments unless what follows makes it an array: "[]", "[,]", "[*]"
			if (position + 1 < text.Length && text[position] == '[' && text[position + 1] != ']' && text[position + 1] != ',' && text[position + 1] != '*')
			{
				++position;
				name.Append('[');
				while (true)
				{
					while (position != text.Length && text[position] == ' ') ++position;
					if (position == text.Length) return false;

					if (text[position] == '[')
					{
						// a type argument with its assembly: "[Name, Assembly]"
						++position;
						if (!ReadType(text, ref position, name, ref missingAssembly)) return false;
						int assemblyStart = position;
						while (position != text.Length && text[position] != ']') ++position;
						if (position == text.Length) return false;
						if (assemblyStart != position)
						{
							if (text[assemblyStart] != ',') return false;
							string argumentAssembly = SimpleName(text, assemblyStart + 1, position);
							if (AssemblyIndex(argumentAssembly) < 0)
							{
								missingAssembly = argumentAssembly;
								return false;
							}
						}
						++position;
					}
					else if (!ReadType(text, ref position, name, ref missingAssembly))
					{
						return false;
					}

					while (position != text.Length && text[position] == ' ') ++position;
					if (position == text.Length) return false;
					char next = text[position++];
					if (next == ']') break;
					if (next != ',') return false;
					name.Append(',');
				}
				name.Append(']');
			}

			// arrays, in the order they are written; "&" and "*" behind a type are part of a name nothing has
			while (position != text.Length && (text[position] == '[' || text[position] == '&' || text[position] == '*'))
			{
				if (text[position] != '[')
				{
					name.Append(text[position++]);
					continue;
				}

				name.Append('[');
				++position;
				while (position != text.Length && text[position] != ']')
				{
					char c = text[position++];
					if (c == ',' || c == '*') name.Append(c);
					else if (c != ' ') return false;
				}
				if (position == text.Length) return false;
				++position;
				name.Append(']');
			}

			return true;
		}
	}
}
