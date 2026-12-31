using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using TownOfHost;

namespace TownOfHost.Modules
{
    public static class ModCompatibilityChecker
    {
        // Modリストから除外するプラグインたち
        private static readonly HashSet<string> IgnoredGuids = new(StringComparer.OrdinalIgnoreCase)
        {
            Main.PluginGuid,
            "com.sinai.unityexplorer",
            "com.sinai-dev.unityexplorer",
            "com.bepis.bepinex.configurationmanager",
        };

        private const string GameAssemblyName = "Assembly-CSharp"; // これを参照してたら対象Mod。
        private static List<string> otherModNames; // nullなら未検出

        /// <summary>
        /// フィルタ済みの他Mod名のリストを返します。検出済みでない場合は検出を行います。
        /// </summary>
        public static List<string> GetOtherModNames()
        {
            otherModNames ??= Detect();
            return otherModNames;
        }

        public static bool HasOtherMods() => GetOtherModNames().Count > 0;

        public static string GetWarningText()
        {
            var names = GetOtherModNames();
            if (names.Count == 0) return null;
            var text = "SpecialTextOtherModsDetected".GetString();
            if (string.IsNullOrEmpty(text)) return null;
            return text;
        }

        private static List<string> Detect()
        {
            var result = new List<string>();
            var utilities = new List<string>();
            try
            {
                var plugins = IL2CPPChainloader.Instance?.Plugins;
                if (plugins != null)
                {
                    foreach (var kv in plugins)
                    {
                        var info = kv.Value;
                        var metadata = info?.Metadata;
                        var guid = metadata?.GUID;
                        if (string.IsNullOrEmpty(guid)) guid = kv.Key;
                        if (string.IsNullOrEmpty(guid)) continue;

                        var name = metadata?.Name;
                        if (string.IsNullOrEmpty(name)) name = guid;

                        if (IgnoredGuids.Contains(guid)) continue;

                        if (IsOtherMod(name, info))
                        {
                            if (!result.Contains(name)) result.Add(name);
                        }
                        else if (!utilities.Contains(name)) utilities.Add(name);
                    }
                }
            }
            catch (Exception ex)
            {
                // 検出に失敗したときは他Modなしとして扱う
                Logger.Warn($"他Modの検出に失敗しました。他Modなしとして扱います\n{ex}", "ModCompatibilityChecker");
                return new List<string>();
            }

            if (0 < result.Count)
                Logger.Warn($"他Modの同時ロードを検出しました: {string.Join(", ", result)}", "ModCompatibilityChecker");
            else
                Logger.Info("他Modは検出されませんでした", "ModCompatibilityChecker");
            if (0 < utilities.Count)
                Logger.Info($"検出対象外プラグイン: {string.Join(", ", utilities)}", "ModCompatibilityChecker");

            return result;
        }

        /// <summary>
        /// Among Usを書き換えるModかどうか。Modであることを示す根拠が無いプラグインは検出対象外ツール扱い。
        /// </summary>
        private static bool IsOtherMod(string name, PluginInfo info)
        {
            if (info?.Processes?.Any() == true) return true;
            return ReferencesGameAssembly(info);
        }

        private static bool ReferencesGameAssembly(PluginInfo info)
        {
            try
            {
                var assembly = info?.Instance?.GetType().Assembly;
                return assembly != null && assembly.GetReferencedAssemblies().Any(r => string.Equals(r.Name, GameAssemblyName, StringComparison.OrdinalIgnoreCase));
            }
            catch
            {
                return false;
            }
        }
    }
}
