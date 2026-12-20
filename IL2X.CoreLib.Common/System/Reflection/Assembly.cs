using System.IO;
using IL2X;
using IL2X.Runtime;

namespace System.Reflection
{
	/// <summary>
	/// One of the assemblies the program was compiled from.
	///
	/// Deviations from .NET: a compiled program is one executable; its assemblies are not files and cannot be
	/// loaded, listed or inspected. What is left of an assembly is its name and its manifest resources:
	/// - <see cref="Location"/> is empty, like for an assembly that was loaded from memory in .NET.
	/// - <see cref="Load(string)"/> finds an assembly of the program by its name; nothing can be loaded that the
	///   program was not compiled from.
	/// - The attributes of an assembly are only kept for the assemblies the program was published with as
	///   reflectable (--reflect): see <see cref="GetCustomAttributes(bool)"/>.
	/// - <see cref="GetTypes"/> lists the types of an assembly, which keeps all of them in the program: see there.
	/// - Manifest resources are only part of a program that reads resources. Small ones are part of the
	///   executable; large ones are files the compiler writes into the directory "NAME.resources" next to the
	///   executable (NAME is the name of the program), which has to be shipped with it. The limit is an option
	///   of the emit target (C: CTargetDescription.MaxEmbeddedResourceSize, --embed-resources).
	/// </summary>
	public abstract class Assembly : ICustomAttributeProvider
	{
		internal Assembly() { }

		/// <summary>"Name, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null"</summary>
		public abstract string FullName { get; }

		public abstract AssemblyName GetName();

		/// <summary>Always empty: the assembly is not a file.</summary>
		public virtual string Location => string.Empty;

		public abstract Module ManifestModule { get; }

		/// <summary>The names of the manifest resources of the assembly.</summary>
		public abstract string[] GetManifestResourceNames();

		/// <summary>
		/// Opens a manifest resource for reading, or returns null when the assembly has no resource of that
		/// name. The name is case sensitive.
		/// </summary>
		public abstract Stream? GetManifestResourceStream(string name);

		/// <summary>The resource whose name is the namespace of the type, a dot and the given name.</summary>
		public virtual Stream? GetManifestResourceStream(Type type, string name)
		{
			if (type == null)
			{
				if (name == null) throw new ArgumentNullException("type");
				return GetManifestResourceStream(name);
			}

			string? prefix = type.Namespace;
			return GetManifestResourceStream(string.IsNullOrEmpty(prefix) ? name : prefix + "." + name);
		}

		/// <summary>
		/// The types the assembly defines, in the order of its metadata, nested types included.
		///
		/// A compiled program only contains the types it uses, so a call of this method changes what the
		/// program is made of: every type of the assembly gets a runtime description, also the ones nothing
		/// else uses. When the assembly is one the compiler knows where the method is called
		/// (Assembly.GetExecutingAssembly() or typeof(X).Assembly, used directly or kept in a local that is set
		/// once), only that assembly is kept like this; a call on any other assembly object keeps the types of
		/// every assembly of the program. Programs that never call the method carry none of it.
		///
		/// Deviations from .NET: generic type definitions (List&lt;&gt;) are not listed, because types without
		/// type arguments do not exist in a compiled program. What a listed type tells is what every
		/// <see cref="Type"/> tells; its static constructor can be run through <see cref="Type.TypeInitializer"/>.
		/// </summary>
		[RuntimeIntrinsic(RuntimeIntrinsics.AssemblyGetTypes)]
		public abstract Type[] GetTypes();

		/// <summary>
		/// The type of the assembly with the given name ("Namespace.Name", nested types as "Outer+Inner"), or
		/// null when there is none. The name is looked up when the program runs, among the types the program
		/// has a runtime description of: see <see cref="TypeNames"/> for what is found and how that differs
		/// from .NET.
		/// </summary>
		public virtual Type? GetType(string name) => GetType(name, false, false);

		/// <summary>Like <see cref="GetType(string)"/>; a type that is not found throws TypeLoadException.</summary>
		public virtual Type? GetType(string name, bool throwOnError) => GetType(name, throwOnError, false);

