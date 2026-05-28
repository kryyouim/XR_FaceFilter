using UnityEngine;

namespace XRFaceFilter
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class ProceduralBlueMaskFilter : MonoBehaviour
    {
        [SerializeField] private int textureWidth = 512;
        [SerializeField] private int textureHeight = 720;
        [SerializeField] private float pixelsPerUnit = 700f;

        private void Awake()
        {
            BuildSprite();
        }

        private void OnValidate()
        {
            textureWidth = Mathf.Max(128, textureWidth);
            textureHeight = Mathf.Max(128, textureHeight);
            pixelsPerUnit = Mathf.Max(100f, pixelsPerUnit);
        }

        private void BuildSprite()
        {
            var texture = new Texture2D(textureWidth, textureHeight, TextureFormat.RGBA32, false)
            {
                name = "Generated Round Blue Mask",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            var pixels = new Color32[textureWidth * textureHeight];
            for (var y = 0; y < textureHeight; y++)
            {
                for (var x = 0; x < textureWidth; x++)
                {
                    var uv = new Vector2(
                        (x + 0.5f) / textureWidth * 2f - 1f,
                        (y + 0.5f) / textureHeight * 2f - 1f);

                    pixels[y * textureWidth + x] = SampleMask(uv);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);

            var sprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, textureWidth, textureHeight),
                new Vector2(0.5f, 0.5f),
                pixelsPerUnit);

            var spriteRenderer = GetComponent<SpriteRenderer>();
            spriteRenderer.sprite = sprite;
            spriteRenderer.sortingOrder = 40;
        }

        private static Color32 SampleMask(Vector2 uv)
        {
            var face = FaceShape(uv);
            if (face <= 0f)
            {
                return new Color32(0, 0, 0, 0);
            }

            var alpha = Smooth01(face * 8f);
            var baseColor = new Color(0.09f, 0.78f, 1f, alpha * 0.96f);
            var edgeShade = Mathf.Clamp01((1f - face) * 2.1f);
            baseColor = Color.Lerp(baseColor, new Color(0.02f, 0.33f, 0.52f, baseColor.a), edgeShade * 0.5f);

            AddSoftMark(ref baseColor, uv, new Vector2(0f, -0.05f), new Vector2(0.5f, 0.55f), new Color(0.03f, 0.42f, 0.68f, 0.3f), 0.35f);

            var leftEye = EllipseDistance(uv, new Vector2(-0.25f, 0.22f), new Vector2(0.12f, 0.12f));
            var rightEye = EllipseDistance(uv, new Vector2(0.25f, 0.22f), new Vector2(0.12f, 0.12f));
            if (leftEye < 1f || rightEye < 1f)
            {
                baseColor = Color.Lerp(baseColor, new Color(0.01f, 0.06f, 0.08f, baseColor.a), 0.95f);
            }

            var mouth = EllipseDistance(uv, new Vector2(0f, -0.34f), new Vector2(0.12f, 0.15f));
            if (mouth < 1f)
            {
                baseColor = Color.Lerp(baseColor, new Color(0.01f, 0.06f, 0.08f, baseColor.a), 0.95f);
            }

            return baseColor;
        }

        private static float FaceShape(Vector2 uv)
        {
            var horizontal = uv.x / 0.82f;
            var vertical = uv.y / 0.82f;
            return 1f - (horizontal * horizontal + vertical * vertical);
        }

        private static float EllipseDistance(Vector2 uv, Vector2 center, Vector2 radius)
        {
            var d = uv - center;
            return Mathf.Sqrt(d.x * d.x / (radius.x * radius.x) + d.y * d.y / (radius.y * radius.y));
        }

        private static void AddSoftMark(ref Color color, Vector2 uv, Vector2 center, Vector2 radius, Color mark, float strength)
        {
            var distance = EllipseDistance(uv, center, radius);
            var amount = Mathf.Clamp01(1f - distance) * strength;
            color = Color.Lerp(color, new Color(mark.r, mark.g, mark.b, color.a), amount * mark.a);
        }

        private static float Smooth01(float value)
        {
            value = Mathf.Clamp01(value);
            return value * value * (3f - 2f * value);
        }
    }
}
