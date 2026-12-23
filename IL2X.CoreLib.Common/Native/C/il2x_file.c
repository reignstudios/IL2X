/*
 * IL2X file support implemented on the C standard I/O library, so it works wherever there is a hosted C
 * library. Three things cannot be done in C89 and use the operating system where it is known:
 *
 *   paths            Windows takes UTF-16 paths (_wfopen); everything else gets the path encoded as UTF-8.
 *   large files      fseek and ftell work with 'long', which is 32 bits wide on some platforms. Windows and
 *                    POSIX.1-2001 systems have 64 bit variants; elsewhere files are limited to LONG_MAX bytes.
 *   changing length  _chsize_s on Windows, ftruncate on POSIX.1-2001 systems, unsupported elsewhere.
 *
 * Whether a path exists is asked from the operating system as well where possible; the C library can only
 * try to open the file for reading.
 *
 * Directories and the information about files (the second half of this file) are not part of C at all:
 * Windows and POSIX systems have their own code there, other platforms report that they cannot do it.
 */
#include "il2x_file.h"
#include "il2x_gc.h"

#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <errno.h>

#if defined(_WIN32)

#define IL2X_FILE_WINDOWS 1
#include <io.h>

/* declared here instead of including <windows.h>, see il2x_time.c */
#if !defined(_WINDOWS_) && !defined(_WINDOWS_H)
__declspec(dllimport) unsigned long __stdcall GetFileAttributesW(const wchar_t* path);
__declspec(dllimport) int __stdcall GetFileAttributesExW(const wchar_t* path, int level, void* data);
__declspec(dllimport) void* __stdcall FindFirstFileW(const wchar_t* pattern, void* data);
__declspec(dllimport) int __stdcall FindNextFileW(void* handle, void* data);
__declspec(dllimport) int __stdcall FindClose(void* handle);
__declspec(dllimport) int __stdcall CreateDirectoryW(const wchar_t* path, void* security);
__declspec(dllimport) int __stdcall RemoveDirectoryW(const wchar_t* path);
__declspec(dllimport) unsigned long __stdcall GetCurrentDirectoryW(unsigned long capacity, wchar_t* buffer);
__declspec(dllimport) int __stdcall SetCurrentDirectoryW(const wchar_t* path);
__declspec(dllimport) unsigned long __stdcall GetLastError(void);
#define IL2X_FILE_WIN_LEVEL(level) (level)
#else
#define IL2X_FILE_WIN_LEVEL(level) ((GET_FILEEX_INFO_LEVELS)(level))
#endif

typedef wchar_t il2x_file_path_char;

#elif defined(__unix__) || defined(__unix) || defined(__APPLE__)

/* il2x_platform.h asks for these declarations (_POSIX_C_SOURCE) when the compiler runs in strict ISO C mode */
#define IL2X_FILE_POSIX 1
#include <unistd.h>
#include <sys/types.h>
#include <sys/stat.h>
#include <dirent.h>

/* fseeko, ftello and ftruncate: part of the system since POSIX.1-2001, and only when they are declared */
#if defined(_POSIX_VERSION) && _POSIX_VERSION >= 200112L \
	&& ((defined(_POSIX_C_SOURCE) && _POSIX_C_SOURCE >= 200112L) || (!defined(_POSIX_C_SOURCE) && !defined(__STRICT_ANSI__)))
#define IL2X_FILE_POSIX_2001 1
#endif

typedef char il2x_file_path_char;

#else

typedef char il2x_file_path_char;

#endif

#define IL2X_FILE_LAST_NONE  0
#define IL2X_FILE_LAST_READ  1
#define IL2X_FILE_LAST_WRITE 2

struct il2x_file
{
	FILE* stream;
	int lastOperation; /* C wants a positioning call between reading and writing the same stream */
#if defined(__native_client__)
	/* sel_ldr implements truncate(path) but not ftruncate(fd); keep the path for SetLength. */
	il2x_file_path_char* path;
#endif
};

/* ---- paths ---- */

/* Drop trailing directory separators except for a root path ("/" or "C:\"). */
static void il2x_file_trim_trailing_separators(il2x_file_path_char* path)
{
	size_t n;
	if (path == 0) return;
	n = 0;
	while (path[n] != 0) ++n;
	while (n > 1)
	{
		il2x_file_path_char c = path[n - 1];
		if (c != '/' && c != '\\') break;
		/* keep "C:\" */
		if (n == 3 && path[1] == ':') break;
		path[--n] = 0;
	}
}

