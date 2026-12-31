using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using AmongUs.Data;
using HarmonyLib;
using TownOfHost.Attributes;
using static TownOfHost.Translator;

namespace TownOfHost
{
    public static class SystemMessageManager
    {
        public static string GetWelcomeMessage()
        {
            return $"<size=110%>ようこそ!!\nこのロビーでは、</size>\n<b><size=190%>{Main.ColorModName}</size></b><color=#52cc5a>v.{Main.PluginVersion}</color>\n<size=110%>を使用しています。</size>\n<size=85%>[コマンド]</size>\n<size=80%>/cmd n r               → 役職一覧を表示\n/cmd h r <color=#ff0000>{{役職名}}</color> → <color=#ff0000>{{役職名}}</color>の役職の詳細を表示\n/cmd h                 → その他のコマンドを表示</size>\n<size=130%><u><b>野良勧誘は厳禁です</b></u></size>\n<size=90%>野良勧誘に該当する行為を行った場合、\n全てのModの使用が\n禁止される可能性があります。</size>\n<color=#444444><size=80%>【野良勧誘とは？】</size>\n<size=60%>・公開ルームで部屋を立て、入ってきた人たちに\n　Mod部屋のコードを伝えること\n・公開ルームに入り、その部屋の人たちに\n　Mod部屋のコードを伝えること</size><size=50%><sub>など</sub></size></color>";
        }

        public static string GetDebugReleaseMsg()
        {
            var expiration = "";
            return $"<size=120%>☆これはデバッグ版です☆</size>\n<line-height=80%><size=70%>\n・正式リリース版ではありません。\n・バグが発生する場合があります。\nバグが発生した場合はTOH-FのDiscordで報告してください。\n{expiration}";
        }

        public static string GetDebugReleaseTitle()
        {
            return @"<#ff1919>【=====　これはデバッグ版です　=====】</color>";
        }

        public static string NotifyTermsOfUse()
        {
            return $"TOH-Fのご利用にあたって、本Modの利用規約およびプライバシーポリシーの確認を推奨しています。\n利用規約およびプライバシーポリシー本文は、TOH-Fの公式GitHub Wikiへ掲載しています。\n<size=70%>https://github.com/ToritenKabosu/TownOfHost-Fun/wiki/利用規約\nhttps://github.com/ToritenKabosu/TownOfHost-Fun/wiki/プライバシーポリシー</size>\nなお、TOH-Fを利用することで、利用規約に同意したことになります。";
        }

        public static string NotifyTermsOfUseTitle()
        {
            return $"<#ff1919>【===== 利用規約について =====】</color>";
        }

