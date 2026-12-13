using System.Runtime.InteropServices;
using Arm = System.Runtime.Intrinsics.Arm;
using X86 = System.Runtime.Intrinsics.X86;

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
/// One SIMD permutation: the CPU instruction sets the generated code may use.
///
/// IL2X models what .NET Native AOT does for a fixed set of instruction sets: <c>Sse2.IsSupported</c>,
/// <c>Vector128.IsHardwareAccelerated</c>, <c>Vector&lt;T&gt;.Count</c> and the like are constants of the permutation,
/// and code behind a check that is false is not compiled at all. Nothing is checked at run time. To cover CPUs
/// with different capabilities a program is published once per permutation (see <see cref="TargetDescription.Simd"/>);
/// each permutation is a complete, independent output. <see cref="None"/> uses no intrinsics at all: every vector
/// operation runs its portable implementation, on any CPU and with any C compiler.
/// </summary>
public sealed class SimdDescription
{
	// each level includes the ones before it
	private static readonly (string Name, InstructionSet Set)[] x86Levels =
	[
		("sse", InstructionSet.Sse), ("sse2", InstructionSet.Sse2), ("sse3", InstructionSet.Sse3), ("ssse3", InstructionSet.Ssse3),
		("sse4.1", InstructionSet.Sse41), ("sse4.2", InstructionSet.Sse42), ("avx", InstructionSet.Avx), ("avx2", InstructionSet.Avx2),
		("avx512", InstructionSet.Avx512F)
	];

	// AVX-512 is one level, x86-64-v4: the instruction sets every CPU with 512 bit vectors has (with VL, which has
	// no member of its own). As in .NET that includes what x86-64-v3 adds to AVX2.
	private static readonly InstructionSet[] avx512Sets =
	[
		InstructionSet.Avx512F, InstructionSet.Avx512BW, InstructionSet.Avx512CD, InstructionSet.Avx512DQ,
		InstructionSet.Fma, InstructionSet.Bmi1, InstructionSet.Bmi2, InstructionSet.Lzcnt
	];

	private readonly SortedSet<InstructionSet> instructionSets;

	private SimdDescription(string name, TargetArchitecture architecture, IEnumerable<InstructionSet> instructionSets)
	{
		Name = name;
		this.instructionSets = new SortedSet<InstructionSet>(instructionSets);
		Architecture = this.instructionSets.Count == 0 ? TargetArchitecture.Unknown : architecture;
	}

	/// <summary>No intrinsics: portable code only.</summary>
	public static SimdDescription None { get; } = new("none", TargetArchitecture.Unknown, []);

	/// <summary>Name as given by the user; names the output directory when more than one permutation is emitted.</summary>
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
	/// and VL on top of x86-64-v3), which is one level here ('avx512').
	///
	/// Deviation from .NET, which reports false on the CPUs that lower their clock rate for 512 bit instructions
	/// (the first Intel generations with AVX-512): a permutation does not know the CPU it will run on, so
	/// naming AVX-512 is taken as the wish to use it.
	/// </summary>
	public bool IsVector512Accelerated => IsSupported(InstructionSet.Avx512F);

	/// <summary>
	/// Size of System.Numerics.Vector&lt;T&gt;: 256 bits with AVX2 and 128 bits otherwise. As in .NET it stays at
	/// 256 bits with AVX-512; programs that want 512 bit vectors use Vector512.
	/// </summary>
	public int VectorBits => IsVector256Accelerated ? 256 : 128;

	/// <summary>Two permutations with the same key generate the same code.</summary>
	public string Key => Architecture + ":" + string.Join(",", instructionSets);

	/// <summary>
	/// A name that only depends on the instruction sets: the highest level followed by the instruction sets it
	/// does not include, for example <c>sse2</c> for the baseline of x64, <c>avx2+lzcnt+bmi1+bmi2+fma</c> for
	/// x86-64-v3, <c>avx512</c> for x86-64-v4 (which includes those four) or <c>avx512+vbmi</c>.
	/// </summary>
	public string CanonicalName
	{
		get
		{
			if (!IsEnabled) return "none";
			if (IsArm) return IsSupported(InstructionSet.AdvSimd) ? "neon" : "arm";

			string name = "x86";
			foreach (var (levelName, set) in x86Levels)
			{
				if (IsSupported(set)) name = levelName;
			}
			if (IsSupported(InstructionSet.Popcnt) && !IsSupported(InstructionSet.Sse42)) name += "+popcnt";
			if (!IsSupported(InstructionSet.Avx512F))
			{
				if (IsSupported(InstructionSet.Lzcnt)) name += "+lzcnt";
				if (IsSupported(InstructionSet.Bmi1)) name += "+bmi1";
				if (IsSupported(InstructionSet.Bmi2)) name += "+bmi2";
				if (IsSupported(InstructionSet.Fma)) name += "+fma";
			}
			if (IsSupported(InstructionSet.Avx512Vbmi)) name += "+vbmi";
			return name;
		}
	}

