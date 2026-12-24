namespace IL2X.Emitter.Java;

/// <summary>
/// Writes a compiled program as class files of the JVM, packed into one jar.
///
/// So far only what writes class files and jars is there (<see cref="ClassFile"/>); the code that turns
/// the methods of a program into them is the next step, so every program is an error for now.
/// </summary>
public sealed class JavaEmitter : IEmitter
{
	public EmitResult Emit(EmitContext context)
	{
		context.Diagnostics.Error("The Java target cannot compile a program yet: it is under construction");
		return new EmitResult
		{
			TargetName = context.Target.TargetName,
			Simd = context.Simd,
			OutputDirectory = context.OutputDirectory,
			Success = false
		};
	}
}