/* The path in the form the platform opens files with; released with free. Returns 0 when out of memory. */
static il2x_file_path_char* il2x_file_native_path(const il2x_char* path, il2x_i32 length)
{
#if defined(IL2X_FILE_WINDOWS)
	wchar_t* result = (wchar_t*)malloc(((size_t)length + 1) * sizeof(wchar_t));
	il2x_i32 i;
	if (result == 0) return 0;

	for (i = 0; i < length; ++i) result[i] = (wchar_t)path[i];
	result[length] = 0;
	/* Do not trim on Windows: File.Exists("file/") must stay false like .NET. */
	return result;
#else
	/* UTF-8 needs at most three bytes per UTF-16 code unit */
	unsigned char* result = (unsigned char*)malloc((size_t)length * 3 + 1);
	size_t size = 0;
	il2x_i32 i = 0;
	if (result == 0) return 0;

	while (i < length)
	{
		unsigned long codePoint = path[i++];

		/* combine surrogate pairs; unpaired surrogates become U+FFFD */
		if (codePoint >= 0xD800UL && codePoint <= 0xDBFFUL && i < length && path[i] >= 0xDC00 && path[i] <= 0xDFFF)
		{
			codePoint = 0x10000UL + ((codePoint - 0xD800UL) << 10) + ((unsigned long)path[i++] - 0xDC00UL);
		}
		else if (codePoint >= 0xD800UL && codePoint <= 0xDFFFUL)
		{
			codePoint = 0xFFFDUL;
		}

		if (codePoint < 0x80UL)
		{
			result[size++] = (unsigned char)codePoint;
		}
		else if (codePoint < 0x800UL)
		{
			result[size++] = (unsigned char)(0xC0UL | (codePoint >> 6));
			result[size++] = (unsigned char)(0x80UL | (codePoint & 0x3FUL));
		}
		else if (codePoint < 0x10000UL)
		{
			result[size++] = (unsigned char)(0xE0UL | (codePoint >> 12));
			result[size++] = (unsigned char)(0x80UL | ((codePoint >> 6) & 0x3FUL));
			result[size++] = (unsigned char)(0x80UL | (codePoint & 0x3FUL));
		}
		else
		{
			result[size++] = (unsigned char)(0xF0UL | (codePoint >> 18));
			result[size++] = (unsigned char)(0x80UL | ((codePoint >> 12) & 0x3FUL));
			result[size++] = (unsigned char)(0x80UL | ((codePoint >> 6) & 0x3FUL));
			result[size++] = (unsigned char)(0x80UL | (codePoint & 0x3FUL));
		}
	}
	result[size] = 0;
#if defined(__native_client__) || defined(__EMSCRIPTEN__)
	/* Hosted POSIX-like FS: Directory.Exists("dir/") needs the trailing slash dropped. */
	il2x_file_trim_trailing_separators((char*)result);
#endif
	return (char*)result;
#endif
}

/* fopen with a native path; mode is one of the binary modes of the C library ("rb", "r+b", "wb", "w+b"). */
static FILE* il2x_file_stream_open(const il2x_file_path_char* path, const char* mode)
{
#if defined(IL2X_FILE_WINDOWS)
	wchar_t wideMode[4];
	int i = 0;
	while (i < 3 && mode[i] != 0)
	{
		wideMode[i] = (wchar_t)mode[i];
		++i;
	}
	wideMode[i] = 0;
	return _wfopen(path, wideMode);
#else
	return fopen(path, mode);
#endif
}

/* Whether the path names an existing file that is not a directory. */
static int il2x_file_path_exists(const il2x_file_path_char* path)
{
#if defined(IL2X_FILE_WINDOWS)
	unsigned long attributes = GetFileAttributesW(path);
	return attributes != 0xFFFFFFFFUL && (attributes & 0x10UL) == 0; /* FILE_ATTRIBUTE_DIRECTORY */
#elif defined(IL2X_FILE_POSIX)
	struct stat status;
	return stat(path, &status) == 0 && !S_ISDIR(status.st_mode);
#else
	/* all the C library offers: files that cannot be read look like they do not exist */
	FILE* stream = fopen(path, "rb");
	if (stream == 0) return 0;
	fclose(stream);
	return 1;
#endif
}

/* Why the C library call that just failed did so. C89 does not define these error numbers, hosted libraries do. */
static il2x_i32 il2x_file_error_status(void)
{
#if defined(ENOENT)
	if (errno == ENOENT) return IL2X_FILE_NOT_FOUND;
#endif
#if defined(ENOTDIR)
	if (errno == ENOTDIR) return IL2X_FILE_NOT_FOUND;
#endif
#if defined(EACCES)
	if (errno == EACCES) return IL2X_FILE_ACCESS_DENIED;
#endif
#if defined(EPERM)
	if (errno == EPERM) return IL2X_FILE_ACCESS_DENIED;
#endif
#if defined(EISDIR)
	if (errno == EISDIR) return IL2X_FILE_ACCESS_DENIED;
#endif
#if defined(EROFS)
	if (errno == EROFS) return IL2X_FILE_ACCESS_DENIED;
#endif
#if defined(EEXIST)
	if (errno == EEXIST) return IL2X_FILE_EXISTS;
#endif
	return IL2X_FILE_ERROR;
}

/* ---- positions ---- */

static int il2x_file_stream_seek(FILE* stream, il2x_i64 offset, int origin)
{
#if defined(IL2X_FILE_WINDOWS)
	return _fseeki64(stream, offset, origin);
#elif defined(IL2X_FILE_POSIX_2001)
	if ((il2x_i64)(off_t)offset != offset) return -1;
	return fseeko(stream, (off_t)offset, origin);
#else
	if ((il2x_i64)(long)offset != offset) return -1;
	return fseek(stream, (long)offset, origin);
#endif
}

static il2x_i64 il2x_file_stream_tell(FILE* stream)
{
#if defined(IL2X_FILE_WINDOWS)
	return _ftelli64(stream);
#elif defined(IL2X_FILE_POSIX_2001)
	return (il2x_i64)ftello(stream);
#else
	return (il2x_i64)ftell(stream);
#endif
}

