using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace IL2X.Runtime
{
	/// <summary>
	/// The target of a delegate that calls a native function (Marshal.GetDelegateForFunctionPointer): the compiler
	/// binds the delegate to a generated method that converts the arguments and calls <see cref="Pointer"/>.
	/// </summary>
	internal sealed class NativeFunction
	{
		internal readonly IntPtr Pointer;

		internal NativeFunction(IntPtr pointer)
		{
			Pointer = pointer;
		}
	}

	/// <summary>
	/// What the function native code calls keeps on its stack for the time of the call: room for the
	/// il2x_callback_frame of the runtime (il2x_runtime.h), which checks that it fits. Nothing reads the fields.
	/// </summary>
	internal struct CallbackFrame
	{
#pragma warning disable CS0169, IDE0051 // the fields are only there for their size
		private nint _word0, _word1, _word2, _word3;
#pragma warning restore CS0169, IDE0051
	}

	/// <summary>
	/// The two calls the compiler puts into every function that native code calls (the entry points of
	/// delegates that were turned into function pointers, and of [UnmanagedCallersOnly] methods), around the
	/// call of the method that does the work. A class of its own with no static fields: calling it must not
	/// run a static constructor, because before <see cref="Enter"/> the thread is not one that runs compiled
	/// code as far as the collector knows.
	/// </summary>
	internal static unsafe class CallbackTransition
	{
		/// <summary>
		/// From here on the thread runs compiled code, and an exception that nothing catches before
		/// <see cref="Leave"/> ends the program. <paramref name="frame"/> is the address of a
		/// <see cref="CallbackFrame"/> of the caller.
		/// </summary>
		[NativeExtern(NativeTarget.C, "il2x_callback_enter", Header = "il2x_runtime.h")]
		internal static extern void Enter(void* frame);

		/// <summary>Undoes <see cref="Enter"/>.</summary>
		[NativeExtern(NativeTarget.C, "il2x_callback_leave", Header = "il2x_runtime.h")]
		internal static extern void Leave(void* frame);
	}

	/// <summary>
	/// What the code the compiler generates for calls between managed and native code is made of.
	///
	/// IL2X has no marshalling engine that works from metadata at run time. For every P/Invoke method, every
	/// delegate type that is turned into a function pointer and every delegate type a function pointer is
	/// turned into, the compiler writes a method (as IL, before any emitter runs) that converts the arguments
	/// one by one and calls the function through its address. Those methods call the helpers of this class;
	/// the compiler finds them by name (IL2X.Core/Interop/InteropStubGenerator.cs).
	///
	/// Deviations from .NET that concern all of it:
	/// - "ANSI" text is UTF-8 on every platform, Windows included (.NET uses the ANSI code page there).
	/// - CharSet.Auto and UnmanagedType.LPTStr are UTF-16 on every platform (.NET: UTF-8 outside of Windows).
	/// - Objects are never moved by the garbage collectors of IL2X, so nothing is pinned: arrays, strings
	///   (UTF-16) and by-ref arguments of types that need no conversion are passed as the address of the data.
	/// - A function pointer made from a delegate stays valid for the rest of the program and keeps the delegate
	///   alive (.NET: as long as the delegate is alive). There is a fixed number of them per delegate type, see
	///   <see cref="RegisterCallback"/>.
	/// </summary>
	internal static unsafe class InteropMarshal
	{
		// ---- flags of LoadFunction (InteropStubGenerator.cs uses the same values) ----

		/// <summary>The function has exactly the name given (DllImport.ExactSpelling).</summary>
		internal const int ExactSpelling = 1;

		/// <summary>The function takes UTF-16 text: on Windows the name with the suffix 'W' is tried first, otherwise the suffix 'A' last.</summary>
		internal const int UnicodeNames = 2;

		private static readonly object s_lock = new object();
		private static Dictionary<string, IntPtr>? s_libraries;

		[NativeExtern(NativeTarget.C, "il2x_interop_library_open", Header = "il2x_interop.h")]
		private static extern void* LibraryOpen(char* name, byte* utf8Name);

		[NativeExtern(NativeTarget.C, "il2x_interop_library_self", Header = "il2x_interop.h")]
		private static extern void* LibrarySelf();

		[NativeExtern(NativeTarget.C, "il2x_interop_library_close", Header = "il2x_interop.h")]
		private static extern void LibraryClose(void* library);

		[NativeExtern(NativeTarget.C, "il2x_interop_library_symbol", Header = "il2x_interop.h")]
		private static extern IntPtr LibrarySymbol(void* library, byte* name);

		[NativeExtern(NativeTarget.C, "il2x_interop_get_last_error", Header = "il2x_interop.h")]
		internal static extern int GetLastSystemError();

		[NativeExtern(NativeTarget.C, "il2x_interop_set_last_error", Header = "il2x_interop.h")]
		internal static extern void SetLastSystemError(int error);

		// ---- libraries and functions ----

		/// <summary>
		/// The address of a function of a shared library; the library is loaded when it is used for the first
		/// time and stays loaded. Throws DllNotFoundException or EntryPointNotFoundException like .NET.
		/// </summary>
		internal static IntPtr LoadFunction(string library, string entryPoint, int flags)
		{
			IntPtr handle = LoadLibrary(library);
			IntPtr function = FindFunction(handle, entryPoint, flags);
			if (function == 0)
			{
				throw new EntryPointNotFoundException("Unable to find an entry point named '" + entryPoint + "' in shared library '" + library + "'.");
			}
			return function;
		}

		/// <summary>Asks the resolvers of NativeLibrary.SetDllImportResolver for a library; null until one is set.</summary>
		internal static Func<string, IntPtr>? s_resolveLibrary;

		/// <summary>The handle of a library P/Invoke methods name; loaded once per name.</summary>
		internal static IntPtr LoadLibrary(string name)
		{
			lock (s_lock)
			{
				s_libraries ??= new Dictionary<string, IntPtr>();
				if (s_libraries.TryGetValue(name, out IntPtr handle)) return handle;

				// the resolvers of NativeLibrary.SetDllImportResolver come first, in a program that set one
				Func<string, IntPtr>? resolve = s_resolveLibrary;
				if (resolve != null) handle = resolve(name);
				if (handle == 0) handle = OpenLibrary(name);
				if (handle == 0)
				{
					throw new DllNotFoundException("Unable to load shared library '" + name + "' or one of its dependencies.");
				}
				s_libraries.Add(name, handle);
				return handle;
			}
		}

		/// <summary>
		/// Loads a library by the name a program gives it, which usually is not the name of the file: like .NET,
		/// the name is tried as it is and with the prefix and the extension shared libraries have on the
		/// platform, next to the executable first. Returns 0 when nothing can be loaded.
		/// </summary>
		internal static IntPtr OpenLibrary(string name)
		{
			if (name.Length == 0) return 0;
			if (name == "__Internal") return (IntPtr)LibrarySelf();

			int platform = InteropNative.OSPlatform();
			if (platform == OSInfoPlatform.Windows)
			{
				// the system looks next to the executable first on its own and appends ".dll" to names without a dot
				IntPtr handle = OpenExact(name);
				if (handle == 0 && !EndsWithIgnoreCase(name, ".dll") && !EndsWithIgnoreCase(name, ".exe")) handle = OpenExact(name + ".dll");
				return handle;
			}

			string extension = platform == OSInfoPlatform.OSX || platform == OSInfoPlatform.IOS ? ".dylib" : ".so";
			if (name.IndexOf('/') >= 0)
			{
				IntPtr handle = OpenExact(name);
				return handle != 0 ? handle : OpenExact(name + extension);
			}

			// "name.so", "libname.so", "name", "libname"; a name that has the extension already is not given another one
			bool hasExtension = name.EndsWith(extension, StringComparison.Ordinal) || name.IndexOf(".so.", StringComparison.Ordinal) >= 0;
			IntPtr library = 0;
			if (!hasExtension)
			{
				library = OpenNextToExecutable(name + extension);
				if (library == 0) library = OpenNextToExecutable("lib" + name + extension);
			}
			if (library == 0) library = OpenNextToExecutable(name);
			if (library == 0) library = OpenNextToExecutable("lib" + name);

			// The C library is part of every program, but its file has a version in its name ("libc.so.6") that
			// programs do not know: its functions are found through the program itself.
			if (library == 0 && (name == "libc" || name == "c" || name == "libm" || name == "m" || name == "libdl" || name == "dl"
				|| name == "libpthread" || name == "pthread"))
			{
				library = (IntPtr)LibrarySelf();
			}
			return library;
		}

		/// <summary>Tries the directory of the executable, then the places the system searches.</summary>
		private static IntPtr OpenNextToExecutable(string fileName)
		{
			string directory = AppContext.BaseDirectory;
			IntPtr handle = directory.Length != 0 ? OpenExact(directory + fileName) : 0;
			return handle != 0 ? handle : OpenExact(fileName);
		}

		private static bool EndsWithIgnoreCase(string text, string end)
		{
			if (text.Length < end.Length) return false;
			for (int i = 0; i != end.Length; ++i)
			{
				char a = text[text.Length - end.Length + i];
				char b = end[i];
				if (a >= 'A' && a <= 'Z') a = (char)(a + ('a' - 'A'));
				if (a != b) return false;
			}
			return true;
		}

		private static IntPtr OpenExact(string name)
		{
			byte* utf8 = StringToUtf8(name);
			IntPtr handle;
			fixed (char* chars = &name.GetRawStringData())
			{
				handle = (IntPtr)LibraryOpen(chars, utf8);
			}
			InteropNative.Free(utf8);
			return handle;
		}

		internal static void CloseLibrary(IntPtr handle) => LibraryClose((void*)handle);

		/// <summary>The address of something a library exports under exactly this name, or 0.</summary>
		internal static IntPtr FindSymbol(IntPtr library, string name)
		{
			byte* utf8 = StringToUtf8(name);
			IntPtr address = LibrarySymbol((void*)library, utf8);
			InteropNative.Free(utf8);
			return address;
		}

		/// <summary>
		/// Finds a function the way P/Invoke does: on Windows, functions that take text exist in two variants
		/// with the suffix 'A' or 'W', and a P/Invoke method may name them without it.
		/// </summary>
		internal static IntPtr FindFunction(IntPtr library, string entryPoint, int flags)
		{
			bool probe = (flags & ExactSpelling) == 0 && InteropNative.OSPlatform() == OSInfoPlatform.Windows;
			bool unicode = (flags & UnicodeNames) != 0;

			IntPtr function;
			if (probe && unicode)
			{
				function = FindSymbol(library, entryPoint + "W");
				if (function != 0) return function;
			}

			function = FindSymbol(library, entryPoint);
			if (function == 0 && probe && !unicode) function = FindSymbol(library, entryPoint + "A");
			return function;
		}

		// ---- the error of the last call (DllImport.SetLastError) ----

		internal static void ClearLastError() => SetLastSystemError(0);

		internal static void SaveLastError() => Marshal.SetLastPInvokeError(GetLastSystemError());

		// ---- text ----

		/// <summary>The characters of a string, which are followed by a terminating zero; null for null.</summary>
		internal static char* StringPointer(string? value)
		{
			if (value == null) return null;
			fixed (char* chars = &value.GetRawStringData())
			{
				return chars;
			}
		}

		// Two kinds of native copies, like in .NET:
		// - A copy that only lives for the time of a call (a string argument) is on the C heap. Native code
		//   reads it and must not keep or release it.
		// - A copy native code may keep, replace or release (the text of a structure), and text native code
		//   allocates for managed code to release (a string as the result), is CoTaskMem memory: on Windows
		//   CoTaskMemAlloc and CoTaskMemFree, see Marshal.

		/// <summary>A zero terminated UTF-8 copy on the C heap for the time of a call (release with <see cref="Free"/>); null for null.</summary>
		internal static byte* StringToUtf8(string? value) => (byte*)Marshal.StringToUtf8(value, Marshal.CHeap);

		internal static void Free(void* block) => InteropNative.Free(block);

		/// <summary>A zero terminated UTF-8 copy in CoTaskMem memory (release with <see cref="FreeTask"/>); null for null.</summary>
		internal static byte* StringToTaskUtf8(string? value) => (byte*)Marshal.StringToUtf8(value, Marshal.CoTaskMem);

		/// <summary>A zero terminated UTF-16 copy in CoTaskMem memory (release with <see cref="FreeTask"/>); null for null.</summary>
		internal static char* StringToTaskUtf16(string? value) => (char*)Marshal.StringToUtf16(value, Marshal.CoTaskMem);

		internal static void FreeTask(void* block) => InteropNative.TaskFree(block);

		internal static string? Utf16ToString(char* text) => Marshal.PtrToStringUni((IntPtr)text);

		internal static string? Utf8ToString(byte* text) => Marshal.PtrToStringUTF8((IntPtr)text);

		/// <summary>
		/// A string a native function returns: copied, and then released like .NET does, since the function
		/// allocated it for its caller (with CoTaskMemAlloc on Windows, with malloc everywhere else).
		/// </summary>
		internal static string? Utf16ResultToString(char* text)
		{
			string? result = Marshal.PtrToStringUni((IntPtr)text);
			InteropNative.TaskFree(text);
			return result;
		}

		internal static string? Utf8ResultToString(byte* text)
		{
			string? result = Marshal.PtrToStringUTF8((IntPtr)text);
			InteropNative.TaskFree(text);
			return result;
		}

		/// <summary>Text embedded in a structure (UnmanagedType.ByValTStr): cut to fit and always zero terminated.</summary>
		internal static void StringToFixedUtf16(string? value, char* buffer, int capacity)
		{
			int length = value == null ? 0 : Math.Min(value.Length, capacity - 1);
			for (int i = 0; i < length; ++i) buffer[i] = value![i];
			for (int i = Math.Max(length, 0); i < capacity; ++i) buffer[i] = '\0';
		}

		/// <summary>
		/// Copies an array into a structure that embeds it (UnmanagedType.ByValArray): the first elements of a
		/// longer array, zeros for no array. Like .NET, an array that is shorter than the layout says is refused.
		/// </summary>
		internal static void ArrayToFixed(Array? array, void* buffer, int count, int elementSize)
		{
			nuint size = (nuint)count * (nuint)elementSize;
			if (array == null)
			{
				System.Runtime.CompilerServices.Unsafe.InitBlockUnaligned(buffer, 0, (uint)size);
				return;
			}
			if (array.Length < count)
			{
				throw new ArgumentException("Type could not be marshaled because the length of an embedded array instance does not match the declared length in the layout.");
			}
			fixed (byte* source = &MemoryMarshal.GetArrayDataReference(array))
			{
				System.Runtime.CompilerServices.Unsafe.CopyBlockUnaligned(buffer, source, (uint)size);
			}
		}

		/// <summary>Copies the elements a structure embeds into an array of as many elements.</summary>
		internal static void FixedToArray(Array array, void* buffer, int count, int elementSize)
		{
			fixed (byte* destination = &MemoryMarshal.GetArrayDataReference(array))
			{
				System.Runtime.CompilerServices.Unsafe.CopyBlockUnaligned(destination, buffer, (uint)((nuint)count * (nuint)elementSize));
			}
		}

		internal static string FixedUtf16ToString(char* buffer, int capacity)
		{
			int length = 0;
			while (length < capacity && buffer[length] != '\0') ++length;
			return length == 0 ? string.Empty : new string(buffer, 0, length);
		}

		internal static void StringToFixedUtf8(string? value, byte* buffer, int capacity)
		{
			int length = 0;
			if (value != null && value.Length != 0 && capacity > 1)
			{
				byte* utf8 = StringToUtf8(value);
				while (length < capacity - 1 && utf8[length] != 0) ++length;

				// not in the middle of a character
				if (utf8[length] != 0)
				{
					while (length > 0 && (utf8[length] & 0xC0) == 0x80) --length;
				}
				for (int i = 0; i < length; ++i) buffer[i] = utf8[i];
				InteropNative.Free(utf8);
			}
			for (int i = length; i < capacity; ++i) buffer[i] = 0;
		}

		internal static string FixedUtf8ToString(byte* buffer, int capacity)
		{
			int length = 0;
			while (length < capacity && buffer[length] != 0) ++length;
			return length == 0 ? string.Empty : Encoding.UTF8.GetString(buffer, length);
		}

		/// <summary>
		/// A buffer for a native function to write text to, with room for as many characters as the builder
		/// has capacity for and a terminating zero; it starts with the text of the builder. Null for null.
		/// </summary>
		internal static void* StringBuilderToNative(StringBuilder? builder, bool utf16)
		{
			if (builder == null) return null;

			int capacity = builder.Capacity;
			string text = builder.ToString();
			if (utf16)
			{
				char* chars = (char*)InteropNative.AllocZeroed((nuint)capacity + 2, sizeof(char));
				if (chars == null) ThrowHelper.ThrowOutOfMemory();
				for (int i = 0; i < text.Length && i < capacity; ++i) chars[i] = text[i];
				return chars;
			}

			// room for the longest encoding of every character
			byte* bytes = (byte*)InteropNative.AllocZeroed((nuint)capacity * 3 + 4, 1);
			if (bytes == null) ThrowHelper.ThrowOutOfMemory();
			if (text.Length != 0)
			{
				fixed (char* chars = &text.GetRawStringData())
				{
					Encoding.UTF8.GetBytes(chars, text.Length, bytes, capacity * 3 + 3);
				}
			}
			return bytes;
		}

		/// <summary>Replaces the text of the builder with the zero terminated text in the buffer and releases the buffer.</summary>
		internal static void StringBuilderFromNative(StringBuilder? builder, void* buffer, bool utf16)
		{
			if (builder == null || buffer == null) return;

			string? text = utf16 ? Utf16ToString((char*)buffer) : Utf8ToString((byte*)buffer);
			builder.Clear();
			builder.Append(text);
			InteropNative.Free(buffer);
		}

		// ---- arrays and handles ----

		/// <summary>The address of the first element; null for null.</summary>
		internal static void* ArrayPointer(Array? array) => array == null ? null : InteropNative.ArrayData(array);

		// Arrays whose elements are not the same in native code (bool, ANSI characters, text): native code gets
		// a copy on the C heap for the time of the call. Like .NET: the copy is copied back only for [Out],
		// with [Out] alone it starts as zeros, no array is no address and an empty array is still an address.
		// The texts of an array of text are CoTaskMem memory, so native code may release one and store another.
		//
		// Deviation from .NET: an ANSI character is the low byte of the char (.NET: the ANSI code page).

		private static void* AllocElements(int length, int elementSize)
		{
			void* elements = InteropNative.AllocZeroed((nuint)(length == 0 ? 1 : length), (nuint)elementSize);
			if (elements == null) ThrowHelper.ThrowOutOfMemory();
			return elements;
		}

		/// <summary>A bool[] as an array of BOOL (4 bytes each) or VARIANT_BOOL (2 bytes each, true is -1); release with <see cref="Free"/>.</summary>
		internal static void* BoolArrayToNative(bool[]? array, int elementSize, bool copyIn)
		{
			if (array == null) return null;

			void* elements = AllocElements(array.Length, elementSize);
			if (copyIn)
			{
				if (elementSize == 4)
				{
					for (int i = 0; i < array.Length; ++i) ((int*)elements)[i] = array[i] ? 1 : 0;
				}
				else
				{
					for (int i = 0; i < array.Length; ++i) ((short*)elements)[i] = (short)(array[i] ? -1 : 0);
				}
			}
			return elements;
		}

		internal static void BoolArrayFromNative(bool[]? array, void* elements, int elementSize)
		{
			if (array == null) return;

			if (elementSize == 4)
			{
				for (int i = 0; i < array.Length; ++i) array[i] = ((int*)elements)[i] != 0;
			}
			else
			{
				for (int i = 0; i < array.Length; ++i) array[i] = ((short*)elements)[i] != 0;
			}
		}

		/// <summary>A char[] as an array of ANSI characters (1 byte each); release with <see cref="Free"/>.</summary>
		internal static void* CharArrayToNative(char[]? array, bool copyIn)
		{
			if (array == null) return null;

			byte* elements = (byte*)AllocElements(array.Length, 1);
			if (copyIn)
			{
				for (int i = 0; i < array.Length; ++i) elements[i] = (byte)array[i];
			}
			return elements;
		}

		internal static void CharArrayFromNative(char[]? array, void* elements)
		{
			if (array == null) return;
			for (int i = 0; i < array.Length; ++i) array[i] = (char)((byte*)elements)[i];
		}

		/// <summary>A string[] as an array of addresses of zero terminated text; release with <see cref="StringArrayFree"/>.</summary>
		internal static void* StringArrayToNative(string?[]? array, bool utf16, bool copyIn)
		{
			if (array == null) return null;

			void** elements = (void**)AllocElements(array.Length, sizeof(void*));
			if (copyIn)
			{
				for (int i = 0; i < array.Length; ++i)
				{
					elements[i] = utf16 ? (void*)StringToTaskUtf16(array[i]) : StringToTaskUtf8(array[i]);
				}
			}
			return elements;
		}

		internal static void StringArrayFromNative(string?[]? array, void* elements, bool utf16)
		{
			if (array == null) return;
			for (int i = 0; i < array.Length; ++i)
			{
				void* text = ((void**)elements)[i];
				array[i] = utf16 ? Utf16ToString((char*)text) : Utf8ToString((byte*)text);
			}
		}

		/// <summary>
		/// Releases the texts the array holds after the call, those of the program or what native code stored
		/// in their place, and the array.
		/// </summary>
		internal static void StringArrayFree(string?[]? array, void* elements)
		{
			if (array == null) return;
			for (int i = 0; i < array.Length; ++i) InteropNative.TaskFree(((void**)elements)[i]);
			InteropNative.Free(elements);
		}

		/// <summary>
		/// The handle a SafeHandle argument stands for.
		/// Deviation from .NET: the handle is not kept open for the time of the call (no DangerousAddRef).
		/// </summary>
		internal static IntPtr SafeHandleValue(SafeHandle? handle)
		{
			if (handle == null) throw new ArgumentNullException("pHandle");
			return handle.DangerousGetHandle();
		}

		/// <summary>Gives the object made for it the handle native code returned (a SafeHandle as the result or by reference).</summary>
		internal static void InitSafeHandle(IntPtr handle, SafeHandle safeHandle) => safeHandle.InitHandle(handle);

		internal static void ThrowArgumentNull(string name) => throw new ArgumentNullException(name);

		/// <summary>What a native function returned whose HRESULT is not the result of its method (PreserveSig = false).</summary>
		internal static void ThrowForHResult(int result)
		{
			if (result < 0) throw Marshal.GetExceptionForHR(result)!;
		}

		/// <summary>A structure is read from a null address (Marshal.PtrToStructure of a value type).</summary>
		internal static void ThrowNullReference() => throw new NullReferenceException();

		// ---- delegates as native function pointers ----

		/// <summary>The native function a delegate of Marshal.GetDelegateForFunctionPointer calls, otherwise 0.</summary>
		internal static IntPtr NativeFunctionOf(Delegate callback)
		{
			return callback.HasSingleTarget && callback.Target is NativeFunction function ? function.Pointer : 0;
		}

		/// <summary>
		/// Gives a delegate one of the entry points native code can call, and returns its number.
		///
		/// Native code calls a plain function that carries no data, so every delegate needs a function of its
		/// own. Code cannot be generated at run time, so the compiler generates <paramref name="capacity"/>
		/// entry points per delegate type ahead of time; each one calls the delegate stored in its slot.
		/// Equal delegates (same target, same method) share a slot.
		///
		/// Deviation from .NET: a slot is never given back, so its delegate is never collected, and a program
		/// that turns more than <paramref name="capacity"/> different delegates of one type into function
		/// pointers gets NotSupportedException.
		/// </summary>
		internal static int RegisterCallback(ref Delegate?[]? slots, Delegate callback, int capacity)
		{
			lock (s_lock)
			{
				Delegate?[] table = slots ??= new Delegate?[capacity];
				int free = -1;
				for (int i = 0; i != table.Length; ++i)
				{
					Delegate? existing = table[i];
					if (existing == null)
					{
						if (free < 0) free = i;
					}
					else if (ReferenceEquals(existing, callback) || existing.Equals(callback))
					{
						return i;
					}
				}

				if (free < 0)
				{
					throw new NotSupportedException("More than " + capacity.ToString()
						+ " different delegates of one type were converted to native function pointers; IL2X generates a fixed number of native entry points per delegate type.");
				}
				table[free] = callback;
				return free;
			}
		}

		// the entry points that were handed out, and the delegate each one calls
		private static IntPtr[]? s_entryPoints;
		private static Delegate[]? s_entryPointDelegates;
		private static int s_entryPointCount;

		/// <summary>
		/// Notes which delegate an entry point calls and returns the entry point, so that a function pointer
		/// that comes back from native code becomes the delegate it was made from, see <see cref="CallbackOf"/>.
		/// </summary>
		internal static IntPtr RememberCallback(IntPtr entryPoint, Delegate callback)
		{
			lock (s_lock)
			{
				IntPtr[]? entryPoints = s_entryPoints;
				int count = s_entryPointCount;
				for (int i = 0; i != count; ++i)
				{
					if (entryPoints![i] == entryPoint) return entryPoint;
				}

				if (entryPoints == null || count == entryPoints.Length)
				{
					var moreEntryPoints = new IntPtr[count == 0 ? 8 : count * 2];
					var moreDelegates = new Delegate[moreEntryPoints.Length];
					if (count != 0)
					{
						Array.Copy(entryPoints!, moreEntryPoints, count);
						Array.Copy(s_entryPointDelegates!, moreDelegates, count);
					}
					s_entryPoints = entryPoints = moreEntryPoints;
					s_entryPointDelegates = moreDelegates;
				}
				entryPoints[count] = entryPoint;
				s_entryPointDelegates![count] = callback;
				s_entryPointCount = count + 1;
			}
			return entryPoint;
		}

		/// <summary>The delegate a function pointer was made from (<see cref="RememberCallback"/>), or null for any other function.</summary>
		internal static Delegate? CallbackOf(IntPtr function)
		{
			lock (s_lock)
			{
				IntPtr[]? entryPoints = s_entryPoints;
				int count = s_entryPointCount;
				for (int i = 0; i != count; ++i)
				{
					if (entryPoints![i] == function) return s_entryPointDelegates![i];
				}
			}
			return null;
		}
	}
}
