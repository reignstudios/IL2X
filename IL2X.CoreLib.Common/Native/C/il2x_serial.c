/*
 * IL2X serial ports. See il2x_serial.h.
 *
 * Define IL2X_NO_SERIAL to build without serial ports on a platform that would have them.
 */
#if defined(__linux__) && !defined(_DEFAULT_SOURCE)
#define _DEFAULT_SOURCE 1 /* CRTSCTS and the speeds above 38400 in <termios.h>; must precede the first system header */
#endif
#include "il2x_serial.h"
#include "il2x_runtime.h"

#include <stdlib.h>
#include <string.h>

#if defined(IL2X_NO_SERIAL)
#define IL2X_SERIAL_NONE 1
#elif defined(_WIN32)
#define IL2X_SERIAL_WINDOWS 1
#elif defined(__unix__) || defined(__unix) || defined(__APPLE__)
#define IL2X_SERIAL_POSIX 1
#else
#define IL2X_SERIAL_NONE 1
#endif

/* ---- little-endian int32 in a byte buffer (port name list) ---- */

static void il2x_serial_write_i32(unsigned char* destination, il2x_i32 value)
{
	destination[0] = (unsigned char)(value & 0xFF);
	destination[1] = (unsigned char)((value >> 8) & 0xFF);
	destination[2] = (unsigned char)((value >> 16) & 0xFF);
	destination[3] = (unsigned char)((value >> 24) & 0xFF);
}

static il2x_i32 il2x_serial_append_name(unsigned char* buffer, il2x_i32 capacityBytes, il2x_i32 used, const il2x_char* name, il2x_i32 length)
{
	il2x_i32 need = 4 + length * (il2x_i32)sizeof(il2x_char);
	if (used < 0 || need < 0 || used > capacityBytes - need) return -1;
	if (buffer != 0)
	{
		il2x_serial_write_i32(buffer + used, length);
		memcpy(buffer + used + 4, name, (size_t)length * sizeof(il2x_char));
	}
	return used + need;
}

#if defined(IL2X_SERIAL_WINDOWS)

/*
 * ==== Windows ====
 *
 * Declared here instead of including <windows.h> (see il2x_file.c).
 */
#if !defined(_WINDOWS_) && !defined(_WINDOWS_H)
__declspec(dllimport) void* __stdcall CreateFileW(const wchar_t* fileName, unsigned long access, unsigned long share, void* security, unsigned long creation, unsigned long flags, void* templateFile);
__declspec(dllimport) int __stdcall CloseHandle(void* handle);
__declspec(dllimport) int __stdcall ReadFile(void* handle, void* buffer, unsigned long count, unsigned long* read, void* overlapped);
__declspec(dllimport) int __stdcall WriteFile(void* handle, const void* buffer, unsigned long count, unsigned long* written, void* overlapped);
__declspec(dllimport) int __stdcall FlushFileBuffers(void* handle);
__declspec(dllimport) unsigned long __stdcall GetLastError(void);
__declspec(dllimport) unsigned long __stdcall QueryDosDeviceW(const wchar_t* deviceName, wchar_t* targetPath, unsigned long capacity);
__declspec(dllimport) int __stdcall GetCommState(void* handle, void* dcb);
__declspec(dllimport) int __stdcall SetCommState(void* handle, void* dcb);
__declspec(dllimport) int __stdcall SetCommTimeouts(void* handle, void* timeouts);
__declspec(dllimport) int __stdcall GetCommModemStatus(void* handle, unsigned long* status);
__declspec(dllimport) int __stdcall EscapeCommFunction(void* handle, unsigned long function);
__declspec(dllimport) int __stdcall PurgeComm(void* handle, unsigned long flags);
__declspec(dllimport) int __stdcall ClearCommError(void* handle, unsigned long* errors, void* stat);
__declspec(dllimport) int __stdcall SetupComm(void* handle, unsigned long inQueue, unsigned long outQueue);
#endif

#define IL2X_SERIAL_INVALID_HANDLE ((void*)(il2x_native_int)-1)
#define IL2X_SERIAL_GENERIC_READ  0x80000000UL
#define IL2X_SERIAL_GENERIC_WRITE 0x40000000UL
#define IL2X_SERIAL_OPEN_EXISTING 3UL
#define IL2X_SERIAL_FILE_FLAG_OVERLAPPED 0x40000000UL

#define IL2X_SERIAL_ERROR_FILE_NOT_FOUND 2UL
#define IL2X_SERIAL_ERROR_ACCESS_DENIED 5UL
#define IL2X_SERIAL_ERROR_INVALID_PARAM 87UL
#define IL2X_SERIAL_ERROR_TIMEOUT 1460UL

#define IL2X_SERIAL_MS_CTS_ON  0x0010UL
#define IL2X_SERIAL_MS_DSR_ON  0x0020UL
#define IL2X_SERIAL_MS_RING_ON 0x0040UL
#define IL2X_SERIAL_MS_RLSD_ON 0x0080UL

#define IL2X_SERIAL_SETDTR  5UL
#define IL2X_SERIAL_CLRDTR  6UL
#define IL2X_SERIAL_SETRTS  3UL
#define IL2X_SERIAL_CLRRTS  4UL
#define IL2X_SERIAL_SETBREAK 8UL
#define IL2X_SERIAL_CLRBREAK 9UL

#define IL2X_SERIAL_PURGE_TXABORT 0x0001UL
#define IL2X_SERIAL_PURGE_RXABORT 0x0002UL
#define IL2X_SERIAL_PURGE_TXCLEAR 0x0004UL
#define IL2X_SERIAL_PURGE_RXCLEAR 0x0008UL

