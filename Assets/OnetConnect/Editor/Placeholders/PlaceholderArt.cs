using System.IO;
using UnityEditor;
using UnityEngine;

namespace Onet.EditorTools
{
    /// <summary>
    /// Repaints the tile icons, tile frames, power-ups, backdrops, app icon and tutorial hand with simple art drawn in code.
    /// Each PNG keeps its file name, pixel size and import settings, so the theme builder and scenes use them exactly
    /// as before. Every icon gets its own colour, shape and two letters, so all 36 stay easy to tell apart.
    /// Menu: Onet > Setup > Repaint Placeholder Art.
    /// </summary>
    public static class PlaceholderArt
    {
        private const string Root = "Assets/OnetConnect/Art";
        private static readonly string[] Folders = { Root + "/Cute", Root + "/AppIcon" };
        private const string HandPath = Root + "/UI/hand.png";

        private static readonly Color Ink = new Color(0.25f, 0.18f, 0.3f);

        [MenuItem("Onet/Setup/Repaint Placeholder Art")]
        public static void RepaintAll()
        {
            foreach (string folder in Folders)
            {
                foreach (string path in Directory.GetFiles(folder, "*.png", SearchOption.AllDirectories))
                {
                    Repaint(path.Replace('\\', '/'));
                }
            }

            Repaint(HandPath);
            AssetDatabase.Refresh();
            Debug.Log("[Onet] Placeholder art repainted.");
        }

        private static void Repaint(string path)
        {
            Vector2Int size = ReadPngSize(path);
            var canvas = new PixelCanvas(size.x, size.y);
            string folder = Path.GetFileName(Path.GetDirectoryName(path));
            Paint(folder, Path.GetFileNameWithoutExtension(path), canvas);

            Texture2D texture = canvas.ToTexture();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
        }

        /// <summary>Chooses what to draw from the folder and file name.</summary>
        private static void Paint(string folder, string name, PixelCanvas pixelCanvas)
        {
            switch (folder)
            {
                case "Icons":
                    Icon(name, pixelCanvas, happy: false);
                    break;
                case "Happy":
                    Icon(name, pixelCanvas, happy: true);
                    break;
                case "Tiles":
                    Tile(name, pixelCanvas);
                    break;
                case "Powerups":
                    Powerup(name, pixelCanvas);
                    break;
                case "Backdrops":
                    Backdrop(name, pixelCanvas);
                    break;
                case "AppIcon":
                    AppIcon(name, pixelCanvas);
                    break;
                default:
                    if (name == "hand")
                    {
                        Hand(pixelCanvas);
                    }

                    break;
            }
        }

        #region icons
        /// <summary>
        /// "07_strawberry" becomes a shape picked by the number, in one of twelve colours, with "ST" written on it.
        /// The happy version adds a smile and a sparkle.
        /// </summary>
        private static void Icon(string name, PixelCanvas pixelCanvas, bool happy)
        {
            int index = int.TryParse(name.Substring(0, 2), out int parsedValue) ? parsedValue - 1 : name.GetHashCode() & 0xFF;
            string word = name.Length > 3 ? name.Substring(3) : name;
            string letters = word.Substring(0, Mathf.Min(2, word.Length)).ToUpperInvariant();

            Color color = Color.HSVToRGB((index % 12) / 12f, 0.55f, 0.95f);
            Color outline = Color.Lerp(color, Ink, 0.6f);
            float cx = pixelCanvas.Width * 0.5f, cy = pixelCanvas.Height * 0.5f, radius = pixelCanvas.Width * 0.4f;

            switch ((index / 12) % 3)
            {
                case 0:
                    pixelCanvas.Circle(cx, cy, radius, radius, color, outline, 8f, shine: true);
                    break;
                case 1:
                    pixelCanvas.RoundedBox(cx, cy, radius * 1.8f, radius * 1.8f, radius * 0.45f, Color.Lerp(color, Ink, 0.15f), Color.Lerp(color, Color.white, 0.3f), outline, 8f);
                    break;
                default:
                    pixelCanvas.Star(cx, cy, radius * 1.1f, radius * 0.62f, 6, outline);
                    pixelCanvas.Star(cx, cy, radius * 0.98f, radius * 0.52f, 6, color);
                    break;
            }

            pixelCanvas.Text(letters, cx, cy + (happy ? radius * 0.15f : 0f), radius * 0.6f, Color.white);
            if (happy)
            {
                pixelCanvas.Circle(cx, cy - radius * 0.45f, radius * 0.28f, radius * 0.12f, outline);
                pixelCanvas.Star(cx + radius * 0.75f, cy + radius * 0.75f, radius * 0.3f, radius * 0.08f, 4, Color.white);
            }
        }
        #endregion icons