/* ---- open and close ---- */

il2x_i32 il2x_file_open(const il2x_char* path, il2x_i32 pathLength, il2x_i32 mode, il2x_i32 access, il2x_file** file)
{
	il2x_file_path_char* nativePath;
	il2x_file* result;
	FILE* stream = 0;
	il2x_i32 status = IL2X_FILE_OK;
	int readable = (access & IL2X_FILE_ACCESS_READ) != 0;
	int writable = (access & IL2X_FILE_ACCESS_WRITE) != 0;
	int exists;
	int create = 0; /* whether the file is opened as a new, empty file */

	*file = 0;
	nativePath = il2x_file_native_path(path, pathLength);
	if (nativePath == 0) return IL2X_FILE_ERROR;
	exists = il2x_file_path_exists(nativePath);

	switch (mode)
	{
		case IL2X_FILE_MODE_CREATE_NEW:
			create = 1;
			if (exists) status = IL2X_FILE_EXISTS;
			break;

		case IL2X_FILE_MODE_CREATE:
			create = 1;
			break;

		case IL2X_FILE_MODE_OPEN:
			break;

		case IL2X_FILE_MODE_OPEN_OR_CREATE:
		case IL2X_FILE_MODE_APPEND:
			create = !exists;
			break;

		case IL2X_FILE_MODE_TRUNCATE:
			create = 1;
			if (!exists) status = IL2X_FILE_NOT_FOUND;
			break;

		default:
			status = IL2X_FILE_ERROR;
			break;
	}

#if defined(IL2X_FILE_POSIX)
	if (status == IL2X_FILE_OK)
	{
		/* the C library of Linux opens a directory for reading, and only reading from it fails; Windows and .NET do not open one */
		struct stat directory;
		if (stat(nativePath, &directory) == 0 && S_ISDIR(directory.st_mode)) status = IL2X_FILE_ACCESS_DENIED;
	}
#endif

	if (status == IL2X_FILE_OK)
	{
		errno = 0;
		if (create && !writable)
		{
			/* FileMode.OpenOrCreate with read access: the C library only creates files it opens for writing */
			stream = il2x_file_stream_open(nativePath, "wb");
			if (stream != 0)
			{
				fclose(stream);
				stream = il2x_file_stream_open(nativePath, "rb");
			}
		}
		else if (create)
		{
			stream = il2x_file_stream_open(nativePath, readable ? "w+b" : "wb");
		}
		else
		{
			/* there is no mode that only writes and keeps the content; FileStream refuses to read such a file */
			stream = il2x_file_stream_open(nativePath, writable ? "r+b" : "rb");
		}

		if (stream == 0)
		{
			status = il2x_file_error_status();
			if (status == IL2X_FILE_ERROR && !create && !exists) status = IL2X_FILE_NOT_FOUND;
		}
	}

	if (stream == 0)
	{
		free(nativePath);
		return status;
	}

	result = (il2x_file*)malloc(sizeof(il2x_file));
	if (result == 0)
	{
		fclose(stream);
		free(nativePath);
		return IL2X_FILE_ERROR;
	}

	/* FileStream buffers; a second buffer in between would only copy the data once more */
	setvbuf(stream, 0, _IONBF, 0);

	if (mode == IL2X_FILE_MODE_APPEND && il2x_file_stream_seek(stream, 0, SEEK_END) != 0)
	{
		fclose(stream);
		free(nativePath);
		free(result);
		return IL2X_FILE_ERROR;
	}

	result->stream = stream;
	result->lastOperation = IL2X_FILE_LAST_NONE;
#if defined(__native_client__)
	result->path = nativePath;
#else
	free(nativePath);
#endif
	*file = result;
	return IL2X_FILE_OK;
}

il2x_bool il2x_file_close(il2x_file* file)
{
	int failed = fclose(file->stream);
#if defined(__native_client__)
	free(file->path);
#endif
	free(file);
	return (il2x_bool)(failed == 0);
}

/* ---- reading and writing ---- */

il2x_i32 il2x_file_read(il2x_file* file, void* buffer, il2x_i32 count)
{
	size_t read;
	volatile void* keep = buffer;
	if (count <= 0) return 0;

	if (file->lastOperation == IL2X_FILE_LAST_WRITE && fseek(file->stream, 0L, SEEK_CUR) != 0) return -1;
	file->lastOperation = IL2X_FILE_LAST_READ;

	il2x_gc_set_blocking_root((void*)keep);
	il2x_gc_blocking_enter();
	read = fread((void*)keep, 1, (size_t)count, file->stream);
	il2x_gc_blocking_leave();
	(void)keep;
	if (read == 0 && ferror(file->stream))
	{
		clearerr(file->stream);
		return -1;
	}

	/* the end of the file is not final: the file may grow, and writing may follow */
	if (feof(file->stream)) clearerr(file->stream);
	return (il2x_i32)read;
}

