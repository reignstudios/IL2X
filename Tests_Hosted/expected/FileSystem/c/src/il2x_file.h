/*
 * IL2X file support (System.IO.FileStream, System.IO.File, System.IO.Directory and the classes around
 * them). Only linked into programs that use files.
 *
 * Paths are UTF-16 text that is not zero terminated. Files are always opened in binary mode and are not
 * buffered here: System.IO.FileStream keeps its own buffer.
 */
#ifndef IL2X_FILE_H
#define IL2X_FILE_H

#include "il2x_platform.h"

/* An open file. */
typedef struct il2x_file il2x_file;

/* Results of the functions that return a status. */
#define IL2X_FILE_OK            0
#define IL2X_FILE_NOT_FOUND     1 /* the file, or a directory of its path, does not exist */
#define IL2X_FILE_ACCESS_DENIED 2
#define IL2X_FILE_EXISTS        3 /* the file was to be created but exists already */
#define IL2X_FILE_ERROR         4 /* any other failure */
#define IL2X_FILE_UNSUPPORTED   5 /* the platform cannot do this */
#define IL2X_FILE_NOT_EMPTY     6 /* the directory to delete has entries */

/* The values of System.IO.FileMode. */
#define IL2X_FILE_MODE_CREATE_NEW     1
#define IL2X_FILE_MODE_CREATE         2
#define IL2X_FILE_MODE_OPEN           3
#define IL2X_FILE_MODE_OPEN_OR_CREATE 4
#define IL2X_FILE_MODE_TRUNCATE       5
#define IL2X_FILE_MODE_APPEND         6

/* The values of System.IO.FileAccess. */
#define IL2X_FILE_ACCESS_READ  1
#define IL2X_FILE_ACCESS_WRITE 2

/* The values of System.IO.SeekOrigin. */
#define IL2X_FILE_SEEK_BEGIN   0
#define IL2X_FILE_SEEK_CURRENT 1
#define IL2X_FILE_SEEK_END     2

/*
 * Opens a file the way System.IO.FileStream does for the given FileMode and FileAccess. With
 * IL2X_FILE_MODE_APPEND the file is positioned at its end. Stores the file in *file and returns
 * IL2X_FILE_OK, or stores 0 and returns why the file could not be opened.
 */
il2x_i32 il2x_file_open(const il2x_char* path, il2x_i32 pathLength, il2x_i32 mode, il2x_i32 access, il2x_file** file);

/* Closes the file and releases it. Returns 0 when that failed; the file is gone in either case. */
il2x_bool il2x_file_close(il2x_file* file);

/* Reads up to count bytes. Returns the number of bytes read, 0 at the end of the file, or -1 on failure. */
il2x_i32 il2x_file_read(il2x_file* file, void* buffer, il2x_i32 count);

/* Writes count bytes. Returns 0 when not everything could be written. */
il2x_bool il2x_file_write(il2x_file* file, const void* buffer, il2x_i32 count);

/* Moves the position relative to an IL2X_FILE_SEEK origin. Returns the new position, or -1 on failure. */
il2x_i64 il2x_file_seek(il2x_file* file, il2x_i64 offset, il2x_i32 origin);

/* The size of the file in bytes, or -1 on failure. The position is not changed. */
il2x_i64 il2x_file_length(il2x_file* file);

/*
 * Truncates or extends the file. Returns a status; the position is unspecified afterwards.
 * C has no way to do this, so platforms without their own block in il2x_file.c return IL2X_FILE_UNSUPPORTED.
 */
il2x_i32 il2x_file_set_length(il2x_file* file, il2x_i64 length);

/* Hands written data to the operating system. Returns 0 on failure. */
il2x_bool il2x_file_flush(il2x_file* file);

/* Whether the path names an existing file (not a directory). */
il2x_bool il2x_file_exists(const il2x_char* path, il2x_i32 pathLength);

/* Deletes a file. Returns a status; IL2X_FILE_NOT_FOUND when there is no such file. */
il2x_i32 il2x_file_delete(const il2x_char* path, il2x_i32 pathLength);

/*
 * ---- directories and information about files ----
 *
 * C89 knows nothing about directories, so these functions exist on Windows and POSIX systems only; elsewhere
 * they return IL2X_FILE_UNSUPPORTED (0 where they return a length).
 */

/* The values of System.IO.FileAttributes that are reported. */
#define IL2X_FILE_ATTRIBUTE_READ_ONLY 0x0001
#define IL2X_FILE_ATTRIBUTE_HIDDEN    0x0002 /* POSIX systems: the name starts with a period */
#define IL2X_FILE_ATTRIBUTE_DIRECTORY 0x0010
#define IL2X_FILE_ATTRIBUTE_NORMAL    0x0080 /* a file with no other attribute */

/*
 * What the system knows about a file or directory. Times are in units of 100 nanoseconds since
 * 1970-01-01 00:00:00 UTC (see il2x_time_utc_now). Windows reports all of its attributes; their numbers are
 * the ones of System.IO.FileAttributes. POSIX systems have no time of creation: it is the time of the last
 * change of the status there. The core library has the same struct (System.IO.FileInfoNative).
 */
typedef struct il2x_file_info
{
	il2x_i64 length; /* 0 for a directory */
	il2x_i64 creationTime;
	il2x_i64 lastAccessTime;
	il2x_i64 lastWriteTime;
	il2x_i32 attributes;
} il2x_file_info;

/* Stores the information about a file or directory. Returns a status. */
il2x_i32 il2x_file_get_info(const il2x_char* path, il2x_i32 pathLength, il2x_file_info* info);

/* The entries of a directory, one after the other. */
typedef struct il2x_directory il2x_directory;

/* Starts listing a directory. Stores it in *directory and returns IL2X_FILE_OK, or stores 0 and returns why not. */
il2x_i32 il2x_directory_open(const il2x_char* path, il2x_i32 pathLength, il2x_directory** directory);

/*
 * The next entry, in the order of the system; "." and ".." are left out. Stores up to capacity UTF-16 code
 * units of its name (not zero terminated), the length of the whole name, and the information about the entry.
 * Returns 1, 0 when there are no more entries, or -1 on failure.
 */
il2x_i32 il2x_directory_read(il2x_directory* directory, il2x_char* name, il2x_i32 capacity, il2x_i32* nameLength, il2x_file_info* info);

void il2x_directory_close(il2x_directory* directory);

/* Creates one directory; the directory it is in has to exist. Returns a status (IL2X_FILE_EXISTS when the path exists). */
il2x_i32 il2x_directory_create(const il2x_char* path, il2x_i32 pathLength);

/* Deletes a directory without entries. Returns a status. */
il2x_i32 il2x_directory_delete(const il2x_char* path, il2x_i32 pathLength);

/*
 * Stores the current directory of the process (not zero terminated) and returns its length in UTF-16 code
 * units. A result above capacity means the buffer was too small and nothing was stored; 0 is a failure.
 */
il2x_i32 il2x_directory_get_current(il2x_char* buffer, il2x_i32 capacity);

/* Makes a directory the current one. Returns a status. */
il2x_i32 il2x_directory_set_current(const il2x_char* path, il2x_i32 pathLength);

#endif
