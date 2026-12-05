using IL2X.Core.IR;
using IL2X.Core.Optimization.Passes;
using IL2X.Core.TypeSystem;

namespace IL2X.Core.Optimization;

/// <summary>Whole program facts available to optimization passes.</summary>
public sealed class OptimizationContext
{
	public OptimizationContext(TypeSystemContext types, OptimizationDescription options, IReadOnlyList<ResolvedType> constructedTypes)
	{
		Types = types;
		Options = options;
		ConstructedTypes = constructedTypes;
	}

	public TypeSystemContext Types { get; }
	public OptimizationDescription Options { get; }

	/// <summary>Types that are instantiated somewhere in the program; no other type can be the runtime type of an object.</summary>
	public IReadOnlyList<ResolvedType> ConstructedTypes { get; }
}

/// <summary>A transformation of one method body. Passes are target independent: every emitter benefits from them.</summary>
public interface IOptimizationPass
{
	void Run(IRMethod method, OptimizationContext context);
}

/// <summary>
/// The IL optimizer: runs after lowering and before any emitter sees a method.
/// Besides making code faster it folds the temps of the lowered stack code back into expressions,
/// which is what keeps emitted code small and readable.
/// </summary>
public sealed class ILOptimizer
{
	private readonly List<IOptimizationPass> passes = [];

	public ILOptimizer(OptimizationDescription options)
	{
		// requested removal of checks is not an optimization that can be switched off
		passes.Add(new CheckRemovalPass());

		if (!options.OptimizeIL) return;

		passes.Add(new DevirtualizationPass());
		passes.Add(new BlockCleanupPass());
		passes.Add(new NullCheckEliminationPass());
		passes.Add(new StaticInitCheckEliminationPass());
		passes.Add(new ExpressionFoldingPass());
		passes.Add(new DeadStoreEliminationPass());
	}

	public void Optimize(IEnumerable<ResolvedMethod> methods, OptimizationContext context)
	{
		foreach (var method in methods)
		{
			if (method.Body == null) continue;
			foreach (var pass in passes) pass.Run(method.Body, context);
		}
	}
}
