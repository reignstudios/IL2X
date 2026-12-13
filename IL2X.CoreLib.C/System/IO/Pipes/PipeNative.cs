using IL2X;

namespace System.IO.Pipes
{
	/// <summary>Status results of il2x_pipe.h.</summary>
	internal static class PipeStatus
	{
		internal const int Ok = 0;
		internal const int NotFound = 1;
		internal const int AccessDenied = 2;
		internal const int Busy = 3;
		internal const int Error = 4;
		internal const int Unsupported = 5;
		internal const int Disconnected = 6;
		internal const int Timeout = 7;
	}

	/// <summary>The native named pipe functions (il2x_pipe.c).</summary>
	internal static unsafe class PipeNative
	{
		[NativeExtern(NativeTarget.C, "il2x_pipe_server_create", Header = "il2x_pipe.h")]
		internal static extern int ServerCreate(char* name, int nameLength, int direction, int transmissionMode, int maxInstances, int bufferSize, void** pipe);

		[NativeExtern(NativeTarget.C, "il2x_pipe_server_wait", Header = "il2x_pipe.h")]
		internal static extern int ServerWait(void* pipe);

		[NativeExtern(NativeTarget.C, "il2x_pipe_server_disconnect", Header = "il2x_pipe.h")]
		internal static extern int ServerDisconnect(void* pipe);

		[NativeExtern(NativeTarget.C, "il2x_pipe_client_connect", Header = "il2x_pipe.h")]
		internal static extern int ClientConnect(char* name, int nameLength, int direction, int timeoutMilliseconds, void** pipe);

		[NativeExtern(NativeTarget.C, "il2x_pipe_is_connected", Header = "il2x_pipe.h")]
		internal static extern bool IsConnected(void* pipe);

		/// <summary>The number of bytes read, 0 when the other side closed, -1 on failure.</summary>
		[NativeExtern(NativeTarget.C, "il2x_pipe_read", Header = "il2x_pipe.h")]
		internal static extern int Read(void* pipe, byte* buffer, int count);

		[NativeExtern(NativeTarget.C, "il2x_pipe_write", Header = "il2x_pipe.h")]
		internal static extern bool Write(void* pipe, byte* buffer, int count);

		[NativeExtern(NativeTarget.C, "il2x_pipe_flush", Header = "il2x_pipe.h")]
		internal static extern bool Flush(void* pipe);

		[NativeExtern(NativeTarget.C, "il2x_pipe_close", Header = "il2x_pipe.h")]
		internal static extern void Close(void* pipe);
	}
}