il2x_bool il2x_file_write(il2x_file* file, const void* buffer, il2x_i32 count)
{
	volatile const void* keep = buffer;
	if (count <= 0) return 1;

	if (file->lastOperation == IL2X_FILE_LAST_READ && fseek(file->stream, 0L, SEEK_CUR) != 0) return 0;
	file->lastOperation = IL2X_FILE_LAST_WRITE;

	il2x_gc_set_blocking_root((void*)keep);
	il2x_gc_blocking_enter();
	if (fwrite((const void*)keep, 1, (size_t)count, file->stream) != (size_t)count)
	{
		il2x_gc_blocking_leave();
		(void)keep;
		clearerr(file->stream);
		return 0;
	}
	il2x_gc_blocking_leave();
	(void)keep;
	return 1;
}

il2x_i64 il2x_file_seek(il2x_file* file, il2x_i64 offset, il2x_i32 origin)
{
	int streamOrigin = origin == IL2X_FILE_SEEK_BEGIN ? SEEK_SET : (origin == IL2X_FILE_SEEK_CURRENT ? SEEK_CUR : SEEK_END);

	file->lastOperation = IL2X_FILE_LAST_NONE;
	if (il2x_file_stream_seek(file->stream, offset, streamOrigin) != 0) return -1;
	return il2x_file_stream_tell(file->stream);
}

il2x_i64 il2x_file_length(il2x_file* file)
{
	il2x_i64 position = il2x_file_stream_tell(file->stream);
	il2x_i64 length;
	if (position < 0) return -1;

	file->lastOperation = IL2X_FILE_LAST_NONE;
	if (il2x_file_stream_seek(file->stream, 0, SEEK_END) != 0) return -1;
	length = il2x_file_stream_tell(file->stream);
	if (il2x_file_stream_seek(file->stream, position, SEEK_SET) != 0) return -1;
	return length;
}

il2x_i32 il2x_file_set_length(il2x_file* file, il2x_i64 length)
{
	if (length < 0 || fflush(file->stream) != 0) return IL2X_FILE_ERROR;
	file->lastOperation = IL2X_FILE_LAST_NONE;

#if defined(IL2X_FILE_WINDOWS)
	return _chsize_s(_fileno(file->stream), length) == 0 ? IL2X_FILE_OK : IL2X_FILE_ERROR;
#elif defined(__native_client__)
	/* NaCl sel_ldr: ftruncate is ENOSYS; truncate(path) works. */
	if (file->path == 0) return IL2X_FILE_UNSUPPORTED;
	if ((il2x_i64)(off_t)length != length) return IL2X_FILE_ERROR;
	return truncate(file->path, (off_t)length) == 0 ? IL2X_FILE_OK : IL2X_FILE_ERROR;
#elif defined(IL2X_FILE_POSIX_2001)
	if ((il2x_i64)(off_t)length != length) return IL2X_FILE_ERROR;
	return ftruncate(fileno(file->stream), (off_t)length) == 0 ? IL2X_FILE_OK : IL2X_FILE_ERROR;
#else
	return IL2X_FILE_UNSUPPORTED;
#endif
}

il2x_bool il2x_file_flush(il2x_file* file)
{
	return (il2x_bool)(fflush(file->stream) == 0);
}

/* ---- files by path ---- */

il2x_bool il2x_file_exists(const il2x_char* path, il2x_i32 pathLength)
{
	il2x_file_path_char* nativePath = il2x_file_native_path(path, pathLength);
	int exists;
	if (nativePath == 0) return 0;

	exists = il2x_file_path_exists(nativePath);
	free(nativePath);
	return (il2x_bool)(exists != 0);
}

il2x_i32 il2x_file_delete(const il2x_char* path, il2x_i32 pathLength)
{
	il2x_file_path_char* nativePath = il2x_file_native_path(path, pathLength);
	il2x_i32 status = IL2X_FILE_OK;
	if (nativePath == 0) return IL2X_FILE_ERROR;

	if (!il2x_file_path_exists(nativePath))
	{
		status = IL2X_FILE_NOT_FOUND;
	}
	else
	{
		errno = 0;
#if defined(IL2X_FILE_WINDOWS)
		if (_wremove(nativePath) != 0) status = il2x_file_error_status();
#else
		if (remove(nativePath) != 0) status = il2x_file_error_status();
#endif
	}

	free(nativePath);
	return status;
}

/* ---- directories and information about files ---- */

#if defined(IL2X_FILE_WINDOWS)

/* FILETIME: units of 100 nanoseconds since 1601-01-01 */
typedef struct il2x_file_win_time
{
	unsigned long low;
	unsigned long high;
} il2x_file_win_time;

/* WIN32_FILE_ATTRIBUTE_DATA */
typedef struct il2x_file_win_attributes
{
	unsigned long attributes;
	il2x_file_win_time creationTime;
	il2x_file_win_time lastAccessTime;
	il2x_file_win_time lastWriteTime;
	unsigned long sizeHigh;
	unsigned long sizeLow;
} il2x_file_win_attributes;

/* WIN32_FIND_DATAW */
typedef struct il2x_file_win_find_data
{
	unsigned long attributes;
	il2x_file_win_time creationTime;
	il2x_file_win_time lastAccessTime;
	il2x_file_win_time lastWriteTime;
	unsigned long sizeHigh;
	unsigned long sizeLow;
	unsigned long reserved0;
	unsigned long reserved1;
	wchar_t fileName[260];
	wchar_t alternateFileName[14];
	il2x_u8 more[64]; /* room for what other versions of the struct add */
} il2x_file_win_find_data;