		public abstract Type? GetType(string name, bool throwOnError, bool ignoreCase);

		/// <summary>
		/// The attributes of the assembly, created anew with every call.
		///
		/// Deviations from .NET: custom attributes are not part of a compiled program. The attributes of an
		/// assembly are kept when the program was published with the assembly as reflectable (--reflect);
		/// for every other assembly this throws NotSupportedException. Left out are the attributes of the
		/// namespaces compilers use for themselves (System.Runtime.CompilerServices, System.Diagnostics, ...)
		/// and attributes of types the program cannot contain.
		/// </summary>
		public abstract object[] GetCustomAttributes(bool inherit);

		/// <summary>The attributes of the given type or of a type derived from it. Deviation from .NET: the array is an object[] for every attribute type.</summary>
		public virtual object[] GetCustomAttributes(Type attributeType, bool inherit)
		{
			if (attributeType == null) throw new ArgumentNullException("attributeType");

			object[] all = GetCustomAttributes(inherit);
			int count = 0;
			for (int i = 0; i != all.Length; ++i)
			{
				if (attributeType.IsInstanceOfType(all[i])) ++count;
			}
			if (count == all.Length) return all;

			var result = new object[count];
			count = 0;
			for (int i = 0; i != all.Length; ++i)
			{
				if (attributeType.IsInstanceOfType(all[i])) result[count++] = all[i];
			}
			return result;
		}

		public virtual bool IsDefined(Type attributeType, bool inherit) => GetCustomAttributes(attributeType, inherit).Length != 0;

		/// <summary>The assembly of the method that calls this; known to the compiler, nothing is looked up at run time.</summary>
		[RuntimeIntrinsic(RuntimeIntrinsics.AssemblyGetExecutingAssembly)]
		public static extern Assembly GetExecutingAssembly();

		/// <summary>
		/// The assembly with the given name: its simple name ("Name") or its display name ("Name, Version=...",
		/// of which only the simple name is compared, without regard to case).
		///
		/// Deviation from .NET: nothing is loaded. The assemblies that can be found are the ones the program was
		/// compiled from: the assembly of the program, everything it references directly or indirectly, and the
		/// assemblies that were named when it was published (--reflect, or a name the compiler reads where it is
		/// given to this method). Any other name throws FileNotFoundException, as a name without a file does in
		/// .NET; the message says that the assembly is not part of the program and how to add it.
		/// </summary>
		public static Assembly Load(string assemblyString)
		{
			if (assemblyString == null) throw new ArgumentNullException("assemblyString");
			if (assemblyString.Length == 0) throw new ArgumentException("String cannot have zero length.");
			return RuntimeAssembly.Find(new AssemblyName(assemblyString).Name, assemblyString);
		}

		public static Assembly Load(AssemblyName assemblyRef)
		{
			if (assemblyRef == null) throw new ArgumentNullException("assemblyRef");
			return RuntimeAssembly.Find(assemblyRef.Name, assemblyRef.FullName);
		}

		/// <summary>Like <see cref="Load(string)"/>, but null for an assembly that is not part of the program.</summary>
		[Obsolete("Assembly.LoadWithPartialName has been deprecated. Use Assembly.Load() instead.")]
		public static Assembly? LoadWithPartialName(string partialName)
		{
			if (partialName == null) throw new ArgumentNullException("partialName");
			int index = partialName.Length == 0 ? -1 : RuntimeAssembly.IndexOf(new AssemblyName(partialName).Name);
			return index < 0 ? null : RuntimeAssembly.Get(index);
		}

		/// <summary>The assembly with the entry point of the program.</summary>
		public static Assembly? GetEntryAssembly() => RuntimeAssembly.Get(AssemblyNative.Entry());

		public override string ToString() => FullName;

		/// <summary>There is one object per assembly, so assemblies are equal when they are the same object.</summary>
		public static bool operator ==(Assembly? left, Assembly? right) => ReferenceEquals(left, right);

