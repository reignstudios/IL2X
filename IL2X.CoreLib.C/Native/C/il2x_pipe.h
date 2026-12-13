/*
 * IL2X named pipes (System.IO.Pipes). Only linked into programs that use them.
 *
 * Windows: Win32 named pipes (CreateNamedPipeW / CreateFileW).
 * POSIX: Unix domain sockets, like .NET Core (a FIFO cannot do what NamedPipeServerStream does).
 * Elsewhere: every call returns IL2X_PIPE_UNSUPPORTED.
 *
 * Names are UTF-16 text that is not zero terminated. On Windows the short name is used under
 * "\\.\pipe\"; on POSIX an absolute path is used as given, otherwise "/tmp/CoreFxPipe_<name>".
 */
#ifndef IL2X_PIPE_H
#define IL2X_PIPE_H

#include "il2x_platform.h"

/* An open pipe (server waiting for a client, or either side of a connection). */
typedef struct il2x_pipe il2x_pipe;

/* Results of the functions that return a status. */
#define IL2X_PIPE_OK             0
#define IL2X_PIPE_NOT_FOUND      1 /* no such pipe (client), or the path cannot be used */
#define IL2X_PIPE_ACCESS_DENIED  2
#define IL2X_PIPE_BUSY           3 /* every instance is taken; try again */
#define IL2X_PIPE_ERROR          4 /* any other failure */
#define IL2X_PIPE_UNSUPPORTED    5 /* the platform cannot do this */
#define IL2X_PIPE_DISCONNECTED   6 /* the other side closed the connection */
#define IL2X_PIPE_TIMEOUT        7 /* Connect timed out */

/* The values of System.IO.Pipes.PipeDirection. */
#define IL2X_PIPE_DIRECTION_IN    1
#define IL2X_PIPE_DIRECTION_OUT   2
#define IL2X_PIPE_DIRECTION_INOUT 3

/* The values of System.IO.Pipes.PipeTransmissionMode. */
#define IL2X_PIPE_MODE_BYTE    0
#define IL2X_PIPE_MODE_MESSAGE 1

/* NamedPipeServerStream.MaxAllowedServerInstances: as many as the system allows. */
#define IL2X_PIPE_MAX_INSTANCES (-1)

/*
 * Creates a named pipe server that is not yet connected. Stores it in *pipe and returns IL2X_PIPE_OK,
 * or stores 0 and returns why not. maxInstances is how many servers of the same name may exist at once
 * (IL2X_PIPE_MAX_INSTANCES for as many as the system allows). bufferSize is a hint for the system buffer
 * in either direction (0 picks a default). transmissionMode is IL2X_PIPE_MODE_BYTE or MESSAGE; on POSIX
 * only byte mode is supported.
 */
il2x_i32 il2x_pipe_server_create(const il2x_char* name, il2x_i32 nameLength, il2x_i32 direction, il2x_i32 transmissionMode, il2x_i32 maxInstances, il2x_i32 bufferSize, il2x_pipe** pipe);

/*
 * Waits until a client connects. Returns IL2X_PIPE_OK, or why not. On success the pipe can be read and
 * written according to its direction.
 */
il2x_i32 il2x_pipe_server_wait(il2x_pipe* pipe);

/*
 * Ends the current connection so another client can connect. The pipe must have been connected.
 * Returns IL2X_PIPE_OK, or why not. After a successful call Wait has to be called again.
 */
il2x_i32 il2x_pipe_server_disconnect(il2x_pipe* pipe);

/*
 * Connects a client to a named pipe of this machine. timeoutMilliseconds is how long to wait when the
 * pipe is busy (-1 for no limit, 0 to try once). Stores the pipe in *pipe and returns IL2X_PIPE_OK, or
 * stores 0 and returns why not. Remote servers are not supported.
 */
il2x_i32 il2x_pipe_client_connect(const il2x_char* name, il2x_i32 nameLength, il2x_i32 direction, il2x_i32 timeoutMilliseconds, il2x_pipe** pipe);

/* Whether the pipe has a client (server) or is connected to a server (client). */
il2x_bool il2x_pipe_is_connected(il2x_pipe* pipe);

/* Reads up to count bytes. Returns the number of bytes read, 0 when the other side closed, or -1 on failure. */
il2x_i32 il2x_pipe_read(il2x_pipe* pipe, void* buffer, il2x_i32 count);

/* Writes count bytes. Returns 0 when not everything could be written. */
il2x_bool il2x_pipe_write(il2x_pipe* pipe, const void* buffer, il2x_i32 count);

/* Hands written data to the operating system. Returns 0 on failure. */
il2x_bool il2x_pipe_flush(il2x_pipe* pipe);

/* Closes the pipe and releases it. Safe to call with 0. */
void il2x_pipe_close(il2x_pipe* pipe);

#endif
