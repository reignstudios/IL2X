import java.lang.reflect.Method;
import java.lang.reflect.Modifier;
import java.util.Arrays;
import java.util.concurrent.CountDownLatch;

/*
 * The application that hosts the program of this directory, which IL2X built as a library of the Java target:
 * a jar without a class to start, whose class IL2X.Main has what a host calls as public static methods.
 *
 * It runs the program on a thread of its own (IL2X.Main.IL2X_Main), waits until the program calls ready(),
 * calls the exported methods from its first thread and from four more at once, asks the program to end
 * (IL2X.Main.IL2X_Shutdown), waits for IL2X_Main to return and ends with the number it returned.
 */
public final class Host {
	private static final CountDownLatch running = new CountDownLatch(1);
	private static volatile int result = -1;
	private static final int THREADS = 5;

	/* What Main of the program calls when it runs (Program.Ready). From here on the host may call the exported methods. */
	public static void ready() {
		running.countDown();
	}

	private static int wrong;

	private static void expect(boolean right, String what) {
		if (!right) {
			++wrong;
			System.out.println("host: wrong: " + what);
		}
	}

	public static void main(String[] arguments) throws Exception {
		/* what a host sees of the library: the public static methods of IL2X.Main */
		Method[] methods = IL2X.Main.class.getDeclaredMethods();
		String[] seen = new String[methods.length];
		for (int index = 0; index != methods.length; ++index) {
			Method method = methods[index];
			StringBuilder text = new StringBuilder(Modifier.toString(method.getModifiers())).append(' ')
				.append(method.getReturnType().getName()).append(' ').append(method.getName()).append('(');
			Class<?>[] parameters = method.getParameterTypes();
			for (int parameter = 0; parameter != parameters.length; ++parameter) {
				text.append(parameter == 0 ? "" : ", ").append(parameters[parameter].getTypeName());
			}
			seen[index] = text.append(')').toString();
		}
		Arrays.sort(seen);
		for (String line : seen) System.out.println("host: IL2X.Main has " + line);

		/* asking before the program runs is allowed: here it would end the program at once, so it is not done */
		System.out.println("host: calls IL2X_Main on a thread of its own");
		Thread program = new Thread(() -> result = IL2X.Main.IL2X_Main(new String[] { "first", "second" }));
		program.start();
		running.await();

		System.out.println("host: exports_add(40, 2) = " + IL2X.Main.exports_add(40, 2));
		System.out.println("host: exports_scale(1.5, 4) = " + IL2X.Main.exports_scale(1.5, 4f));
		System.out.println("host: exports_apply(Multiply, 6, 7) = " + IL2X.Main.exports_apply(1, 6, 7));
		IL2X.Main.exports_note(40);
		IL2X.Main.exports_note(2);

		/* the other types of values */
		expect(IL2X.Main.exports_sbyte((byte)127) == -128, "sbyte");
		expect(IL2X.Main.exports_byte(200) == 201, "byte");
		expect(IL2X.Main.exports_byte(255) == 0, "byte at its end");
		expect(IL2X.Main.exports_byte(0x1FF) == 0, "a byte that is no byte: its low eight bits count");
		expect(IL2X.Main.exports_short(Short.MAX_VALUE) == Short.MIN_VALUE, "short");
		expect(IL2X.Main.exports_ushort((char)65535) == 0, "ushort");
		expect(IL2X.Main.exports_ushort((char)40000) == 40001, "ushort above 32767");
		expect(IL2X.Main.exports_uint(-1) == 0, "uint at its end");
		expect(IL2X.Main.exports_uint(Integer.MAX_VALUE) == Integer.MIN_VALUE, "uint above 2147483647");
		expect(IL2X.Main.exports_half(-2) == Integer.MAX_VALUE, "uint is unsigned to the program");
		expect(IL2X.Main.exports_long(Long.MAX_VALUE) == Long.MIN_VALUE, "long");
		expect(IL2X.Main.exports_ulong(-2L) == Long.MAX_VALUE, "ulong is unsigned to the program");
		expect(IL2X.Main.exports_float(1.25f) == 2.5f, "float");
		expect(IL2X.Main.exports_nint(-1L) == 0, "nint");
		expect(IL2X.Main.exports_nint(0x100000000L) == 0x100000001L, "nint has 64 bits");
		expect(IL2X.Main.exports_nuint(-1L) == 0, "nuint");
		expect(!IL2X.Main.exports_bool(true) && IL2X.Main.exports_bool(false), "bool");
		expect(IL2X.Main.exports_char('a') == 'b', "char");
		expect(IL2X.Main.exports_operation(0) == 1 && IL2X.Main.exports_operation(2) == 0, "an enum");
		expect(IL2X.Main.exports_switch(0) == 200 && IL2X.Main.exports_switch(200) == 0, "an enum of bytes");
		System.out.println("host: " + wrong + " of the other types of values came back wrong");
		wrong = 0;

		/* structs by value: objects the host makes */
		Shapes.Vec2 vector = new Shapes.Vec2();
		vector.X = 3;
		vector.Y = 4;
		Shapes.Vec2 flipped = IL2X.Main.exports_flip(vector);
		expect(flipped.X == 4 && flipped.Y == 3 && flipped != vector, "a struct of two floats");

		Shapes.Vec2 grown = IL2X.Main.exports_grow(vector, 10);
		expect(grown.X == 13 && grown.Y == 14, "a struct the method changes");
		expect(vector.X == 3 && vector.Y == 4, "the struct of the host after the method changed its own");

		Shapes.Vec2 origin = IL2X.Main.exports_origin();
		expect(origin.X == 1 && origin.Y == 2, "the value of a field of the program");
		origin.X = 100;
		expect(IL2X.Main.exports_origin().X == 1, "the field of the program after the host changed what it got");

		Shapes.Segment segment = new Shapes.Segment();
		segment.To.X = 3;
		segment.To.Y = 4;
		expect(IL2X.Main.exports_length(segment) == 25, "a struct of structs");

		Shapes.Packed packed = new Shapes.Packed();
		packed.A = 1;
		packed.B = 2;
		packed.C = (byte)253;
		packed.D = 4;
		packed.E = 5;
		packed.F = false;
		packed.G = 'a';
		packed.H = -2;
		Shapes.Packed back = IL2X.Main.exports_packed(packed);
		expect(back.A == 2 && back.B == 4 && (back.C & 0xFF) == 0 && back.D == 8 && back.E == 10 && back.F && back.G == 'g' && back.H == Integer.MAX_VALUE,
			"a struct with a field of every kind");

		Program$Pair pair = new Program$Pair();
		pair.First = 1;
		pair.Second = 2;
		Program$Pair swapped = IL2X.Main.exports_swap(pair);
		expect(swapped.First == 2 && swapped.Second == 1, "a nested struct");
		System.out.println("host: " + wrong + " of the calls with structs by value came back wrong");

		/* from five threads at once: the first thread and four more */
		final int built = IL2X.Main.exports_build(20);
		final int[] different = new int[THREADS];
		Thread[] threads = new Thread[THREADS - 1];
		for (int index = 0; index != threads.length; ++index) {
			final int own = index + 1;
			threads[index] = new Thread(() -> calls(own, built, different));
			threads[index].start();
		}
		calls(0, built, different);
		for (Thread thread : threads) thread.join();

		int others = 0;
		for (int count : different) others += count;
		System.out.println("host: exports_build(20) = " + built + ", and " + others + " of 100 calls on 5 threads gave something else");
		System.out.println("host: exports_count says " + IL2X.Main.exports_count(0) + " after 20000 calls on each of 5 threads");

		/* the program ends when it is asked to; the request is one that stays, so a second one changes nothing */
		IL2X.Main.IL2X_Shutdown();
		IL2X.Main.IL2X_Shutdown();
		program.join();
		IL2X.Main.IL2X_Shutdown();
		System.out.println("host: IL2X_Main returned " + result);
		System.exit(result);
	}

	private static void calls(int thread, int built, int[] different) {
		for (int round = 0; round != 20; ++round) {
			if (IL2X.Main.exports_build(20) != built) ++different[thread];
		}
		for (int round = 0; round != 20000; ++round) IL2X.Main.exports_count(1);
	}
}
