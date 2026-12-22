using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace FullCount
{
    public sealed class OutfieldNameplates : MonoBehaviour
    {
        [SerializeField] private OutfieldResultLayout layout;
        [SerializeField, Range(.5f, 1.2f)] private float letteringScale = .86f;
        [SerializeField, Range(0f, 3f)] private float outlineSize = 2.6f;
        [SerializeField] private RectTransform runnerBases;
        private const float Height = 180f;
        private static readonly Color Cream = new Color32(255, 244, 211, 255);
        private static readonly Color Gold = new Color32(255, 179, 56, 255);
        private static readonly PocketKind[] Strip = {
            PocketKind.Single, PocketKind.Out, PocketKind.Double, PocketKind.HomeRun, PocketKind.Triple
        };

        internal sealed class Reel
        {
            public OutfieldResultLayout.Slot slot;
            public RectTransform root;
            public Vector3 rest;
            public Image rim, face;
            public Text current, next;
            private Text bonus;

            public void ShowBonus(Text source, Color tint)
            {
                if (!bonus)
                {
                    var panel = Plate("Bonus", root, 364, 94, new Color32(9,24,46,248)).rectTransform;
                    panel.anchorMin = panel.anchorMax = panel.pivot = Vector2.one;
                    panel.anchoredPosition = new Vector2(0, 96);
                    bonus = Rect("Caption", panel, 350, 88).gameObject.AddComponent<Text>();
                    bonus.alignment = TextAnchor.MiddleCenter;
                    bonus.raycastTarget = false;
                    bonus.resizeTextForBestFit = true;
                    bonus.resizeTextMinSize = 32;
                    bonus.resizeTextMaxSize = bonus.fontSize = 64;
                    bonus.horizontalOverflow = HorizontalWrapMode.Wrap;
                }
                bonus.font = source.font;
                bonus.color = tint;
                bonus.text = source.text;
                bonus.transform.parent.gameObject.SetActive(true);
            }

            public void HideBonus()
            {
                if (bonus) bonus.transform.parent.gameObject.SetActive(false);
            }
            public int settled = -1;
            public int tintedRoll = -1;
            public bool spinning;
        }

        internal IReadOnlyList<Reel> Reels => reels;
        private readonly List<Reel> reels = new List<Reel>();

        private static RectTransform Rect(string name, Transform parent, float width, float height)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }

        private static Image Plate(string name, Transform parent, float width, float height, Color tint)
        {
            var image = Rect(name, parent, width, height).gameObject.AddComponent<Image>();
            image.raycastTarget = false;
            image.color = tint;
            return image;
        }

        private Text Row(Transform parent, Font font)
        {
            var text = Rect("Symbol", parent, 414, Height).gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = Mathf.RoundToInt(164 * letteringScale);
            text.fontStyle = FontStyle.BoldAndItalic;
            text.alignment = TextAnchor.MiddleCenter;
            text.alignByGeometry = true;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.color = Cream;
            var shadow = text.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0, 0, 0, .75f);
            shadow.effectDistance = new Vector2(0, -outlineSize * 2);
            return text;
        }

        private void OnEnable()
        {
            if (layout == null || layout.Slots == null) return;
            foreach (var slot in layout.Slots)
            {
                var panel = Array.Find(slot.surfaces, s => s && s.name.StartsWith("Fence_Result_Panel", StringComparison.Ordinal));
                if (!panel || !slot.label) continue;
                // Only the new masked window may draw lettering.
                slot.label.GetComponent<Renderer>().enabled = false;
                panel.enabled = false;
                var root = Rect("Reel_" + panel.name, transform, 460, 210);
                var canvas = root.gameObject.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.WorldSpace;
                root.sizeDelta = new Vector2(460, 210);
                root.SetPositionAndRotation(panel.transform.position - panel.transform.forward * .13f, panel.transform.rotation);
                root.localScale = Vector3.one * .01f;
                
                var rim = Plate("Trim", root, 460, 210, Gold);
                var face = Plate("Drum", root, 432, 184, Color.black);
                var mask = Rect("Window", root, 418, Height);
                mask.gameObject.AddComponent<RectMask2D>();
                var reel = new Reel { slot = slot, root = root, rim = rim, face = face,
                    current = Row(mask, slot.label.font), next = Row(mask, slot.label.font) };
                foreach (int side in new[] { -1, 1 })
                {
                    var notch = Plate("Stop mark", root, 20, 20, Cream).rectTransform;
                    notch.anchoredPosition = Vector2.right * (side * 215);
                    notch.localRotation = Quaternion.Euler(0, 0, 45);
                }
                reel.rest=root.position;
                reels.Add(reel);
            }
            reels.Sort((a, b) => a.root.position.x.CompareTo(b.root.position.x));
        }

        private void LateUpdate()
        {
            if (!layout || layout.RollNumber == 0) return;
            if (runnerBases && runnerBases.gameObject.activeSelf == layout.Rolling)
                runnerBases.gameObject.SetActive(!layout.Rolling);
            for (int i = 0; i < reels.Count; i++)
            {
                var reel = reels[i];
                if (reel.settled == layout.RollNumber) continue;
                float remaining = OutfieldResultLayout.StopTime(i) - layout.ReelTime;
                var kind = reel.slot.trigger.Kind;
                var tint = OutfieldResultLayout.ColorFor(kind);
                if (reel.spinning != (remaining > 0) || reel.tintedRoll != layout.RollNumber)
                {
                    layout.Tint(reel.slot, remaining > 0 ? new Color32(22, 48, 63, 255) : tint);
                    reel.spinning = remaining > 0;
                    reel.tintedRoll = layout.RollNumber;
                }
                if (remaining > 0)
                {
                    // Constant speed into a quadratic brake over the last two symbols.
                    float rows = remaining < .4f ? 12.5f * remaining * remaining : 10f * remaining - 2f;
                    int whole = Mathf.FloorToInt(rows);
                    float y = (rows - whole) * Height;
                    int offset = Array.IndexOf(Strip, kind);
                    reel.current.text = OutfieldResultLayout.Label(Strip[(offset + whole) % Strip.Length]);
                    reel.next.text = OutfieldResultLayout.Label(Strip[(offset + whole + 1) % Strip.Length]);
                    reel.current.rectTransform.anchoredPosition = Vector2.up * y;
                    reel.next.rectTransform.anchoredPosition = Vector2.up * (y - Height);
                    reel.next.enabled = true;
                    reel.face.color = new Color32(12, 31, 51, 255);
                    reel.rim.color = Gold;
                }
                else
                {
                    float t = Mathf.Clamp01(-remaining / .16f);
                    float bounce = Mathf.Sin(t * Mathf.PI) * (1 - t);
                    reel.next.enabled = false;
                    reel.current.text = OutfieldResultLayout.Label(kind);
                    reel.current.rectTransform.anchoredPosition = Vector2.down * (bounce * 17);
                    reel.rim.color = Color.Lerp(Cream, tint, t);
                    reel.face.color = Color.Lerp(new Color(.025f,.055f,.11f), tint, .32f + .45f * (1 - t));
                    if (t >= 1f) reel.settled = layout.RollNumber;
                }
            }
        }

        private void OnDisable()
        {
            if (runnerBases) runnerBases.gameObject.SetActive(true);
            foreach (var reel in reels)
                if (reel.root) Destroy(reel.root.gameObject);
            reels.Clear();
        }
    }
}
