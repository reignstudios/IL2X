using IL2X;

namespace System.Runtime.InteropServices
{
	/// <summary>
	/// The class of .NET between a program and native code. A program of the Java target has no native code:
	/// what is here are the members that turn an HRESULT into an exception and back.
	/// A program of the Java target has no unsafe code: every member here but the ones with code is marked
	/// as such (<c>[NativeExtern(NativeTarget.Java, "unsafe")]</c>), so a program that calls one is told that
	/// it has unsafe code, and the method that calls it throws when it is reached.
	/// </summary>
	public static unsafe class Marshal
	{
		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern IntPtr AllocHGlobal(int cb);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern IntPtr AllocHGlobal(IntPtr cb);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void FreeHGlobal(IntPtr hglobal);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern IntPtr ReAllocHGlobal(IntPtr pv, IntPtr cb);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern IntPtr AllocCoTaskMem(int cb);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void FreeCoTaskMem(IntPtr ptr);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern IntPtr ReAllocCoTaskMem(IntPtr pv, int cb);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void Copy(byte[] source, int startIndex, IntPtr destination, int length);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void Copy(char[] source, int startIndex, IntPtr destination, int length);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void Copy(short[] source, int startIndex, IntPtr destination, int length);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void Copy(int[] source, int startIndex, IntPtr destination, int length);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void Copy(long[] source, int startIndex, IntPtr destination, int length);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void Copy(float[] source, int startIndex, IntPtr destination, int length);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void Copy(double[] source, int startIndex, IntPtr destination, int length);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void Copy(IntPtr[] source, int startIndex, IntPtr destination, int length);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void Copy(IntPtr source, byte[] destination, int startIndex, int length);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void Copy(IntPtr source, char[] destination, int startIndex, int length);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void Copy(IntPtr source, short[] destination, int startIndex, int length);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void Copy(IntPtr source, int[] destination, int startIndex, int length);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void Copy(IntPtr source, long[] destination, int startIndex, int length);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void Copy(IntPtr source, float[] destination, int startIndex, int length);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void Copy(IntPtr source, double[] destination, int startIndex, int length);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void Copy(IntPtr source, IntPtr[] destination, int startIndex, int length);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern IntPtr UnsafeAddrOfPinnedArrayElement<T>(T[] arr, int index);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern IntPtr UnsafeAddrOfPinnedArrayElement(Array arr, int index);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern byte ReadByte(IntPtr ptr);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern byte ReadByte(IntPtr ptr, int ofs);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern short ReadInt16(IntPtr ptr);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern short ReadInt16(IntPtr ptr, int ofs);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern int ReadInt32(IntPtr ptr);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern int ReadInt32(IntPtr ptr, int ofs);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern long ReadInt64(IntPtr ptr);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern long ReadInt64(IntPtr ptr, int ofs);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern IntPtr ReadIntPtr(IntPtr ptr);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern IntPtr ReadIntPtr(IntPtr ptr, int ofs);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void WriteByte(IntPtr ptr, byte val);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void WriteByte(IntPtr ptr, int ofs, byte val);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void WriteInt16(IntPtr ptr, short val);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void WriteInt16(IntPtr ptr, int ofs, short val);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void WriteInt16(IntPtr ptr, char val);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void WriteInt16(IntPtr ptr, int ofs, char val);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void WriteInt32(IntPtr ptr, int val);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void WriteInt32(IntPtr ptr, int ofs, int val);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void WriteInt64(IntPtr ptr, long val);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void WriteInt64(IntPtr ptr, int ofs, long val);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void WriteIntPtr(IntPtr ptr, IntPtr val);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void WriteIntPtr(IntPtr ptr, int ofs, IntPtr val);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern string? PtrToStringAnsi(IntPtr ptr);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern string PtrToStringAnsi(IntPtr ptr, int len);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern string? PtrToStringUni(IntPtr ptr);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern string PtrToStringUni(IntPtr ptr, int len);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern string? PtrToStringUTF8(IntPtr ptr);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern string PtrToStringUTF8(IntPtr ptr, int byteLen);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern string? PtrToStringAuto(IntPtr ptr);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern string? PtrToStringAuto(IntPtr ptr, int len);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern IntPtr StringToHGlobalAnsi(string? s);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern IntPtr StringToHGlobalUni(string? s);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern IntPtr StringToHGlobalAuto(string? s);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern IntPtr StringToCoTaskMemAnsi(string? s);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern IntPtr StringToCoTaskMemUni(string? s);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern IntPtr StringToCoTaskMemUTF8(string? s);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern IntPtr StringToCoTaskMemAuto(string? s);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void ZeroFreeCoTaskMemUnicode(IntPtr s);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void ZeroFreeCoTaskMemUTF8(IntPtr s);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void ZeroFreeGlobalAllocUnicode(IntPtr s);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void ZeroFreeGlobalAllocAnsi(IntPtr s);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern IntPtr StringToBSTR(string? s);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern string PtrToStringBSTR(IntPtr ptr);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void FreeBSTR(IntPtr ptr);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void ZeroFreeBSTR(IntPtr s);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern int SizeOf<T>();

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern int SizeOf<T>(T structure);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern int SizeOf(Type t);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern int SizeOf(object structure);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern T? PtrToStructure<T>(IntPtr ptr);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern object? PtrToStructure(IntPtr ptr, Type structureType);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void StructureToPtr<T>([System.Diagnostics.CodeAnalysis.NotNull] T structure, IntPtr ptr, bool fDeleteOld);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void StructureToPtr(object structure, IntPtr ptr, bool fDeleteOld);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void DestroyStructure<T>(IntPtr ptr);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void DestroyStructure(IntPtr ptr, Type structuretype);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern int GetLastPInvokeError();

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void SetLastPInvokeError(int error);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern int GetLastWin32Error();

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern int GetHRForLastWin32Error();

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern int GetLastSystemError();

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void SetLastSystemError(int error);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void InitHandle(SafeHandle safeHandle, IntPtr handle);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern Delegate GetDelegateForFunctionPointer(IntPtr ptr, Type t);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern TDelegate GetDelegateForFunctionPointer<TDelegate>(IntPtr ptr);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern IntPtr GetFunctionPointerForDelegate(Delegate d);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern IntPtr GetFunctionPointerForDelegate<TDelegate>(TDelegate d) where TDelegate : notnull;

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern int AddRef(IntPtr pUnk);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern int Release(IntPtr pUnk);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern int QueryInterface(IntPtr pUnk, in Guid iid, out IntPtr ppv);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern bool AreComObjectsAvailableForCleanup();

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void CleanupUnusedObjectsInCurrentContext();

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern bool IsComObject(object o);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern bool IsTypeVisibleFromCom(Type t);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern int ReleaseComObject(object o);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern int FinalReleaseComObject(object o);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern object? GetComObjectData(object obj, object key);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern bool SetComObjectData(object obj, object key, object? data);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern IntPtr GetIUnknownForObject(object o);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern IntPtr GetIDispatchForObject(object o);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern IntPtr GetComInterfaceForObject(object o, Type T);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern IntPtr GetComInterfaceForObject<T, TInterface>(T o);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern object GetObjectForIUnknown(IntPtr pUnk);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern object GetUniqueObjectForIUnknown(IntPtr unknown);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern object GetTypedObjectForIUnknown(IntPtr pUnk, Type t);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern IntPtr CreateAggregatedObject(IntPtr pOuter, object o);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern IntPtr CreateAggregatedObject<T>(IntPtr pOuter, T o) where T : notnull;

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern object? CreateWrapperOfType(object? o, Type t);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern TWrapper CreateWrapperOfType<T, TWrapper>(T? o);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void ChangeWrapperHandleStrength(object otp, bool fIsWeak);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern object BindToMoniker(string monikerName);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern int GetStartComSlot(Type t);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern int GetEndComSlot(Type t);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void GetNativeVariantForObject(object? obj, IntPtr pDstNativeVariant);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern void GetNativeVariantForObject<T>(T? obj, IntPtr pDstNativeVariant);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern object? GetObjectForNativeVariant(IntPtr pSrcNativeVariant);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern T? GetObjectForNativeVariant<T>(IntPtr pSrcNativeVariant);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern object?[] GetObjectsForNativeVariants(IntPtr aSrcNativeVariant, int cVars);