		public static bool operator !=(Assembly? left, Assembly? right) => !ReferenceEquals(left, right);

		public override bool Equals(object? o) => ReferenceEquals(this, o);

		public override int GetHashCode() => base.GetHashCode();
	}

	/// <summary>The one implementation of <see cref="Assembly"/>: an entry of the assembly table of the program.</summary>
	internal sealed unsafe class RuntimeAssembly : Assembly
	{
		private static RuntimeAssembly?[]? s_assemblies;

		private readonly int _index;
		private RuntimeModule? _module;

		private RuntimeAssembly(int index)
		{
			_index = index;
		}

		/// <summary>The object of an assembly; there is one per assembly, so assemblies compare by reference.</summary>
		internal static Assembly Get(int index)
		{
			RuntimeAssembly?[]? assemblies = s_assemblies;
			if (assemblies == null)
			{
				// when two threads get here at once one array is lost, and with it at most a few objects that
				// were handed out; the next calls agree on the array that was stored last
				assemblies = new RuntimeAssembly?[AssemblyNative.Count()];
				s_assemblies = assemblies;
			}

			RuntimeAssembly? assembly = assemblies[index];
			if (assembly == null)
			{
				assembly = new RuntimeAssembly(index);
				assemblies[index] = assembly;
			}
			return assembly;
		}

		/// <summary>The assembly of the program with a simple name; throws like .NET does for an assembly that has no file.</summary>
		internal static Assembly Find(string? name, string displayName)
		{
			int index = IndexOf(name);
			if (index >= 0) return Get(index);

			string option = string.IsNullOrEmpty(name) ? "--reflect" : "--reflect " + name;
			throw new FileNotFoundException("Could not load file or assembly '" + displayName + "'. The assembly was not compiled into the program; it can be added with " + option + " when the program is published.", displayName);
		}

		/// <summary>The number of the assembly of the program with a simple name, compared without regard to case, or -1.</summary>
		internal static int IndexOf(string? name)
		{
			if (string.IsNullOrEmpty(name)) return -1;

			int count = AssemblyNative.Count();
			for (int i = 0; i != count; ++i)
			{
				if (string.Equals(String.CreateFromUtf8(AssemblyNative.Name(i)), name, StringComparison.OrdinalIgnoreCase)) return i;
			}
			return -1;
		}

		/// <summary>The number of the assembly in the assembly table of the program.</summary>
		internal int Index => _index;

		public override Type? GetType(string name, bool throwOnError, bool ignoreCase) => TypeNames.FindIn(_index, name, throwOnError, ignoreCase);

		public override string FullName => String.CreateFromUtf8(AssemblyNative.FullName(_index));

		public override AssemblyName GetName() => new AssemblyName(FullName);

		public override Module ManifestModule => _module ??= new RuntimeModule(this, String.CreateFromUtf8(AssemblyNative.ModuleName(_index)));

		public override object[] GetCustomAttributes(bool inherit)
		{
			string name = String.CreateFromUtf8(AssemblyNative.Name(_index));
			object[]? attributes = ReflectableAttributes(name);
			if (attributes == null)
			{
				throw new NotSupportedException("The attributes of assembly '" + name + "' are not part of the program. They are kept for an assembly the program is published with as reflectable (--reflect " + name + ").");
			}
			return attributes;
		}

		/// <summary>Replaced by the compiler with the code it generates for the reflectable assemblies of the program.</summary>
		[RuntimeIntrinsic(RuntimeIntrinsics.ReflectableAssemblyAttributes)]
		private static extern object[]? ReflectableAttributes(string name);

