using System.Collections.Generic;
using Il2CppInterop.Runtime;
using UnityEngine;

namespace TownOfHost
{
    public static class UtilsCache
    {
        public static Dictionary<string, Texture2D> texturecaches;
        public static Dictionary<CustomRoles, Texture2D> rolemarkcaches;

        public static System.Collections.IEnumerator Cache()
        {
            var names = ModAssemblyInfo.ModAssembly.GetManifestResourceNames();
            yield return UtilsTexture.LoadAllTexture(names);
            EjectMainMenuCache.Cache();
            yield return null;

            rolemarkcaches = new();
            var allRoles = CustomRolesHelper.AllRoles;
            var count = 0;
            foreach (var role in allRoles)
            {
                var labelPath = UtilsSprite.GetLabelPath(role.ToString());
                if (string.IsNullOrEmpty(labelPath)) continue;
                var mark = texturecaches.GetValueOrDefault(labelPath);
                if (mark != null) rolemarkcaches.Add(role, mark);

                if (++count % 15 == 0) yield return null;
            }
            yield return null;

            // 音声の読み込みは中で少しずつ分けて行われるので、メインメニューへ移る前にここで終わらせる
            yield return AudioLoader.CacheAll(names);
        }

        public static class AmongUsSpriteCaches
        {
            public static Sprite HelpButton;

            public static void Cache()
            {
                foreach (var obj in Resources.FindObjectsOfTypeAll(Il2CppType.Of<UnityEngine.Object>()))
                {
                    if (obj.name == "help")
                    {
                        HelpButton = obj.TryCast<Sprite>();
                        continue;
                    }
                }
            }
        }
    }
}