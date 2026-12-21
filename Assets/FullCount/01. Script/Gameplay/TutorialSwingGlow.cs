using UnityEngine;
using UnityEngine.UI;

namespace FullCount
{
    // A separate, non-interactive layer above the swing artwork.
    public sealed class TutorialSwingGlow : MaskableGraphic
    {
        [Range(0f, 2f)] public float pulsesPerSecond = 1.2f;
        [Range(1f, 12f)] public float rimWidth = 6f;
        const int Segments = 72;

        void Update() => SetVerticesDirty();

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = rectTransform.rect;
            float radius = Mathf.Min(rect.width, rect.height) * .5f;
            float pulse = .5f + .5f * Mathf.Sin(Time.unscaledTime * pulsesPerSecond * Mathf.PI * 2f);
            float edge = radius + 2f + 3f * pulse;
            Color gold = color;
            Color clear = new Color(gold.r, gold.g, gold.b, 0f);
            Color hot = Color.Lerp(gold, Color.white, .55f + .35f * pulse);
            Band(mesh, rect.center, radius * .42f, edge - rimWidth, clear, gold * new Color(1,1,1,.25f + .2f*pulse));
            Band(mesh, rect.center, edge - rimWidth, edge, hot, gold);
            Band(mesh, rect.center, edge, edge + 17f + 15f * pulse, gold, clear);
            float wave = Mathf.Repeat(Time.unscaledTime * pulsesPerSecond, 1f);
            float outer = edge + 6f + 28f * wave;
            gold.a *= 1f - wave;
            Band(mesh, rect.center, outer, outer + 3f, gold, clear);
        }

        static void Band(VertexHelper mesh, Vector2 center, float inner, float outer, Color from, Color to)
        {
            int first = mesh.currentVertCount;
            for (int i = 0; i < Segments; i++)
            {
                float angle = i * (2f * Mathf.PI / Segments);
                Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                mesh.AddVert(center + inner * dir, from, Vector2.zero);
                mesh.AddVert(center + outer * dir, to, Vector2.zero);
                int a = first + 2 * i;
                int b = first + 2 * ((i + 1) % Segments);
                mesh.AddTriangle(a, b, a + 1);
                mesh.AddTriangle(a + 1, b, b + 1);
            }
        }
    }
}
