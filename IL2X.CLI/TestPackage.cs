using System.Text;

namespace IL2X.CLI;

/// <summary>
/// The tests of a run as a directory that is copied to another machine and run there (<c>test --package</c>):
/// for a machine the tests cannot be built on, because it is too slow or has no compiler, and which is the
/// only place they may run, since a program runs on the processor it was built for and nowhere else.
///
/// The machine needs a POSIX shell and nothing else. <c>run-tests.sh</c> starts every program as the test run
/// does (its directory as the working directory, its arguments, its standard input, a time limit) and keeps
/// what it wrote and its exit code under <c>results</c>. The verdict is given where the tests were built
/// (<c>test --package-results</c>), by the comparison every test run makes; the script prints a first one of
/// its own, which is the same wherever a program writes no carriage return.
///
/// <code>
/// run-tests.sh
/// tests/&lt;test&gt;.&lt;configuration&gt;/label              the name the test is listed under
///                                  bin/               the directory of the executable, as it was built
///                                  command.sh         starts the program with its arguments
///                                  input              what the program reads from its standard input
///                                  expected-output    absent when the output is not compared
///                                  expected-exit-code
/// results/&lt;test&gt;.&lt;configuration&gt;/output, error, exit-code    written by run-tests.sh; exit-code is "timeout" for a program that was ended
/// </code>
/// </summary>
internal sealed class TestPackage
{
	private readonly string directory;
	private readonly int timeoutSeconds;

	public TestPackage(string directory, int timeoutSeconds)
	{
		this.directory = Path.GetFullPath(directory);
		this.timeoutSeconds = timeoutSeconds;
	}

	public int Count { get; private set; }

	/// <summary>Empties the directory and writes the script; null, or why the directory cannot be used.</summary>
	public string? Begin()
	{
		try
		{
			if (Directory.Exists(directory))
			{
				// only a directory that holds a package, or nothing, is emptied
				bool isPackage = File.Exists(Path.Combine(directory, ScriptName));
				if (!isPackage && Directory.EnumerateFileSystemEntries(directory).Any())
					return $"The directory of --package is not empty and holds no test package: {directory}";
				Directory.Delete(directory, recursive: true);
			}
			Directory.CreateDirectory(Path.Combine(directory, "tests"));
			string script = Path.Combine(directory, ScriptName);
			File.WriteAllText(script, Script.Replace("\r\n", "\n").Replace("@TIMEOUT@", timeoutSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture)), new UTF8Encoding(false));
			MakeExecutable(script);
			return null;
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
		{
			return $"The directory of --package cannot be written: {exception.Message}";
		}
	}

	/// <summary>Adds a built test; null, or why it could not be copied.</summary>
	public string? Add(string testName, string configuration, string label, string executable, IReadOnlyList<string> arguments, byte[] input, string? expectedOutput, int expectedExitCode)
	{
		try
		{
			string test = Path.Combine(directory, "tests", testName + "." + configuration);
			string bin = Path.Combine(test, "bin");
			CopyDirectory(Path.GetDirectoryName(executable)!, bin);
			MakeExecutable(Path.Combine(bin, Path.GetFileName(executable)));

			var encoding = new UTF8Encoding(false);
			File.WriteAllText(Path.Combine(test, "label"), label + "\n", encoding);
			File.WriteAllBytes(Path.Combine(test, "input"), input);
			if (expectedOutput != null) File.WriteAllText(Path.Combine(test, "expected-output"), expectedOutput, encoding);
			File.WriteAllText(Path.Combine(test, "expected-exit-code"), expectedExitCode.ToString(System.Globalization.CultureInfo.InvariantCulture) + "\n", encoding);

			// by its full path, as a test run starts it: a program that starts itself again goes by that path (Processes)
			var command = new StringBuilder("exec \"$PWD\"/").Append(Quote(Path.GetFileName(executable)));
			foreach (string argument in arguments) command.Append(' ').Append(Quote(argument));
			File.WriteAllText(Path.Combine(test, "command.sh"), command.Append('\n').ToString(), encoding);
			++Count;
			return null;
		}
		catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
		{
			return $"could not be added to the package: {exception.Message}";
		}
	}

	/// <summary>A word of the shell that stands for the text, whatever it holds.</summary>
	private static string Quote(string text) => "'" + text.Replace("'", "'\\''") + "'";

	private static void CopyDirectory(string source, string target)
	{
		Directory.CreateDirectory(target);
		foreach (string file in Directory.GetFiles(source)) File.Copy(file, Path.Combine(target, Path.GetFileName(file)), overwrite: true);
		foreach (string child in Directory.GetDirectories(source)) CopyDirectory(child, Path.Combine(target, Path.GetFileName(child)));
	}

	private static void MakeExecutable(string file)
	{
		if (OperatingSystem.IsWindows()) return;
		File.SetUnixFileMode(file, File.GetUnixFileMode(file) | UnixFileMode.UserExecute | UnixFileMode.GroupExecute | UnixFileMode.OtherExecute);
	}

	// ---- results ----