	/// <summary>The CPU this compiler runs on has every instruction set of the permutation, so its output can be run here.</summary>
	public bool CanRunOnHost
	{
		get
		{
			if (!IsEnabled) return true;
			if (Architecture != HostArchitecture) return false;
			var native = new HashSet<InstructionSet>();
			AddNative(native, Architecture);
			return instructionSets.IsSubsetOf(native);
		}
	}

	/// <summary>The instruction sets every CPU of the architecture .NET runs on has: SSE2 on x86 and x64, NEON on ARM64.</summary>
	public static SimdDescription Baseline(TargetArchitecture architecture) => Parse("baseline", architecture);

	/// <summary>Everything the CPU this compiler runs on supports. The result only runs on CPUs that are at least as capable.</summary>
	public static SimdDescription Native(TargetArchitecture architecture) => Parse("native", architecture);

	public static TargetArchitecture HostArchitecture => RuntimeInformation.ProcessArchitecture switch
	{
		System.Runtime.InteropServices.Architecture.X86 => TargetArchitecture.X86,
		System.Runtime.InteropServices.Architecture.X64 => TargetArchitecture.X64,
		System.Runtime.InteropServices.Architecture.Arm => TargetArchitecture.Arm,
		System.Runtime.InteropServices.Architecture.Arm64 => TargetArchitecture.Arm64,
		_ => TargetArchitecture.Unknown
	};

	/// <summary>Short description of the accepted names, for help texts and error messages.</summary>
	public const string Syntax = "none, baseline, native, sse, sse2, sse3, ssse3, sse4.1, sse4.2, avx, avx2, avx512, "
		+ "x86-64-v2, x86-64-v3, x86-64-v4, neon; add single instruction sets with '+': fma, bmi1, bmi2, lzcnt, popcnt, vbmi (avx2+fma+bmi2)";

	/// <summary>
	/// Parses one permutation, for example <c>none</c>, <c>sse4.2</c> or <c>avx2+fma+bmi2</c> (see <see cref="Syntax"/>).
	/// A level includes the levels below it (avx2 includes avx, sse4.2, ..., sse); sse4.2 includes popcnt, and
	/// avx512 stands for x86-64-v4: AVX-512 F, BW, CD, DQ and VL with fma, bmi1, bmi2 and lzcnt.
	/// Throws <see cref="FormatException"/> for names that are unknown or not available on the architecture.
	/// </summary>
	public static SimdDescription Parse(string text, TargetArchitecture architecture)
	{
		string name = text.Trim().ToLowerInvariant();
		if (name.Length == 0) throw new FormatException("Empty SIMD permutation name");

		var sets = new HashSet<InstructionSet>();
		bool none = false;
		string[] parts = name.Split('+', StringSplitOptions.TrimEntries);
		foreach (string part in parts)
		{
			switch (part)
			{
				case "none":
					none = true;
					break;
				case "baseline":
					if (architecture is TargetArchitecture.X86 or TargetArchitecture.X64) AddX86Level(sets, InstructionSet.Sse2);
					else if (architecture == TargetArchitecture.Arm64) AddArm(sets);
					else none = true;
					break;
				case "native":
					AddNative(sets, architecture);
					none |= sets.Count == 0;
					break;

				case "sse4.1" or "sse41":
					AddX86Level(sets, InstructionSet.Sse41);
					break;
				case "sse4.2" or "sse42" or "x86-64-v2":
					AddX86Level(sets, InstructionSet.Sse42);
					break;
				case "x86-64-v1" or "x86-64":
					AddX86Level(sets, InstructionSet.Sse2);
					break;
				case "x86-64-v3":
					AddX86Level(sets, InstructionSet.Avx2);
					sets.UnionWith([InstructionSet.Fma, InstructionSet.Bmi1, InstructionSet.Bmi2, InstructionSet.Lzcnt]);
					break;
				case "avx512f" or "avx-512" or "x86-64-v4":
					AddX86Level(sets, InstructionSet.Avx512F);
					break;
				case "vbmi" or "avx512vbmi":
					AddX86Level(sets, InstructionSet.Avx512F);
					sets.Add(InstructionSet.Avx512Vbmi);
					break;
				case "fma":
					AddX86Level(sets, InstructionSet.Avx);
					sets.Add(InstructionSet.Fma);
					break;
				case "bmi1" or "bmi":
					sets.UnionWith([InstructionSet.X86Base, InstructionSet.Bmi1]);
					break;
				case "bmi2":
					sets.UnionWith([InstructionSet.X86Base, InstructionSet.Bmi2]);
					break;
				case "lzcnt" or "abm":
					sets.UnionWith([InstructionSet.X86Base, InstructionSet.Lzcnt]);
					break;
				case "popcnt":
					sets.UnionWith([InstructionSet.X86Base, InstructionSet.Popcnt]);
					break;

				case "neon" or "advsimd":
					AddArm(sets);
					break;

				default:
				{
					int level = Array.FindIndex(x86Levels, candidate => candidate.Name == part);
					if (level < 0) throw new FormatException($"Unknown SIMD instruction set '{part}' (expected {Syntax})");
					AddX86Level(sets, x86Levels[level].Set);
					break;
				}
			}
		}

		if (none)
		{
			if (parts.Length != 1 && sets.Count != 0) throw new FormatException($"'{name}' combines 'none' with instruction sets");
			return new SimdDescription(name, TargetArchitecture.Unknown, []);
		}

		bool x86 = sets.Contains(InstructionSet.X86Base);
		bool arm = sets.Contains(InstructionSet.ArmBase);
		if (x86 && arm) throw new FormatException($"'{name}' mixes x86 and ARM instruction sets");
		if (x86 && architecture is not (TargetArchitecture.X86 or TargetArchitecture.X64))
		{
			throw new FormatException($"'{name}' names x86 instruction sets, but the target architecture is {architecture}");
		}
		if (arm && architecture is not (TargetArchitecture.Arm or TargetArchitecture.Arm64))
		{
			throw new FormatException($"'{name}' names ARM instruction sets, but the target architecture is {architecture}");
		}
		return new SimdDescription(name, architecture, sets);
	}