struct il2x_directory
{
	void* handle;
	il2x_file_win_find_data data;
	int pending; /* data holds an entry that was not handed out yet */
};

#define IL2X_FILE_WIN_INVALID_HANDLE ((void*)(il2x_native_int)-1)

static il2x_i64 il2x_file_win_to_time(const il2x_file_win_time* time)
{
	il2x_i64 value = (il2x_i64)(((il2x_u64)time->high << 32) | (il2x_u64)time->low);

	/* from 1601 to 1970 */
	return value - (((il2x_i64)27111902 << 32) + (il2x_i64)3577643008UL);
}

static void il2x_file_win_to_info(unsigned long attributes, const il2x_file_win_time* creation, const il2x_file_win_time* access,
	const il2x_file_win_time* write, unsigned long sizeHigh, unsigned long sizeLow, il2x_file_info* info)
{
	info->attributes = (il2x_i32)attributes;
	info->length = (attributes & 0x10UL) != 0 ? 0 : (il2x_i64)(((il2x_u64)sizeHigh << 32) | (il2x_u64)sizeLow);
	info->creationTime = il2x_file_win_to_time(creation);
	info->lastAccessTime = il2x_file_win_to_time(access);
	info->lastWriteTime = il2x_file_win_to_time(write);
}

/* Why the function of the system that just failed did so. */
static il2x_i32 il2x_file_win_status(void)
{
	switch (GetLastError())
	{
		case 2UL: /* ERROR_FILE_NOT_FOUND */
		case 3UL: /* ERROR_PATH_NOT_FOUND */
		case 15UL: /* ERROR_INVALID_DRIVE */
		case 53UL: /* ERROR_BAD_NETPATH */
		case 67UL: /* ERROR_BAD_NET_NAME */
		case 123UL: /* ERROR_INVALID_NAME */
		case 267UL: /* ERROR_DIRECTORY */
			return IL2X_FILE_NOT_FOUND;
		case 5UL: /* ERROR_ACCESS_DENIED */
		case 32UL: /* ERROR_SHARING_VIOLATION */
			return IL2X_FILE_ACCESS_DENIED;
		case 80UL: /* ERROR_FILE_EXISTS */
		case 183UL: /* ERROR_ALREADY_EXISTS */
			return IL2X_FILE_EXISTS;
		case 145UL: /* ERROR_DIR_NOT_EMPTY */
			return IL2X_FILE_NOT_EMPTY;
		default:
			return IL2X_FILE_ERROR;
	}
}

il2x_i32 il2x_file_get_info(const il2x_char* path, il2x_i32 pathLength, il2x_file_info* info)
{
	il2x_file_win_attributes data;
	wchar_t* nativePath = il2x_file_native_path(path, pathLength);
	il2x_i32 status = IL2X_FILE_OK;

	memset(info, 0, sizeof(*info));
	if (nativePath == 0) return IL2X_FILE_ERROR;

	memset(&data, 0, sizeof(data));
	if (GetFileAttributesExW(nativePath, IL2X_FILE_WIN_LEVEL(0), (void*)&data))
	{
		il2x_file_win_to_info(data.attributes, &data.creationTime, &data.lastAccessTime, &data.lastWriteTime, data.sizeHigh, data.sizeLow, info);
	}
	else
	{
		status = il2x_file_win_status();
	}

	free(nativePath);
	return status;
}

il2x_i32 il2x_directory_open(const il2x_char* path, il2x_i32 pathLength, il2x_directory** directory)
{
	il2x_directory* result;
	wchar_t* pattern;
	unsigned long attributes;
	il2x_i32 i;
	il2x_i32 length = pathLength;

	*directory = 0;
	if (pathLength <= 0) return IL2X_FILE_NOT_FOUND;

	/* the path followed by "\*": every entry of the directory */
	pattern = (wchar_t*)malloc(((size_t)pathLength + 3) * sizeof(wchar_t));
	if (pattern == 0) return IL2X_FILE_ERROR;
	for (i = 0; i < pathLength; ++i) pattern[i] = (wchar_t)path[i];
	pattern[length] = 0;

	attributes = GetFileAttributesW(pattern);
	if (attributes == 0xFFFFFFFFUL || (attributes & 0x10UL) == 0)
	{
		il2x_i32 status = attributes == 0xFFFFFFFFUL ? il2x_file_win_status() : IL2X_FILE_NOT_FOUND;
		free(pattern);
		return status;
	}

	if (pattern[length - 1] != L'\\' && pattern[length - 1] != L'/' && pattern[length - 1] != L':') pattern[length++] = L'\\';
	pattern[length++] = L'*';
	pattern[length] = 0;

	result = (il2x_directory*)malloc(sizeof(il2x_directory));
	if (result == 0)
	{
		free(pattern);
		return IL2X_FILE_ERROR;
	}

	memset(&result->data, 0, sizeof(result->data));
	result->handle = FindFirstFileW(pattern, (void*)&result->data);
	result->pending = result->handle != IL2X_FILE_WIN_INVALID_HANDLE;
	if (!result->pending)
	{
		/* a directory without any entry (the root of an empty drive) is not an error */
		il2x_i32 status = GetLastError() == 2UL ? IL2X_FILE_OK : il2x_file_win_status();
		if (status != IL2X_FILE_OK)
		{
			free(result);
			free(pattern);
			return status;
		}
	}

	free(pattern);
	*directory = result;
	return IL2X_FILE_OK;
}