	/// <summary>
	/// What <c>run-tests.sh</c> left of one test, compared as a test run compares: null when the test passed,
	/// otherwise what differs. <paramref name="label"/> is the name the test is listed under.
	/// </summary>
	public static IEnumerable<(string Label, string? Failure)> Check(string directory)
	{
		string tests = Path.Combine(directory, "tests");
		foreach (string test in Directory.GetDirectories(tests).Order(StringComparer.Ordinal))
		{
			string name = Path.GetFileName(test);
			string label = File.Exists(Path.Combine(test, "label")) ? File.ReadAllText(Path.Combine(test, "label")).Trim() : name;
			string results = Path.Combine(directory, "results", name);
			string exitFile = Path.Combine(results, "exit-code");
			if (!File.Exists(exitFile))
			{
				yield return (label, "was not run: the package has no result for it");
				continue;
			}

			string exit = File.ReadAllText(exitFile).Trim();
			if (exit == "timeout")
			{
				yield return (label, $"did not finish within its time limit");
				continue;
			}

			string expectedExit = File.ReadAllText(Path.Combine(test, "expected-exit-code")).Trim();
			string output = TestCommand.Normalize(ReadText(Path.Combine(results, "output")));
			string error = TestCommand.Normalize(ReadText(Path.Combine(results, "error")));
			string expectedFile = Path.Combine(test, "expected-output");
			string? expected = File.Exists(expectedFile) ? File.ReadAllText(expectedFile) : null;

			var problems = new StringBuilder();
			if (exit != expectedExit)
			{
				problems.Append(int.TryParse(exit, out int code)
					? $"exit code {code} (0x{code:X8}), expected {expectedExit}\n"
					: $"exit code '{exit}', expected {expectedExit}\n");
			}
			if (expected != null && output != expected) problems.Append(TestCommand.DescribeOutputDifference(expected, output));
			if (problems.Length == 0)
			{
				yield return (label, null);
				continue;
			}
			if (error.Length != 0) problems.Append("standard error:\n").Append(error).Append('\n');
			yield return (label, problems.ToString().TrimEnd());
		}
	}

	/// <summary>The output of a program as the test run reads it from a pipe: UTF-8, whatever the bytes are.</summary>
	private static string ReadText(string file) => File.Exists(file) ? Encoding.UTF8.GetString(File.ReadAllBytes(file)) : "";

	public const string ScriptName = "run-tests.sh";

	/// <summary>
	/// POSIX shell and the tools every system has with it (cmp, tr, sleep, kill): the machine the package is
	/// for may have nothing else. A program that runs longer than the limit is ended; where the system has the
	/// command timeout it is used, otherwise a second process waits and ends the program.
	/// </summary>
	private const string Script = """
		#!/bin/sh
		# Runs the tests of an IL2X test package (IL2X.CLI test --package) on this machine and keeps what
		# each program wrote under results/. Copy the directory back and let the machine that built it
		# give the verdict: IL2X.CLI test --package-results <directory>.
		#
		#   sh run-tests.sh [text ...]     only the tests whose name contains one of the texts

		cd "$(dirname "$0")" || exit 2
		root=$(pwd)
		limit=${IL2X_TEST_TIMEOUT:-@TIMEOUT@}
		rm -rf "$root/results"
		mkdir "$root/results" || exit 2

		passed=0
		failed=0
		failures=

		for test in "$root"/tests/*/
		do
			test=${test%/}
			name=${test##*/}
			[ -f "$test/command.sh" ] || continue

			if [ $# -ne 0 ]
			then
				wanted=no
				for text in "$@"
				do
					case $name in *"$text"*) wanted=yes ;; esac
				done
				[ $wanted = yes ] || continue
			fi

			label=$name
			[ -f "$test/label" ] && label=$(cat "$test/label")
			results=$root/results/$name
			mkdir -p "$results"
			cd "$test/bin" || continue

			if command -v timeout > /dev/null 2>&1
			then
				timeout -s KILL "$limit" sh ../command.sh < ../input > "$results/output" 2> "$results/error"
				code=$?
				# 137: ended by the signal of timeout
				[ $code -eq 137 ] && code=timeout
			else
				sh ../command.sh < ../input > "$results/output" 2> "$results/error" &
				program=$!
				(
					trap 'kill $waiting 2> /dev/null; exit 0' TERM
					sleep "$limit" &
					waiting=$!
					wait $waiting
					kill -KILL $program 2> /dev/null && echo timeout > "$results/ended"
				) &
				watch=$!
				wait $program
				code=$?
				kill -TERM $watch 2> /dev/null
				wait $watch 2> /dev/null
				[ -f "$results/ended" ] && code=timeout
				rm -f "$results/ended"
			fi
			echo "$code" > "$results/exit-code"

			verdict=PASS
			expected=$(cat "$test/expected-exit-code")
			if [ "$code" = timeout ]
			then
				verdict="FAIL  (did not finish within $limit seconds)"
			elif [ "$code" != "$expected" ]
			then
				verdict="FAIL  (exit code $code, expected $expected)"
			elif [ -f "$test/expected-output" ]
			then
				tr -d '\r' < "$results/output" | cmp -s - "$test/expected-output" || verdict="FAIL  (output differs)"
			fi

			case $verdict in
				PASS) passed=$((passed + 1)); echo "PASS  $label" ;;
				*) failed=$((failed + 1)); failures="$failures  failed: $label
		"; echo "$verdict  $label" | sed 's/^FAIL  \(([^)]*)\)  \(.*\)$/FAIL  \2: \1/' ;;
			esac
		done

		echo
		echo "$passed passed, $failed failed on $(uname -sm) (first verdict of this machine; IL2X.CLI test --package-results gives the one that counts)"
		printf '%s' "$failures"
		[ $failed -eq 0 ]
		""";
}
