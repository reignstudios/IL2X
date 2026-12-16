using System.Runtime.InteropServices;

namespace IL2X.Core;

/// <summary>CPU families a target can generate hardware intrinsics for.</summary>
public enum TargetArchitecture
{
	/// <summary>Not known, or a CPU without intrinsics support in IL2X: only portable code is generated.</summary>
	Unknown,
	X86,
	X64,
	Arm,
	Arm64
}

/// <summary>
/// One SIMD level: the CPU instruction sets the generated code may use.
///
/// IL2X models what .NET Native AOT does for a fixed set of instruction sets: <c>Sse2.IsSupported</c>,
/// <c>Vector128.IsHardwareAccelerated</c>, <c>Vector&lt;T&gt;.Count</c> and the like are constants of the level,
/// and code behind a check that is false is not compiled at all. Nothing is checked at run time, not at launch
/// either: a program built for a level needs a CPU that has it and ends with an illegal instruction on one that
/// does not. A publish makes one build for one level (see <see cref="TargetDescription.Simd"/>); to cover CPUs
/// with different capabilities a program is published once for each. <see cref="None"/>, the default, uses no
/// intrinsics at all: every vector operation runs its portable implementation, on any CPU and with any C compiler.
/// </summary>
public sealed class SimdDescription
{
	private static readonly TargetArchitecture[] x86 = [TargetArchitecture.X64, TargetArchitecture.X86];
	private static readonly TargetArchitecture[] arm64 = [TargetArchitecture.Arm64];
	private static readonly TargetArchitecture[] arm = [TargetArchitecture.Arm];

	/// <summary>
	/// The levels: (architecture, level) -> instruction sets. A row names what its level adds to the rows of the
	/// same architecture before it.
	///
	/// x86 and x64: the levels of the x86-64 psABI, with the instruction sets IL2X has classes for. AVX-512 only
	/// exists as the unit x86-64-v4 defines (F, BW, CD, DQ and VL, which has no member of its own).
	/// Avx512Vbmi is in no level, so it is never supported.
	///
	/// ARM has no such standard: the levels follow the versions of the architecture. Only the first of each
	/// exists so far (ARMv8.0-A for arm64, ARMv7-A with NEON for arm).
	/// </summary>
	private static readonly (string Name, TargetArchitecture[] Architectures, InstructionSet[] Adds)[] levels =
	[
		("x86-64-v1", x86, [InstructionSet.X86Base, InstructionSet.Sse, InstructionSet.Sse2]),
		("x86-64-v2", x86, [InstructionSet.Sse3, InstructionSet.Ssse3, InstructionSet.Sse41, InstructionSet.Sse42, InstructionSet.Popcnt]),
		("x86-64-v3", x86, [InstructionSet.Avx, InstructionSet.Avx2, InstructionSet.Fma, InstructionSet.Bmi1, InstructionSet.Bmi2, InstructionSet.Lzcnt]),
		("x86-64-v4", x86, [InstructionSet.Avx512F, InstructionSet.Avx512BW, InstructionSet.Avx512CD, InstructionSet.Avx512DQ]),
		("arm64-v1", arm64, [InstructionSet.ArmBase, InstructionSet.AdvSimd]),
		("arm-v1", arm, [InstructionSet.ArmBase, InstructionSet.AdvSimd]),
	];

	/// <summary>Names kept for levels IL2X has no classes for yet (ARMv8.2-A, ARMv9.0-A, ARMv8 in 32 bit mode).</summary>
	private static readonly string[] reservedLevels = ["arm64-v2", "arm64-v3", "arm-v2"];

	private readonly SortedSet<InstructionSet> instructionSets;

	private SimdDescription(string name, TargetArchitecture architecture, IEnumerable<InstructionSet> instructionSets)
	{
		Name = name;
		this.instructionSets = new SortedSet<InstructionSet>(instructionSets);
		Architecture = this.instructionSets.Count == 0 ? TargetArchitecture.Unknown : architecture;
	}

	/// <summary>The level without intrinsics: portable code only. The default on every architecture.</summary>
	public static SimdDescription None { get; } = new("none", TargetArchitecture.Unknown, []);

	/// <summary>The name of the level.</summary>
	public string Name { get; }

	/// <summary>The CPU family the intrinsics are for; <see cref="TargetArchitecture.Unknown"/> when there are none.</summary>
	public TargetArchitecture Architecture { get; }

	public IReadOnlyCollection<InstructionSet> InstructionSets => instructionSets;

	/// <summary>False for <see cref="None"/>.</summary>
	public bool IsEnabled => instructionSets.Count != 0;

