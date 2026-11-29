using UnityEngine;

namespace WindowTV
{
    /// <summary>
    /// 电脑开关那种电源符号：一圈开口朝上的圆环 + 一根穿出开口的竖杠。
    /// 和挂锁、旋钮同一套暖铜配色，逐像素画出来，不打包任何素材。
    /// 设置面板打开时符号会亮起来（暖光），一眼能看出开没开。
    /// 贴图按 128x128 生成、显示时缩到 32，边缘更顺。
    /// </summary>
    internal static class TvPowerArt
    {
        internal const float DisplaySize = 32f;

        private const int S = 128;
        private const float Cx = S * 0.5f;
        private const float Cy = S * 0.5f;

        // 圆环：中心线半径 + 半个笔画宽
        private const float RingRadius = 38f;
        private const float Stroke = 7f;
        private const float RingOuter = RingRadius + Stroke;
        private const float RingInner = RingRadius - Stroke;

        // 顶部开口的半角（弧度），留够竖杠穿过去的宽度
        private const float GapHalf = 0.34f;

        // 竖杠：从圆心略上方一直到圆环外沿，两头做圆角
        private const float StemBottom = 2f;
        private const float StemTop = 42f;

        private static readonly Color MetalHigh = Rgb(216, 190, 140);
        private static readonly Color MetalLow = Rgb(124, 97, 56);
        private static readonly Color MetalEdge = Rgb(28, 18, 8);

        // 亮起的颜色：偏暖的琥珀光，和电视机开机时的亮线一个调子
        private static readonly Color LitHigh = Rgb(255, 226, 164);
        private static readonly Color LitLow = Rgb(206, 132, 54);
        private static readonly Color LitEdge = Rgb(70, 36, 10);

        private static Sprite offSprite;
        private static Sprite onSprite;

        internal static Sprite Icon(bool on)
        {
            if (on)
            {
                if (onSprite == null)
                {
                    onSprite = Build(true);
                }
                return onSprite;
            }
            if (offSprite == null)
            {
                offSprite = Build(false);
            }
            return offSprite;
        }

        private static Sprite Build(bool on)
        {
            Color32[] pixels = new Color32[S * S];
            Color high = on ? LitHigh : MetalHigh;
            Color low = on ? LitLow : MetalLow;
            Color edge = on ? LitEdge : MetalEdge;

            for (int y = 0; y < S; y++)
            {
                float ty = (y + 0.5f) / S;

                for (int x = 0; x < S; x++)
                {
                    float px = x + 0.5f;
                    float py = y + 0.5f;
                    float dx = px - Cx;
                    float dy = py - Cy;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);

                    float ring = RingCover(d, dx, dy);
                    float stem = StemCover(px, py);
                    float cover = Mathf.Max(ring, stem);
                    if (cover <= 0f)
                    {
                        if (on)
                        {
                            // 亮着的时候投一点外发光，别太远，32px 下会糊
                            float halo = Mathf.Clamp01((RingOuter + 6f - d) / 6f);
                            if (halo > 0f && d > RingInner - 2f)
                            {
                                pixels[y * S + x] = new Color(LitLow.r, LitLow.g, LitLow.b, halo * halo * 0.30f);
                            }
                            else
                            {
                                pixels[y * S + x] = new Color(0f, 0f, 0f, 0f);
                            }
                        }
                        else
                        {
                            pixels[y * S + x] = new Color(0f, 0f, 0f, 0f);
                        }
                        continue;
                    }

                    Color metal = Color.Lerp(low, high, ty);

                    // 内沿、外沿压暗一圈，金属才有厚度。竖杠不能沿用这一套：
                    // 竖杠贴着圆心，用「离圆环多远」算出来的边缘值是负的，整根会被涂黑。
                    float rim;
                    if (ring >= stem)
                    {
                        rim = Mathf.Clamp01(Mathf.Min(RingOuter - d, d - RingInner) / 2.6f);
                    }
                    else
                    {
                        rim = Mathf.Clamp01((Stroke - Mathf.Abs(px - Cx)) / 2.2f);
                    }
                    metal = Color.Lerp(edge, metal, rim);

                    // 左上一团柔光
                    metal = Color.Lerp(metal, Color.white, Highlight(px, py, 30f, 92f, 26f, on ? 0.30f : 0.20f));

                    Color32 c = metal;
                    c.a = (byte)Mathf.RoundToInt(Mathf.Clamp01(cover) * 255f);
                    pixels[y * S + x] = c;
                }
            }

            Texture2D texture = new Texture2D(S, S, TextureFormat.RGBA32, false);
            texture.name = on ? "WindowTV.PowerOn" : "WindowTV.PowerOff";
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.SetPixels32(pixels);
            texture.Apply(false, false);

            Sprite sprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, S, S),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect);
            sprite.name = texture.name;
            return sprite;
        }

        /// <summary>圆环覆盖率：中心线半径附近的环带，顶部按角度开一个口。</summary>
        private static float RingCover(float d, float dx, float dy)
        {
            float band = Mathf.Clamp01(Stroke + 0.5f - Mathf.Abs(d - RingRadius));
            if (band <= 0f)
            {
                return 0f;
            }

            // 0 = 正上方，±π = 正下方
            float angle = Mathf.Atan2(dx, dy);
            float fromGap = Mathf.Abs(angle) - GapHalf;
            if (fromGap < 0f)
            {
                return 0f;
            }
            // 开口两侧一像素的柔边，免得出现锯齿
            float arcFade = Mathf.Clamp01(fromGap * RingRadius);
            return band * arcFade;
        }

        /// <summary>竖杠覆盖率：一根带圆头的胶囊体。</summary>
        private static float StemCover(float px, float py)
        {
            float ay = Cy + StemBottom;
            float by = Cy + StemTop;
            float clamped = Mathf.Clamp(py, ay, by);
            float d = Mathf.Sqrt((px - Cx) * (px - Cx) + (py - clamped) * (py - clamped));
            return Mathf.Clamp01(Stroke + 0.5f - d);
        }

        /// <summary>左上方一团柔光。</summary>
        private static float Highlight(float px, float py, float cx, float cy, float radius, float strength)
        {
            float hx = (px - cx) / radius;
            float hy = (py - cy) / radius;
            float d = Mathf.Sqrt(hx * hx + hy * hy);
            return Mathf.Pow(Mathf.Max(0f, 1f - d), 2f) * strength;
        }

        internal static void Release()
        {
            DestroySprite(ref offSprite);
            DestroySprite(ref onSprite);
        }

        private static void DestroySprite(ref Sprite sprite)
        {
            if (sprite == null)
            {
                return;
            }
            Texture2D texture = sprite.texture;
            UnityEngine.Object.Destroy(sprite);
            if (texture != null)
            {
                UnityEngine.Object.Destroy(texture);
            }
            sprite = null;
        }

        private static Color Rgb(int r, int g, int b)
        {
            return new Color(r / 255f, g / 255f, b / 255f, 1f);
        }
    }
}
