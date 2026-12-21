using UnityEngine;
namespace FullCount
{
    [ExecuteAlways, RequireComponent(typeof(RectTransform))]
    public sealed class LineupFit : MonoBehaviour
    {
        private void OnEnable() { Fit(); Canvas.preWillRenderCanvases += Fit; }
        private void OnDisable() => Canvas.preWillRenderCanvases -= Fit;
        private void OnRectTransformDimensionsChange() => Fit();
        private void Fit()
        {
            if (!(transform.parent is RectTransform parent)) return;
            var size = ((RectTransform)transform).sizeDelta;
            if (size.x<=0 || size.y<=0 || parent.rect.width<=0 || parent.rect.height<=0) return;
            float scale = Mathf.Min(parent.rect.width/size.x, parent.rect.height/size.y)*.965f;
            if (!Mathf.Approximately(transform.localScale.x, scale)) transform.localScale = Vector3.one * scale;
        }
    }
}