	public bool IsX86 => Architecture is TargetArchitecture.X86 or TargetArchitecture.X64;
	public bool IsArm => Architecture is TargetArchitecture.Arm or TargetArchitecture.Arm64;
	public bool Is64Bit => Architecture is TargetArchitecture.X64 or TargetArchitecture.Arm64;

	public bool IsSupported(InstructionSet instructionSet) => instructionSets.Contains(instructionSet);

	/// <summary>
	/// Vector128 operations run on SIMD instructions. As in .NET this needs SSE2 on x86.
	///
	/// Deviation from .NET: with NEON the answer is false. The vector types of IL2X.CoreLib.C have no NEON
	/// implementation yet, so on ARM they run their portable code (which C compilers vectorize where they can);
	/// reporting acceleration would send programs down the path they wrote for fast vectors. The NEON
	/// instructions themselves are available through System.Runtime.Intrinsics.Arm.AdvSimd.
	/// </summary>
	public bool IsVector128Accelerated => IsSupported(InstructionSet.Sse2);

	/// <summary>Vector256 operations run on 256 bit instructions. As in .NET this needs AVX2 (AVX alone has no integer operations).</summary>
	public bool IsVector256Accelerated => IsSupported(InstructionSet.Avx2);

	/// <summary>
	/// Vector512 operations run on 512 bit instructions. As in .NET this needs x86-64-v4 (AVX-512 F, BW, CD, DQ
	/// and VL on top of x86-64-v3).
	///
	/// Deviation from .NET, which reports false on the CPUs that lower their clock rate for 512 bit instructions
	/// (the first Intel generations with AVX-512): a level does not know the CPU it will run on, so
	/// naming x86-64-v4 is taken as the wish to use it.
	/// </summary>
	public bool IsVector512Accelerated => IsSupported(InstructionSet.Avx512F);

	/// <summary>
	/// Size of System.Numerics.Vector&lt;T&gt;: 256 bits with AVX2 and 128 bits otherwise. As in .NET it stays at
	/// 256 bits with AVX-512; programs that want 512 bit vectors use Vector512.
	/// </summary>
	public int VectorBits => IsVector256Accelerated ? 256 : 128;

	public static TargetArchitecture HostArchitecture => RuntimeInformation.ProcessArchitecture switch
	{
		System.Runtime.InteropServices.Architecture.X86 => TargetArchitecture.X86,
		System.Runtime.InteropServices.Architecture.X64 => TargetArchitecture.X64,
		System.Runtime.InteropServices.Architecture.Arm => TargetArchitecture.Arm,
		System.Runtime.InteropServices.Architecture.Arm64 => TargetArchitecture.Arm64,
		_ => TargetArchitecture.Unknown
	};

	/// <summary>The accepted levels, for help texts and error messages.</summary>
	public const string Syntax = "none, x86-64-v1, x86-64-v2, x86-64-v3, x86-64-v4, arm64-v1 or arm-v1";

	/// <summary>
	/// The level of a name (see <see cref="Syntax"/>) for an architecture. A level has the instruction sets of the
	/// levels of its architecture before it; the four x86-64 levels are the same for x86 and x64.
	/// Throws <see cref="FormatException"/> for a name that is not a level, is reserved for later, or belongs to
	/// another architecture.
	/// </summary>
	public static SimdDescription Parse(string text, TargetArchitecture architecture)
	{
		string name = text.Trim().ToLowerInvariant();
		if (name == "none") return None;

		if (reservedLevels.Contains(name))
		{
			throw new FormatException($"The SIMD level '{name}' is reserved for later: IL2X has no instruction sets for it yet (expected {Syntax})");
		}

		int index = Array.FindIndex(levels, level => level.Name == name);
		if (index < 0) throw new FormatException($"Unknown SIMD level '{text.Trim()}' (expected {Syntax})");

		var architectures = levels[index].Architectures;
		if (!architectures.Contains(architecture))
		{
			string family = string.Join(" and ", architectures.Select(ArchitectureName));
			throw new FormatException($"'{name}' is a SIMD level of {family}, but the target architecture is {ArchitectureName(architecture)}");
		}

		var sets = new List<InstructionSet>();
		for (int i = 0; i <= index; ++i)
		{
			if (levels[i].Architectures == architectures) sets.AddRange(levels[i].Adds);
		}
		return new SimdDescription(name, architecture, sets);
	}

	private static string ArchitectureName(TargetArchitecture architecture) => architecture.ToString().ToLowerInvariant();

	public override string ToString() => Name;
}