il2x_i32 il2x_directory_read(il2x_directory* directory, il2x_char* name, il2x_i32 capacity, il2x_i32* nameLength, il2x_file_info* info)
{
	*nameLength = 0;
	if (directory->handle == IL2X_FILE_WIN_INVALID_HANDLE) return 0;

	for (;;)
	{
		const wchar_t* fileName = directory->data.fileName;
		il2x_i32 length = 0;
		il2x_i32 i;

		if (!directory->pending)
		{
			if (!FindNextFileW(directory->handle, (void*)&directory->data)) return GetLastError() == 18UL ? 0 : -1; /* ERROR_NO_MORE_FILES */
		}
		directory->pending = 0;

		if (fileName[0] == L'.' && (fileName[1] == 0 || (fileName[1] == L'.' && fileName[2] == 0))) continue;

		while (length < 260 && fileName[length] != 0) ++length;
		for (i = 0; i < length && i < capacity; ++i) name[i] = (il2x_char)fileName[i];
		*nameLength = length;

		il2x_file_win_to_info(directory->data.attributes, &directory->data.creationTime, &directory->data.lastAccessTime,
			&directory->data.lastWriteTime, directory->data.sizeHigh, directory->data.sizeLow, info);
		return 1;
	}
}

void il2x_directory_close(il2x_directory* directory)
{
	if (directory->handle != IL2X_FILE_WIN_INVALID_HANDLE) FindClose(directory->handle);
	free(directory);
}

il2x_i32 il2x_directory_create(const il2x_char* path, il2x_i32 pathLength)
{
	wchar_t* nativePath = il2x_file_native_path(path, pathLength);
	il2x_i32 status;
	if (nativePath == 0) return IL2X_FILE_ERROR;

	status = CreateDirectoryW(nativePath, 0) ? IL2X_FILE_OK : il2x_file_win_status();
	free(nativePath);
	return status;
}

il2x_i32 il2x_directory_delete(const il2x_char* path, il2x_i32 pathLength)
{
	wchar_t* nativePath = il2x_file_native_path(path, pathLength);
	il2x_i32 status;
	if (nativePath == 0) return IL2X_FILE_ERROR;

	status = RemoveDirectoryW(nativePath) ? IL2X_FILE_OK : il2x_file_win_status();
	free(nativePath);
	return status;
}

il2x_i32 il2x_directory_get_current(il2x_char* buffer, il2x_i32 capacity)
{
	wchar_t stackBuffer[512];
	wchar_t* text = stackBuffer;
	unsigned long length = GetCurrentDirectoryW(512UL, stackBuffer);
	il2x_i32 result;
	il2x_i32 i;

	if (length == 0) return 0;
	if (length >= 512UL)
	{
		/* too long for the buffer: the length includes the terminating zero then */
		unsigned long needed = length;
		text = (wchar_t*)malloc((size_t)needed * sizeof(wchar_t));
		if (text == 0) return 0;
		length = GetCurrentDirectoryW(needed, text);
		if (length == 0 || length >= needed)
		{
			free(text);
			return 0;
		}
	}

	result = (il2x_i32)length;
	if (result <= capacity)
	{
		for (i = 0; i < result; ++i) buffer[i] = (il2x_char)text[i];
	}
	if (text != stackBuffer) free(text);
	return result;
}

il2x_i32 il2x_directory_set_current(const il2x_char* path, il2x_i32 pathLength)
{
	wchar_t* nativePath = il2x_file_native_path(path, pathLength);
	il2x_i32 status;
	if (nativePath == 0) return IL2X_FILE_ERROR;

	status = SetCurrentDirectoryW(nativePath) ? IL2X_FILE_OK : il2x_file_win_status();
	free(nativePath);
	return status;
}

#elif defined(IL2X_FILE_POSIX)

struct il2x_directory
{
	DIR* stream;
	char* path; /* the directory, with room behind it for the name of an entry */
	size_t pathLength;
	size_t pathCapacity;
};

/*
 * UTF-8 text of the system as UTF-16. Stores up to capacity code units and returns how many the whole text
 * has. Bytes that are not UTF-8 become U+FFFD.
 */
