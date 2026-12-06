using System.Diagnostics.CodeAnalysis;

namespace System
{
	/// <summary>
	/// A reference to an object that, in .NET, does not keep the object alive.
	///
	/// Deviation from .NET: the reference is strong. The garbage collector interface (il2x_gc.h) has no way
	/// to hold an object without keeping it alive, so the target is never collected while the WeakReference
	/// itself is reachable and <see cref="IsAlive"/> stays true until the target is set to null.
	/// Code that uses weak references as a cache keeps working; code that relies on them to release memory
	/// has to clear the target itself.
	/// </summary>
	public class WeakReference
	{
		private object? _target;
		private readonly bool _trackResurrection;

		public WeakReference(object? target) : this(target, false) { }

		public WeakReference(object? target, bool trackResurrection)
		{
			_target = target;
			_trackResurrection = trackResurrection;
		}

		/// <summary>Whether the target has not been collected: here, whether there is a target.</summary>
		public virtual bool IsAlive => _target != null;

		/// <summary>Whether the object is tracked after its finalizer ran. Finalizers never run, so the value has no effect.</summary>
		public virtual bool TrackResurrection => _trackResurrection;

		public virtual object? Target
		{
			get => _target;
			set => _target = value;
		}
	}

	/// <summary>
	/// A typed reference to an object that, in .NET, does not keep the object alive.
	/// Deviation from .NET: the reference is strong, see <see cref="WeakReference"/>.
	/// </summary>
	public sealed class WeakReference<T> where T : class?
	{
		private T? _target;

		public WeakReference(T target) : this(target, false) { }

		public WeakReference(T target, bool trackResurrection)
		{
			_target = target;
		}

		public void SetTarget(T target) => _target = target;

		/// <summary>Gets the target; false when there is none.</summary>
		public bool TryGetTarget([NotNullWhen(true)] out T? target)
		{
			target = _target;
			return target != null;
		}
	}
}