        public static class TemplateManager
        {
            private static readonly string TEMPLATE_FILE_PATH = Main.BaseDirectory + "/template.txt";
            private static Dictionary<string, Func<string>> _replaceDictionary = new()
            {
                ["RoomCode"] = () => InnerNet.GameCode.IntToGameName(AmongUsClient.Instance.GameId),
                ["PlayerName"] = () => DataManager.Player.Customization.Name,
                ["AmongUsVersion"] = () => UnityEngine.Application.version,
                ["ModVersion"] = () => Main.PluginShowVersion + (Main.DebugVersion ? $"☆{GetString("Debug")}☆" : ""),
                ["Map"] = () => Main.NormalOptions.MapId != 7 ? Constants.MapNames[Main.NormalOptions.MapId] : "Submerged",
                ["NumEmergencyMeetings"] = () => Main.NormalOptions.NumEmergencyMeetings.ToString(),
                ["EmergencyCooldown"] = () => Main.NormalOptions.EmergencyCooldown.ToString(),
                ["DiscussionTime"] = () => Main.NormalOptions.DiscussionTime.ToString(),
                ["VotingTime"] = () => Main.NormalOptions.VotingTime.ToString(),
                ["PlayerSpeedMod"] = () => Main.NormalOptions.PlayerSpeedMod.ToString(),
                ["CrewLightMod"] = () => Main.NormalOptions.CrewLightMod.ToString(),
                ["ImpostorLightMod"] = () => Main.NormalOptions.ImpostorLightMod.ToString(),
                ["KillCooldown"] = () => Main.NormalOptions.KillCooldown.ToString(),
                ["NumCommonTasks"] = () => Main.NormalOptions.NumCommonTasks.ToString(),
                ["NumLongTasks"] = () => Main.NormalOptions.NumLongTasks.ToString(),
                ["NumShortTasks"] = () => Main.NormalOptions.NumShortTasks.ToString(),
                ["NumImpostors"] = () => Main.NormalOptions.NumImpostors.ToString(),
                ["Date"] = () => DateTime.Now.ToShortDateString(),
                ["Roles"] = () => UtilsShowOption.GetActiveRoleText(byte.MaxValue),
                ["Timer"] = () => Utils.GetTimer(),
                ["ModColor"] = () => Main.ModColor,

                ["SubModColor"] = () => Main.SubModColor,
                ["ModName"] = () => Main.ModName,
                ["ForkId"] = () => Main.ForkId,
                ["DiscordUrl"] = () => Main.DiscordInviteUrl,
                ["ColorModName"] = () => Main.ColorModName,
                ["ImpostorColor"] = () => ModColors.ImpostorRed.ColorCode(),
                ["CrewmateColor"] = () => ModColors.CrewMateBlue.ColorCode(),
                ["MadmateColor"] = () => ModColors.MadMateOrenge.ColorCode(),
                ["AddonColor"] = () => ModColors.AddonsColor.ColorCode(),
                ["GhostColor"] = () => ModColors.GhostRoleColor.ColorCode(),
                ["NeutralColor"] = () => ModColors.NeutralGray.ColorCode(),
                ["JackalColor"] = () => ModColors.JackalColor.ColorCode(),
                ["CombiColor"] = () => "#f7c114",
                ["SkeldColor"] = () => ModColors.SkeldColor.ColorCode(),
                ["MiraHqColor"] = () => ModColors.MiraHpColor.ColorCode(),
                ["PolusColor"] = () => ModColors.PolusColor.ColorCode(),
                ["AirshipColor"] = () => ModColors.AirShipColor.ColorCode(),
                ["FangleColor"] = () => ModColors.FangleColor.ColorCode(),
                // PlayerColor
                ["Pink"] = () => ModColors.Pink.ColorCode(),
                ["Orange"] = () => ModColors.Orange.ColorCode(),
                ["Yellow"] = () => ModColors.Yellow.ColorCode(),
                ["White"] = () => ModColors.White.ColorCode(),
                ["Cyan"] = () => ModColors.Cyan.ColorCode(),
                ["Lime"] = () => ModColors.Lime.ColorCode(),
                ["Rose"] = () => ModColors.Rose.ColorCode(),
                ["Banana"] = () => ModColors.Banana.ColorCode(),
                ["Coral"] = () => ModColors.Coral.ColorCode(),
                ["Red"] = () => ModColors.Red.ColorCode(),
                ["Blue"] = () => ModColors.Blue.ColorCode(),
                ["Green"] = () => ModColors.Green.ColorCode(),
                ["Black"] = () => ModColors.Black.ColorCode(),
                ["Purple"] = () => ModColors.Purple.ColorCode(),
                ["Brown"] = () => ModColors.Brown.ColorCode(),
                ["Maroon"] = () => ModColors.Maroon.ColorCode(),
                ["Gray"] = () => ModColors.Gray.ColorCode(),
                ["Tan"] = () => ModColors.Tan.ColorCode(),
            };

            [DelayPluginModuleInitializer]
            public static void Init()
            {
                CreateIfNotExists();
            }

            public static void CreateIfNotExists()
            {
                if (!File.Exists(TEMPLATE_FILE_PATH))
                {
                    try
                    {
                        if (!Directory.Exists(Main.BaseDirectory)) Directory.CreateDirectory(Main.BaseDirectory);
                        if (File.Exists(@"./template.txt"))
                        {
                            File.Move(@"./template.txt", TEMPLATE_FILE_PATH);
                        }
                        else
                        {
                            Logger.Info("Among Us.exeと同じフォルダにtemplate.txtが見つかりませんでした。新規作成します。", "TemplateManager");
                            File.WriteAllText(TEMPLATE_FILE_PATH, "test:This is template text.\\nLine breaks are also possible.\ntest:これは定型文です。\\n改行も可能です。");
                        }
                    }
                    catch (Exception ex)
                    {
                        Logger.Exception(ex, "TemplateManager");
                    }
                }
            }

