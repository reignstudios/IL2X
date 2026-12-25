using System;
using IL2X.Java.Util;

namespace IL2X.Runtime
{
	/// <summary>
	/// What the compiler wrote into the jar about the methods, the assemblies and the delegate types of the
	/// program: the text of the class <c>IL2X/Reflection</c> (JavaReflection of the emitter says what a line
	/// holds), read when the first of them is asked for. Only a program with code that reaches this class has
	/// the class in its jar.
	/// </summary>
	internal static class ReflectionTable
	{
		// the cells of the line of a method; cell 0 is the letter of the line
		internal const int MethodName = 1, MethodDeclaringType = 2, MethodReturnType = 3, MethodFlags = 4, MethodParameterTypes = 5,
			MethodParameterNames = 6, MethodParameterFlags = 7, MethodFunction = 8, MethodSlot = 9, MethodHas = 10;

		// the cells of the line of an assembly
		internal const int AssemblyName = 1, AssemblyFullName = 2, AssemblyModule = 3, AssemblyTypes = 4;

		private static bool s_loaded;
		private static string[][] s_methods = new string[0][];
		private static uint[] s_methodFlags = new uint[0];
		private static int[]?[] s_parameterTypes = new int[0][];
		private static int[][] s_genericMethods = new int[0][];
		private static string[][] s_assemblies = new string[0][];
		private static int[]?[] s_assemblyTypes = new int[0][];
		private static int s_entry;
		private static int[]?[] s_delegateTypes = new int[0][];
		private static HashMap? s_functions;
		private static HashMap? s_slots;

		[NativeExtern(NativeTarget.Java, "IL2X/Reflection.data()[Ljava/lang/String;")]
		private static extern string[] Data();

		private static void Load()
		{
			string[] lines = TableText.Split(string.Concat(Data()), '\n');
			int methods = 0, generics = 0, assemblies = 0;
			for (int i = 0; i != lines.Length; ++i)
			{
				string line = lines[i];
				if (line.Length == 0) continue;
				if (line[0] == 'M') ++methods;
				else if (line[0] == 'G') ++generics;
				else if (line[0] == 'A') ++assemblies;
			}

			var methodRows = new string[methods][];
			var flags = new uint[methods];
			var genericRows = new int[generics][];
			var assemblyRows = new string[assemblies][];
			var delegateTypes = new int[]?[RuntimeType.TypeCount];
			var functions = new HashMap();
			var slots = new HashMap();
			int entry = 0;
			methods = generics = assemblies = 0;
			for (int i = 0; i != lines.Length; ++i)
			{
				string line = lines[i];
				if (line.Length == 0) continue;
				string[] cells = TableText.Split(line, '\t');
				switch (line[0])
				{
					case 'M':
						if (cells[MethodFunction].Length != 0) functions.Put(cells[MethodFunction], methods);
						if (cells[MethodSlot].Length != 0) functions.Put(cells[MethodSlot], methods);
						flags[methods] = (uint)TableText.Long(cells[MethodFlags]);
						methodRows[methods++] = cells;
						break;
					case 'G':
					{
						// the generic method, the instantiation, the type arguments
						int[] arguments = TableText.Ints(cells[3]);
						int[] row = new int[arguments.Length + 2];
						row[0] = TableText.Int(cells[1]);
						row[1] = TableText.Int(cells[2]);
						for (int a = 0; a != arguments.Length; ++a) row[a + 2] = arguments[a];
						genericRows[generics++] = row;
						break;
					}
					case 'V':
						// the class that stands for a slot and the type of an object: the method the object has for the slot
						slots.Put(cells[1] + "," + cells[2], TableText.Int(cells[3]));
						break;
					case 'A':
						assemblyRows[assemblies++] = cells;
						break;
					case 'E':
						entry = TableText.Int(cells[1]);
						break;
					case 'D':
					{
						// what Invoke returns, then what it takes
						int[] parameters = TableText.Ints(cells[3]);
						int[] row = new int[parameters.Length + 1];
						row[0] = TableText.Int(cells[2]);
						for (int p = 0; p != parameters.Length; ++p) row[p + 1] = parameters[p];
						delegateTypes[TableText.Int(cells[1])] = row;
						break;
					}
				}
			}

			s_methods = methodRows;
			s_methodFlags = flags;
			s_parameterTypes = new int[methodRows.Length][];
			s_genericMethods = genericRows;
			s_assemblies = assemblyRows;
			s_assemblyTypes = new int[assemblyRows.Length][];
			s_entry = entry;
			s_delegateTypes = delegateTypes;
			s_functions = functions;
			s_slots = slots;
			s_loaded = true;
		}

		/// <summary>The cells of the line of each described method; the index of a method is its row.</summary>
		internal static string[][] Methods
		{
			get
			{
				if (!s_loaded) Load();
				return s_methods;
			}
		}

		internal static uint FlagsOf(int method)
		{
			if (!s_loaded) Load();
			return s_methodFlags[method];
		}

		internal static int[] ParameterTypesOf(int method)
		{
			if (!s_loaded) Load();
			int[]? types = s_parameterTypes[method];
			if (types == null)
			{
				types = TableText.Ints(s_methods[method][MethodParameterTypes]);
				s_parameterTypes[method] = types;
			}
			return types;
		}

		/// <summary>The instantiations of generic methods: the row of the generic method, the row of the instantiation, the type arguments.</summary>
		internal static int[][] GenericMethods
		{
			get
			{
				if (!s_loaded) Load();
				return s_genericMethods;
			}
		}

		internal static string[][] Assemblies
		{
			get
			{
				if (!s_loaded) Load();
				return s_assemblies;
			}
		}

		internal static int[] TypesOf(int assembly)
		{
			if (!s_loaded) Load();
			int[]? types = s_assemblyTypes[assembly];
			if (types == null)
			{
				types = TableText.Ints(s_assemblies[assembly][AssemblyTypes]);
				s_assemblyTypes[assembly] = types;
			}
			return types;
		}

		internal static int Entry
		{
			get
			{
				if (!s_loaded) Load();
				return s_entry;
			}
		}

		/// <summary>What the Invoke method of a delegate type returns, and then what it takes; null for a type that is no delegate type a delegate can be made of.</summary>
		internal static int[]? DelegateType(int type)
		{
			if (!s_loaded) Load();
			return type >= 0 && type < s_delegateTypes.Length ? s_delegateTypes[type] : null;
		}

		/// <summary>
		/// The row of the method a delegate calls whose function is the object of a class of the jar; -1 for
		/// a method that is not described. A class that stands for a slot (a virtual method, a method of an
		/// interface) calls what the type of the target has for the slot.
		/// </summary>
		internal static int MethodOfFunction(string className, int targetType)
		{
			if (!s_loaded) Load();
			object? row = targetType >= 0 ? s_slots!.Get(className + "," + targetType.ToString()) : null;
			row ??= s_functions!.Get(className);
			return row != null ? (int)row : -1;
		}
	}
}