/* DCB without windows.h: the layout of the Win32 DCB on x86/x64. */
typedef struct il2x_serial_dcb
{
	unsigned long DCBlength;
	unsigned long BaudRate;
	unsigned long Flags;
	unsigned short wReserved;
	unsigned short XonLim;
	unsigned short XoffLim;
	unsigned char ByteSize;
	unsigned char Parity;
	unsigned char StopBits;
	char XonChar;
	char XoffChar;
	char ErrorChar;
	char EofChar;
	char EvtChar;
	unsigned short wReserved1;
} il2x_serial_dcb;

typedef struct il2x_serial_timeouts
{
	unsigned long ReadIntervalTimeout;
	unsigned long ReadTotalTimeoutMultiplier;
	unsigned long ReadTotalTimeoutConstant;
	unsigned long WriteTotalTimeoutMultiplier;
	unsigned long WriteTotalTimeoutConstant;
} il2x_serial_timeouts;

typedef struct il2x_serial_comstat
{
	unsigned long Flags;
	unsigned long cbInQue;
	unsigned long cbOutQue;
} il2x_serial_comstat;

struct il2x_serial
{
	void* handle;
};

static il2x_i32 il2x_serial_windows_status(unsigned long error)
{
	if (error == IL2X_SERIAL_ERROR_FILE_NOT_FOUND) return IL2X_SERIAL_NOT_FOUND;
	if (error == IL2X_SERIAL_ERROR_ACCESS_DENIED) return IL2X_SERIAL_ACCESS_DENIED;
	if (error == IL2X_SERIAL_ERROR_TIMEOUT) return IL2X_SERIAL_TIMEOUT;
	if (error == IL2X_SERIAL_ERROR_INVALID_PARAM) return IL2X_SERIAL_INVALID;
	return IL2X_SERIAL_ERROR;
}

/* "\\.\COM1" from "COM1"; released with free. */
static wchar_t* il2x_serial_windows_path(const il2x_char* name, il2x_i32 nameLength)
{
	static const wchar_t prefix[] = L"\\\\.\\";
	const size_t prefixLength = 4;
	wchar_t* path;
	il2x_i32 i;

	if (nameLength <= 0) return 0;
	path = (wchar_t*)malloc((prefixLength + (size_t)nameLength + 1) * sizeof(wchar_t));
	if (path == 0) return 0;
	memcpy(path, prefix, prefixLength * sizeof(wchar_t));
	for (i = 0; i < nameLength; ++i) path[prefixLength + (size_t)i] = (wchar_t)name[i];
	path[prefixLength + (size_t)nameLength] = 0;
	return path;
}

static int il2x_serial_is_com_name(const wchar_t* name)
{
	il2x_i32 i;
	if (name[0] != L'C' && name[0] != L'c') return 0;
	if (name[1] != L'O' && name[1] != L'o') return 0;
	if (name[2] != L'M' && name[2] != L'm') return 0;
	if (name[3] < L'0' || name[3] > L'9') return 0;
	for (i = 4; name[i] != 0; ++i)
	{
		if (name[i] < L'0' || name[i] > L'9') return 0;
	}
	return 1;
}

il2x_i32 il2x_serial_get_port_names(void* buffer, il2x_i32 capacityBytes, il2x_i32* count)
{
	wchar_t* devices;
	unsigned long size;
	unsigned long needed;
	il2x_i32 used = 0;
	il2x_i32 found = 0;
	il2x_i32 truncated = 0;
	wchar_t* current;

	*count = 0;
	if (capacityBytes < 0) return IL2X_SERIAL_ERROR;

	size = 16384;
	for (;;)
	{
		devices = (wchar_t*)malloc(size * sizeof(wchar_t));
		if (devices == 0) return IL2X_SERIAL_ERROR;
		needed = QueryDosDeviceW(0, devices, size);
		if (needed != 0) break;
		free(devices);
		if (GetLastError() != 122UL) return il2x_serial_windows_status(GetLastError()); /* ERROR_INSUFFICIENT_BUFFER */
		if (size >= 1024UL * 1024UL) return IL2X_SERIAL_ERROR;
		size *= 2;
	}

	current = devices;
	while (*current != 0)
	{
		if (il2x_serial_is_com_name(current))
		{
			il2x_i32 length = 0;
			il2x_char temp[32];
			while (current[length] != 0 && length < 31)
			{
				temp[length] = (il2x_char)current[length];
				++length;
			}
			if (current[length] == 0)
			{
				il2x_i32 next = il2x_serial_append_name((unsigned char*)buffer, capacityBytes, used, temp, length);
				++found;
				if (next < 0) truncated = 1;
				else used = next;
			}
		}
		while (*current != 0) ++current;
		++current;
	}

	free(devices);
	*count = found;
	if (truncated || (capacityBytes == 0 && found > 0)) return IL2X_SERIAL_ERROR;
	return IL2X_SERIAL_OK;
}

