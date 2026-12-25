/*
 * IL2X named pipes. See il2x_pipe.h.
 *
 * Define IL2X_NO_PIPES to build without pipes on a platform that would have them.
 */
#include "il2x_pipe.h"
#include "il2x_runtime.h"

#include <stdlib.h>
#include <string.h>

#if defined(IL2X_NO_PIPES)
#define IL2X_PIPE_NONE 1
#elif defined(_WIN32)
#define IL2X_PIPE_WINDOWS 1
#elif defined(__unix__) || defined(__unix) || defined(__APPLE__)
#define IL2X_PIPE_POSIX 1
#else
#define IL2X_PIPE_NONE 1
#endif

#if defined(IL2X_PIPE_WINDOWS)

/*
 * ==== Windows ====
 *
 * Declared here instead of including <windows.h> (see il2x_time.c / il2x_file.c).
 */
#if !defined(_WINDOWS_) && !defined(_WINDOWS_H)
__declspec(dllimport) void* __stdcall CreateNamedPipeW(const wchar_t* name, unsigned long openMode, unsigned long pipeMode, unsigned long maxInstances, unsigned long outBufferSize, unsigned long inBufferSize, unsigned long defaultTimeout, void* security);
__declspec(dllimport) int __stdcall ConnectNamedPipe(void* handle, void* overlapped);
__declspec(dllimport) int __stdcall DisconnectNamedPipe(void* handle);
__declspec(dllimport) void* __stdcall CreateFileW(const wchar_t* fileName, unsigned long access, unsigned long share, void* security, unsigned long creation, unsigned long flags, void* templateFile);
__declspec(dllimport) int __stdcall WaitNamedPipeW(const wchar_t* name, unsigned long timeout);
__declspec(dllimport) int __stdcall ReadFile(void* handle, void* buffer, unsigned long count, unsigned long* read, void* overlapped);
__declspec(dllimport) int __stdcall WriteFile(void* handle, const void* buffer, unsigned long count, unsigned long* written, void* overlapped);
__declspec(dllimport) int __stdcall FlushFileBuffers(void* handle);
__declspec(dllimport) int __stdcall CloseHandle(void* handle);
__declspec(dllimport) unsigned long __stdcall GetLastError(void);
__declspec(dllimport) void __stdcall Sleep(unsigned long milliseconds);
#endif

#define IL2X_PIPE_INVALID_HANDLE ((void*)(il2x_native_int)-1)
#define IL2X_PIPE_ERROR_PIPE_BUSY 231UL
#define IL2X_PIPE_ERROR_PIPE_CONNECTED 535UL
#define IL2X_PIPE_ERROR_NO_DATA 232UL
#define IL2X_PIPE_ERROR_BROKEN_PIPE 109UL
#define IL2X_PIPE_ERROR_FILE_NOT_FOUND 2UL
#define IL2X_PIPE_ERROR_ACCESS_DENIED 5UL
#define IL2X_PIPE_ERROR_SEM_TIMEOUT 121UL

#define IL2X_PIPE_ACCESS_INBOUND  0x00000001UL
#define IL2X_PIPE_ACCESS_OUTBOUND 0x00000002UL
#define IL2X_PIPE_ACCESS_DUPLEX   0x00000003UL
#define IL2X_PIPE_TYPE_BYTE       0x00000000UL
#define IL2X_PIPE_TYPE_MESSAGE    0x00000004UL
#define IL2X_PIPE_READMODE_BYTE   0x00000000UL
#define IL2X_PIPE_READMODE_MESSAGE 0x00000002UL
#define IL2X_PIPE_WAIT            0x00000000UL
#define IL2X_PIPE_UNLIMITED_INSTANCES 255UL

#define IL2X_PIPE_GENERIC_READ  0x80000000UL
#define IL2X_PIPE_GENERIC_WRITE 0x40000000UL
#define IL2X_PIPE_OPEN_EXISTING 3UL
#define IL2X_PIPE_FILE_FLAG_FIRST_PIPE_INSTANCE 0x00080000UL

