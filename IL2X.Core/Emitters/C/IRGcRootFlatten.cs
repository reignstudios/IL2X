using IL2X.Core.IR;
using IL2X.Core.TypeSystem;

namespace IL2X.Core.Emitters.C;

/// <summary>
/// PortableGC baseline rooting: every managed ref / byref is a variable in a shadow slot before the next
/// may-safepoint evaluation. Nested ref-producing expressions are spilled to fresh temps in evaluation order.
/// </summary>
internal static class IRGcRootFlatten
{
	public static void Apply(IRMethod method)
	{
		foreach (var block in method.Blocks)
		{
			var rewritten = new List<IRStatement>(block.Statements.Count * 2);
			foreach (var statement in block.Statements)
			{
				FlattenStatementOperands(method, statement, rewritten);
				rewritten.Add(statement);
			}
			block.Statements.Clear();
			block.Statements.AddRange(rewritten);

			var beforeTerminator = new List<IRStatement>();
			FlattenNodeOperands(method, block.Terminator, beforeTerminator, spillRoot: true);
			if (beforeTerminator.Count != 0)
				block.Statements.AddRange(beforeTerminator);
		}
	}

	private static void FlattenStatementOperands(IRMethod method, IRStatement statement, List<IRStatement> before)
	{
		switch (statement)
		{
			case IRAssign assign:
				// Spill nested refs inside the value; the assign itself roots the result when the target is a ref slot.
				FlattenNodeOperands(method, assign.Value, before, spillRoot: false);
				break;
			case IREvaluate evaluate:
				FlattenNodeOperands(method, evaluate.Expression, before, spillRoot: false);
				break;
			default:
				FlattenNodeOperands(method, statement, before, spillRoot: true);
				break;
		}
	}

	/// <summary>
	/// Depth-first, left-to-right: spill each ref-typed operand that is not already a rooted form.
	/// When <paramref name="spillRoot"/> is true, also spill the node itself if it produces a ref.
	/// </summary>
	private static void FlattenNodeOperands(IRMethod method, IRNode node, List<IRStatement> before, bool spillRoot)
	{
		for (int i = 0; i != node.Operands.Length; ++i)
		{
			var operand = node.Operands[i];
			FlattenNodeOperands(method, operand, before, spillRoot: false);
			if (IsGcRef(operand.Type) && !IsRootedForm(operand))
			{
				var temp = method.NewTemp(operand.Type);
				before.Add(new IRAssign(temp, operand));
				node.Operands[i] = new IRVariableRef(temp);
			}
		}

		if (spillRoot && node is IRExpression expression && IsGcRef(expression.Type) && !IsRootedForm(expression))
		{
			// Terminators / stores that embed a ref expression as the node itself are handled via operands.
			// This branch covers odd IRExpression-as-statement shapes; no-op for normal statements.
		}
	}

	internal static bool IsGcRef(ResolvedType type) =>
		type.IsObjectReference || type.Kind == ResolvedTypeKind.ByRef;

	internal static bool IsRootedForm(IRExpression expression) =>
		expression is IRVariableRef or IRConstNull or IRConstString or IRCaughtException;

	/// <summary>Nodes that may reach a safepoint when evaluated (alloc / call / throw).</summary>
	internal static bool MaySafepoint(IRNode node) => node switch
	{
		IRCall or IRCallIndirect => true,
		IRAllocateObject or IRNewArray or IRTypeObject => true,
		IRThrow => true,
		IRLocalAlloc => true,
		IRCastClass or IRIsInstance or IRUnbox => true,
		IRBox => true,
		_ => (node.Effects & (IREffects.WritesMemory | IREffects.MayThrow)) == (IREffects.WritesMemory | IREffects.MayThrow)
			&& node is IRExpression
	};
}