static il2x_i32 il2x_serial_windows_configure(void* handle, il2x_i32 baudRate, il2x_i32 dataBits, il2x_i32 parity, il2x_i32 stopBits, il2x_i32 handshake, il2x_i32 readTimeoutMilliseconds, il2x_i32 writeTimeoutMilliseconds)
{
	il2x_serial_dcb dcb;
	il2x_serial_timeouts timeouts;
	unsigned long flags;

	memset(&dcb, 0, sizeof(dcb));
	dcb.DCBlength = (unsigned long)sizeof(dcb);
	if (!GetCommState(handle, &dcb)) return il2x_serial_windows_status(GetLastError());

	dcb.BaudRate = (unsigned long)baudRate;
	dcb.ByteSize = (unsigned char)dataBits;
	dcb.Parity = (unsigned char)parity;
	if (stopBits == IL2X_SERIAL_STOP_ONE) dcb.StopBits = 0; /* ONESTOPBIT */
	else if (stopBits == IL2X_SERIAL_STOP_ONE_POINT_FIVE) dcb.StopBits = 1;
	else if (stopBits == IL2X_SERIAL_STOP_TWO) dcb.StopBits = 2;
	else return IL2X_SERIAL_INVALID;

	/* fBinary | fParity (bit 0 and 1) and handshake bits in Flags */
	flags = 0x1UL; /* fBinary */
	if (parity != IL2X_SERIAL_PARITY_NONE) flags |= 0x2UL; /* fParity */

	if (handshake == IL2X_SERIAL_HANDSHAKE_REQUEST_TO_SEND || handshake == IL2X_SERIAL_HANDSHAKE_REQUEST_TO_SEND_XON_XOFF)
	{
		flags |= 0x4UL; /* fOutxCtsFlow */
		flags |= (0x2UL << 12); /* fRtsControl = RTS_CONTROL_HANDSHAKE (bits 12-13) */
	}
	else
	{
		flags |= (0x1UL << 12); /* RTS_CONTROL_ENABLE; SerialPort toggles via EscapeCommFunction when RtsEnable changes */
	}

	if (handshake == IL2X_SERIAL_HANDSHAKE_XON_XOFF || handshake == IL2X_SERIAL_HANDSHAKE_REQUEST_TO_SEND_XON_XOFF)
	{
		flags |= 0x100UL; /* fOutX */
		flags |= 0x200UL; /* fInX */
	}

	flags |= (0x1UL << 4); /* fDtrControl = DTR_CONTROL_ENABLE */

	dcb.Flags = flags;
	dcb.XonChar = 17;
	dcb.XoffChar = 19;
	dcb.XonLim = 2048;
	dcb.XoffLim = 512;

	if (!SetCommState(handle, &dcb)) return il2x_serial_windows_status(GetLastError());

	memset(&timeouts, 0, sizeof(timeouts));
	if (readTimeoutMilliseconds < 0)
	{
		/* infinite: wait for at least one byte, then return what is there */
		timeouts.ReadIntervalTimeout = 0xFFFFFFFFUL;
		timeouts.ReadTotalTimeoutMultiplier = 0xFFFFFFFFUL;
		timeouts.ReadTotalTimeoutConstant = 0xFFFFFFFFUL - 1UL;
	}
	else if (readTimeoutMilliseconds == 0)
	{
		timeouts.ReadIntervalTimeout = 0xFFFFFFFFUL;
		timeouts.ReadTotalTimeoutMultiplier = 0;
		timeouts.ReadTotalTimeoutConstant = 0;
	}
	else
	{
		timeouts.ReadIntervalTimeout = 0xFFFFFFFFUL;
		timeouts.ReadTotalTimeoutMultiplier = 0;
		timeouts.ReadTotalTimeoutConstant = (unsigned long)readTimeoutMilliseconds;
	}

	if (writeTimeoutMilliseconds < 0)
	{
		timeouts.WriteTotalTimeoutMultiplier = 0;
		timeouts.WriteTotalTimeoutConstant = 0;
	}
	else
	{
		timeouts.WriteTotalTimeoutMultiplier = 0;
		timeouts.WriteTotalTimeoutConstant = (unsigned long)writeTimeoutMilliseconds;
	}

	if (!SetCommTimeouts(handle, &timeouts)) return il2x_serial_windows_status(GetLastError());
	return IL2X_SERIAL_OK;
}

il2x_i32 il2x_serial_open(
	const il2x_char* name, il2x_i32 nameLength,
	il2x_i32 baudRate, il2x_i32 dataBits, il2x_i32 parity, il2x_i32 stopBits, il2x_i32 handshake,
	il2x_i32 readTimeoutMilliseconds, il2x_i32 writeTimeoutMilliseconds,
	il2x_bool dtrEnable, il2x_bool rtsEnable,
	il2x_serial** port)
{
	wchar_t* path;
	void* handle;
	il2x_serial* result;
	il2x_i32 status;

	*port = 0;
	if (name == 0 || nameLength <= 0) return IL2X_SERIAL_ERROR;

	path = il2x_serial_windows_path(name, nameLength);
	if (path == 0) return IL2X_SERIAL_ERROR;

	handle = CreateFileW(path, IL2X_SERIAL_GENERIC_READ | IL2X_SERIAL_GENERIC_WRITE, 0, 0, IL2X_SERIAL_OPEN_EXISTING, 0, 0);
	free(path);
	if (handle == 0 || handle == IL2X_SERIAL_INVALID_HANDLE) return il2x_serial_windows_status(GetLastError());

	SetupComm(handle, 4096, 2048);
	status = il2x_serial_windows_configure(handle, baudRate, dataBits, parity, stopBits, handshake, readTimeoutMilliseconds, writeTimeoutMilliseconds);
	if (status != IL2X_SERIAL_OK)
	{
		CloseHandle(handle);
		return status;
	}

	EscapeCommFunction(handle, dtrEnable ? IL2X_SERIAL_SETDTR : IL2X_SERIAL_CLRDTR);
	if (handshake == IL2X_SERIAL_HANDSHAKE_NONE || handshake == IL2X_SERIAL_HANDSHAKE_XON_XOFF)
	{
		EscapeCommFunction(handle, rtsEnable ? IL2X_SERIAL_SETRTS : IL2X_SERIAL_CLRRTS);
	}

	result = (il2x_serial*)malloc(sizeof(il2x_serial));
	if (result == 0)
	{
		CloseHandle(handle);
		return IL2X_SERIAL_ERROR;
	}
	result->handle = handle;
	*port = result;
	return IL2X_SERIAL_OK;
}