struct il2x_pipe
{
	void* handle;
	int isServer;
	int connected;
	int direction;
};

/* "\\.\pipe\" + name, zero terminated; released with free. */
static wchar_t* il2x_pipe_windows_path(const il2x_char* name, il2x_i32 nameLength)
{
	static const wchar_t prefix[] = L"\\\\.\\pipe\\";
	const size_t prefixLength = 9;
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

static il2x_i32 il2x_pipe_windows_status(unsigned long error)
{
	if (error == IL2X_PIPE_ERROR_FILE_NOT_FOUND) return IL2X_PIPE_NOT_FOUND;
	if (error == IL2X_PIPE_ERROR_ACCESS_DENIED) return IL2X_PIPE_ACCESS_DENIED;
	if (error == IL2X_PIPE_ERROR_PIPE_BUSY) return IL2X_PIPE_BUSY;
	if (error == IL2X_PIPE_ERROR_SEM_TIMEOUT) return IL2X_PIPE_TIMEOUT;
	if (error == IL2X_PIPE_ERROR_BROKEN_PIPE || error == IL2X_PIPE_ERROR_NO_DATA) return IL2X_PIPE_DISCONNECTED;
	return IL2X_PIPE_ERROR;
}

static unsigned long il2x_pipe_windows_open_mode(il2x_i32 direction)
{
	if (direction == IL2X_PIPE_DIRECTION_IN) return IL2X_PIPE_ACCESS_INBOUND;
	if (direction == IL2X_PIPE_DIRECTION_OUT) return IL2X_PIPE_ACCESS_OUTBOUND;
	return IL2X_PIPE_ACCESS_DUPLEX;
}

static unsigned long il2x_pipe_windows_client_access(il2x_i32 direction)
{
	/* the client's In is reading from the server's Out */
	if (direction == IL2X_PIPE_DIRECTION_IN) return IL2X_PIPE_GENERIC_READ;
	if (direction == IL2X_PIPE_DIRECTION_OUT) return IL2X_PIPE_GENERIC_WRITE;
	return IL2X_PIPE_GENERIC_READ | IL2X_PIPE_GENERIC_WRITE;
}

il2x_i32 il2x_pipe_server_create(const il2x_char* name, il2x_i32 nameLength, il2x_i32 direction, il2x_i32 transmissionMode, il2x_i32 maxInstances, il2x_i32 bufferSize, il2x_pipe** pipe)
{
	wchar_t* path;
	void* handle;
	unsigned long openMode;
	unsigned long pipeMode;
	unsigned long instances;
	unsigned long size;
	il2x_pipe* result;

	*pipe = 0;
	if (name == 0 || nameLength <= 0 || bufferSize < 0) return IL2X_PIPE_ERROR;
	if (direction < IL2X_PIPE_DIRECTION_IN || direction > IL2X_PIPE_DIRECTION_INOUT) return IL2X_PIPE_ERROR;
	if (transmissionMode != IL2X_PIPE_MODE_BYTE && transmissionMode != IL2X_PIPE_MODE_MESSAGE) return IL2X_PIPE_ERROR;

	path = il2x_pipe_windows_path(name, nameLength);
	if (path == 0) return IL2X_PIPE_ERROR;

	openMode = il2x_pipe_windows_open_mode(direction);
	pipeMode = IL2X_PIPE_WAIT | (transmissionMode == IL2X_PIPE_MODE_MESSAGE ? (IL2X_PIPE_TYPE_MESSAGE | IL2X_PIPE_READMODE_MESSAGE) : (IL2X_PIPE_TYPE_BYTE | IL2X_PIPE_READMODE_BYTE));
	instances = maxInstances == IL2X_PIPE_MAX_INSTANCES || maxInstances <= 0 ? IL2X_PIPE_UNLIMITED_INSTANCES : (unsigned long)maxInstances;
	if (instances > IL2X_PIPE_UNLIMITED_INSTANCES) instances = IL2X_PIPE_UNLIMITED_INSTANCES;
	size = bufferSize == 0 ? 4096UL : (unsigned long)bufferSize;

	handle = CreateNamedPipeW(path, openMode, pipeMode, instances, size, size, 0, 0);
	free(path);
	if (handle == 0 || handle == IL2X_PIPE_INVALID_HANDLE) return il2x_pipe_windows_status(GetLastError());

	result = (il2x_pipe*)malloc(sizeof(il2x_pipe));
	if (result == 0)
	{
		CloseHandle(handle);
		return IL2X_PIPE_ERROR;
	}
	result->handle = handle;
	result->isServer = 1;
	result->connected = 0;
	result->direction = direction;
	*pipe = result;
	return IL2X_PIPE_OK;
}

il2x_i32 il2x_pipe_server_wait(il2x_pipe* pipe)
{
	unsigned long error;

	if (pipe == 0 || pipe->handle == 0 || !pipe->isServer) return IL2X_PIPE_ERROR;
	if (pipe->connected) return IL2X_PIPE_ERROR;

	/* waits for a client: a collection does not wait for this thread meanwhile */
	il2x_gc_blocking_enter();
	error = ConnectNamedPipe(pipe->handle, 0) ? 0 : GetLastError();
	il2x_gc_blocking_leave();

	/* a client that connected between CreateNamedPipe and ConnectNamedPipe is fine */
	if (error == 0 || error == IL2X_PIPE_ERROR_PIPE_CONNECTED)
	{
		pipe->connected = 1;
		return IL2X_PIPE_OK;
	}
	return il2x_pipe_windows_status(error);
}

/*
 * Waits until the pipe has a free instance. A collection does not wait for this thread meanwhile; the
 * error of the wait is read before the collector is told that the thread runs again, which calls into the
 * system.
 */
static int il2x_pipe_windows_wait(const wchar_t* path, unsigned long milliseconds, unsigned long* error)
{
	int free_instance;
	il2x_gc_blocking_enter();
	free_instance = WaitNamedPipeW(path, milliseconds);
	*error = free_instance ? 0 : GetLastError();
	il2x_gc_blocking_leave();
	return free_instance;
}

il2x_i32 il2x_pipe_server_disconnect(il2x_pipe* pipe)
{
	if (pipe == 0 || pipe->handle == 0 || !pipe->isServer) return IL2X_PIPE_ERROR;
	if (!pipe->connected) return IL2X_PIPE_ERROR;
	if (!DisconnectNamedPipe(pipe->handle)) return il2x_pipe_windows_status(GetLastError());
	pipe->connected = 0;
	return IL2X_PIPE_OK;
}

il2x_i32 il2x_pipe_client_connect(const il2x_char* name, il2x_i32 nameLength, il2x_i32 direction, il2x_i32 timeoutMilliseconds, il2x_pipe** pipe)
{
	wchar_t* path;
	void* handle;
	unsigned long access;
	unsigned long waited;
	unsigned long error;
	il2x_pipe* result;
	il2x_i32 remaining;

	*pipe = 0;
	if (name == 0 || nameLength <= 0) return IL2X_PIPE_ERROR;
	if (direction < IL2X_PIPE_DIRECTION_IN || direction > IL2X_PIPE_DIRECTION_INOUT) return IL2X_PIPE_ERROR;

	path = il2x_pipe_windows_path(name, nameLength);
	if (path == 0) return IL2X_PIPE_ERROR;

	access = il2x_pipe_windows_client_access(direction);
	remaining = timeoutMilliseconds;
	waited = 0;
	error = 0;

	for (;;)
	{
		handle = CreateFileW(path, access, 0, 0, IL2X_PIPE_OPEN_EXISTING, 0, 0);
		if (handle != 0 && handle != IL2X_PIPE_INVALID_HANDLE) break;

		if (GetLastError() != IL2X_PIPE_ERROR_PIPE_BUSY)
		{
			il2x_i32 status = il2x_pipe_windows_status(GetLastError());
			free(path);
			return status;
		}

		if (timeoutMilliseconds == 0)
		{
			free(path);
			return IL2X_PIPE_BUSY;
		}

		if (timeoutMilliseconds < 0)
		{
			if (!il2x_pipe_windows_wait(path, 0xFFFFFFFFUL, &error))
			{
				il2x_i32 status = il2x_pipe_windows_status(error);
				free(path);
				return status == IL2X_PIPE_ERROR ? IL2X_PIPE_TIMEOUT : status;
			}
			continue;
		}

		if (remaining <= 0)
		{
			free(path);
			return IL2X_PIPE_TIMEOUT;
		}

		waited = remaining > 50 ? 50UL : (unsigned long)remaining;
		if (!il2x_pipe_windows_wait(path, waited, &error))
		{
			if (error == IL2X_PIPE_ERROR_SEM_TIMEOUT)
			{
				remaining -= (il2x_i32)waited;
				continue;
			}
			{
				il2x_i32 status = il2x_pipe_windows_status(error);
				free(path);
				return status;
			}
		}
		remaining -= (il2x_i32)waited;
	}

	free(path);
	result = (il2x_pipe*)malloc(sizeof(il2x_pipe));
	if (result == 0)
	{
		CloseHandle(handle);
		return IL2X_PIPE_ERROR;
	}
	result->handle = handle;
	result->isServer = 0;
	result->connected = 1;
	result->direction = direction;
	*pipe = result;
	return IL2X_PIPE_OK;
}

il2x_bool il2x_pipe_is_connected(il2x_pipe* pipe)
{
	return pipe != 0 && pipe->connected != 0;
}

il2x_i32 il2x_pipe_read(il2x_pipe* pipe, void* buffer, il2x_i32 count)
{
	unsigned long read;
	volatile void* keep = buffer;

	if (pipe == 0 || pipe->handle == 0 || !pipe->connected || buffer == 0 || count < 0) return -1;
	if (count == 0) return 0;
	il2x_gc_set_blocking_root((void*)keep);
	il2x_gc_blocking_enter();
	if (!ReadFile(pipe->handle, (void*)keep, (unsigned long)count, &read, 0))
	{
		unsigned long error = GetLastError();
		il2x_gc_blocking_leave();
		(void)keep;
		if (error == IL2X_PIPE_ERROR_BROKEN_PIPE || error == IL2X_PIPE_ERROR_NO_DATA)
		{
			pipe->connected = 0;
			return 0;
		}
		return -1;
	}
	il2x_gc_blocking_leave();
	(void)keep;
	return (il2x_i32)read;
}

il2x_bool il2x_pipe_write(il2x_pipe* pipe, const void* buffer, il2x_i32 count)
{
	unsigned long written;
	volatile const unsigned char* bytes;
	il2x_i32 total;

	if (pipe == 0 || pipe->handle == 0 || !pipe->connected || (buffer == 0 && count != 0) || count < 0) return 0;
	if (count == 0) return 1;

	bytes = (const unsigned char*)buffer;
	total = 0;
	while (total < count)
	{
		il2x_gc_set_blocking_root((void*)bytes);
		il2x_gc_blocking_enter();
		if (!WriteFile(pipe->handle, (const void*)(bytes + total), (unsigned long)(count - total), &written, 0))
		{
			unsigned long error = GetLastError();
			il2x_gc_blocking_leave();
			if (error == IL2X_PIPE_ERROR_BROKEN_PIPE || error == IL2X_PIPE_ERROR_NO_DATA) pipe->connected = 0;
			return 0;
		}
		il2x_gc_blocking_leave();
		if (written == 0) return 0;
		total += (il2x_i32)written;
	}
	(void)bytes;
	return 1;
}

void il2x_pipe_close(il2x_pipe* pipe)
{
	if (pipe == 0) return;
	if (pipe->handle != 0 && pipe->handle != IL2X_PIPE_INVALID_HANDLE) CloseHandle(pipe->handle);
	pipe->handle = 0;
	pipe->connected = 0;
	free(pipe);
}

#elif defined(IL2X_PIPE_POSIX)

/*
 * ==== POSIX ====
 *
 * Named pipes of .NET Core are Unix domain sockets, not FIFOs: a FIFO has no connection and no
 * duplex wait that matches WaitForConnection. The path is the name when it starts with '/', otherwise
 * "CoreFxPipe_<name>" in the directory for temporary files as .NET has it (Path.GetTempPath: what the
 * variable TMPDIR names, "/tmp" without it), which is the path .NET uses. macOS sets TMPDIR for every
 * user, so the path is not in "/tmp" there.
 */
#include <errno.h>
#include <fcntl.h>
#include <unistd.h>
#include <sys/socket.h>
#include <sys/un.h>
#include <sys/time.h>
#include <poll.h>

struct il2x_pipe
{
	int fd;           /* listening socket (server not connected) or the connected one */
	int listenFd;     /* listening socket kept after accept, or -1 for a client */
	                  /* A server has a connection of its own to close exactly while fd is not listenFd, whatever
	                     'connected' says: the other end closing clears 'connected' and leaves the descriptor open. */
	int connected;
	int isServer;
	int direction;
	char* path;       /* server: the bound path, so Disconnect can listen again; otherwise 0 */
};

/* The path as UTF-8, zero terminated; released with free. */
static char* il2x_pipe_posix_path(const il2x_char* name, il2x_i32 nameLength)
{
	static const char stem[] = "CoreFxPipe_";
	const size_t stemLength = sizeof(stem) - 1;
	const char* directory = getenv("TMPDIR");
	size_t directoryLength;
	unsigned char* result;
	size_t size = 0;
	size_t capacity;
	il2x_i32 i = 0;
	int absolute;

	if (nameLength <= 0) return 0;
	if (directory == 0 || directory[0] == 0) directory = "/tmp/";
	directoryLength = strlen(directory);
	absolute = name[0] == (il2x_char)'/';
	capacity = (absolute ? 0 : directoryLength + 1 + stemLength) + (size_t)nameLength * 3 + 1;
	result = (unsigned char*)malloc(capacity);
	if (result == 0) return 0;

	if (!absolute)
	{
		memcpy(result, directory, directoryLength);
		size = directoryLength;
		if (result[size - 1] != '/') result[size++] = '/';
		memcpy(result + size, stem, stemLength);
		size += stemLength;
	}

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

		if (unit < 0x80)
		{
			result[size++] = (unsigned char)unit;
		}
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

static il2x_i32 il2x_pipe_posix_status(int error)
{
	if (error == ENOENT) return IL2X_PIPE_NOT_FOUND;
	if (error == EACCES || error == EPERM) return IL2X_PIPE_ACCESS_DENIED;
	if (error == EAGAIN || error == EWOULDBLOCK || error == EINPROGRESS) return IL2X_PIPE_BUSY;
	if (error == ETIMEDOUT) return IL2X_PIPE_TIMEOUT;
	if (error == ECONNREFUSED || error == EPIPE || error == ENOTCONN || error == ECONNRESET) return IL2X_PIPE_DISCONNECTED;
	return IL2X_PIPE_ERROR;
}

static int il2x_pipe_posix_bind(int fd, const char* path)
{
	struct sockaddr_un address;
	size_t length;

	length = strlen(path);
	if (length >= sizeof(address.sun_path)) return IL2X_PIPE_ERROR;

	memset(&address, 0, sizeof(address));
	address.sun_family = AF_UNIX;
	memcpy(address.sun_path, path, length + 1);

	/* a leftover socket file from a crash would keep the name taken */
	unlink(path);
	if (bind(fd, (struct sockaddr*)&address, (socklen_t)(offsetof(struct sockaddr_un, sun_path) + length + 1)) != 0)
	{
		return il2x_pipe_posix_status(errno);
	}
	return IL2X_PIPE_OK;
}

il2x_i32 il2x_pipe_server_create(const il2x_char* name, il2x_i32 nameLength, il2x_i32 direction, il2x_i32 transmissionMode, il2x_i32 maxInstances, il2x_i32 bufferSize, il2x_pipe** pipe)
{
	char* path;
	int fd;
	il2x_i32 status;
	il2x_pipe* result;
	(void)maxInstances;
	(void)bufferSize;

	*pipe = 0;
	if (name == 0 || nameLength <= 0) return IL2X_PIPE_ERROR;
	if (direction < IL2X_PIPE_DIRECTION_IN || direction > IL2X_PIPE_DIRECTION_INOUT) return IL2X_PIPE_ERROR;
	if (transmissionMode == IL2X_PIPE_MODE_MESSAGE) return IL2X_PIPE_UNSUPPORTED;
	if (transmissionMode != IL2X_PIPE_MODE_BYTE) return IL2X_PIPE_ERROR;

	path = il2x_pipe_posix_path(name, nameLength);
	if (path == 0) return IL2X_PIPE_ERROR;

	fd = socket(AF_UNIX, SOCK_STREAM, 0);
	if (fd < 0)
	{
		free(path);
		return il2x_pipe_posix_status(errno);
	}

	status = il2x_pipe_posix_bind(fd, path);
	if (status != IL2X_PIPE_OK)
	{
		close(fd);
		free(path);
		return status;
	}

	if (listen(fd, 1) != 0)
	{
		status = il2x_pipe_posix_status(errno);
		close(fd);
		unlink(path);
		free(path);
		return status;
	}

	result = (il2x_pipe*)malloc(sizeof(il2x_pipe));
	if (result == 0)
	{
		close(fd);
		unlink(path);
		free(path);
		return IL2X_PIPE_ERROR;
	}
	result->fd = fd;
	result->listenFd = fd;
	result->connected = 0;
	result->isServer = 1;
	result->direction = direction;
	result->path = path;
	*pipe = result;
	return IL2X_PIPE_OK;
}

il2x_i32 il2x_pipe_server_wait(il2x_pipe* pipe)
{
	int accepted;
	int error;

	if (pipe == 0 || pipe->listenFd < 0 || !pipe->isServer) return IL2X_PIPE_ERROR;
	if (pipe->connected) return IL2X_PIPE_ERROR;

	/* the connection of a client that has closed its end, which nothing disconnected */
	if (pipe->fd >= 0 && pipe->fd != pipe->listenFd) close(pipe->fd);
	pipe->fd = pipe->listenFd;

	/* waits for a client: a collection does not wait for this thread meanwhile */
	il2x_gc_blocking_enter();
	accepted = accept(pipe->listenFd, 0, 0);
	error = errno;
	il2x_gc_blocking_leave();
	if (accepted < 0) return il2x_pipe_posix_status(error);

	pipe->fd = accepted;
	pipe->connected = 1;
	return IL2X_PIPE_OK;
}

il2x_i32 il2x_pipe_server_disconnect(il2x_pipe* pipe)
{
	if (pipe == 0 || !pipe->isServer || pipe->listenFd < 0) return IL2X_PIPE_ERROR;
	if (!pipe->connected) return IL2X_PIPE_ERROR;

	if (pipe->fd >= 0 && pipe->fd != pipe->listenFd) close(pipe->fd);
	pipe->fd = pipe->listenFd;
	pipe->connected = 0;
	return IL2X_PIPE_OK;
}

il2x_i32 il2x_pipe_client_connect(const il2x_char* name, il2x_i32 nameLength, il2x_i32 direction, il2x_i32 timeoutMilliseconds, il2x_pipe** pipe)
{
	char* path;
	int fd;
	int connected;
	int error;
	struct sockaddr_un address;
	size_t length;
	il2x_pipe* result;
	il2x_i32 remaining;
	struct timeval start;
	struct timeval now;

	*pipe = 0;
	if (name == 0 || nameLength <= 0) return IL2X_PIPE_ERROR;
	if (direction < IL2X_PIPE_DIRECTION_IN || direction > IL2X_PIPE_DIRECTION_INOUT) return IL2X_PIPE_ERROR;

	path = il2x_pipe_posix_path(name, nameLength);
	if (path == 0) return IL2X_PIPE_ERROR;

	length = strlen(path);
	if (length >= sizeof(address.sun_path))
	{
		free(path);
		return IL2X_PIPE_ERROR;
	}

	memset(&address, 0, sizeof(address));
	address.sun_family = AF_UNIX;
	memcpy(address.sun_path, path, length + 1);
	free(path);

	remaining = timeoutMilliseconds;
	if (timeoutMilliseconds >= 0) gettimeofday(&start, 0);

	for (;;)
	{
		fd = socket(AF_UNIX, SOCK_STREAM, 0);
		if (fd < 0) return il2x_pipe_posix_status(errno);

		/* the connection and the pauses between two tries are waits: a collection does not wait for this thread */
		il2x_gc_blocking_enter();
		connected = connect(fd, (struct sockaddr*)&address, (socklen_t)(offsetof(struct sockaddr_un, sun_path) + length + 1));
		error = errno;
		il2x_gc_blocking_leave();
		if (connected == 0) break;

		{
			close(fd);
			if (error != ENOENT && error != ECONNREFUSED)
			{
				return il2x_pipe_posix_status(error);
			}
		}

		if (timeoutMilliseconds == 0) return IL2X_PIPE_NOT_FOUND;
		if (timeoutMilliseconds < 0)
		{
			il2x_gc_blocking_enter();
			poll(0, 0, 20);
			il2x_gc_blocking_leave();
			continue;
		}

		gettimeofday(&now, 0);
		remaining = timeoutMilliseconds - (il2x_i32)((now.tv_sec - start.tv_sec) * 1000 + (now.tv_usec - start.tv_usec) / 1000);
		if (remaining <= 0) return IL2X_PIPE_TIMEOUT;
		il2x_gc_blocking_enter();
		poll(0, 0, remaining > 20 ? 20 : remaining);
		il2x_gc_blocking_leave();
	}

	result = (il2x_pipe*)malloc(sizeof(il2x_pipe));
	if (result == 0)
	{
		close(fd);
		return IL2X_PIPE_ERROR;
	}
	result->fd = fd;
	result->listenFd = -1;
	result->connected = 1;
	result->isServer = 0;
	result->direction = direction;
	result->path = 0;
	*pipe = result;
	return IL2X_PIPE_OK;
}

il2x_bool il2x_pipe_is_connected(il2x_pipe* pipe)
{
	return pipe != 0 && pipe->connected != 0;
}

il2x_i32 il2x_pipe_read(il2x_pipe* pipe, void* buffer, il2x_i32 count)
{
	ssize_t readCount;
	volatile void* keep = buffer;

	if (pipe == 0 || pipe->fd < 0 || !pipe->connected || buffer == 0 || count < 0) return -1;
	if (count == 0) return 0;

	il2x_gc_set_blocking_root((void*)keep);
	il2x_gc_blocking_enter();
	readCount = read(pipe->fd, (void*)keep, (size_t)count);
	if (readCount < 0)
	{
		int err = errno;
		il2x_gc_blocking_leave();
		(void)keep;
		if (err == EINTR) return il2x_pipe_read(pipe, buffer, count);
		if (err == EPIPE || err == ECONNRESET || err == ENOTCONN)
		{
			pipe->connected = 0;
			return 0;
		}
		return -1;
	}
	il2x_gc_blocking_leave();
	(void)keep;
	if (readCount == 0) pipe->connected = 0;
	return (il2x_i32)readCount;
}

il2x_bool il2x_pipe_write(il2x_pipe* pipe, const void* buffer, il2x_i32 count)
{
	volatile const unsigned char* bytes;
	il2x_i32 total;

	if (pipe == 0 || pipe->fd < 0 || !pipe->connected || (buffer == 0 && count != 0) || count < 0) return 0;
	if (count == 0) return 1;

	bytes = (const unsigned char*)buffer;
	total = 0;
	while (total < count)
	{
		ssize_t written;
		il2x_gc_set_blocking_root((void*)bytes);
		il2x_gc_blocking_enter();
		written = write(pipe->fd, (const void*)(bytes + total), (size_t)(count - total));
		if (written < 0)
		{
			int err = errno;
			il2x_gc_blocking_leave();
			if (err == EINTR) continue;
			if (err == EPIPE || err == ECONNRESET || err == ENOTCONN) pipe->connected = 0;
			return 0;
		}
		il2x_gc_blocking_leave();
		if (written == 0) return 0;
		total += (il2x_i32)written;
	}
	(void)bytes;
	return 1;
}

void il2x_pipe_close(il2x_pipe* pipe)
{
	if (pipe == 0) return;
	/*
	 * Every descriptor is closed once. A second close would close whatever got the number in between: the
	 * connection another thread of the program has just accepted, for example (seen on macOS: a server
	 * whose read then failed with EBADF, when its client closed twice).
	 */
	if (pipe->fd >= 0 && pipe->fd != pipe->listenFd) close(pipe->fd);
	if (pipe->listenFd >= 0) close(pipe->listenFd);
	if (pipe->path != 0)
	{
		unlink(pipe->path);
		free(pipe->path);
	}
	pipe->fd = -1;
	pipe->listenFd = -1;
	pipe->connected = 0;
	free(pipe);
}

#else

/* ==== no pipes ==== */

struct il2x_pipe
{
	int unused;
};

il2x_i32 il2x_pipe_server_create(const il2x_char* name, il2x_i32 nameLength, il2x_i32 direction, il2x_i32 transmissionMode, il2x_i32 maxInstances, il2x_i32 bufferSize, il2x_pipe** pipe)
{
	(void)name; (void)nameLength; (void)direction; (void)transmissionMode; (void)maxInstances; (void)bufferSize;
	*pipe = 0;
	return IL2X_PIPE_UNSUPPORTED;
}

il2x_i32 il2x_pipe_server_wait(il2x_pipe* pipe)
{
	(void)pipe;
	return IL2X_PIPE_UNSUPPORTED;
}

il2x_i32 il2x_pipe_server_disconnect(il2x_pipe* pipe)
{
	(void)pipe;
	return IL2X_PIPE_UNSUPPORTED;
}

il2x_i32 il2x_pipe_client_connect(const il2x_char* name, il2x_i32 nameLength, il2x_i32 direction, il2x_i32 timeoutMilliseconds, il2x_pipe** pipe)
{
	(void)name; (void)nameLength; (void)direction; (void)timeoutMilliseconds;
	*pipe = 0;
	return IL2X_PIPE_UNSUPPORTED;
}

il2x_bool il2x_pipe_is_connected(il2x_pipe* pipe)
{
	(void)pipe;
	return 0;
}

il2x_i32 il2x_pipe_read(il2x_pipe* pipe, void* buffer, il2x_i32 count)
{
	(void)pipe; (void)buffer; (void)count;
	return -1;
}

il2x_bool il2x_pipe_write(il2x_pipe* pipe, const void* buffer, il2x_i32 count)
{
	(void)pipe; (void)buffer; (void)count;
	return 0;
}

void il2x_pipe_close(il2x_pipe* pipe)
{
	(void)pipe;
}

#endif
