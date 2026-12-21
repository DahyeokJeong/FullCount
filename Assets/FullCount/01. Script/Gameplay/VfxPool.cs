using System;
using System.Collections.Generic;
using UnityEngine.Pool;

namespace FullCount {

internal sealed class VfxPool<T> : IDisposable where T : class
{
	private readonly ObjectPool<T> pool;

	private readonly Action<T> destroy;

	private readonly HashSet<T> leased = new HashSet<T>();

	private bool disposed;

	public VfxPool(Func<T> create, Action<T> deactivate, Action<T> destroy, int capacity)
	{
		this.destroy = destroy;
		pool = new ObjectPool<T>(create, null, deactivate, destroy, collectionCheck: true, capacity, capacity);
	}

	public T Rent()
	{
		if (disposed)
		{
			return null;
		}
		T val = pool.Get();
		leased.Add(val);
		return val;
	}

	public void Return(T item)
	{
		if (!disposed && item != null && leased.Remove(item))
		{
			pool.Release(item);
		}
	}

	public void Dispose()
	{
		if (disposed)
		{
			return;
		}
		disposed = true;
		foreach (T item in leased)
		{
			destroy(item);
		}
		leased.Clear();
		pool.Dispose();
	}
}

}