il2x_i32 il2x_serial_configure(
	il2x_serial* port,
	il2x_i32 baudRate, il2x_i32 dataBits, il2x_i32 parity, il2x_i32 stopBits, il2x_i32 handshake,
	il2x_i32 readTimeoutMilliseconds, il2x_i32 writeTimeoutMilliseconds)
{
	if (port == 0 || port->handle == 0) return IL2X_SERIAL_ERROR;
	return il2x_serial_windows_configure(port->handle, baudRate, dataBits, parity, stopBits, handshake, readTimeoutMilliseconds, writeTimeoutMilliseconds);
}

il2x_i32 il2x_serial_set_dtr(il2x_serial* port, il2x_bool enabled)
{
	if (port == 0 || port->handle == 0) return IL2X_SERIAL_ERROR;
	if (!EscapeCommFunction(port->handle, enabled ? IL2X_SERIAL_SETDTR : IL2X_SERIAL_CLRDTR)) return il2x_serial_windows_status(GetLastError());
	return IL2X_SERIAL_OK;
}

il2x_i32 il2x_serial_set_rts(il2x_serial* port, il2x_bool enabled)
{
	if (port == 0 || port->handle == 0) return IL2X_SERIAL_ERROR;
	if (!EscapeCommFunction(port->handle, enabled ? IL2X_SERIAL_SETRTS : IL2X_SERIAL_CLRRTS)) return il2x_serial_windows_status(GetLastError());
	return IL2X_SERIAL_OK;
}

il2x_i32 il2x_serial_set_break(il2x_serial* port, il2x_bool enabled)
{
	if (port == 0 || port->handle == 0) return IL2X_SERIAL_ERROR;
	if (!EscapeCommFunction(port->handle, enabled ? IL2X_SERIAL_SETBREAK : IL2X_SERIAL_CLRBREAK)) return il2x_serial_windows_status(GetLastError());
	return IL2X_SERIAL_OK;
}

il2x_i32 il2x_serial_get_modem_status(il2x_serial* port, il2x_bool* cts, il2x_bool* dsr, il2x_bool* cd, il2x_bool* ring)
{
	unsigned long status;
	if (port == 0 || port->handle == 0) return IL2X_SERIAL_ERROR;
	if (!GetCommModemStatus(port->handle, &status)) return il2x_serial_windows_status(GetLastError());
	if (cts != 0) *cts = (status & IL2X_SERIAL_MS_CTS_ON) != 0;
	if (dsr != 0) *dsr = (status & IL2X_SERIAL_MS_DSR_ON) != 0;
	if (cd != 0) *cd = (status & IL2X_SERIAL_MS_RLSD_ON) != 0;
	if (ring != 0) *ring = (status & IL2X_SERIAL_MS_RING_ON) != 0;
	return IL2X_SERIAL_OK;
}

il2x_i32 il2x_serial_bytes_to_read(il2x_serial* port)
{
	unsigned long errors;
	il2x_serial_comstat stat;
	if (port == 0 || port->handle == 0) return -1;
	memset(&stat, 0, sizeof(stat));
	if (!ClearCommError(port->handle, &errors, &stat)) return -1;
	return (il2x_i32)stat.cbInQue;
}

il2x_i32 il2x_serial_read(il2x_serial* port, void* buffer, il2x_i32 count)
{
	unsigned long read;
	volatile void* keep = buffer;
	if (port == 0 || port->handle == 0 || buffer == 0 || count < 0) return -1;
	if (count == 0) return 0;
	il2x_gc_set_blocking_root((void*)keep);
	il2x_gc_blocking_enter();
	if (!ReadFile(port->handle, (void*)keep, (unsigned long)count, &read, 0))
	{
		unsigned long error = GetLastError();
		il2x_gc_blocking_leave();
		(void)keep;
		if (error == IL2X_SERIAL_ERROR_TIMEOUT) return 0;
		return -1;
	}
	il2x_gc_blocking_leave();
	(void)keep;
	return (il2x_i32)read;
}

il2x_bool il2x_serial_write(il2x_serial* port, const void* buffer, il2x_i32 count)
{
	unsigned long written;
	volatile const unsigned char* bytes;
	il2x_i32 total;
	if (port == 0 || port->handle == 0 || (buffer == 0 && count != 0) || count < 0) return 0;
	if (count == 0) return 1;
	bytes = (const unsigned char*)buffer;
	total = 0;
	while (total < count)
	{
		il2x_gc_set_blocking_root((void*)bytes);
		il2x_gc_blocking_enter();
		if (!WriteFile(port->handle, (const void*)(bytes + total), (unsigned long)(count - total), &written, 0))
		{
			il2x_gc_blocking_leave();
			return 0;
		}
		il2x_gc_blocking_leave();
		if (written == 0) return 0;
		total += (il2x_i32)written;
	}
	(void)bytes;
	return 1;
}

il2x_bool il2x_serial_discard_in(il2x_serial* port)
{
	if (port == 0 || port->handle == 0) return 0;
	return PurgeComm(port->handle, IL2X_SERIAL_PURGE_RXCLEAR | IL2X_SERIAL_PURGE_RXABORT) != 0;
}

il2x_bool il2x_serial_discard_out(il2x_serial* port)
{
	if (port == 0 || port->handle == 0) return 0;
	return PurgeComm(port->handle, IL2X_SERIAL_PURGE_TXCLEAR | IL2X_SERIAL_PURGE_TXABORT) != 0;
}

il2x_bool il2x_serial_flush(il2x_serial* port)
{
	if (port == 0 || port->handle == 0) return 0;
	return FlushFileBuffers(port->handle) != 0;
}

void il2x_serial_close(il2x_serial* port)
{
	if (port == 0) return;
	if (port->handle != 0 && port->handle != IL2X_SERIAL_INVALID_HANDLE) CloseHandle(port->handle);
	port->handle = 0;
	free(port);
}

