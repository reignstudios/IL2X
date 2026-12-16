/*
 * IL2X child processes (System.Diagnostics.Process). Only linked into programs that start a process.
 *
 * Windows: CreateProcessW, or ShellExecuteExW of shell32.dll for what the shell opens (a document, a link).
 * POSIX: fork and execvp; what cannot be run is handed to the program that opens files of the desktop.
 * Elsewhere (Emscripten, Native Client, unknown systems): il2x_child_kind says so and nothing can be started.
 *
 * The standard input and output of a child are those of this program. They cannot be redirected.
 *
 * Define IL2X_NO_PROCESSES to build without child processes on a platform that would have them.
 */
#ifndef IL2X_CHILD_H
#define IL2X_CHILD_H

#include "il2x_platform.h"

/* How processes are started here; it decides which start function is used. */
#define IL2X_CHILD_KIND_NONE    0 /* not at all */
#define IL2X_CHILD_KIND_WINDOWS 1 /* il2x_child_start_command and il2x_child_start_shell */
#define IL2X_CHILD_KIND_POSIX   2 /* il2x_child_start_arguments */

/* Results of the start functions. */
#define IL2X_CHILD_OK          0
#define IL2X_CHILD_FAILED      1 /* *error is the error code of the system: GetLastError on Windows, errno on POSIX */
#define IL2X_CHILD_UNSUPPORTED 2 /* the platform cannot do this */
#define IL2X_CHILD_NO_MEMORY   3

/* Flags of the start functions. */
#define IL2X_CHILD_NO_WINDOW 1 /* no console window for a console program (Windows) */
#define IL2X_CHILD_SHELL     2 /* POSIX: what cannot be run is opened with the desktop's program for it */

/* The values of System.Diagnostics.ProcessWindowStyle, for il2x_child_start_shell. */
#define IL2X_CHILD_WINDOW_NORMAL    0
#define IL2X_CHILD_WINDOW_HIDDEN    1
#define IL2X_CHILD_WINDOW_MINIMIZED 2
#define IL2X_CHILD_WINDOW_MAXIMIZED 3

il2x_i32 il2x_child_kind(void);

/*
 * Windows: starts the program a command line names (CreateProcessW). The texts are UTF-16 with a 0 at their
 * end; directory may be 0 for the directory of this program. Stores the handle of the process, which the
 * caller gives back with il2x_child_close, and its id.
 */
il2x_i32 il2x_child_start_command(const il2x_char* commandLine, const il2x_char* directory, il2x_i32 flags, void** handle, il2x_i32* id, il2x_i32* error);

/*
 * Windows: lets the shell open a file, a program or a link (ShellExecuteExW). arguments, directory and verb
 * may be 0. The shell may open it without a new process, in a program that already runs: then the result
 * is IL2X_CHILD_OK and *handle is 0.
 */
il2x_i32 il2x_child_start_shell(const il2x_char* file, const il2x_char* arguments, const il2x_char* directory, const il2x_char* verb, il2x_i32 windowStyle, void** handle, il2x_i32* id, il2x_i32* error);

/*
 * POSIX: starts a program with its arguments (fork and execvp). arguments holds count texts in the encoding
 * of the system (UTF-8), each with a 0 at its end; the first is the program, which is looked for in PATH
 * when it has no '/'. directory may be 0. With IL2X_CHILD_SHELL a file that cannot be run is opened with
 * xdg-open, or with open on macOS. *handle stays 0: the id is all a process has here.
 */
il2x_i32 il2x_child_start_arguments(const il2x_u8* arguments, il2x_i32 count, const il2x_u8* directory, il2x_i32 flags, void** handle, il2x_i32* id, il2x_i32* error);

/*
 * Waits until the process ends, at most milliseconds (-1: without limit, 0: only looks). Returns 1 and the
 * exit code when it has ended, 0 when the time is over, -1 when the system refuses. On POSIX a process that
 * a signal ended has 128 plus the signal as its exit code, and after the result 1 the id must not be used
 * again: the system has forgotten the process.
 */
il2x_i32 il2x_child_wait(void* handle, il2x_i32 id, il2x_i32 milliseconds, il2x_i32* exitCode);

/* Ends the process at once. Returns 0 when the system refuses. */
il2x_bool il2x_child_kill(void* handle, il2x_i32 id);

/* Gives the handle of a process back. The process runs on. */
void il2x_child_close(void* handle);

#endif