        #region tiles, power-ups and backdrops
        private static void Tile(string name, PixelCanvas pixelCanvas)
        {
            float cx = pixelCanvas.Width * 0.5f, cy = pixelCanvas.Height * 0.5f, tileSize = pixelCanvas.Width * 0.92f;
            Color face = new Color(1f, 0.97f, 0.9f), edge = new Color(0.85f, 0.75f, 0.65f);
            switch (name)
            {
                case "tile_selected":
                    edge = new Color(1f, 0.75f, 0.1f);
                    face = new Color(1f, 0.95f, 0.75f);
                    break;
                case "tile_hint":
                    edge = new Color(0.3f, 0.8f, 0.4f);
                    face = new Color(0.9f, 1f, 0.9f);
                    break;
                case "tile_matching":
                    edge = Color.white;
                    face = new Color(1f, 1f, 0.95f);
                    break;
                case "tile_disabled":
                    edge = new Color(0.6f, 0.6f, 0.65f);
                    face = new Color(0.82f, 0.82f, 0.85f);
                    break;
            }
            pixelCanvas.RoundedBox(cx, cy - 6f, tileSize, tileSize, tileSize * 0.2f, Color.Lerp(edge, Ink, 0.3f), Color.Lerp(edge, Ink, 0.3f)); // shadow lip
            pixelCanvas.RoundedBox(cx, cy + 2f, tileSize, tileSize - 8f, tileSize * 0.2f, Color.Lerp(face, edge, 0.35f), face, edge, 10f);
        }

        private static void Powerup(string name, PixelCanvas pixelCanvas)
        {
            float cx = pixelCanvas.Width * 0.5f, cy = pixelCanvas.Height * 0.5f, radius = pixelCanvas.Width * 0.42f;
            (Color color, string label) look;
            switch (name)
            {
                case "hint":
                    look = (new Color(1f, 0.8f, 0.2f), "?");
                    break;
                case "shuffle":
                    look = (new Color(0.4f, 0.6f, 1f), "<>");
                    break;
                case "remove":
                    look = (new Color(0.95f, 0.35f, 0.4f), "X");
                    break;
                case "find":
                    look = (new Color(0.45f, 0.8f, 0.5f), "F");
                    break;
                case "time":
                    look = (new Color(0.65f, 0.45f, 0.95f), "+T");
                    break;
                default:
                    look = (Color.gray, name.Substring(0, 1).ToUpperInvariant());
                    break;
            }
            pixelCanvas.Circle(cx, cy, radius, radius, look.color, Color.Lerp(look.color, Ink, 0.6f), 9f, shine: true);
            pixelCanvas.Text(look.label, cx, cy, radius * 0.75f, Color.white);
        }