#elif defined(IL2X_SERIAL_POSIX)

#include <dirent.h>
#include <errno.h>
#include <fcntl.h>
#include <unistd.h>
#include <termios.h>
#include <sys/ioctl.h>

struct il2x_serial
{
	int fd;
};

static il2x_i32 il2x_serial_posix_status(int error)
{
	if (error == ENOENT) return IL2X_SERIAL_NOT_FOUND;
	if (error == EACCES || error == EPERM) return IL2X_SERIAL_ACCESS_DENIED;
	if (error == ETIMEDOUT) return IL2X_SERIAL_TIMEOUT;
	if (error == EINVAL) return IL2X_SERIAL_INVALID;
	return IL2X_SERIAL_ERROR;
}

static char* il2x_serial_posix_path(const il2x_char* name, il2x_i32 nameLength)
{
	unsigned char* result;
	size_t size = 0;
	il2x_i32 i = 0;
	if (nameLength <= 0) return 0;
	result = (unsigned char*)malloc((size_t)nameLength * 3 + 1);
	if (result == 0) return 0;
	while (i < nameLength)
	{
		unsigned int unit = (unsigned int)name[i++];
		if (unit >= 0xD800 && unit <= 0xDBFF && i < nameLength)
		{
			unsigned int low = (unsigned int)name[i];
			if (low >= 0xDC00 && low <= 0xDFFF)
			{
				unit = 0x10000 + (((unit - 0xD800) << 10) | (low - 0xDC00));
				++i;
			}
		}
		if (unit < 0x80) result[size++] = (unsigned char)unit;
		else if (unit < 0x800)
		{
			result[size++] = (unsigned char)(0xC0 | (unit >> 6));
			result[size++] = (unsigned char)(0x80 | (unit & 0x3F));
		}
		else if (unit < 0x10000)
		{
			result[size++] = (unsigned char)(0xE0 | (unit >> 12));
			result[size++] = (unsigned char)(0x80 | ((unit >> 6) & 0x3F));
			result[size++] = (unsigned char)(0x80 | (unit & 0x3F));
		}
		else
		{
			result[size++] = (unsigned char)(0xF0 | (unit >> 18));
			result[size++] = (unsigned char)(0x80 | ((unit >> 12) & 0x3F));
			result[size++] = (unsigned char)(0x80 | ((unit >> 6) & 0x3F));
			result[size++] = (unsigned char)(0x80 | (unit & 0x3F));
		}
	}
	result[size] = 0;
	return (char*)result;
}

static int il2x_serial_posix_interesting(const char* name)
{
	static const char* prefixes[] = { "ttyS", "ttyUSB", "ttyACM", "ttyAMA", "tty.usb", "cu.", "rfcomm", 0 };
	il2x_i32 i;
	if (name == 0 || name[0] == '.') return 0;
	for (i = 0; prefixes[i] != 0; ++i)
	{
		size_t n = strlen(prefixes[i]);
		if (strncmp(name, prefixes[i], n) == 0) return 1;
	}
	return 0;
}

static void il2x_serial_utf8_to_utf16(const char* text, il2x_char* destination, il2x_i32* length)
{
	const unsigned char* bytes = (const unsigned char*)text;
	il2x_i32 n = 0;
	while (*bytes != 0)
	{
		unsigned int code;
		if (bytes[0] < 0x80) { code = bytes[0]; bytes += 1; }
		else if ((bytes[0] & 0xE0) == 0xC0 && (bytes[1] & 0xC0) == 0x80)
		{
			code = ((bytes[0] & 0x1F) << 6) | (bytes[1] & 0x3F);
			bytes += 2;
		}
		else if ((bytes[0] & 0xF0) == 0xE0 && (bytes[1] & 0xC0) == 0x80 && (bytes[2] & 0xC0) == 0x80)
		{
			code = ((bytes[0] & 0x0F) << 12) | ((bytes[1] & 0x3F) << 6) | (bytes[2] & 0x3F);
			bytes += 3;
		}
		else if ((bytes[0] & 0xF8) == 0xF0 && (bytes[1] & 0xC0) == 0x80 && (bytes[2] & 0xC0) == 0x80 && (bytes[3] & 0xC0) == 0x80)
		{
			code = ((bytes[0] & 0x07) << 18) | ((bytes[1] & 0x3F) << 12) | ((bytes[2] & 0x3F) << 6) | (bytes[3] & 0x3F);
			bytes += 4;
		}
		else { ++bytes; continue; }

		if (code < 0x10000)
		{
			if (destination != 0) destination[n] = (il2x_char)code;
			++n;
		}
		else
		{
			code -= 0x10000;
			if (destination != 0)
			{
				destination[n] = (il2x_char)(0xD800 + (code >> 10));
				destination[n + 1] = (il2x_char)(0xDC00 + (code & 0x3FF));
			}
			n += 2;
		}
	}
	*length = n;
}

il2x_i32 il2x_serial_get_port_names(void* buffer, il2x_i32 capacityBytes, il2x_i32* count)
{
	DIR* directory;
	struct dirent* entry;
	il2x_i32 used = 0;
	il2x_i32 found = 0;
	il2x_i32 truncated = 0;

	*count = 0;
	directory = opendir("/dev");
	if (directory == 0) return il2x_serial_posix_status(errno);

	while ((entry = readdir(directory)) != 0)
	{
		char path[256];
		il2x_char nameUtf16[256];
		il2x_i32 length;
		il2x_i32 next;
		size_t nameLength;
		if (!il2x_serial_posix_interesting(entry->d_name)) continue;
		nameLength = strlen(entry->d_name);
		if (nameLength + 5 >= sizeof(path)) continue;
		memcpy(path, "/dev/", 5);
		memcpy(path + 5, entry->d_name, nameLength + 1);
		il2x_serial_utf8_to_utf16(path, nameUtf16, &length);
		if (length <= 0 || length >= 256) continue;
		next = il2x_serial_append_name((unsigned char*)buffer, capacityBytes, used, nameUtf16, length);
		++found;
		if (next < 0) truncated = 1;
		else used = next;
	}
	closedir(directory);
	*count = found;
	if (truncated) return IL2X_SERIAL_ERROR;
	if (capacityBytes == 0 && found > 0) return IL2X_SERIAL_ERROR;
	return IL2X_SERIAL_OK;
}

