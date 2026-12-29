using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using IL2X.Core.Toolchains;

namespace IL2X.Emitter.LLVM;

/// <summary>
/// The LLVM that reads the IR of a run, and the one place that says what an older LLVM needs written
/// differently. The IR is text and is built by the Clang of the system (<see cref="LlvmTargetDescription.FindClang"/>),
/// so the emitter asks that Clang for its version and writes what it reads.
///
/// The newest form is the one the emitter writes, and every difference is a member here that names the
/// first version with the newer form: nothing else in the emitter compares version numbers. A form for an
/// older LLVM may be slower; the newest one is never changed for it. A run that only generates code
/// (--output-type exe-source, library-source) has no Clang to ask and writes the newest form.
///
/// LLVM 15 is the oldest (<see cref="Oldest"/>): the first whose pointers are 'ptr' without an option.
/// LLVM 14 refuses the IR at the first 'ptr', with and without its option for opaque pointers.
/// </summary>
internal sealed class LlvmVersion
{
	/// <summary>The oldest LLVM the IR can be written for.</summary>
	public const int Oldest = 15;

	/// <summary>
	/// The first LLVM that reads the newest form of the IR, which is what a run writes that only generates
	/// code: the newest of the versions the members below compare with. A member that is added for a newer
	/// LLVM raises it.
	/// </summary>
	public const int NewestFormSince = 19;

	/// <summary>The form the emitter writes when it knows of no Clang, and the one of every LLVM from the last difference on.</summary>
	public static readonly LlvmVersion Newest = new(int.MaxValue, "the newest LLVM");

	private static readonly ConcurrentDictionary<string, LlvmVersion> known = new(StringComparer.Ordinal);

	private LlvmVersion(int major, string text)
	{
		Major = major;
		Text = text;
	}

	/// <summary>The major version of LLVM. For the Clang of Apple it is the LLVM that Clang is made of, not the number Apple gives it.</summary>
	public int Major { get; }

	/// <summary>What the Clang says it is (the first line of 'clang --version').</summary>
	public string Text { get; }

	// ---- what differs ----

	/// <summary>
	/// The address of a thread-local variable is asked for with llvm.threadlocal.address (LLVM 16). LLVM 15
	/// does not know the intrinsic (it would call a function of that name), and a thread-local variable is
	/// named directly there, which every LLVM still reads.
	/// </summary>
	public bool HasThreadLocalAddress => Major >= 16;

	/// <summary>
	/// The intrinsic that gives the number a landing pad has for a type. Since LLVM 19 its name carries the
	/// kind of pointer it takes; an older LLVM knows it only without.
	/// </summary>
	public string TypeIdFor => Major >= 19 ? "llvm.eh.typeid.for.p0" : "llvm.eh.typeid.for";

	/// <summary>
	/// On ARM64 a call of an intrinsic by name gives the bridge function the address of each vector
	/// (<see cref="LlvmCallRules.VectorsOfCByAddress"/>). The link of LLVM 15.0.6 ends in its own vectorizer
	/// on that code (a segmentation fault in BoUpSLP::setInsertPointAfterBundle; Tests/Vectors at armv8-a,
	/// release builds only), so with LLVM 15 the vectors travel in the registers of the platform, which is
	/// slower where a vector lives across the rounds of a loop. LLVM 19 (Xcode) and 22 build it; nothing
	/// between 15 and 19 was tried.
	/// </summary>
	public bool VectorsOfCByAddress => Major >= 16;

	/// <summary>
	/// The first LLVM that knows an instruction set, for the sets LLVM 15 does not know: AVX-VNNI-INT8,
	/// AVX-IFMA and AVX-NE-CONVERT came with LLVM 16, AVX-VNNI-INT16, SHA-512, SM3 and SM4 with LLVM 17.
	/// An older Clang refuses the option and an older LLVM
	/// ignores the feature, so a build with such a set is refused there
	/// (<see cref="LlvmTargetDescription.CanBuild"/>). <see cref="Oldest"/> for every other set.
	/// </summary>
	public static int FirstWith(InstructionSet set) => set switch
	{
		InstructionSet.AvxVnniInt8 => 16,
		InstructionSet.AvxVnniInt16 => 17,
		InstructionSet.AvxIfma => 16,
		InstructionSet.AvxNeConvert => 16,
		InstructionSet.X86Sha512 => 17,
		InstructionSet.X86Sm3 => 17,
		InstructionSet.X86Sm4 => 17,
		InstructionSet.ArmSme2 => 18,
		InstructionSet.ArmSmeF64f64 => 18,
		_ => Oldest
	};

	// ---- which LLVM a Clang is ----

	/// <summary>The LLVM of a Clang, asked once for each path. A Clang that does not say goes as the newest.</summary>
	public static LlvmVersion Of(string clang) => known.GetOrAdd(clang, static path =>
	{
		try
		{
			var (exitCode, output) = ToolRunner.Run(path, "--version", Path.GetDirectoryName(path) ?? ".", LlvmTargetDescription.ToolEnvironment);
			return exitCode == 0 ? Parse(output) ?? Newest : Newest;
		}
		catch (Exception exception) when (exception is IOException or System.ComponentModel.Win32Exception or InvalidOperationException)
		{
			return Newest;
		}
	});

	/// <summary>
	/// Reads what 'clang --version' prints: "clang version 22.1.3 (...)", with the name of a distribution in
	/// front of it on some systems ("Debian clang version 14.0.6"), or "Apple clang version 17.0.0 (...)".
	/// Null when the text has no such line.
	/// </summary>
	public static LlvmVersion? Parse(string text)
	{
		Match match = Regex.Match(text, @"^(?<vendor>.*?)clang version (?<major>\d+)\.(?<minor>\d+)\.(?<patch>\d+)", RegexOptions.Multiline);
		if (!match.Success) return null;

		int major = int.Parse(match.Groups["major"].Value), minor = int.Parse(match.Groups["minor"].Value), patch = int.Parse(match.Groups["patch"].Value);
		string line = text.AsSpan(match.Index).ToString().Split('\n')[0].Trim();
		bool apple = match.Groups["vendor"].Value.Contains("Apple", StringComparison.Ordinal);
		return new LlvmVersion(apple ? OfApple(major, minor, patch) : major, line);
	}

	/// <summary>
	/// The Clang of Xcode counts its own versions. These are the LLVM versions the releases of Xcode are made
	/// of, as far as a difference above depends on them: Apple 14.0.3 (Xcode 14.3) is LLVM 15, Apple 15
	/// (Xcode 15) is LLVM 16, Apple 16 (Xcode 16) is LLVM 17, and Apple 17 (Xcode 16.3 and Xcode 26) is
	/// LLVM 19, which reads the newest form (the whole suite passes with it). A later one counts as that
	/// until a difference above LLVM 19 needs its row here; Apple 21 (Xcode 27.3) is such a one, and the
	/// whole suite passes with it on an M6. Older ones are below <see cref="Oldest"/>.
	/// </summary>
	private static int OfApple(int major, int minor, int patch) => major switch
	{
		>= 17 => 19,
		16 => 17,
		15 => 16,
		14 when minor > 0 || patch >= 3 => 15,
		_ => Math.Min(major, Oldest - 1),
	};
}
