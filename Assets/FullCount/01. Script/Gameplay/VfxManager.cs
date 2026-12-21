using System;
using System.Collections.Generic;
using UnityEngine;

namespace FullCount {

[DisallowMultipleComponent]
public sealed class VfxManager : MonoBehaviour
{
	private readonly List<IDisposable> pools = new List<IDisposable>();

	private PocketCaptureEffect pocketCapture;

	internal static VfxManager For(GameObject owner)
	{
		return owner.GetComponent<VfxManager>() ?? owner.AddComponent<VfxManager>();
	}

	internal void PreparePockets(IEnumerable<PocketTrigger> pockets)
	{
		if (pocketCapture == null)
		{
			pocketCapture = new PocketCaptureEffect(base.transform, pockets);
		}
	}

	internal void PlayPocketCapture(PocketTrigger pocket)
	{
		pocketCapture?.Play(pocket);
	}

	internal void ResetPocketCapture()
	{
		pocketCapture?.Reset();
	}

	internal VfxPool<T> OwnPool<T>(Func<T> create, Action<T> deactivate, Action<T> destroy, int capacity) where T : class
	{
		VfxPool<T> vfxPool = new VfxPool<T>(create, deactivate, destroy, capacity);
		pools.Add(vfxPool);
		return vfxPool;
	}

	private void OnDestroy()
	{
		pocketCapture?.Dispose();
		foreach (IDisposable pool in pools)
		{
			pool.Dispose();
		}
		pools.Clear();
	}
}

}