static speed_t il2x_serial_posix_baud(il2x_i32 baudRate)
{
	switch (baudRate)
	{
		case 50: return B50;
		case 75: return B75;
		case 110: return B110;
		case 134: return B134;
		case 150: return B150;
		case 200: return B200;
		case 300: return B300;
		case 600: return B600;
		case 1200: return B1200;
		case 1800: return B1800;
		case 2400: return B2400;
		case 4800: return B4800;
		case 9600: return B9600;
		case 19200: return B19200;
		case 38400: return B38400;
#ifdef B57600
		case 57600: return B57600;
#endif
#ifdef B115200
		case 115200: return B115200;
#endif
#ifdef B230400
		case 230400: return B230400;
#endif
		default: return (speed_t)0;
	}
}

static il2x_i32 il2x_serial_posix_configure(int fd, il2x_i32 baudRate, il2x_i32 dataBits, il2x_i32 parity, il2x_i32 stopBits, il2x_i32 handshake, il2x_i32 readTimeoutMilliseconds, il2x_i32 writeTimeoutMilliseconds)
{
	struct termios settings;
	speed_t speed;
	(void)writeTimeoutMilliseconds;

	if (tcgetattr(fd, &settings) != 0) return il2x_serial_posix_status(errno);
	cfmakeraw(&settings);

	speed = il2x_serial_posix_baud(baudRate);
	if (speed == (speed_t)0) return IL2X_SERIAL_INVALID;
	cfsetispeed(&settings, speed);
	cfsetospeed(&settings, speed);

	settings.c_cflag &= ~(unsigned long)CSIZE;
	if (dataBits == 5) settings.c_cflag |= CS5;
	else if (dataBits == 6) settings.c_cflag |= CS6;
	else if (dataBits == 7) settings.c_cflag |= CS7;
	else if (dataBits == 8) settings.c_cflag |= CS8;
	else return IL2X_SERIAL_INVALID;

	if (stopBits == IL2X_SERIAL_STOP_ONE) settings.c_cflag &= ~(unsigned long)CSTOPB;
	else if (stopBits == IL2X_SERIAL_STOP_TWO) settings.c_cflag |= CSTOPB;
	else return IL2X_SERIAL_INVALID; /* 1.5 stop bits are not available */

	if (parity == IL2X_SERIAL_PARITY_NONE)
	{
		settings.c_cflag &= ~(unsigned long)PARENB;
	}
	else if (parity == IL2X_SERIAL_PARITY_ODD)
	{
		settings.c_cflag |= PARENB | PARODD;
	}
	else if (parity == IL2X_SERIAL_PARITY_EVEN)
	{
		settings.c_cflag |= PARENB;
		settings.c_cflag &= ~(unsigned long)PARODD;
	}
	else
	{
		return IL2X_SERIAL_INVALID; /* mark/space not portable */
	}

	settings.c_cflag |= CLOCAL | CREAD;
#ifdef CRTSCTS
	settings.c_cflag &= ~(unsigned long)CRTSCTS;
#endif
	settings.c_iflag &= ~(unsigned long)(IXON | IXOFF | IXANY);

	if (handshake == IL2X_SERIAL_HANDSHAKE_REQUEST_TO_SEND || handshake == IL2X_SERIAL_HANDSHAKE_REQUEST_TO_SEND_XON_XOFF)
	{
#ifdef CRTSCTS
		settings.c_cflag |= CRTSCTS;
#else
		return IL2X_SERIAL_UNSUPPORTED;
#endif
	}
	if (handshake == IL2X_SERIAL_HANDSHAKE_XON_XOFF || handshake == IL2X_SERIAL_HANDSHAKE_REQUEST_TO_SEND_XON_XOFF)
	{
		settings.c_iflag |= IXON | IXOFF;
	}

	if (readTimeoutMilliseconds < 0)
	{
		settings.c_cc[VMIN] = 1;
		settings.c_cc[VTIME] = 0;
	}
	else if (readTimeoutMilliseconds == 0)
	{
		settings.c_cc[VMIN] = 0;
		settings.c_cc[VTIME] = 0;
	}
	else
	{
		il2x_i32 tenths = (readTimeoutMilliseconds + 99) / 100;
		if (tenths < 1) tenths = 1;
		if (tenths > 255) tenths = 255;
		settings.c_cc[VMIN] = 0;
		settings.c_cc[VTIME] = (cc_t)tenths;
	}

	if (tcsetattr(fd, TCSANOW, &settings) != 0) return il2x_serial_posix_status(errno);
	return IL2X_SERIAL_OK;
}

