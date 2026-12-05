using IL2X.Core.IR;
using IL2X.Core.TypeSystem;

namespace IL2X.Core.Optimization.Passes;

/// <summary>
/// Removes static constructor checks that are known to have happened already: a repeated check inside a block,
/// and any check for a type the entry block of the method has checked (the entry block always runs first).
/// </summary>
public sealed class StaticInitCheckEliminationPass : IOptimizationPass
{
	public void Run(IRMethod method, OptimizationContext context)
	{
		if (method.Blocks.Count == 0) return;

		var checkedAtEntry = new HashSet<ResolvedType>();
		RemoveRepeated(method.Blocks[0], checkedAtEntry);

		// an entry block inside a try can be left through an exception before it reaches its checks,
		// so its handlers cannot rely on them
		if (method.Blocks[0].Region != null) checkedAtEntry.Clear();

		for (int i = 1; i < method.Blocks.Count; ++i)
		{
			RemoveRepeated(method.Blocks[i], new HashSet<ResolvedType>(checkedAtEntry));
		}
	}

	private static void RemoveRepeated(IRBlock block, HashSet<ResolvedType> alreadyChecked)
	{
		block.Statements.RemoveAll(statement => statement is IREnsureStaticInit init && !alreadyChecked.Add(init.Type));
	}
}
