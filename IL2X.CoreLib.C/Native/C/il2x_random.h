/*
 * IL2X random numbers of the operating system (System.Security.Cryptography.RandomNumberGenerator):
 * numbers that are fit for keys, unlike the ones of System.Random. Only linked into programs that use it.
 */
#ifndef IL2X_RANDOM_H
#define IL2X_RANDOM_H

#include "il2x_platform.h"

/*
 * Fills the buffer with random bytes of the operating system. Returns 1, or 0 when the platform has no
 * source of such numbers or the source failed; the buffer has no usable content then.
 */
il2x_bool il2x_random_bytes(il2x_u8* buffer, il2x_i32 count);

#endif