il2x_i32 il2x_serial_open(
	const il2x_char* name, il2x_i32 nameLength,
	il2x_i32 baudRate, il2x_i32 dataBits, il2x_i32 parity, il2x_i32 stopBits, il2x_i32 handshake,
	il2x_i32 readTimeoutMilliseconds, il2x_i32 writeTimeoutMilliseconds,
	il2x_bool dtrEnable, il2x_bool rtsEnable,
	il2x_serial** port)
{
	char* path;
	int fd;
	il2x_serial* result;
	il2x_i32 status;
	int lines;

	*port = 0;
	path = il2x_serial_posix_path(name, nameLength);
	if (path == 0) return IL2X_SERIAL_ERROR;

	fd = open(path, O_RDWR | O_NOCTTY | O_NONBLOCK);
	free(path);
	if (fd < 0) return il2x_serial_posix_status(errno);

	/* clear O_NONBLOCK after open */
	{
		int flags = fcntl(fd, F_GETFL, 0);
		if (flags >= 0) fcntl(fd, F_SETFL, flags & ~O_NONBLOCK);
	}

	status = il2x_serial_posix_configure(fd, baudRate, dataBits, parity, stopBits, handshake, readTimeoutMilliseconds, writeTimeoutMilliseconds);
	if (status != IL2X_SERIAL_OK)
	{
		close(fd);
		return status;
	}

	lines = 0;
#ifdef TIOCMGET
	if (ioctl(fd, TIOCMGET, &lines) == 0)
	{
#ifdef TIOCM_DTR
		if (dtrEnable) lines |= TIOCM_DTR; else lines &= ~TIOCM_DTR;
#endif
#ifdef TIOCM_RTS
		if (handshake == IL2X_SERIAL_HANDSHAKE_NONE || handshake == IL2X_SERIAL_HANDSHAKE_XON_XOFF)
		{
			if (rtsEnable) lines |= TIOCM_RTS; else lines &= ~TIOCM_RTS;
		}
#endif
		ioctl(fd, TIOCMSET, &lines);
	}
#else
	(void)dtrEnable;
	(void)rtsEnable;
#endif

	result = (il2x_serial*)malloc(sizeof(il2x_serial));
	if (result == 0)
	{
		close(fd);
		return IL2X_SERIAL_ERROR;
	}
	result->fd = fd;
	*port = result;
	return IL2X_SERIAL_OK;
}

il2x_i32 il2x_serial_configure(
	il2x_serial* port,
	il2x_i32 baudRate, il2x_i32 dataBits, il2x_i32 parity, il2x_i32 stopBits, il2x_i32 handshake,
	il2x_i32 readTimeoutMilliseconds, il2x_i32 writeTimeoutMilliseconds)
{
	if (port == 0 || port->fd < 0) return IL2X_SERIAL_ERROR;
	return il2x_serial_posix_configure(port->fd, baudRate, dataBits, parity, stopBits, handshake, readTimeoutMilliseconds, writeTimeoutMilliseconds);
}

il2x_i32 il2x_serial_set_dtr(il2x_serial* port, il2x_bool enabled)
{
#ifdef TIOCMGET
	int lines;
	if (port == 0 || port->fd < 0) return IL2X_SERIAL_ERROR;
	if (ioctl(port->fd, TIOCMGET, &lines) != 0) return il2x_serial_posix_status(errno);
	if (enabled) lines |= TIOCM_DTR; else lines &= ~TIOCM_DTR;
	if (ioctl(port->fd, TIOCMSET, &lines) != 0) return il2x_serial_posix_status(errno);
	return IL2X_SERIAL_OK;
#else
	(void)port; (void)enabled;
	return IL2X_SERIAL_UNSUPPORTED;
#endif
}

il2x_i32 il2x_serial_set_rts(il2x_serial* port, il2x_bool enabled)
{
#ifdef TIOCMGET
	int lines;
	if (port == 0 || port->fd < 0) return IL2X_SERIAL_ERROR;
	if (ioctl(port->fd, TIOCMGET, &lines) != 0) return il2x_serial_posix_status(errno);
	if (enabled) lines |= TIOCM_RTS; else lines &= ~TIOCM_RTS;
	if (ioctl(port->fd, TIOCMSET, &lines) != 0) return il2x_serial_posix_status(errno);
	return IL2X_SERIAL_OK;
#else
	(void)port; (void)enabled;
	return IL2X_SERIAL_UNSUPPORTED;
#endif
}

il2x_i32 il2x_serial_set_break(il2x_serial* port, il2x_bool enabled)
{
	if (port == 0 || port->fd < 0) return IL2X_SERIAL_ERROR;
	if (enabled)
	{
		if (tcsendbreak(port->fd, 0) != 0) return il2x_serial_posix_status(errno);
	}
	return IL2X_SERIAL_OK;
}

il2x_i32 il2x_serial_get_modem_status(il2x_serial* port, il2x_bool* cts, il2x_bool* dsr, il2x_bool* cd, il2x_bool* ring)
{
#ifdef TIOCMGET
	int lines;
	if (port == 0 || port->fd < 0) return IL2X_SERIAL_ERROR;
	if (ioctl(port->fd, TIOCMGET, &lines) != 0) return il2x_serial_posix_status(errno);
	if (cts != 0) *cts = (lines & TIOCM_CTS) != 0;
	if (dsr != 0) *dsr = (lines & TIOCM_DSR) != 0;
	if (cd != 0) *cd = (lines & TIOCM_CD) != 0;
	if (ring != 0) *ring = (lines & TIOCM_RI) != 0;
	return IL2X_SERIAL_OK;
#else
	(void)port;
	if (cts != 0) *cts = 0;
	if (dsr != 0) *dsr = 0;
	if (cd != 0) *cd = 0;
	if (ring != 0) *ring = 0;
	return IL2X_SERIAL_UNSUPPORTED;
#endif
}

il2x_i32 il2x_serial_bytes_to_read(il2x_serial* port)
{
#ifdef FIONREAD
	int available = 0;
	if (port == 0 || port->fd < 0) return -1;
	if (ioctl(port->fd, FIONREAD, &available) != 0) return -1;
	return available;
#else
	(void)port;
	return 0;
#endif
}