		/// <summary>
		/// Reached when the assembly is not known where GetTypes is called: a program that contains this method
		/// keeps the types of every assembly, so a call of it has to stay one.
		/// </summary>
		[System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
		public override Type[] GetTypes() => ListTypes();

		/// <summary>
		/// What GetTypes returns. The compiler calls this instead of GetTypes when it knows which assembly it
		/// is, and keeps the types of that assembly only; the name is relied on by the compiler.
		/// </summary>
		internal static Type[] ListTypes(Assembly assembly) => ((RuntimeAssembly)assembly).ListTypes();

		private Type[] ListTypes()
		{
			int count = AssemblyNative.TypeCount(_index);
			Type[] types = new Type[count];
			for (int i = 0; i != count; ++i) types[i] = RuntimeType.FromHandle(AssemblyNative.TypeAt(_index, i));
			return types;
		}

		public override string[] GetManifestResourceNames()
		{
			int count = AssemblyNative.ResourceCount(_index);
			string[] names = new string[count];
			for (int i = 0; i != count; ++i) names[i] = String.CreateFromUtf8(AssemblyNative.ResourceName(_index, i));
			return names;
		}

		public override Stream? GetManifestResourceStream(string name)
		{
			if (name == null) throw new ArgumentNullException("name");
			if (name.Length == 0) throw new ArgumentException("String cannot have zero length.", "name");

			int count = AssemblyNative.ResourceCount(_index);
			for (int i = 0; i != count; ++i)
			{
				if (String.CreateFromUtf8(AssemblyNative.ResourceName(_index, i)) != name) continue;

				byte* data = AssemblyNative.ResourceData(_index, i);
				if (data != null) return new UnmanagedMemoryStream(data, AssemblyNative.ResourceSize(_index, i));

				// a resource the compiler wrote next to the executable; '/' separates directories on every platform
				string file = String.CreateFromUtf8(AssemblyNative.ResourceFile(_index, i));
				string path = AppContext.BaseDirectory + file;
				if (!File.Exists(path))
				{
					throw new FileNotFoundException("The file of manifest resource '" + name + "' was not found. It has to be next to the executable: " + file, path);
				}
				return new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
			}
			return null;
		}
	}

	/// <summary>
	/// The name of an assembly.
	/// Deviation from .NET: only the simple name and the version are kept apart; culture and public key token
	/// are part of <see cref="FullName"/> as text.
	/// </summary>
	public sealed class AssemblyName
	{
		private string? _fullName;

		public AssemblyName() { }

		/// <summary>"Name" or "Name, Version=1.0.0.0, ..."</summary>
		public AssemblyName(string assemblyName)
		{
			if (assemblyName == null) throw new ArgumentNullException("assemblyName");

			int comma = assemblyName.IndexOf(',');
			Name = (comma < 0 ? assemblyName : assemblyName.Substring(0, comma)).Trim();
			if (comma < 0) return;

			_fullName = assemblyName;
			const string versionKey = "Version=";
			int start = assemblyName.IndexOf(versionKey, comma);
			if (start < 0) return;

			start += versionKey.Length;
			int end = assemblyName.IndexOf(',', start);
			if (Version.TryParse(assemblyName.Substring(start, (end < 0 ? assemblyName.Length : end) - start).Trim(), out Version? version)) Version = version;
		}

		public string? Name { get; set; }

		public Version? Version { get; set; }

		public string FullName
		{
			get
			{
				if (_fullName != null) return _fullName;
				if (Name == null) return string.Empty;
				return Version != null ? Name + ", Version=" + Version.ToString() : Name;
			}
		}

		public override string ToString() => FullName;
	}

	/// <summary>
	/// The file an assembly was compiled into. Deviation from .NET: only the name is kept; every assembly has
	/// one module.
	/// </summary>
	public abstract class Module
	{
		internal Module() { }

		public abstract Assembly Assembly { get; }

		/// <summary>The file name of the module, like "Program.dll".</summary>
		public abstract string Name { get; }

		public virtual string ScopeName => Name;

		public override string ToString() => ScopeName;
	}

	internal sealed class RuntimeModule : Module
	{
		private readonly Assembly _assembly;
		private readonly string _name;

		internal RuntimeModule(Assembly assembly, string name)
		{
			_assembly = assembly;
			_name = name;
		}

		public override Assembly Assembly => _assembly;
		public override string Name => _name;
	}
}