            private static readonly System.Collections.Generic.Dictionary<string, string[]> TemplateCache = new(StringComparer.OrdinalIgnoreCase);
            private static readonly System.Collections.Generic.HashSet<string> TemplateTags = new(StringComparer.OrdinalIgnoreCase);
            private static DateTime templateCacheWriteTimeUtc = DateTime.MinValue;

            private static string[] ReadTemplateLines(string tagKey)
            {
                CreateIfNotExists();
                var writeTimeUtc = File.GetLastWriteTimeUtc(TEMPLATE_FILE_PATH);
                if (templateCacheWriteTimeUtc != writeTimeUtc)
                {
                    TemplateCache.Clear();
                    TemplateTags.Clear();
                    using StreamReader sr = new(TEMPLATE_FILE_PATH, Encoding.GetEncoding("UTF-8"));
                    string line;
                    while ((line = sr.ReadLine()) != null)
                    {
                        var sepIndex = line.IndexOf(':');
                        if (sepIndex > 0 && sepIndex + 1 < line.Length)
                        {
                            var key = line.Substring(0, sepIndex);
                            TemplateTags.Add(key);
                            var value = line.Substring(sepIndex + 1).Replace("\\n", "\n");
                            if (!TemplateCache.TryGetValue(key, out var list))
                            {
                                list = new[] { value };
                            }
                            else
                            {
                                var next = new string[list.Length + 1];
                                Array.Copy(list, next, list.Length);
                                next[list.Length] = value;
                                list = next;
                            }
                            TemplateCache[key] = list;
                        }
                    }
                    templateCacheWriteTimeUtc = writeTimeUtc;
                }

                return TemplateCache.TryGetValue(tagKey, out var cached) ? cached : Array.Empty<string>();
            }

            public static void SendTemplate(string str = "", byte playerId = 0xff, bool noErr = false)
            {
                if (str == "rule")
                {
                    var presetValue = PresetOptionItem.Preset.CurrentValue + 1;
                    str = $"preset{presetValue}rule";
                }

                var sendList = ReadTemplateLines(str);
                if (sendList.Length == 0 && !noErr)
                {
                    var tags = TemplateTags.Join(delimiter: ", ");
                    if (playerId == 0xff)
                        Utils.SendMessage(string.Format(GetString("Message.TemplateNotFoundHost"), str, tags), PlayerControl.LocalPlayer.PlayerId);
                    else Utils.SendMessage(string.Format(GetString("Message.TemplateNotFoundClient"), str), playerId);
                }
                else for (int i = 0; i < sendList.Length; i++) Utils.SendMessage(ApplyReplaceDictionary(sendList[i]), playerId, str == "welcome" ? $"<{Main.ModColor}>【This Room Use \"Town Of Host-Fun\"】" : "");
            }
            public static string GetTemplate(string str = "")
            {
                var sendList = ReadTemplateLines(str);
                if (sendList.Length == 0)
                {
                    return "";
                }
                else
                {
                    var sb = new StringBuilder();
                    for (int i = 0; i < sendList.Length; i++)
                    {
                        sb.Append(ApplyReplaceDictionary(sendList[i]));
                    }
                    return sb.ToString();
                }
            }

            private static string ApplyReplaceDictionary(string text)
            {
                if (string.IsNullOrEmpty(text) || !text.Contains("{{")) return text;

                foreach (var kvp in _replaceDictionary)
                {
                    var token = "{{" + kvp.Key + "}}";
                    if (text.Contains(token, StringComparison.OrdinalIgnoreCase))
                    {
                        text = text.Replace(token, kvp.Value.Invoke() ?? "", StringComparison.OrdinalIgnoreCase);
                    }
                }
                return text;
            }
        }

    }
}