il2x_i32 il2x_serial_read(il2x_serial* port, void* buffer, il2x_i32 count)
{
	ssize_t readCount;
	volatile void* keep = buffer;
	if (port == 0 || port->fd < 0 || buffer == 0 || count < 0) return -1;
	if (count == 0) return 0;
	il2x_gc_set_blocking_root((void*)keep);
	il2x_gc_blocking_enter();
	readCount = read(port->fd, (void*)keep, (size_t)count);
	if (readCount < 0)
	{
		int err = errno;
		il2x_gc_blocking_leave();
		(void)keep;
		if (err == EINTR) return il2x_serial_read(port, buffer, count);
		if (err == EAGAIN || err == EWOULDBLOCK) return 0;
		return -1;
	}
	il2x_gc_blocking_leave();
	(void)keep;
	return (il2x_i32)readCount;
}

il2x_bool il2x_serial_write(il2x_serial* port, const void* buffer, il2x_i32 count)
{
	volatile const unsigned char* bytes;
	il2x_i32 total;
	if (port == 0 || port->fd < 0 || (buffer == 0 && count != 0) || count < 0) return 0;
	if (count == 0) return 1;
	bytes = (const unsigned char*)buffer;
	total = 0;
	while (total < count)
	{
		ssize_t written;
		il2x_gc_set_blocking_root((void*)bytes);
		il2x_gc_blocking_enter();
		written = write(port->fd, (const void*)(bytes + total), (size_t)(count - total));
		if (written < 0)
		{
			int err = errno;
			il2x_gc_blocking_leave();
			if (err == EINTR) continue;
			return 0;
		}
		il2x_gc_blocking_leave();
		if (written == 0) return 0;
		total += (il2x_i32)written;
	}
	(void)bytes;
	return 1;
}

il2x_bool il2x_serial_discard_in(il2x_serial* port)
{
	if (port == 0 || port->fd < 0) return 0;
	return tcflush(port->fd, TCIFLUSH) == 0;
}

il2x_bool il2x_serial_discard_out(il2x_serial* port)
{
	if (port == 0 || port->fd < 0) return 0;
	return tcflush(port->fd, TCOFLUSH) == 0;
}

il2x_bool il2x_serial_flush(il2x_serial* port)
{
	if (port == 0 || port->fd < 0) return 0;
	return tcdrain(port->fd) == 0;
}

void il2x_serial_close(il2x_serial* port)
{
	if (port == 0) return;
	if (port->fd >= 0) close(port->fd);
	port->fd = -1;
	free(port);
}

#else

struct il2x_serial { int unused; };

il2x_i32 il2x_serial_get_port_names(void* buffer, il2x_i32 capacityBytes, il2x_i32* count)
{
	(void)buffer; (void)capacityBytes;
	*count = 0;
	return IL2X_SERIAL_UNSUPPORTED;
}

il2x_i32 il2x_serial_open(const il2x_char* name, il2x_i32 nameLength, il2x_i32 baudRate, il2x_i32 dataBits, il2x_i32 parity, il2x_i32 stopBits, il2x_i32 handshake, il2x_i32 readTimeoutMilliseconds, il2x_i32 writeTimeoutMilliseconds, il2x_bool dtrEnable, il2x_bool rtsEnable, il2x_serial** port)
{
	(void)name; (void)nameLength; (void)baudRate; (void)dataBits; (void)parity; (void)stopBits; (void)handshake;
	(void)readTimeoutMilliseconds; (void)writeTimeoutMilliseconds; (void)dtrEnable; (void)rtsEnable;
	*port = 0;
	return IL2X_SERIAL_UNSUPPORTED;
}

il2x_i32 il2x_serial_configure(il2x_serial* port, il2x_i32 baudRate, il2x_i32 dataBits, il2x_i32 parity, il2x_i32 stopBits, il2x_i32 handshake, il2x_i32 readTimeoutMilliseconds, il2x_i32 writeTimeoutMilliseconds)
{
	(void)port; (void)baudRate; (void)dataBits; (void)parity; (void)stopBits; (void)handshake;
	(void)readTimeoutMilliseconds; (void)writeTimeoutMilliseconds;
	return IL2X_SERIAL_UNSUPPORTED;
}

il2x_i32 il2x_serial_set_dtr(il2x_serial* port, il2x_bool enabled) { (void)port; (void)enabled; return IL2X_SERIAL_UNSUPPORTED; }
il2x_i32 il2x_serial_set_rts(il2x_serial* port, il2x_bool enabled) { (void)port; (void)enabled; return IL2X_SERIAL_UNSUPPORTED; }
il2x_i32 il2x_serial_set_break(il2x_serial* port, il2x_bool enabled) { (void)port; (void)enabled; return IL2X_SERIAL_UNSUPPORTED; }
il2x_i32 il2x_serial_get_modem_status(il2x_serial* port, il2x_bool* cts, il2x_bool* dsr, il2x_bool* cd, il2x_bool* ring)
{
	(void)port;
	if (cts) *cts = 0; if (dsr) *dsr = 0; if (cd) *cd = 0; if (ring) *ring = 0;
	return IL2X_SERIAL_UNSUPPORTED;
}
il2x_i32 il2x_serial_bytes_to_read(il2x_serial* port) { (void)port; return -1; }
il2x_i32 il2x_serial_read(il2x_serial* port, void* buffer, il2x_i32 count) { (void)port; (void)buffer; (void)count; return -1; }
il2x_bool il2x_serial_write(il2x_serial* port, const void* buffer, il2x_i32 count) { (void)port; (void)buffer; (void)count; return 0; }
il2x_bool il2x_serial_discard_in(il2x_serial* port) { (void)port; return 0; }
il2x_bool il2x_serial_discard_out(il2x_serial* port) { (void)port; return 0; }
il2x_bool il2x_serial_flush(il2x_serial* port) { (void)port; return 0; }
void il2x_serial_close(il2x_serial* port) { (void)port; }

#endif
