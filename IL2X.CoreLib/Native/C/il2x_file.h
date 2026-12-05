/*
 * IL2X file support (System.IO.FileStream and System.IO.File). Only linked into programs that use files.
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

#endif
