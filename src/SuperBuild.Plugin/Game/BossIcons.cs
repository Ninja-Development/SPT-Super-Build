using System;
using System.Collections.Generic;
using System.IO;
using EFT.InventoryLogic;
using EFT.UI.DragAndDrop;
using SuperBuild.Core;
using UnityEngine;

namespace SuperBuild.Plugin.Game
{
    /// <summary>
    /// The purple inventory icons of BOSS rounds. The server can't give an item its own icon, so the game would draw
    /// the round it was copied from. The icons ship next to the plugin as icons\boss-&lt;slug&gt;.png, named after
    /// <see cref="BossAmmo.SlugFor"/> of the round's caliber, so a new caliber only needs a new file.
    /// </summary>
    internal static class BossIcons
    {
        // One sprite per caliber and size. Null means "no file", so a missing icon is looked for only once.
        private static readonly Dictionary<string, Sprite?> Cache = new Dictionary<string, Sprite?>();
        private static readonly HashSet<string> Logged = new HashSet<string>();

        private static string Folder =>
            Path.Combine(Path.GetDirectoryName(typeof(BossIcons).Assembly.Location) ?? "", "icons");

        /// <summary>The BOSS icon for this item, or null if it isn't a BOSS round or has no icon file.</summary>
        public static Sprite? For(Item? item, int scaleFactor)
        {
            if (item is not EFT.InventoryLogic.Ammo ammo || !BossAmmo.IsBoss(item.TemplateId.ToString()) || string.IsNullOrEmpty(ammo.Caliber))
            {
                return null;
            }
            scaleFactor = Math.Max(1, scaleFactor);
            string slug = BossAmmo.SlugFor(ammo.Caliber);
            string key = slug + "@" + scaleFactor;
            if (Cache.TryGetValue(key, out var cached))
            {
                return cached;
            }

            Sprite? sprite = null;
            string file = Path.Combine(Folder, "boss-" + slug + ".png");
            try
            {
                if (File.Exists(file))
                {
                    sprite = Load(file, scaleFactor);
                }
                else if (Logged.Add(slug))
                {
                    SuperBuildPlugin.Log.LogWarning($"No BOSS icon for {ammo.Caliber} (looked for {file}); the game's own icon is used.");
                }
            }
            catch (Exception e)
            {
                if (Logged.Add(slug))
                {
                    SuperBuildPlugin.Log.LogError($"Could not load the BOSS icon {file}: {e}");
                }
            }
            Cache[key] = sprite;
            return sprite;
        }

        private static Sprite Load(string file, int scaleFactor)
        {
            var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!source.LoadImage(File.ReadAllBytes(file)))
            {
                throw new InvalidDataException("not a PNG image");
            }

            // The drawn icons are 512 px. Shrink to the size the game renders a one-cell item at, so the icon
            // sits in the slot exactly like the game's own.
            var cell = ItemViewFactory.GetCellPixelSize(new IntVec2(1, 1));
            int width = Math.Max(1, cell.X * scaleFactor), height = Math.Max(1, cell.Y * scaleFactor);

            var target = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);
            var previous = RenderTexture.active;
            try
            {
                Graphics.Blit(source, target);
                RenderTexture.active = target;
                var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
                texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                texture.Apply(false, true);
                return Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f));
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(target);
                UnityEngine.Object.Destroy(source);
            }
        }
    }
}
