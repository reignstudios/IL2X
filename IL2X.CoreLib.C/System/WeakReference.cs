using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using IL2X.Runtime;

namespace System
{
	/// <summary>
	/// A reference to an object that does not keep the object alive: once nothing else refers to the target,
	/// the garbage collector frees it and the reference reads as null.
	///
	/// A reference that tracks resurrection still has its target while the finalizer of the target runs, and
	/// keeps it when the finalizer has made the object reachable again; one that does not is empty from the
	/// moment the finalizer is due.
	/// </summary>
	public class WeakReference
	{
		// a weak slot of the collector, see WeakSlot
		private nint _target;
		private readonly bool _trackResurrection;

		public WeakReference(object? target) : this(target, false) { }

		public WeakReference(object? target, bool trackResurrection)
		{
			_trackResurrection = trackResurrection;
			if (trackResurrection) WeakSlot.AddTracking(ref _target);
			else WeakSlot.Add(ref _target);
			WeakSlot.Set(ref _target, target);
		}

		/// <summary>Whether there is a target that has not been collected.</summary>
		public virtual bool IsAlive => WeakSlot.Get(ref _target) != null;

		/// <summary>Whether the reference still has its target once the finalizer of the target is due.</summary>
		public virtual bool TrackResurrection => _trackResurrection;

		/// <summary>The target; null once it has been collected.</summary>
		public virtual object? Target
		{
			get => WeakSlot.Get(ref _target);
			set => WeakSlot.Set(ref _target, value);
		}
	}

	/// <summary>
	/// A typed reference to an object that does not keep the object alive, see <see cref="WeakReference"/>.
	/// </summary>
	public sealed class WeakReference<T> where T : class?
	{
		// a weak slot of the collector, see WeakSlot
		private nint _target;

		public WeakReference(T target) : this(target, false) { }

		public WeakReference(T target, bool trackResurrection)
		{
			if (trackResurrection) WeakSlot.AddTracking(ref _target);
			else WeakSlot.Add(ref _target);
			WeakSlot.Set(ref _target, target);
		}

		public void SetTarget(T target) => WeakSlot.Set(ref _target, target);

		/// <summary>Gets the target; false when there is none or it has been collected.</summary>
		public bool TryGetTarget([NotNullWhen(true)] out T? target)
		{
			target = Unsafe.As<T>(WeakSlot.Get(ref _target));
			return target != null;
		}
	}
}
