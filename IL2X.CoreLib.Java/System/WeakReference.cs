using System.Diagnostics.CodeAnalysis;
using IL2X.Java.Lang.Ref;

namespace System
{
	/// <summary>
	/// A reference to an object that does not keep the object alive: once nothing else refers to the target,
	/// the garbage collector frees it and the reference reads as null.
	///
	/// It is a weak reference of the JVM. Deviation from .NET: a reference that tracks resurrection is empty
	/// from the moment the finalizer of its target is due, like one that does not, because the JVM empties
	/// every weak reference before it runs <c>finalize</c>.
	/// </summary>
	public class WeakReference
	{
		private JavaWeakReference? _target;
		private readonly bool _trackResurrection;

		public WeakReference(object? target) : this(target, false) { }

		public WeakReference(object? target, bool trackResurrection)
		{
			_trackResurrection = trackResurrection;
			if (target != null) _target = JavaWeakReference.Create(target);
		}

		/// <summary>Whether there is a target that has not been collected.</summary>
		public virtual bool IsAlive => Target != null;

		/// <summary>What the reference was made with (see the deviation of the class).</summary>
		public virtual bool TrackResurrection => _trackResurrection;

		/// <summary>The target; null once it has been collected.</summary>
		public virtual object? Target
		{
			get
			{
				JavaWeakReference? target = _target;
				return target?.Get();
			}
			set => _target = value == null ? null : JavaWeakReference.Create(value);
		}
	}

	/// <summary>
	/// A typed reference to an object that does not keep the object alive, see <see cref="WeakReference"/>.
	/// </summary>
	public sealed class WeakReference<T> where T : class?
	{
		private JavaWeakReference? _target;

		public WeakReference(T target) : this(target, false) { }

		public WeakReference(T target, bool trackResurrection)
		{
			_ = trackResurrection;
			if (target != null) _target = JavaWeakReference.Create(target);
		}

		public void SetTarget(T target) => _target = target == null ? null : JavaWeakReference.Create(target);

		/// <summary>Gets the target; false when there is none or it has been collected.</summary>
		public bool TryGetTarget([NotNullWhen(true)] out T? target)
		{
			JavaWeakReference? held = _target;
			target = (T?)held?.Get();
			return target != null;
		}
	}
}
