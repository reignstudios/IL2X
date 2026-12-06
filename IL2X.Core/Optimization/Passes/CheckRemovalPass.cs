using IL2X.Core.IR;

namespace IL2X.Core.Optimization.Passes;

/// <summary>Drops null and bounds checks program wide when the compiler options ask for it.</summary>
public sealed class CheckRemovalPass : IOptimizationPass
{
	public void Run(IRMethod method, OptimizationContext context)
	{
		bool removeNullChecks = context.Options.RemoveNullChecks;
		bool removeBoundsChecks = context.Options.RemoveBoundsChecks;
		if (!removeNullChecks && !removeBoundsChecks) return;

		foreach (var node in method.AllNodes())
		{
			switch (node)
			{
				case IRLoadField load when removeNullChecks: load.NullCheck = false; break;
				case IRFieldAddress address when removeNullChecks: address.NullCheck = false; break;
				case IRStoreField store when removeNullChecks: store.NullCheck = false; break;
				case IRArrayLength length when removeNullChecks: length.NullCheck = false; break;
				case IRCall call when removeNullChecks: call.NullCheck = false; break;

				case IRLoadElement load:
					if (removeNullChecks) load.NullCheck = false;
					if (removeBoundsChecks) load.BoundsCheck = false;
					break;
				case IRElementAddress address:
					if (removeNullChecks) address.NullCheck = false;
					if (removeBoundsChecks) address.BoundsCheck = false;
					break;
				case IRStoreElement store:
					if (removeNullChecks) store.NullCheck = false;
					if (removeBoundsChecks) store.BoundsCheck = false;
					break;
				case IRMultiDimElementAddress address:
					if (removeNullChecks) address.NullCheck = false;
					if (removeBoundsChecks) address.BoundsCheck = false;
					break;
			}
		}
	}
}