		[NativeExtern(NativeTarget.Java, "unsafe")]
		public static extern T[] GetObjectsForNativeVariants<T>(IntPtr aSrcNativeVariant, int cVars);

		// ---- HRESULTs ----

		/// <summary>
		/// The exception that stands for a failure code of native code; null for a code of success.
		/// Deviation from .NET: the codes the core library has an exception for give that exception, all others
		/// a <see cref="COMException"/>; the message is the one of the exception type, not a text of the
		/// system, and there is no error information of COM (IErrorInfo).
		/// </summary>
		public static Exception? GetExceptionForHR(int errorCode)
		{
			if (errorCode >= 0) return null;

			Exception exception;
			switch ((uint)errorCode)
			{
				case 0x8007000E: exception = new OutOfMemoryException(); break; // E_OUTOFMEMORY
				case 0x80070057: exception = new ArgumentException(); break; // E_INVALIDARG
				case 0x80004001: exception = new NotImplementedException(); break; // E_NOTIMPL
				case 0x80004002: exception = new InvalidCastException(); break; // E_NOINTERFACE
				case 0x80004003: exception = new NullReferenceException(); break; // E_POINTER
				case 0x80070005: exception = new UnauthorizedAccessException(); break; // E_ACCESSDENIED
				case 0x80070002: exception = new System.IO.FileNotFoundException(); break;
				case 0x80070003: exception = new System.IO.DirectoryNotFoundException(); break;
				case 0x80020012: exception = new DivideByZeroException(); break; // DISP_E_DIVBYZERO
				case 0x80131502: exception = new ArgumentOutOfRangeException(); break;
				case 0x80131508: exception = new IndexOutOfRangeException(); break;
				case 0x80131509: exception = new InvalidOperationException(); break;
				case 0x80131515: exception = new NotSupportedException(); break;
				case 0x80131516: exception = new OverflowException(); break;
				case 0x80131537: exception = new FormatException(); break;
				case 0x80131539: exception = new PlatformNotSupportedException(); break;
				case 0x8013153B: exception = new OperationCanceledException(); break;
				case 0x80131620: exception = new System.IO.IOException(); break;
				case 0x80131622: exception = new ObjectDisposedException(null); break;
				default: exception = new COMException("Exception from HRESULT: 0x" + InteropFormat.Hex8(errorCode), errorCode); break;
			}
			exception.HResult = errorCode;
			return exception;
		}

