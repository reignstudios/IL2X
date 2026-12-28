/*
 * The application that hosts the program of this directory, which IL2X built as a library of the Java target,
 * and asks it to end with IL2X.Main.IL2X_Shutdown.
 *
 * It runs the program on a thread of its own. The program then runs until it is asked to end: the host waits
 * a short moment, calls IL2X_Shutdown from its first thread and waits for the other thread, on which
 * IL2X_Main returns when Main has returned and the thread the program started has ended. The program is not
 * given an array of arguments, which is the same to it as an empty one.
 *
 * Nothing here depends on where the program was when the request came (it may not even have started). The
 * call of IL2X_Shutdown after IL2X_Main has returned shows that the call is harmless then.
 */
public final class Host {
	private static volatile int result = -1;

	public static void main(String[] arguments) throws Exception {
		System.out.println("host: calls IL2X_Main on a thread of its own");
		Thread program = new Thread(() -> result = IL2X.Main.IL2X_Main(null));
		program.start();

		Thread.sleep(200);
		IL2X.Main.IL2X_Shutdown();
		program.join();

		IL2X.Main.IL2X_Shutdown();
		System.out.println("host: asked the program to end, and IL2X_Main returned " + result);
		System.exit(result);
	}
}