	/// <summary>Parses a comma separated list of permutations. A name that is listed twice is kept once.</summary>
	public static List<SimdDescription> ParseList(string text, TargetArchitecture architecture)
	{
		var result = new List<SimdDescription>();
		foreach (string item in text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
		{
			var permutation = Parse(item, architecture);
			if (result.Any(existing => existing.Name == permutation.Name)) continue;
			result.Add(permutation);
		}
		if (result.Count == 0) throw new FormatException("Empty SIMD permutation list");
		return result;
	}

	private static void AddX86Level(HashSet<InstructionSet> sets, InstructionSet level)
	{
		sets.Add(InstructionSet.X86Base);
		foreach (var (_, set) in x86Levels)
		{
			sets.Add(set);
			if (set == level) break;
		}

		// Every CPU with SSE4.2 has POPCNT, and .NET treats the two as one level (x86-64-v2).
		if (sets.Contains(InstructionSet.Sse42)) sets.Add(InstructionSet.Popcnt);
		if (sets.Contains(InstructionSet.Avx512F)) sets.UnionWith(avx512Sets);
	}

	private static void AddArm(HashSet<InstructionSet> sets)
	{
		sets.Add(InstructionSet.ArmBase);
		sets.Add(InstructionSet.AdvSimd);
	}

	/// <summary>Instruction sets of the CPU the compiler itself runs on, as reported by the .NET runtime.</summary>
	private static void AddNative(HashSet<InstructionSet> sets, TargetArchitecture architecture)
	{
		if (architecture != HostArchitecture)
		{
			throw new FormatException($"'native' needs the target architecture ({architecture}) to be the one of this machine ({HostArchitecture})");
		}

		if (architecture is TargetArchitecture.X86 or TargetArchitecture.X64)
		{
			// levels are only usable in order: AVX2 without SSE4.1 is not a permutation the vector code is written for
			(bool Supported, InstructionSet Set)[] levels =
			[
				(X86.Sse.IsSupported, InstructionSet.Sse), (X86.Sse2.IsSupported, InstructionSet.Sse2), (X86.Sse3.IsSupported, InstructionSet.Sse3),
				(X86.Ssse3.IsSupported, InstructionSet.Ssse3), (X86.Sse41.IsSupported, InstructionSet.Sse41), (X86.Sse42.IsSupported, InstructionSet.Sse42),
				(X86.Avx.IsSupported, InstructionSet.Avx), (X86.Avx2.IsSupported, InstructionSet.Avx2),

				// one level here: a CPU that only has some of x86-64-v4 is treated as one without AVX-512
				(X86.Avx512F.IsSupported && X86.Avx512BW.IsSupported && X86.Avx512CD.IsSupported && X86.Avx512DQ.IsSupported
					&& X86.Avx512F.VL.IsSupported && X86.Fma.IsSupported && X86.Bmi1.IsSupported && X86.Bmi2.IsSupported
					&& X86.Lzcnt.IsSupported, InstructionSet.Avx512F)
			];
			foreach (var (supported, set) in levels)
			{
				if (!supported) break;
				AddX86Level(sets, set);
			}

			if (sets.Count == 0) return;
			if (X86.Fma.IsSupported && sets.Contains(InstructionSet.Avx)) sets.Add(InstructionSet.Fma);
			if (X86.Bmi1.IsSupported) sets.Add(InstructionSet.Bmi1);
			if (X86.Bmi2.IsSupported) sets.Add(InstructionSet.Bmi2);
			if (X86.Lzcnt.IsSupported) sets.Add(InstructionSet.Lzcnt);
			if (X86.Popcnt.IsSupported) sets.Add(InstructionSet.Popcnt);
			if (X86.Avx512Vbmi.IsSupported && sets.Contains(InstructionSet.Avx512F)) sets.Add(InstructionSet.Avx512Vbmi);
		}
		else if (architecture is TargetArchitecture.Arm or TargetArchitecture.Arm64)
		{
			if (Arm.AdvSimd.IsSupported) AddArm(sets);
		}
	}

	public override string ToString() => Name;
}