static il2x_i32 il2x_file_from_native(const char* text, il2x_char* buffer, il2x_i32 capacity)
{
	const unsigned char* bytes = (const unsigned char*)text;
	il2x_i32 length = 0;

	while (*bytes != 0)
	{
		unsigned long codePoint = *bytes++;
		int more = 0;
		unsigned long minimum = 0;

		if (codePoint >= 0xF0UL && codePoint <= 0xF4UL) { codePoint &= 0x07UL; more = 3; minimum = 0x10000UL; }
		else if (codePoint >= 0xE0UL && codePoint <= 0xEFUL) { codePoint &= 0x0FUL; more = 2; minimum = 0x800UL; }
		else if (codePoint >= 0xC2UL && codePoint <= 0xDFUL) { codePoint &= 0x1FUL; more = 1; minimum = 0x80UL; }
		else if (codePoint >= 0x80UL) codePoint = 0xFFFDUL;

		while (more > 0 && (*bytes & 0xC0) == 0x80)
		{
			codePoint = (codePoint << 6) | (unsigned long)(*bytes++ & 0x3F);
			--more;
		}
		if (more > 0 || codePoint < minimum || codePoint > 0x10FFFFUL || (codePoint >= 0xD800UL && codePoint <= 0xDFFFUL)) codePoint = 0xFFFDUL;

		if (codePoint >= 0x10000UL)
		{
			codePoint -= 0x10000UL;
			if (length < capacity) buffer[length] = (il2x_char)(0xD800UL + (codePoint >> 10));
			++length;
			if (length < capacity) buffer[length] = (il2x_char)(0xDC00UL + (codePoint & 0x3FFUL));
			++length;
		}
		else
		{
			if (length < capacity) buffer[length] = (il2x_char)codePoint;
			++length;
		}
	}
	return length;
}

/* The name of a file inside its path. */
static const char* il2x_file_posix_name(const char* path)
{
	const char* name = path;
	const char* current;
	for (current = path; *current != 0; ++current)
	{
		if (*current == '/' && current[1] != 0) name = current + 1;
	}
	return name;
}

static void il2x_file_posix_to_info(const struct stat* status, const char* name, il2x_file_info* info)
{
	il2x_i32 attributes = 0;
	if (S_ISDIR(status->st_mode)) attributes |= IL2X_FILE_ATTRIBUTE_DIRECTORY;
	if ((status->st_mode & S_IWUSR) == 0) attributes |= IL2X_FILE_ATTRIBUTE_READ_ONLY;
	if (name[0] == '.' && name[1] != 0 && !(name[1] == '.' && name[2] == 0)) attributes |= IL2X_FILE_ATTRIBUTE_HIDDEN;
	if (attributes == 0) attributes = IL2X_FILE_ATTRIBUTE_NORMAL;

	info->attributes = attributes;
	info->length = S_ISDIR(status->st_mode) ? 0 : (il2x_i64)status->st_size;
	info->creationTime = (il2x_i64)status->st_ctime * 10000000;
	info->lastAccessTime = (il2x_i64)status->st_atime * 10000000;
	info->lastWriteTime = (il2x_i64)status->st_mtime * 10000000;
}

il2x_i32 il2x_file_get_info(const il2x_char* path, il2x_i32 pathLength, il2x_file_info* info)
{
	struct stat status;
	char* nativePath = il2x_file_native_path(path, pathLength);
	il2x_i32 result = IL2X_FILE_OK;

	memset(info, 0, sizeof(*info));
	if (nativePath == 0) return IL2X_FILE_ERROR;

	errno = 0;
	if (stat(nativePath, &status) == 0) il2x_file_posix_to_info(&status, il2x_file_posix_name(nativePath), info);
	else result = il2x_file_error_status();

	free(nativePath);
	return result;
}

il2x_i32 il2x_directory_open(const il2x_char* path, il2x_i32 pathLength, il2x_directory** directory)
{
	il2x_directory* result;
	char* nativePath;
	DIR* stream;

	*directory = 0;
	nativePath = il2x_file_native_path(path, pathLength);
	if (nativePath == 0) return IL2X_FILE_ERROR;

	errno = 0;
	stream = opendir(nativePath);
	if (stream == 0)
	{
		il2x_i32 status = il2x_file_error_status();
#if defined(ENOTDIR)
		/* the path names a file: an error of its own on Windows and in .NET, not a directory that is missing */
		if (errno == ENOTDIR && il2x_file_path_exists(nativePath)) status = IL2X_FILE_ERROR;
#endif
		free(nativePath);
		return status;
	}

	result = (il2x_directory*)malloc(sizeof(il2x_directory));
	if (result == 0)
	{
		closedir(stream);
		free(nativePath);
		return IL2X_FILE_ERROR;
	}

	result->stream = stream;
	result->path = nativePath;
	result->pathLength = strlen(nativePath);
	result->pathCapacity = result->pathLength + 1;
	*directory = result;
	return IL2X_FILE_OK;
}

il2x_i32 il2x_directory_read(il2x_directory* directory, il2x_char* name, il2x_i32 capacity, il2x_i32* nameLength, il2x_file_info* info)
{
	*nameLength = 0;
	for (;;)
	{
		struct dirent* entry;
		struct stat status;
		const char* entryName;
		size_t entryLength;
		size_t needed;

		errno = 0;
		entry = readdir(directory->stream);
		if (entry == 0) return errno == 0 ? 0 : -1;

		entryName = entry->d_name;
		if (entryName[0] == '.' && (entryName[1] == 0 || (entryName[1] == '.' && entryName[2] == 0))) continue;

		/* the path of the entry, for what the system knows about it */
		entryLength = strlen(entryName);
		needed = directory->pathLength + entryLength + 2;
		if (needed > directory->pathCapacity)
		{
			char* larger = (char*)realloc(directory->path, needed + 64);
			if (larger == 0) return -1;
			directory->path = larger;
			directory->pathCapacity = needed + 64;
		}
		directory->path[directory->pathLength] = '/';
		memcpy(directory->path + directory->pathLength + 1, entryName, entryLength + 1);

		memset(info, 0, sizeof(*info));
		if (stat(directory->path, &status) == 0)
		{
			il2x_file_posix_to_info(&status, entryName, info);
		}
		else
		{
			/* an entry that cannot be looked at (a link to nowhere): a file without anything known about it */
			info->attributes = entryName[0] == '.' ? IL2X_FILE_ATTRIBUTE_HIDDEN : IL2X_FILE_ATTRIBUTE_NORMAL;
		}
		directory->path[directory->pathLength] = 0;

		*nameLength = il2x_file_from_native(entryName, name, capacity);
		return 1;
	}
}

