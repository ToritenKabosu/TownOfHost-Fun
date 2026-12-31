using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using TownOfHost.Attributes;

namespace TownOfHost
{
    public static class GpManager
    {
        private static readonly string CUSTOM_PROMATION_PATH = @"./TOHF_DATA/CustomPromation.txt";
        private static readonly string CUSTOM_PROMATION_HOW_USE =
@"RoomCode or Code → ルームコード(Room Code)
Map → マップ名(Map Name)
Host or HostName → ホスト名(Host Name)
ModName → Mod名(Mod Name)
AbbreviationModName or ForkId → Mod名の略称(Mod Name Abbreviation)
ModColor → Modの色(Mod ColorCode)
ModVersion or PluginVersion or Version → Modバージョン(Mod Version)
Roles → 有効な役職一覧(Enabled Roles)
Server → サーバー名(Server Name)
BuildType → ビルド構成(Build Config)

改行には\n又は<br>を使用します。
(Use \n or <br> for line breaks.)

例(example):
CustomPromationTest:{Code}\n{ModName}\n{Server}\n{Map}\n誰でも
";
        private const string UNSUPPORTED_MAP_NAME = "Unsupported_map(Bug risk is high)";
        private static Dictionary<string, Func<string>> _replaceDictionary = new()
        {
            ["RoomCode"] = () => UtilsF.GetRoomCode(),
            ["Code"] = () => UtilsF.GetRoomCode(),
            ["Map"] = () => Main.NormalOptions.MapId != 7 ? Constants.MapNames[Main.NormalOptions.MapId] : "Submerged",
            ["Host"] = () => UtilsF.GetHost().GetRealName(),
            ["HostName"] = () => UtilsF.GetHost().GetRealName(),
            ["ModName"] = () => Main.ModName,
            ["AbbreviationModName"] = () => Main.ForkId,
            ["ForkId"] = () => Main.ForkId,
            ["ModColor"] = () => Main.ModColor,
            ["ModVersion"] = () => Main.PluginVersionWithDebugNumber,
            ["PluginVersion"] = () => Main.PluginVersionWithDebugNumber,
            ["Version"] = () => Main.PluginVersionWithDebugNumber,
            ["Roles"] = () => UtilsShowOption.GetActiveRoleText(byte.MaxValue) + (Main.DebugVersion && Main.DebugNumber != 0 ? "." + Main.DebugNumber : ""),
            ["Server"] = () => UtilsF.GetServerName().GetString(),
            ["BuildType"] = () =>
#if DEBUG
            "DebugBuild".GetString()
#else
            "ReleaseBuild".GetString()
#endif
        };

        [PluginModuleInitializer]
        public static void Init()
        {
            Directory.CreateDirectory("TOHF_DATA");
            if (!File.Exists(CUSTOM_PROMATION_PATH))
            {
                File.Create(CUSTOM_PROMATION_PATH).Close();
                File.WriteAllText(CUSTOM_PROMATION_PATH, CUSTOM_PROMATION_HOW_USE);
            }
        }

        /* 使いかた
         * [引数]:[内容]
         * 注意
         * ・途中で改行はしないでね。
         * 改行は\nか<br>で表記すること。
         * 
         * 例
         * gp1: {RoomCode}\nTOH-F\n{Server}\n誰でも
         * gp2: {RoomCode}\nTOH-F\n{Server}\n誰でも\n役職:\n{Roles}
        */
        public static string GetCustomPromation(string args)
        {
            try
            {
                if (!File.Exists(CUSTOM_PROMATION_PATH))
                {
                    File.Create(CUSTOM_PROMATION_PATH).Close();
                    File.WriteAllText(CUSTOM_PROMATION_PATH, CUSTOM_PROMATION_HOW_USE);
                }

                string result = "???";
                {
                    using StreamReader sr = new(CUSTOM_PROMATION_PATH);
                    string line;
                    while ((line = sr.ReadLine()) != null)
                    {
                        if (line == "") continue;
                        if (line.StartsWith(args + ":"))
                        {
                            foreach (var kvp in _replaceDictionary)
                                line = Regex.Replace(line, "{" + kvp.Key + "}", kvp.Value.Invoke() ?? "", RegexOptions.IgnoreCase);
                            line = RegexHelper.GetRegex(@"^\w+:").Replace(line, ""); // 先頭の引数を削除
                            line = line
                                .Replace(@"\n", Environment.NewLine) // \nを改行に変換
                                .Replace(@"<br>", Environment.NewLine); // する人いないと思うけど一応...

                            result = line;
                            break;
                        }
                    }
                }
                if (Main.IsPrivateFork) result += $"\n{UtilsF.TOHK}のプライベートフォーク";
                return result;
            }
            catch (Exception ex)
            {
                Logger.Exception(ex, "GetCustomPromation");
            }
            return "?????";
        }

        /// <summary>
        /// 部屋宣伝用テンプレートを取得する用のメソッド
        /// </summary>
        public static string GetRoomPromotion()
        {
            if (GameStates.IsLocalGame) return "";

            StringBuilder Promotion = new();
            Promotion.Append(UtilsF.GetRoomCode()); // ルームコード

            if (Options.Gp_ModNameAbbreviation.GetBool()) // Mod名
                Promotion.Append($"\n{Main.ForkId}");
            else
                Promotion.Append($"\n{Main.ModName}");

            if (Options.Gp_IncludesVersion.GetBool())
                Promotion.Append($"(v.{Main.PluginVersionWithDebugNumber})");

            var id = Main.NormalOptions.MapId;
            string nowMapName = id switch
            {
                (byte)CustomMapNames.Skeld => "Skeld",
                (byte)CustomMapNames.MiraHQ => "Mira HQ",
                (byte)CustomMapNames.Polus => "Polus",
                (byte)CustomMapNames.Airship => "Airship",
                (byte)CustomMapNames.Fungle => "Fungle",

                _ => UNSUPPORTED_MAP_NAME
            };
            if (nowMapName == UNSUPPORTED_MAP_NAME && SubmergedPatch.IsPluginLoaded)
                nowMapName = "Submerged";

            if (Options.Gp_IncludesMapName.GetBool())
                Promotion.Append($"\n{nowMapName}");

            Promotion.Append($"\n{UtilsF.GetServerName().GetString()}"); // サーバー名

            if (Options.Gp_IncludesHostName.GetBool())
                Promotion.Append($"\n{UtilsF.GetHost().GetRealName().RemoveHtmlTags()}の部屋");

            if (PresetOptionItem.Preset.Name.Contains("闇鍋") || Options.Gp_IncludesYaminabe.GetBool()) // プリセット名に闇鍋が含まれるか設定がオンなら闇鍋と追加
                Promotion.Append("\n闇鍋");

            // サブマ時はPCのみ
            if (!Main.IsCs() && !SubmergedPatch.IsPluginLoaded) // 誰でも参加可能
                Promotion.Append($"\n{"Anyone".GetString()}");

            if (Main.IsPrivateFork)
                Promotion.Append($"\n{UtilsF.TOHK}のプライベートフォーク");

#if DEBUG
            Promotion.Append("\n" + "DebugBuild".GetString());
#endif

            return Promotion.ToString();
        }
    }
}
