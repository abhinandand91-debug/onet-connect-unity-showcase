using UnityEngine;

namespace Onet.EditorTools
{
    /// <summary>
    /// A tiny drawing surface for making placeholder art in code: fills, rounded boxes, circles, glows and text.
    /// Every shape is anti-aliased and blended over what is already there. Pixel (0, 0) is the bottom-left corner.
    /// </summary>
    public sealed class PixelCanvas
    {
        public readonly int Width;
        public readonly int Height;
        public readonly Color[] Pixels;

        public PixelCanvas(int width, int height)
        {
            Width = width;
            Height = height;
            Pixels = new Color[width * height]; // starts fully transparent
        }

        /// <summary>Copies the canvas into a new texture (the caller destroys it).</summary>
        public Texture2D ToTexture()
        {
            var texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            texture.SetPixels(Pixels);
            texture.Apply();
            return texture;
        }

        #region shapes
        /// <summary>A vertical gradient over the whole canvas.</summary>
        public void Gradient(Color bottom, Color top)
        {
            for (int pixelRow = 0; pixelRow < Height; pixelRow++)
            {
                Color row = Color.Lerp(bottom, top, pixelRow / (float)(Height - 1));
                for (int column = 0; column < Width; column++)
                {
                    Pixels[pixelRow * Width + column] = row;
                }
            }
        }

        /// <summary>A rounded rectangle centred at (cx, cy), with a vertical gradient fill and an optional outline.</summary>
        public void RoundedBox(float cx, float cy, float width, float height, float radius, Color bottom, Color top,
                               Color outline = default, float outlineWidth = 0f)
        {
            radius = Mathf.Min(radius, Mathf.Min(width, height) * 0.5f);
            Vector2 half = new Vector2(width * 0.5f, height * 0.5f);
            ForEachPixelIn(cx - half.x, cy - half.y, cx + half.x, cy + half.y, (column, row) =>
            {
                Vector2 position = new Vector2(column + 0.5f - cx, row + 0.5f - cy);
                Vector2 cornerOffset = new Vector2(Mathf.Abs(position.x), Mathf.Abs(position.y)) - (half - Vector2.one * radius);
                float distance = Vector2.Max(cornerOffset, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(cornerOffset.x, cornerOffset.y), 0f) - radius;
                float coverage = Mathf.Clamp01(0.5f - distance);
                if (coverage <= 0f)
                {
                    return;
                }

                float verticalBlend = Mathf.InverseLerp(cy - half.y, cy + half.y, row);
                Color color = Color.Lerp(bottom, top, verticalBlend);
                if (outlineWidth > 0f && distance > -outlineWidth)
                {
                    color = outline;
                }

                Blend(column, row, color, coverage);
            });
        }

