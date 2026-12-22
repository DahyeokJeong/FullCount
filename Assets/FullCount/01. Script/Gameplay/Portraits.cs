using UnityEngine;
using UnityEngine.UI;

namespace FullCount
{
    public static class Portraits
    {
        // Stable save and network IDs. The original bool used 0 for navy and 1 for red.
        internal static readonly Color32[] Palette = {
            new Color32(32,54,101,255), new Color32(227,41,57,255), new Color32(23,120,235,255),
            new Color32(255,117,27,255), new Color32(235,32,124,255), new Color32(23,25,30,255),
            new Color32(134,29,67,255), new Color32(20,149,85,255), new Color32(135,71,220,255),
            new Color32(255,209,39,255)
        };
        internal static byte Valid(int index) => (uint)index < Palette.Length ? (byte)index : (byte)0;
        public static byte Uniform
        {
            get => Valid(PlayerPrefs.GetInt(AccountSave.Key("FullCount.Red"), 0));
            set => PlayerPrefs.SetInt(AccountSave.Key("FullCount.Red"), Valid(value));
        }
        internal static byte Team(bool home)
        {
            if (TutorialSession.Active) return Uniform;
            if (!NetworkGameSession.IsActive) return home ? Uniform : (byte)(Uniform == 0 ? 1 : 0);
            var net = NetworkGameSession.Instance;
            return home != net.HostPlaysAway ? net.HostUniform : net.GuestUniform;
        }

        internal static void Tint(MaterialPropertyBlock block, byte index)
        {
            block.SetColor("_TeamTint", index < 2 ? Color.clear : (Color)Palette[index]);
        }

        static readonly Sprite[,] cache = new Sprite[2, Palette.Length];
        public static void Set(Image image, bool pitcher, byte index)
        {
            if (!image) return;
            int role = pitcher ? 1 : 0;
            index = Valid(index);
            if (!cache[role,index])
            {
                string path = "FullCount/Players/" + (pitcher ? "Pitcher" : "Batter");
                var source = Resources.Load<Sprite>(path + (index == 1 ? "Red" : "Navy"));
                cache[role,index] = index < 2 ? source : Recolor(source, Palette[index]);
            }
            image.sprite = cache[role,index];
            image.preserveAspect = true;
        }

        // The two navy portraits use blue fabric and warm skin, bat and glove tones.
        static Sprite Recolor(Sprite source, Color tint)
        {
            var original = source.texture;
            var pixels = original.GetPixels32();
            for (int i = 0; i < pixels.Length; i++)
            {
                var p = pixels[i];
                if (p.a == 0 || p.b <= p.r * 1.24f || p.b <= p.g * 1.1f) continue;
                float shade = Mathf.Clamp(p.b / 87f, .22f, 1.08f);
                Color fabric = tint * shade;
                fabric.a = p.a / 255f;
                pixels[i] = fabric;
            }
            var texture = new Texture2D(original.width, original.height, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, source.rect, Vector2.one * .5f, source.pixelsPerUnit, 0, SpriteMeshType.FullRect);
        }
    }
}