void il2x_directory_close(il2x_directory* directory)
{
	closedir(directory->stream);
	free(directory->path);
	free(directory);
}

il2x_i32 il2x_directory_create(const il2x_char* path, il2x_i32 pathLength)
{
	char* nativePath = il2x_file_native_path(path, pathLength);
	il2x_i32 status = IL2X_FILE_OK;
	if (nativePath == 0) return IL2X_FILE_ERROR;

	errno = 0;
	if (mkdir(nativePath, (mode_t)0777) != 0) status = il2x_file_error_status();
	free(nativePath);
	return status;
}

il2x_i32 il2x_directory_delete(const il2x_char* path, il2x_i32 pathLength)
{
	char* nativePath = il2x_file_native_path(path, pathLength);
	il2x_i32 status = IL2X_FILE_OK;
	if (nativePath == 0) return IL2X_FILE_ERROR;

	errno = 0;
	if (rmdir(nativePath) != 0)
	{
		status = il2x_file_error_status();
#if defined(ENOTEMPTY)
		if (errno == ENOTEMPTY) status = IL2X_FILE_NOT_EMPTY;
#endif
		if (errno == EEXIST) status = IL2X_FILE_NOT_EMPTY;
#if defined(ENOTDIR)
		/* the path names a file, see il2x_directory_open */
		if (errno == ENOTDIR && il2x_file_path_exists(nativePath)) status = IL2X_FILE_ERROR;
#endif
	}
	free(nativePath);
	return status;
}

il2x_i32 il2x_directory_get_current(il2x_char* buffer, il2x_i32 capacity)
{
	size_t size = 1024;
	il2x_i32 result = 0;

	for (;;)
	{
		char* text = (char*)malloc(size);
		if (text == 0) return 0;

		errno = 0;
		if (getcwd(text, size) != 0)
		{
#if defined(__native_client__)
			/* Windows sel_ldr returns host paths with '\\'; Path on NaCl uses '/'. Keep "D:/..." so the
			 * host FS still opens the real path; Path.cs treats drive letters as rooted on NaCl. */
			{
				char* p = text;
				while (*p != 0)
				{
					if (*p == '\\') *p = '/';
					++p;
				}
			}
#endif
			result = il2x_file_from_native(text, buffer, capacity);
			free(text);
			return result;
		}

		free(text);
		if (errno != ERANGE || size > (size_t)1024 * 1024) return 0;
		size *= 2;
	}
}

il2x_i32 il2x_directory_set_current(const il2x_char* path, il2x_i32 pathLength)
{
	char* nativePath = il2x_file_native_path(path, pathLength);
	il2x_i32 status = IL2X_FILE_OK;
	if (nativePath == 0) return IL2X_FILE_ERROR;

	errno = 0;
	if (chdir(nativePath) != 0) status = il2x_file_error_status();
	free(nativePath);
	return status;
}

#else

struct il2x_directory
{
	int unused;
};

il2x_i32 il2x_file_get_info(const il2x_char* path, il2x_i32 pathLength, il2x_file_info* info)
{
	(void)path;
	(void)pathLength;
	memset(info, 0, sizeof(*info));
	return IL2X_FILE_UNSUPPORTED;
}

il2x_i32 il2x_directory_open(const il2x_char* path, il2x_i32 pathLength, il2x_directory** directory)
{
	(void)path;
	(void)pathLength;
	*directory = 0;
	return IL2X_FILE_UNSUPPORTED;
}

il2x_i32 il2x_directory_read(il2x_directory* directory, il2x_char* name, il2x_i32 capacity, il2x_i32* nameLength, il2x_file_info* info)
{
	(void)directory;
	(void)name;
	(void)capacity;
	(void)info;
	*nameLength = 0;
	return -1;
}

void il2x_directory_close(il2x_directory* directory)
{
	(void)directory;
}

il2x_i32 il2x_directory_create(const il2x_char* path, il2x_i32 pathLength)
{
	(void)path;
	(void)pathLength;
	return IL2X_FILE_UNSUPPORTED;
}

il2x_i32 il2x_directory_delete(const il2x_char* path, il2x_i32 pathLength)
{
	(void)path;
	(void)pathLength;
	return IL2X_FILE_UNSUPPORTED;
}

il2x_i32 il2x_directory_get_current(il2x_char* buffer, il2x_i32 capacity)
{
	(void)buffer;
	(void)capacity;
	return 0;
}

il2x_i32 il2x_directory_set_current(const il2x_char* path, il2x_i32 pathLength)
{
	(void)path;
	(void)pathLength;
	return IL2X_FILE_UNSUPPORTED;
}

#endif
