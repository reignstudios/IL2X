using System.Linq;
using IL2X.Core.IR;
using IL2X.Core.TypeSystem;

namespace IL2X.Core.Emitters.C;

/// <summary>
/// Fails the build when PortableGC rooting is incomplete: unrooted refs across may-safepoint
/// evaluation, address-taken locals not frame-backed, typed struct roots that miss InlineArray
/// (or other) leaves, or Optimized live-slot clears that leave a later use of that root.
/// </summary>
internal static class IRGcRootVerifier
{
	public static void Verify(
		ResolvedMethod method,
		IRMethod body,
		IReadOnlySet<IRVariable> frameBackedObjectSlots,
		IReadOnlyDictionary<IRVariable, string> frameBackedStructStorage,
		IReadOnlyList<(IRVariable Variable, int DeclaredLeafCount)> typedStructLeafCounts,
		IRGcLiveness? liveSlots,
		IReadOnlyCollection<IRVariable> trackedRoots,
		bool verifyUnrootedExpressions)
	{
		foreach (var variable in body.Parameters.Concat(body.Locals).Concat(body.Temps).Concat(body.StackSlots))
		{
			if (!RequiresFrameBacking(variable)) continue;
			bool backed = frameBackedObjectSlots.Contains(variable) || frameBackedStructStorage.ContainsKey(variable);
			if (!backed)
			{
				throw new CompilationException(
					$"PortableGC rooting verifier: {method.FullName}: address-taken {variable.Kind} '{variable.Name}' of type {variable.Type} is not frame-backed");
			}
		}

		// Catches InlineArray typed roots that only register f_t: after Optimized clears the byrefs used
		// to write later elements, those elements are no longer reachable to the marker.
		foreach (var (variable, declared) in typedStructLeafCounts)
		{
			int expected = IRGcStructRefLayout.CountLeaves(variable.Type);
			if (declared != expected)
			{
				throw new CompilationException(
					$"PortableGC rooting verifier: {method.FullName}: typed root for {variable.Kind} '{variable.Name}' of type {variable.Type} declares {declared} GC leaf offset(s) but layout requires {expected} (InlineArray/struct refs must all be scanned; clearing byref slots into the struct otherwise leaves later elements unrooted)");
			}
		}

		if (verifyUnrootedExpressions)
		{
			foreach (var block in body.Blocks)
			{
				foreach (var statement in block.Statements)
				{
					switch (statement)
					{
						case IRAssign assign:
							// The assign itself roots the result (GC_STORE / publish). Nested operands must already be slots.
							VerifyExpressionTree(method, assign.Value, allowComplexRoot: true);
							break;
						case IREvaluate evaluate:
							VerifyExpressionTree(method, evaluate.Expression, allowComplexRoot: true);
							break;
						default:
							VerifyNode(method, statement);
							break;
					}
				}
				VerifyNode(method, block.Terminator);
			}
		}

		if (liveSlots != null)
			VerifyLiveSlotUses(method, body, liveSlots, trackedRoots);
	}

	/// <summary>
	/// Optimized live-slot clearing: every use of a tracked root must happen while that root is still
	/// live under <see cref="IRGcLiveness"/>. A clear that precedes a use (including a use folded into a
	/// later expression) is rejected here; the emitter must not clear early.
	/// </summary>
	private static void VerifyLiveSlotUses(
		ResolvedMethod method,
		IRMethod body,
		IRGcLiveness liveSlots,
		IReadOnlyCollection<IRVariable> trackedRoots)
	{
		var tracked = new HashSet<IRVariable>(trackedRoots);
		if (tracked.Count == 0) return;

		foreach (var block in body.Blocks)
		{
			var live = new HashSet<IRVariable>(liveSlots.LiveIn(block));
			if (ReferenceEquals(block, body.Blocks[0]))
			{
				foreach (var parameter in body.Parameters)
				{
					if (tracked.Contains(parameter)) live.Add(parameter);
				}
			}

			foreach (var statement in block.Statements)
			{
				VerifyUsesWhileLive(method, statement, live, tracked, defineBeforeUse: statement is IRAssign);
				if (statement is IRAssign assign && tracked.Contains(assign.Target))
					live.Add(assign.Target);

				var after = liveSlots.LiveAfter(statement);
				foreach (var variable in tracked)
				{
					bool stay = after.Contains(variable) || variable.IsAddressTaken || variable.IsPinned;
					if (!stay) live.Remove(variable);
					else live.Add(variable);
				}
			}

			VerifyUsesWhileLive(method, block.Terminator, live, tracked, defineBeforeUse: false);
		}
	}

	private static void VerifyUsesWhileLive(
		ResolvedMethod method,
		IRNode node,
		HashSet<IRVariable> live,
		HashSet<IRVariable> tracked,
		bool defineBeforeUse)
	{
		IRVariable? defined = defineBeforeUse && node is IRAssign assign ? assign.Target : null;
		foreach (var descendant in node.SelfAndDescendants())
		{
			IRVariable? used = descendant switch
			{
				IRVariableRef reference => reference.Variable,
				IRVariableAddress address => address.Variable,
				_ => null
			};
			if (used == null || !tracked.Contains(used)) continue;
			if (defined != null && ReferenceEquals(used, defined)) continue;
			if (live.Contains(used)) continue;
			throw new CompilationException(
				$"PortableGC rooting verifier: {method.FullName}: use of {used.Kind} '{used.Name}' after its live slot was cleared (including uses reached through folded expressions)");
		}
	}

	private static bool RequiresFrameBacking(IRVariable variable) =>
		variable.IsAddressTaken
		&& (variable.Type.IsObjectReference
			|| variable.Type.Kind == ResolvedTypeKind.ByRef
			|| (variable.Type.Kind == ResolvedTypeKind.Struct && variable.Type.ContainsReferences));

	private static void VerifyNode(ResolvedMethod method, IRNode node)
	{
		for (int i = 0; i != node.Operands.Length; ++i)
		{
			var operand = node.Operands[i];
			if (IRGcRootFlatten.IsGcRef(operand.Type) && !IRGcRootFlatten.IsRootedForm(operand))
			{
				throw new CompilationException(
					$"PortableGC rooting verifier: {method.FullName}: {node.GetType().Name} operand [{i}] is unrooted {operand.GetType().Name} of type {operand.Type}");
			}
			VerifyExpressionTree(method, operand, allowComplexRoot: false);
		}
	}

	private static void VerifyExpressionTree(ResolvedMethod method, IRExpression expression, bool allowComplexRoot)
	{
		for (int i = 0; i != expression.Operands.Length; ++i)
		{
			var operand = expression.Operands[i];
			if (IRGcRootFlatten.IsGcRef(operand.Type) && !IRGcRootFlatten.IsRootedForm(operand))
			{
				throw new CompilationException(
					$"PortableGC rooting verifier: {method.FullName}: {expression.GetType().Name} operand [{i}] is unrooted {operand.GetType().Name} of type {operand.Type}");
			}
			VerifyExpressionTree(method, operand, allowComplexRoot: false);
		}

		if (!allowComplexRoot
			&& IRGcRootFlatten.IsGcRef(expression.Type)
			&& !IRGcRootFlatten.IsRootedForm(expression)
			&& IRGcRootFlatten.MaySafepoint(expression))
		{
			throw new CompilationException(
				$"PortableGC rooting verifier: {method.FullName}: unrooted may-safepoint {expression.GetType().Name} of type {expression.Type} nested in an expression");
		}
	}
}
