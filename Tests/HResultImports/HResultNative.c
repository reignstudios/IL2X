/*
 * The native code of the HResultImports test: functions that return an HRESULT, and what they produce
 * through the address they are given as their last argument.
 *
 * 'IL2X.CLI test' builds this file into a static library with the compiler of the run and links it into the
 * program (the NativeLibrary item of the project). For the expected output the same file is built as a DLL,
 * which the program loads when it runs on .NET:
 *   cl /LD /DHRESULT_NATIVE_DLL HResultNative.c
 */
#if defined(HRESULT_NATIVE_DLL)
#define HRESULT_API __declspec(dllexport)
#else
#define HRESULT_API
#endif

#define S_OK 0
#define S_FALSE 1
#define E_INVALIDARG ((int)0x80070057)
#define E_FAIL ((int)0x80004005)
#define E_NOTIMPL ((int)0x80004001)

static int calls;

/* nothing but the HRESULT */
HRESULT_API int hresult_check(int value)
{
	++calls;
	if (value < 0) return E_INVALIDARG;
	if (value == 0) return S_FALSE;
	return value > 100 ? E_FAIL : S_OK;
}

/* a result */
HRESULT_API int hresult_divide(int numerator, int denominator, int* quotient)
{
	++calls;
	if (denominator == 0) return E_INVALIDARG;
	*quotient = numerator / denominator;
	return S_OK;
}

HRESULT_API int hresult_half(double value, double* half)
{
	++calls;
	*half = value / 2;
	return S_OK;
}

/* a result that is converted: the BOOL of Windows */
HRESULT_API int hresult_is_even(int value, int* even)
{
	++calls;
	if (value < 0) return E_NOTIMPL;
	*even = (value & 1) == 0 ? 5 : 0;
	return S_OK;
}

/* a result and an argument that is copied back */
HRESULT_API int hresult_next(int* counter, void** address)
{
	++calls;
	*counter += 1;
	if (*counter > 3) return E_FAIL;
	*address = counter;
	return S_OK;
}

HRESULT_API int hresult_calls(void)
{
	return calls;
}