		public static Exception? GetExceptionForHR(int errorCode, IntPtr errorInfo) => GetExceptionForHR(errorCode);

		/// <summary>
		/// The exception for a failure code that a method of a COM interface returned; iid and pUnk name the
		/// interface and the object. Deviation from .NET, which asks the object for its error information
		/// (ISupportErrorInfo, IErrorInfo): they are not looked at, see <see cref="GetExceptionForHR(int)"/>.
		/// </summary>
		public static Exception? GetExceptionForHR(int errorCode, in Guid iid, IntPtr pUnk) => GetExceptionForHR(errorCode);

		/// <summary>Throws the exception of a failure code, see <see cref="GetExceptionForHR(int)"/>; does nothing for a code of success.</summary>
		public static void ThrowExceptionForHR(int errorCode)
		{
			if (errorCode < 0) throw GetExceptionForHR(errorCode)!;
		}

		public static void ThrowExceptionForHR(int errorCode, IntPtr errorInfo) => ThrowExceptionForHR(errorCode);

		/// <summary>Throws the exception of <see cref="GetExceptionForHR(int, in Guid, IntPtr)"/>; does nothing for a code of success.</summary>
		public static void ThrowExceptionForHR(int errorCode, in Guid iid, IntPtr pUnk) => ThrowExceptionForHR(errorCode);

		/// <summary>The HRESULT of an exception; 0 for none.</summary>
		public static int GetHRForException(Exception? e) => e == null ? 0 : e.HResult;

	}
}
