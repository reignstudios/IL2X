/*
 * IL2X serial ports (System.IO.Ports.SerialPort). Only linked into programs that use them.
 *
 * Windows: the Win32 communications API (CreateFileW, DCB, COMMTIMEOUTS).
 * POSIX: termios on a device file (typically under /dev).
 * Elsewhere: every call returns IL2X_SERIAL_UNSUPPORTED.
 *
 * Port names are UTF-16 text that is not zero terminated. On Windows they look like "COM1";
 * CreateFile is given "\\.\COM1". On POSIX they are paths such as "/dev/ttyUSB0".
 */
#ifndef IL2X_SERIAL_H
#define IL2X_SERIAL_H

#include "il2x_platform.h"

/* An open serial port. */
typedef struct il2x_serial il2x_serial;

/* Results of the functions that return a status. */
#define IL2X_SERIAL_OK            0
#define IL2X_SERIAL_NOT_FOUND     1
#define IL2X_SERIAL_ACCESS_DENIED 2
#define IL2X_SERIAL_ERROR         3
#define IL2X_SERIAL_UNSUPPORTED   4
#define IL2X_SERIAL_TIMEOUT       5
#define IL2X_SERIAL_INVALID       6 /* settings the platform cannot apply */

/* The values of System.IO.Ports.Parity. */
#define IL2X_SERIAL_PARITY_NONE  0
#define IL2X_SERIAL_PARITY_ODD   1
#define IL2X_SERIAL_PARITY_EVEN  2
#define IL2X_SERIAL_PARITY_MARK  3
#define IL2X_SERIAL_PARITY_SPACE 4

/* The values of System.IO.Ports.StopBits. */
#define IL2X_SERIAL_STOP_ONE            1
#define IL2X_SERIAL_STOP_TWO            2
#define IL2X_SERIAL_STOP_ONE_POINT_FIVE 3

/* The values of System.IO.Ports.Handshake. */
#define IL2X_SERIAL_HANDSHAKE_NONE                0
#define IL2X_SERIAL_HANDSHAKE_XON_XOFF             1
#define IL2X_SERIAL_HANDSHAKE_REQUEST_TO_SEND      2
#define IL2X_SERIAL_HANDSHAKE_REQUEST_TO_SEND_XON_XOFF 3

/*
 * The names of the serial ports of this machine, written one after another into buffer as UTF-16
 * (not zero terminated), each preceded by its length as a 32 bit integer (native endian). Stores how
 * many names there are in *count. Returns IL2X_SERIAL_OK, or IL2X_SERIAL_ERROR when the buffer is too
 * small (nothing is stored then; *count is the number of names that would have been written). capacity
 * is in UTF-16 code units of buffer space after the length prefixes are accounted for in the layout:
 * each entry is [il2x_i32 length][length code units]. The total bytes written are
 * count * 4 + sum(lengths) * sizeof(il2x_char), measured in bytes against capacity * sizeof(il2x_char)
 * is awkward — capacity is the number of il2x_char cells the buffer holds; length prefixes occupy
 * (sizeof(il2x_i32)/sizeof(il2x_char)) cells each on the same buffer. Simpler contract below.
 */

/*
 * Lists port names into a byte buffer: for each name, a little-endian int32 character count, then that
 * many UTF-16 code units. Sets *count to the number of names. Returns OK, or ERROR when capacityBytes
 * is too small (*count still set to how many names exist). Unsupported platforms return UNSUPPORTED.
 */
il2x_i32 il2x_serial_get_port_names(void* buffer, il2x_i32 capacityBytes, il2x_i32* count);

/*
 * Opens the port and applies the given settings. readTimeoutMilliseconds / writeTimeoutMilliseconds
 * use -1 for no limit (SerialPort.InfiniteTimeout). Stores the port in *port and returns OK, or stores
 * 0 and returns why not.
 */
il2x_i32 il2x_serial_open(
	const il2x_char* name, il2x_i32 nameLength,
	il2x_i32 baudRate, il2x_i32 dataBits, il2x_i32 parity, il2x_i32 stopBits, il2x_i32 handshake,
	il2x_i32 readTimeoutMilliseconds, il2x_i32 writeTimeoutMilliseconds,
	il2x_bool dtrEnable, il2x_bool rtsEnable,
	il2x_serial** port);

/* Applies settings to an open port (everything Open takes after the name). */
il2x_i32 il2x_serial_configure(
	il2x_serial* port,
	il2x_i32 baudRate, il2x_i32 dataBits, il2x_i32 parity, il2x_i32 stopBits, il2x_i32 handshake,
	il2x_i32 readTimeoutMilliseconds, il2x_i32 writeTimeoutMilliseconds);

il2x_i32 il2x_serial_set_dtr(il2x_serial* port, il2x_bool enabled);
il2x_i32 il2x_serial_set_rts(il2x_serial* port, il2x_bool enabled);
il2x_i32 il2x_serial_set_break(il2x_serial* port, il2x_bool enabled);

/* Modem status lines: 1 when asserted, 0 when not. */
il2x_i32 il2x_serial_get_modem_status(il2x_serial* port, il2x_bool* cts, il2x_bool* dsr, il2x_bool* cd, il2x_bool* ring);

/* How many bytes can be read without blocking; -1 on failure. */
il2x_i32 il2x_serial_bytes_to_read(il2x_serial* port);

/* Reads up to count bytes. Returns the number read, 0 on end/timeout with nothing, or -1 on failure. */
il2x_i32 il2x_serial_read(il2x_serial* port, void* buffer, il2x_i32 count);

/* Writes count bytes. Returns 0 when not everything could be written. */
il2x_bool il2x_serial_write(il2x_serial* port, const void* buffer, il2x_i32 count);

il2x_bool il2x_serial_discard_in(il2x_serial* port);
il2x_bool il2x_serial_discard_out(il2x_serial* port);
il2x_bool il2x_serial_flush(il2x_serial* port);

void il2x_serial_close(il2x_serial* port);

#endif
