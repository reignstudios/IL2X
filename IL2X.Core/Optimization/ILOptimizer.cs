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

	/// <summary>
	/// The interfaces an object can be used through without its class implementing them (see
	/// <see cref="Analysis.ProgramAnalyzer.DynamicInterfaces"/>): what a call through one of them runs is not
	/// known from the classes of the program. Empty in a program without such objects.
	/// </summary>
	public IReadOnlySet<ResolvedType> DynamicInterfaces { get; init; } = new HashSet<ResolvedType>();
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
	private readonly OptimizationDescription options;

	/// <summary>Run on every method before anything else, so that inlining sees what calls finally look like.</summary>
	private readonly List<IOptimizationPass> preparation = [];

	private readonly List<IOptimizationPass> passes = [];

	/// <summary>False while a method is being optimized, true once it is done.</summary>
	private readonly Dictionary<IRMethod, bool> optimized = [];

	private OptimizationContext context = null!;
	private InliningPass? inlining;

	public ILOptimizer(OptimizationDescription options)
	{
		this.options = options;

		// requested removal of checks is not an optimization that can be switched off
		preparation.Add(new CheckRemovalPass());

		// neither is this: without it the program is wrong on such a target
		if (options.NeedsAlignedAddresses) preparation.Add(new UnalignedArgumentPass());

		if (!options.OptimizeIL) return;

		preparation.Add(new DevirtualizationPass());

		passes.Add(new BlockCleanupPass());
		passes.Add(new StackSlotPromotionPass());
		passes.Add(new NullCheckEliminationPass());
		passes.Add(new StaticInitCheckEliminationPass());
		passes.Add(new StaticInitHoistingPass());
		passes.Add(new ExpressionFoldingPass());
		passes.Add(new ZeroStoreForwardingPass());
		passes.Add(new DeadStoreEliminationPass());
	}

	public void Optimize(IEnumerable<ResolvedMethod> methods, OptimizationContext context)
	{
		var bodies = new List<IRMethod>();
		foreach (var method in methods)
		{
			if (method.Body != null) bodies.Add(method.Body);
		}

		foreach (var body in bodies)
		{
			foreach (var pass in preparation) pass.Run(body, context);
		}
		if (!options.OptimizeIL) return;

		this.context = context;
		inlining = options.InlineMethods ? new InliningPass(context, Optimize) : null;
		foreach (var body in bodies) Optimize(body);
	}

	/// <summary>
	/// Optimizes one method. Inlining asks for the methods it wants to copy to be optimized first, which makes
	/// this recursive: methods end up being optimized callee first. Returns false when the method is one that
	/// is being optimized right now (recursion in the program), true when it is done.
	/// </summary>
	private bool Optimize(IRMethod body)
	{
		if (optimized.TryGetValue(body, out bool done)) return done;
		optimized.Add(body, false);

		inlining?.Run(body);
		foreach (var pass in passes) pass.Run(body, context);

		optimized[body] = true;
		return true;
	}
}