        private static void Backdrop(string name, PixelCanvas pixelCanvas)
        {
            Color top, bottom;
            switch (name)
            {
                case "bg_meadow":
                    top = new Color(0.65f, 0.9f, 0.75f);
                    bottom = new Color(0.35f, 0.7f, 0.5f);
                    break;
                case "bg_sunset":
                    top = new Color(1f, 0.75f, 0.55f);
                    bottom = new Color(0.85f, 0.45f, 0.55f);
                    break;
                default:
                    top = new Color(0.7f, 0.65f, 0.95f);
                    bottom = new Color(0.4f, 0.35f, 0.7f);
                    break;
            }
            pixelCanvas.Gradient(bottom, top);
            var random = new System.Random(name.Length * 97);
            for (int index = 0; index < 14; index++)
            {
                float xPosition = (float)random.NextDouble() * pixelCanvas.Width, yPosition = (float)random.NextDouble() * pixelCanvas.Height;
                pixelCanvas.Glow(xPosition, yPosition, pixelCanvas.Width * (0.06f + 0.1f * (float)random.NextDouble()), new Color(1f, 1f, 1f, 0.18f));
            }
        }

        /// <summary>The launcher icon: a tile with the first icon on it, plus the adaptive background and foreground layers.</summary>
        private static void AppIcon(string name, PixelCanvas pixelCanvas)
        {
            float cx = pixelCanvas.Width * 0.5f, cy = pixelCanvas.Height * 0.5f;
            bool background = name.Contains("background"), foreground = name.Contains("foreground");
            if (!foreground)
            {
                pixelCanvas.Gradient(new Color(0.55f, 0.4f, 0.85f), new Color(0.75f, 0.65f, 1f));
            }

            if (background)
            {
                return;
            }

            // the adaptive foreground must stay inside the middle two thirds, which the launcher never crops
            float scale = foreground ? 0.55f : 0.75f;
            var tile = new PixelCanvas(256, 256);
            Tile("tile_default", tile);
            Icon("01_onet", tile, happy: true);
            for (int row = 0; row < pixelCanvas.Height; row++)
            {
                for (int column = 0; column < pixelCanvas.Width; column++)
                {
                    float normalizedX = (column - cx) / (pixelCanvas.Width * scale) + 0.5f, normalizedY = (row - cy) / (pixelCanvas.Height * scale) + 0.5f;
                    if (normalizedX < 0f || normalizedY < 0f || normalizedX >= 1f || normalizedY >= 1f)
                    {
                        continue;
                    }

                    Color source = tile.Pixels[(int)(normalizedY * 256) * 256 + (int)(normalizedX * 256)];
                    pixelCanvas.Blend(column, row, source, 1f);
                }
            }
        }

        /// <summary>A simple pointing hand: palm, an upright finger with its tip at the top centre, and a thumb.</summary>
        private static void Hand(PixelCanvas pixelCanvas)
        {
            float width = pixelCanvas.Width, height = pixelCanvas.Height, cx = width * 0.5f;
            Color skin = new Color(1f, 0.85f, 0.7f), line = new Color(0.45f, 0.3f, 0.25f);
            pixelCanvas.RoundedBox(cx, height * 0.62f, width * 0.2f, height * 0.7f, width * 0.1f, skin, skin, line, 5f);          // finger
            pixelCanvas.RoundedBox(cx + width * 0.08f, height * 0.3f, width * 0.6f, height * 0.4f, width * 0.16f, skin, skin, line, 5f); // palm
            pixelCanvas.RoundedBox(cx - width * 0.25f, height * 0.36f, width * 0.18f, height * 0.22f, width * 0.09f, skin, skin, line, 5f); // thumb
        }
        #endregion tiles, power-ups and backdrops

        private static Vector2Int ReadPngSize(string path)
        {
            byte[] header = new byte[24];
            using (var stream = File.OpenRead(path))
            {
                stream.Read(header, 0, header.Length);
            }

            int Read(int offset) => (header[offset] << 24) | (header[offset + 1] << 16) | (header[offset + 2] << 8) | header[offset + 3];
            return new Vector2Int(Read(16), Read(20)); // width and height from the IHDR chunk
        }
    }
}
