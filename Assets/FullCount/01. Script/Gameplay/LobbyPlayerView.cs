using UnityEngine;
using UnityEngine.EventSystems;

namespace FullCount
{
    public sealed class LobbyPlayerView : MonoBehaviour, IDragHandler, IPointerClickHandler
    {
        public Transform model;
        public float sensitivity = 360;
        Quaternion initial;
        Vector3 scale;
        float yaw, tap = -1;

        void Awake()
        {
            initial = model.localRotation;
            scale = model.localScale;
        }

        public void OnDrag(PointerEventData e) => yaw -= sensitivity * e.delta.x / Screen.width;
        public void OnPointerClick(PointerEventData e)
        {
            if (!e.dragging) tap = Time.unscaledTime;
        }

        void Update()
        {
            float t = Time.unscaledTime;
            float bow = Mathf.Sin(Mathf.Clamp01((t-tap)/.55f)*Mathf.PI);
            model.localRotation = Quaternion.Euler(0,yaw,0)*initial*Quaternion.Euler(13*bow,0,0);
            model.localScale = Vector3.Scale(scale,new Vector3(1,1+.009f*Mathf.Sin(t*2.4f),1));
        }
    }
}
