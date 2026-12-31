using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using TownOfHost.Attributes;
using TownOfHost.Roles.Core;

namespace TownOfHost
{
    public static class CustomAddonMark
    {
        private static readonly string CUSTOM_ADDON_MARK_PATH = Main.BaseDirectory + "/CustomAddOnMark.dat";
        public static Dictionary<CustomRoles, string> TranslateMaps;

        [DelayPluginModuleInitializer]
        public static void Init()
        {
            Directory.CreateDirectory(Main.BaseDirectory);
            if (!File.Exists(CUSTOM_ADDON_MARK_PATH)) CreateTemplate();
            else Load();
        }
        public static void Load()
        {
            TranslateMaps = new();
            using StreamReader sr = new(CUSTOM_ADDON_MARK_PATH);
            string line;
            string[] tmp = Array.Empty<string>();
            while ((line = sr.ReadLine()) != null)
            {
                if (line == "" || line.StartsWith("#")) continue;
                line = line.Replace(" ", "");
                tmp = line.Split(':');
                if (tmp.Length > 1 && tmp[1] != "")
                {
                    if (UtilsRoleInfo.GetRoleByInputName(Translator.GetString(tmp[0]), out CustomRoles addon) && addon.IsAddOn()) TranslateMaps[addon] = tmp[1];
                    else Logger.Warn($"{tmp[0]}は無効です", "CustomAddonMark");
                }
            }
        }
        private static void CreateTemplate()
        {
            TranslateMaps = new();
            File.Create(CUSTOM_ADDON_MARK_PATH).Close();
            const string header =
@"#このコメントは削除しても構いません/You may delete this comment if you wish.
#概要
#属性のマークをカスタマイズすることが出来ます。
#カスタム翻訳ファイル(template.dat)と同じ感覚で設定できます。
#マークの記入がない場合、デフォルトのマークが使用されます。
#なお、半角スペースは無視されます。
#==============================#
#Overview
#Add-On marks can be customized.
#They can be configured in the same way as the custom translation file (template.dat).
#If no mark is specified, the default mark will be used.
#Note that half-width spaces are ignored.
";
            StringBuilder sb = new(header + '\n');
            foreach (var addon in IAddon.GetAllAddons())
                sb.AppendLine($"{addon.Role}: {addon.RoleMark}");
            File.WriteAllText(CUSTOM_ADDON_MARK_PATH, sb.ToString());
        }

        public static string GetCustomMark(CustomRoles role)
            => TranslateMaps.ContainsKey(role) ? TranslateMaps[role] : "";
    }
}