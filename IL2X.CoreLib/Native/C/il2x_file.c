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
 */
#include "il2x_file.h"

#include <stdio.h>
#include <stdlib.h>
#include <errno.h>

#if defined(_WIN32)

#define IL2X_FILE_WINDOWS 1
#include <io.h>

/* declared here instead of including <windows.h>, see il2x_time.c */
#if !defined(_WINDOWS_) && !defined(_WINDOWS_H)
__declspec(dllimport) unsigned long __stdcall GetFileAttributesW(const wchar_t* path);
#endif

typedef wchar_t il2x_file_path_char;

#elif defined(__unix__) || defined(__unix) || defined(__APPLE__)

/* il2x_platform.h asks for these declarations (_POSIX_C_SOURCE) when the compiler runs in strict ISO C mode */
#define IL2X_FILE_POSIX 1
#include <unistd.h>
#include <sys/types.h>
#include <sys/stat.h>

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
};

/* ---- paths ---- */

/* The path in the form the platform opens files with; released with free. Returns 0 when out of memory. */
static il2x_file_path_char* il2x_file_native_path(const il2x_char* path, il2x_i32 length)
{
#if defined(IL2X_FILE_WINDOWS)
	wchar_t* result = (wchar_t*)malloc(((size_t)length + 1) * sizeof(wchar_t));
	il2x_i32 i;
	if (result == 0) return 0;

	for (i = 0; i < length; ++i) result[i] = (wchar_t)path[i];
	result[length] = 0;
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

	free(nativePath);
	if (stream == 0) return status;

	result = (il2x_file*)malloc(sizeof(il2x_file));
	if (result == 0)
	{
		fclose(stream);
		return IL2X_FILE_ERROR;
	}

	/* FileStream buffers; a second buffer in between would only copy the data once more */
	setvbuf(stream, 0, _IONBF, 0);

	if (mode == IL2X_FILE_MODE_APPEND && il2x_file_stream_seek(stream, 0, SEEK_END) != 0)
	{
		fclose(stream);
		free(result);
		return IL2X_FILE_ERROR;
	}

	result->stream = stream;
	result->lastOperation = IL2X_FILE_LAST_NONE;
	*file = result;
	return IL2X_FILE_OK;
}

il2x_bool il2x_file_close(il2x_file* file)
{
	int failed = fclose(file->stream);
	free(file);
	return (il2x_bool)(failed == 0);
}

/* ---- reading and writing ---- */

il2x_i32 il2x_file_read(il2x_file* file, void* buffer, il2x_i32 count)
{
	size_t read;
	if (count <= 0) return 0;

	if (file->lastOperation == IL2X_FILE_LAST_WRITE && fseek(file->stream, 0L, SEEK_CUR) != 0) return -1;
	file->lastOperation = IL2X_FILE_LAST_READ;

	read = fread(buffer, 1, (size_t)count, file->stream);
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
	if (count <= 0) return 1;

	if (file->lastOperation == IL2X_FILE_LAST_READ && fseek(file->stream, 0L, SEEK_CUR) != 0) return 0;
	file->lastOperation = IL2X_FILE_LAST_WRITE;

	if (fwrite(buffer, 1, (size_t)count, file->stream) != (size_t)count)
	{
		clearerr(file->stream);
		return 0;
	}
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
