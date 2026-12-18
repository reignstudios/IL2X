/*
 * IL2X BSTR text: the strings of COM (System.Runtime.InteropServices.Marshal.StringToBSTR, BStrStringMarshaller).
 * Only linked into programs that use it.
 *
 * A BSTR is the address of UTF-16 text that is followed by a zero and has its length in bytes, as a 32 bit
 * number, in the four bytes before it. Like every block that one side of a native call allocates and the
 * other releases, it has to come from the allocator both sides use, which is the one .NET uses:
 *
 *   Windows        SysAllocStringLen and SysFreeString of oleaut32.dll, which is loaded when the first BSTR
 *                  is made or released and is not linked.
 *   anything else  the C heap, with the layout .NET uses there: the block starts one pointer before the text.
 */
#ifndef IL2X_BSTR_H
#define IL2X_BSTR_H

#include "il2x_platform.h"

/*
 * Allocates a BSTR for a number of UTF-16 code units: the length is set and the text ends with a zero, the
 * code units themselves are not initialized. Returns 0 when there is not enough memory.
 */
void* il2x_bstr_alloc(size_t charCount);

/* Releases a BSTR. Null is ignored. */
void il2x_bstr_free(void* text);

#endif
