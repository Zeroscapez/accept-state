using System.Collections.Generic;
using UnityEngine;

namespace AcceptState.Game
{
    public static class Shapes
    {
        private const int Size = 128;
        private static Sprite _disc;
        private static readonly Dictionary<float, Sprite> Rings = new Dictionary<float, Sprite>();
        private static Material _lineMaterial;

        public static Sprite Disc => _disc ? _disc : (_disc = Make(r => r <= 1f ? 1f - Smooth(r, 1f) : 0f));

        public static Sprite Ring(float inner)
        {
            if (Rings.TryGetValue(inner, out Sprite s) && s) return s;
            s = Make(r => r <= 1f && r >= inner ? Mathf.Min(1f - Smooth(r, 1f), Smooth(r, inner)) : 0f);
            Rings[inner] = s;
            return s;
        }

        public static Material LineMaterial =>
            _lineMaterial ? _lineMaterial : (_lineMaterial = new Material(Shader.Find("Sprites/Default")));

        public static LineRenderer NewLine(Transform parent, string name, float width, Color color, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.material = LineMaterial;
            line.startWidth = line.endWidth = width;
            line.startColor = line.endColor = color;
            line.sortingOrder = order;
            line.numCapVertices = 2;
            line.numCornerVertices = 2;
            return line;
        }

        public static void SetColor(LineRenderer line, Color color) => line.startColor = line.endColor = color;

        private static float Smooth(float r, float edge)
        {
            float px = 1.5f / (Size * 0.5f);
            return Mathf.Clamp01((r - edge + px) / px);
        }

        private static Sprite Make(System.Func<float, float> alphaAtRadius)
        {
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var pixels = new Color32[Size * Size];
            float half = Size * 0.5f;
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float dx = (x + 0.5f - half) / half, dy = (y + 0.5f - half) / half;
                    float a = Mathf.Clamp01(alphaAtRadius(Mathf.Sqrt(dx * dx + dy * dy)));
                    pixels[y * Size + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), Size);
        }
    }

    public static class Palette
    {
        public static readonly Color Background = new Color(0.12f, 0.13f, 0.16f);
        public static readonly Color Ink = new Color(0.90f, 0.91f, 0.94f);
        public static readonly Color StateFill = new Color(0.22f, 0.25f, 0.32f);
        public static readonly Color Active = new Color(1.00f, 0.80f, 0.25f);
        public static readonly Color Accept = new Color(0.35f, 0.85f, 0.45f);
        public static readonly Color Reject = new Color(0.95f, 0.35f, 0.35f);
        public static readonly Color Edge = new Color(0.70f, 0.73f, 0.80f);
    }
}
