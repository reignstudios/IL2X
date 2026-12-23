// The address of a method that is a function of C ([NativeExtern]): a delegate over it, a function pointer to
// it, and the same for one whose C name is a macro or a function with other types than the method has.
using System;
using System.Runtime.CompilerServices;

static unsafe class Program
{
	private static double Apply(Func<double, double> function, double value) => function(value);
	private static float Apply(Func<float, float> function, float value) => function(value);
	private static double Apply(Func<double, double, double> function, double left, double right) => function(left, right);

	[MethodImpl(MethodImplOptions.NoInlining)]
	private static Func<double, double> Pick(int which) => which switch
	{
		0 => Math.Sqrt,
		1 => Math.Abs,
		2 => Math.Floor,
		3 => Math.Ceiling,
		4 => Math.Sin,
		_ => Math.Cos,
	};

	private static int Main()
	{
		Console.WriteLine("delegates");
		Console.WriteLine(Apply(Math.Sqrt, 2.25));
		Console.WriteLine(Apply(Math.Abs, -7.5));
		Console.WriteLine(Apply(Math.Floor, -1.5));
		Console.WriteLine(Apply(Math.Ceiling, -1.5));
		Console.WriteLine(Apply(Math.Atan2, 0.0, -1.0) > 3.14);
		Console.WriteLine(Apply(Math.Pow, 2.0, 10.0));
		Console.WriteLine(Apply(MathF.Sqrt, 6.25f));
		Console.WriteLine(Apply(MathF.Abs, -3.5f));
		Console.WriteLine(Apply(Math.Max, 3.0, 4.0));
		Console.WriteLine(Apply(Math.Min, 3.0, 4.0));
		Console.WriteLine(Apply(Math.Truncate, -2.75));
		Console.WriteLine(Apply(Math.Round, 2.5));
		Console.WriteLine(Apply(Math.Exp, 0.0));
		Console.WriteLine(Apply(Math.Log, 1.0));

		Console.WriteLine("picked");
		double sum = 0;
		for (int which = 0; which < 6; which++) sum += Math.Round(Pick(which)(-0.0 + which * 0.5 + 0.25), 6);
		Console.WriteLine(sum);

		Console.WriteLine("function pointers");
		delegate*<double, double> root = &Math.Sqrt;
		delegate*<double, double, double> power = &Math.Pow;
		delegate*<float, float> rootOfFloat = &MathF.Sqrt;
		Console.WriteLine(root(81.0));
		Console.WriteLine(power(3.0, 4.0));
		Console.WriteLine(rootOfFloat(2.25f));

		Console.WriteLine("multicast and equality");
		Func<double, double> first = Math.Sqrt, second = Math.Sqrt, third = Math.Abs;
		Console.WriteLine(first == second);
		Console.WriteLine(first == third);
		Action<double> both = null!;
		double seen = 0;
		both += value => seen += Math.Sqrt(value);
		both += value => seen += Apply(Math.Abs, -value);
		both(16.0);
		Console.WriteLine(seen);
		return 0;
	}
}
