// The smallest program: the value returned by Main becomes the exit code of the process.
internal static class Program
{
	private static int Twice(int value) => value * 2;

	private static int Main()
	{
		int result = 0;
		for (int i = 0; i < 6; ++i) result += i; // 15
		return Twice(result) + 12;
	}
}
