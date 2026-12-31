using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;
using static TownOfHost.UtilsCache;

namespace TownOfHost
{
    #region Sprite
    public static class UtilsTexture
    {
        public static Texture2D LoadTexture(string path)
        {
            Texture2D texture = null;
            if (string.IsNullOrEmpty(path)) return texture;
            try
            {
                if (texturecaches.ContainsKey(path))
                {
                    texture = texturecaches[path];
                }
                else
                {
                    var stream = ModAssemblyInfo.ModAssembly.GetManifestResourceStream(path);
                    if (stream == null) return null;
                    texture = new Texture2D(1, 1, TextureFormat.ARGB32, false);
                    texture.Apply();
                    using MemoryStream ms = new();
                    stream.CopyTo(ms);
                    ImageConversion.LoadImage(texture, ms.ToArray());
                    texturecaches[path] = texture;

                    texture.hideFlags = HideFlags.DontUnloadUnusedAsset;
                    UnityEngine.Object.DontDestroyOnLoad(texture);
                }
            }
            catch
            {
                Logger.Error($"\"{path}\"の読み込みに失敗しました。", "LoadTexture");
            }
            return texture;
        }
        public static System.Collections.IEnumerator LoadAllTexture(string[] names)
        {
            if (texturecaches != null) yield break;

            texturecaches = new();
            foreach (var name in names)
            {
                if (name.EndsWith(".png"))
                {
#if DEBUG
                    Logger.Info($"cache: {name}", "UtilsTexture");
#endif
                    LoadTexture(name);
                    if (texturecaches.Count % 8 == 0) yield return null;
                }
            }
        }
    }
    public static class UtilsSprite
    {
        public const string ResourcesPath = "TownOfHost.Resources";
        public static string[] ButtonPaths =
        {
            ".Kurage",
            ".Shema",
            ".Nun",
            ".Supa",
            ".ToritenAndKabosu"
        };
        public static string[] LabelPaths =
        {
            ".Yuki",
            ".ToritenAndKabosu",
            ".Shema",
        };

        public static string GetButtonPath(string sprite) => GetResourcePath("Button", ButtonPaths, sprite);
        public static string GetLabelPath(string sprite) => GetResourcePath("Label", LabelPaths, sprite);
        public static string GetResourcePath(string resourceType, string[] paths, string sprite)
        {
            var fileName = sprite.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ? sprite : $"{sprite}.png";

            // アビリティボタン名とかでフォルダ名まで指定されてても、一旦は通す。いずれはフォルダ名指定をなくしたい。
            var directPath = $"{ResourcesPath}.{resourceType}.{fileName}";
            if (Exists(directPath))
                return directPath;

            foreach (var path in paths)
            {
                var candidate = $"{ResourcesPath}.{resourceType}{path}.{fileName}";
                if (Exists(candidate))
                    return candidate;
            }

            return null;
        }
        public static bool Exists(string path) => ModAssemblyInfo.ManifestResourceNames.Contains(path);

        public static Sprite LoadSprite(Texture2D texture, float pixelsPerUnit = 1f)
        {
            Sprite sprite = null;
            try
            {
                if (texture == null)
                {
#if DEBUG
                    Logger.Warn($"Textureキャッシュがnullです。", "LoadSprite");
#endif
                    return null;
                }

                sprite = Sprite.Create(texture, new(0, 0, texture.width, texture.height), new(0.5f, 0.5f), pixelsPerUnit);
            }
            catch (Exception ex)
            {
                Logger.Exception(ex, $"LoadSprite_{texture.name}(Tex)");
            }
            return sprite;
        }

        private static readonly HashSet<string> WarnedNullSpriteKeys = new();
        public static Sprite LoadSprite(string path, float pixelsPerUnit = 1f)
        {
            Sprite sprite = null;
            if (string.IsNullOrEmpty(path))
            {
                // 空のパスは同じ内容ごとに1回だけ記録する
                var key = path ?? "<null>";
                if (WarnedNullSpriteKeys.Add(key))
                    Logger.Warn($"スプライトのパスが空のため読み込めません。({key})", "LoadSprite");
                return sprite;
            }
            try
            {
                if (!texturecaches.TryGetValue(path, out var texture))
                {
#if DEBUG
                    Logger.Warn($"\"{path}\"のTextureキャッシュが見つかりませんでした。新規作成します", "LoadSprite");
#endif
                    texture = UtilsTexture.LoadTexture(path);
                }

                sprite = LoadSprite(texture, pixelsPerUnit);
            }
            catch (Exception ex)
            {
                Logger.Exception(ex, $"LoadSprite_{path}");
            }
            return sprite;
        }

        public static Sprite TrimSprite(this Sprite sprite)
        {
            if (sprite == null) return null;

            var texture = sprite.texture;
            var rect = sprite.rect;

            int minX = (int)rect.xMax;
            int minY = (int)rect.yMax;
            int maxX = (int)rect.xMin;
            int maxY = (int)rect.yMin;

            bool found = false;

            for (int y = (int)rect.yMin; y < (int)rect.yMax; y++)
            {
                for (int x = (int)rect.xMin; x < (int)rect.xMax; x++)
                {
                    if (texture.GetPixel(x, y).a > 0)
                    {
                        found = true;

                        minX = Mathf.Min(minX, x);
                        minY = Mathf.Min(minY, y);
                        maxX = Mathf.Max(maxX, x);
                        maxY = Mathf.Max(maxY, y);
                    }
                }
            }

            if (!found)
                return sprite;

            Rect trimmedRect = new(
                minX,
                minY,
                maxX - minX + 1,
                maxY - minY + 1
            );

            return Sprite.Create(
                texture,
                trimmedRect,
                new Vector2(0.5f, 0.5f),
                sprite.pixelsPerUnit
            );
        }


        public static Sprite SetOption(this Sprite sprite, Vector2? pivot = null, int? pixelsPerUnit = null, uint? extrude = null, SpriteMeshType? meshType = null, Vector4? border = null, bool? generateFallbackPhysicsShape = null, Il2CppReferenceArray<SecondarySpriteTexture> secondaryTexture = null)
        {
            if (sprite == null) return null;

            return Sprite.Create(
                sprite.texture,
                sprite.rect,
                pivot ?? new Vector2(sprite.pivot.x / sprite.rect.width, sprite.pivot.y / sprite.rect.height),
                pixelsPerUnit ?? sprite.pixelsPerUnit,
                extrude ?? 0,
                meshType ?? SpriteMeshType.FullRect,
                border ?? sprite.border,
                generateFallbackPhysicsShape ?? false,
                secondaryTexture
                );
        }
    }
}
    #endregion