        /// <summary>A filled circle (or ellipse when rx and ry differ) with a soft top-left highlight if asked.</summary>
        public void Circle(float cx, float cy, float rx, float ry, Color color, Color outline = default, float outlineWidth = 0f, bool shine = false)
        {
            ForEachPixelIn(cx - rx, cy - ry, cx + rx, cy + ry, (column, row) =>
            {
                float nx = (column + 0.5f - cx) / rx, ny = (row + 0.5f - cy) / ry;
                float distance = Mathf.Sqrt(nx * nx + ny * ny);
                float edge = (1f - distance) * Mathf.Min(rx, ry); // distance to the edge in pixels
                float coverage = Mathf.Clamp01(edge + 0.5f);
                if (coverage <= 0f)
                {
                    return;
                }

                Color pixelColor = color;
                if (shine)
                {
                    // darker towards the bottom, lighter spot near the top-left
                    pixelColor = Color.Lerp(pixelColor, pixelColor * 0.7f, Mathf.Clamp01(-ny * 0.6f));
                    float spot = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(nx, ny), new Vector2(-0.35f, 0.4f)) / 0.45f);
                    pixelColor = Color.Lerp(pixelColor, Color.white, spot * 0.75f);
                    pixelColor.a = color.a;
                }
                if (outlineWidth > 0f && edge < outlineWidth)
                {
                    pixelColor = outline;
                }

                Blend(column, row, pixelColor, coverage);
            });
        }

        /// <summary>A soft radial glow that fades to transparent at the radius.</summary>
        public void Glow(float cx, float cy, float radius, Color color)
        {
            ForEachPixelIn(cx - radius, cy - radius, cx + radius, cy + radius, (column, row) =>
            {
                float distance = Vector2.Distance(new Vector2(column + 0.5f, row + 0.5f), new Vector2(cx, cy)) / radius;
                float intensity = Mathf.Clamp01(1f - distance);
                Blend(column, row, color, intensity * intensity);
            });
        }

        /// <summary>A straight line with round ends.</summary>
        public void Line(Vector2 from, Vector2 to, float thickness, Color color)
        {
            float halfThickness = thickness * 0.5f;
            ForEachPixelIn(Mathf.Min(from.x, to.x) - halfThickness, Mathf.Min(from.y, to.y) - halfThickness, Mathf.Max(from.x, to.x) + halfThickness, Mathf.Max(from.y, to.y) + halfThickness, (column, row) =>
            {
                Vector2 position = new Vector2(column + 0.5f, row + 0.5f);
                Vector2 ab = to - from;
                float segmentPosition = Mathf.Clamp01(Vector2.Dot(position - from, ab) / Mathf.Max(ab.sqrMagnitude, 0.0001f));
                float distance = Vector2.Distance(position, from + ab * segmentPosition);
                Blend(column, row, color, Mathf.Clamp01(halfThickness - distance + 0.5f));
            });
        }

        /// <summary>A star with the given number of points.</summary>
        public void Star(float cx, float cy, float outer, float inner, int points, Color color)
        {
            ForEachPixelIn(cx - outer, cy - outer, cx + outer, cy + outer, (column, row) =>
            {
                Vector2 position = new Vector2(column + 0.5f - cx, row + 0.5f - cy);
                float angle = Mathf.Atan2(position.x, position.y);
                float sector = Mathf.PI / points;
                float local = Mathf.Abs(Mathf.Repeat(angle, sector * 2f) - sector) / sector; // 0 at a tip, 1 between tips
                float limit = Mathf.Lerp(outer, inner, local);
                Blend(column, row, color, Mathf.Clamp01(limit - position.magnitude + 0.5f));
            });
        }

        /// <summary>Writes text with the built-in pixel font, centred on (cx, cy) and scaled to the given letter height.</summary>
        public void Text(string text, float cx, float cy, float letterHeight, Color color)
        {
            PixelFont.Draw(this, text, cx, cy, letterHeight, color);
        }
        #endregion shapes

        #region helpers
        /// <summary>Blends a colour onto one pixel with the given coverage (0..1).</summary>
        public void Blend(int column, int pixelRow, Color color, float coverage)
        {
            if (column < 0 || pixelRow < 0 || column >= Width || pixelRow >= Height)
            {
                return;
            }

            float alpha = color.a * coverage;
            if (alpha <= 0f)
            {
                return;
            }

            int index = pixelRow * Width + column;
            Color dst = Pixels[index];
            float outA = alpha + dst.a * (1f - alpha);
            Color rgb = outA > 0f ? (color * alpha + dst * dst.a * (1f - alpha)) / outA : Color.clear;
            rgb.a = outA;
            Pixels[index] = rgb;
        }

        private void ForEachPixelIn(float xMin, float yMin, float xMax, float yMax, System.Action<int, int> action)
        {
            int x0 = Mathf.Max(0, Mathf.FloorToInt(xMin) - 1), x1 = Mathf.Min(Width - 1, Mathf.CeilToInt(xMax) + 1);
            int y0 = Mathf.Max(0, Mathf.FloorToInt(yMin) - 1), y1 = Mathf.Min(Height - 1, Mathf.CeilToInt(yMax) + 1);
            for (int row = y0; row <= y1; row++)
            {
                for (int column = x0; column <= x1; column++)
                {
                    action(column, row);
                }
            }
        }
        #endregion helpers
    }
}
