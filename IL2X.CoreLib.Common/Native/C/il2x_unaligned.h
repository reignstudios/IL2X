/*
 * IL2X access to a value at an address that need not be a multiple of the alignment of its type. Only part of
 * programs for a target that reads and writes values at aligned addresses alone (asm.js: its typed arrays
 * drop the low bits of the address; RISC-V with the vector extension: the compiler reads neighbouring values
 * as a vector, which a processor may refuse at such an address), and only of those that take the address of a field that lies unaligned
 * in its struct: a struct with a Pack below the alignment of the field, or with explicit offsets.
 *
 * C reads such a field correctly where it is named as a member of its struct, which is declared packed. Once
 * the address of the field is in a pointer to the type of the field, the compiler takes the pointer for an
 * aligned one. IL2X_UNALIGNED names the value behind the pointer as the member of a packed struct again, so
 * the compiler assumes nothing about the address. It is a value that can be read, assigned and, for a struct,
 * continued with a member.
 */
#ifndef IL2X_UNALIGNED_H
#define IL2X_UNALIGNED_H

#include "il2x_platform.h"

#if defined(__GNUC__) || defined(__clang__)
#define IL2X_UNALIGNED(type, pointer) (((struct __attribute__((packed)) { type il2x_value; } *)(void*)(pointer))->il2x_value)
#else
#error "IL2X_UNALIGNED: this compiler has no known way to declare a packed struct inside an expression"
#endif

#endif
