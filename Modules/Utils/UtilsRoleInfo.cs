using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using AmongUs.GameOptions;
using TownOfHost.Roles.AddOns.Common;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Impostor;
using UnityEngine;
using static TownOfHost.ChatCommands;
using static TownOfHost.Translator;
using static TownOfHost.Utils;
using static TownOfHost.UtilsRoleText;
using static TownOfHost.UtilsShowOption;

namespace TownOfHost
{
    class UtilsRoleInfo
    {
        public static bool isRoleCommandInitialized = false;
        [Attributes.DelayPluginModuleInitializer]
        public static void Load()
        {
            // 一時的な失敗(型ロードの遅延等)に備え、最大3回まで再構築を試みる
            for (var attempt = 1; attempt <= 3; attempt++)
            {
                try
                {
                    BuildRoleCommands();
                    break;
                }
                catch (Exception ex)
                {
                    Logger.Warn($"{ex.Data}:{ex.Message} | 失敗{attempt}回目(あと{3 - attempt}回で中断します)", "UtilsRoleInfo_Load");
                    if (attempt == 3) Logger.Error($"処理を中断しました", "UtilsRoleInfo_Load");
                }
            }
            isRoleCommandInitialized = true;
        }

        /// <summary>
        /// roleCommandsを一括構築する。<br/>
        /// 成功するまでroleCommandsへ代入しない(例外時に部分構築の辞書が残るのを防ぐ)。<br/>
        /// かつてLoad用/GetRolesInfo用の2重実装で内容が不一致だったため統合した。
        /// </summary>
        private static void BuildRoleCommands()
        {
#pragma warning disable IDE0028  // Dictionary初期化の簡素化をしない
            var addons = IAddon.GetAllAddons();
            var commands = new Dictionary<CustomRoles, string>();

            // GM
            commands.Add(CustomRoles.GM, "gm");

            // Impostor役職
            commands.Add((CustomRoles)(-1), $"【=== {GetString("Impostor")} ===】");  // 区切り用
            commands.Add(CustomRoles.Shapeshifter, "She");
            //commands.Add(CustomRoles.Phantom, "Pha");//アプデ対応用 仮
            commands.Add(CustomRoles.Viper, "vi");
            ConcatCommands(commands, CustomRoleTypes.Impostor);

            // Madmate役職
            commands.Add((CustomRoles)(-2), $"【=== {GetString("Madmate")} ===】");  // 区切り用
            ConcatCommands(commands, CustomRoleTypes.Madmate);
            commands.Add(CustomRoles.SKMadmate, "sm");

            // Crewmate役職
            commands.Add((CustomRoles)(-3), $"【=== {GetString("Crewmate")} ===】");  // 区切り用
            commands.Add(CustomRoles.Engineer, "Eng");
            commands.Add(CustomRoles.Scientist, "Sci");
            commands.Add(CustomRoles.Tracker, "Trac");
            commands.Add(CustomRoles.Noisemaker, "Nem");//アプデ対応用 仮
            commands.Add(CustomRoles.Detective, "Det");
            commands.Add(CustomRoles.Judge, "ju");

            ConcatCommands(commands, CustomRoleTypes.Crewmate);

            // Neutral役職
            commands.Add((CustomRoles)(-4), $"【=== {GetString("Neutral")} ===】");  // 区切り用
            ConcatCommands(commands, CustomRoleTypes.Neutral);
            // 属性
            commands.Add((CustomRoles)(-5), $"【=== {GetString("Addons")} ===】");  // 区切り用
                                                                                   //ラスト
            commands.Add(CustomRoles.Workhorse, "wh");
            commands.Add(CustomRoles.LastNeutral, "ln");
            commands.Add(CustomRoles.LastImpostor, "li");
            commands.Add(CustomRoles.OneWolf, "Ow");
            //バフ
            //commands.Add(CustomRoles.AntiTeleporter, "At");
            foreach (var addon in addons)
            {
                if (addon.Role.IsBuffAddon())
                    commands.Add(addon.Role, addon.Command);
            }

            //デバフ
            //第三
            commands.Add(CustomRoles.Lovers, "lo");
            commands.Add(CustomRoles.OneLove, "ol");
            commands.Add(CustomRoles.MadonnaLovers, "Ml");
            commands.Add(CustomRoles.Amanojaku, "Ama");

            // Tohf
            commands.Add(CustomRoles.AkujoHonmei, "Ahm");
            commands.Add(CustomRoles.AkujoKeep, "Akp");
            commands.Add(CustomRoles.BlindGhost, "Blg");

            foreach (var addon in addons)
            {
                if (addon.Role.IsDebuffAddon())
                    commands.Add(addon.Role, addon.Command);
            }

            commands.Add((CustomRoles)(-7), $"== {GetString("GhostRole")} ==");  // 区切り用
                                                                                 //幽霊
            commands.Add(CustomRoles.Ghostbuttoner, "Bbu");
            commands.Add(CustomRoles.GhostNoiseSender, "NiS");
            commands.Add(CustomRoles.GhostReseter, "Res");
            commands.Add(CustomRoles.GhostRumour, "Rum");
            commands.Add(CustomRoles.GuardianAngel, "Gan");
            commands.Add(CustomRoles.DemonicCrusher, "DCr");
            commands.Add(CustomRoles.DemonicSupporter, "DSu");
            commands.Add(CustomRoles.DemonicTracker, "DTr");
            commands.Add(CustomRoles.DemonicVenter, "Dve");
            commands.Add(CustomRoles.AsistingAngel, "AsA");
            commands.Add(CustomRoles.SpiritGuide, "SpG");

            // HAS
            commands.Add((CustomRoles)(-6), $"== {GetString("HideAndSeek")} ==");  // 区切り用
            commands.Add(CustomRoles.HASFox, "hfo");
            commands.Add(CustomRoles.HASTroll, "htr");
            LastL = "N";
#pragma warning restore IDE0028
            roleCommands = commands;
        }

        public static string LastL = "N";
        public static void GetRolesInfo(string role, byte player = 255)
        {

            if ((Options.HideGameSettings.GetBool() || (Options.HideSettingsDuringGame.GetBool() && GameStates.IsInGame)) && player != byte.MaxValue)
            {
                SendMessage(GetString("Message.HideGameSettings"), player);
                return;
            }
            // 初回のみ処理(起動時のLoadが失敗していた場合のみここに到達する)
            if (roleCommands == null)
            {
                BuildRoleCommands();
            }

            var msg = "";
            var rolemsg = $"{GetString("Command.h_args")}";
            if (Main.DebugVersion is false)//デバッグバージョンなら役職一覧表示させへん。
            {
                switch (role)
                {
                    case "i":
                    case "I":
                    case "imp":
                    case "インポスター":
                    case "impostor":
                    case "impostors":
                    case "インポス":
                        rolemsg = $"{GetString("h_r_impostor").Color(Palette.ImpostorRed)}</u><size=50%>";
                        foreach (var im in roleCommands.Where(r => r.Key.IsImpostor()))
                        {
                            if (!Event.CheckRole(im.Key)) continue;
                            rolemsg += $"\n{GetString($"{im.Key}")}({im.Value})";
                        }
                        if (player == byte.MaxValue) player = 0;
                        SendMessage(rolemsg, player);
                        return;
                    case "c":
                    case "C":
                    case "crew":
                    case "crewmate":
                    case "クルー":
                    case "クルーメイト":
                        rolemsg = $"{GetString("h_r_crew").Color(Color.blue)}</u><size=50%>";
                        foreach (var im in roleCommands.Where(r => r.Key.IsCrewmate()))
                        {
                            if (!Event.CheckRole(im.Key)) continue;
                            rolemsg += $"\n{GetString($"{im.Key}")}({im.Value})";
                        }
                        if (player == byte.MaxValue) player = 0;
                        SendMessage(rolemsg, player);
                        return;
                    case "n":
                    case "N":
                    case "Neu":
                    case "Neutral":
                    case "第三":
                    case "第三陣営":
                    case "ニュートラル":
                        rolemsg = $"{GetString("h_r_Neutral").Color(Palette.DisabledGrey)}</u><size=50%>";
                        foreach (var im in roleCommands.Where(r => r.Key.IsNeutral()))
                        {
                            if (!Event.CheckRole(im.Key)) continue;
                            rolemsg += $"\n{GetString($"{im.Key}")}({im.Value})";
                        }
                        if (player == byte.MaxValue) player = 0;
                        SendMessage(rolemsg, player);
                        return;
                    case "m":
                    case "Mad":
                    case "マッド":
                    case "狂人":
                    case "M":
                        rolemsg = $"{GetString("h_r_MadMate").Color(ModColors.MadMateOrenge)}</u><size=50%>";
                        foreach (var im in roleCommands.Where(r => r.Key.IsMadmate()))
                        {
                            if (!Event.CheckRole(im.Key)) continue;
                            rolemsg += $"\n{GetString($"{im.Key}")}({im.Value})";
                        }
                        if (player == byte.MaxValue) player = 0;
                        SendMessage(rolemsg, player);
                        return;
                    case "a":
                    case "A":
                    case "Addon":
                    case "アドオン":
                    case "属性":
                    case "モディフィア":
                    case "重複役職":
                        rolemsg = $"{GetString("h_r_Addon").Color(ModColors.AddonsColor)}</u><size=50%>";
                        foreach (var im in roleCommands.Where(r => r.Key.IsAddOn() || r.Key is CustomRoles.Amanojaku))
                        {
                            if (!Event.CheckRole(im.Key)) continue;
                            rolemsg += $"\n{GetString($"{im.Key}")}({im.Value})";
                        }
                        if (player == byte.MaxValue) player = 0;
                        SendMessage(rolemsg, player);
                        return;
                    case "g":
                    case "G":
                    case "Ghost":
                    case "幽霊":
                    case "幽霊役職":
                        rolemsg = $"{GetString("h_r_GhostRole").Color(ModColors.GhostRoleColor)}</u><size=50%>";
                        foreach (var im in roleCommands.Where(r => r.Key.IsGhostRole()))
                        {
                            if (!Event.CheckRole(im.Key)) continue;
                            rolemsg += $"\n{GetString($"{im.Key}")}({im.Value})";
                        }
                        if (player == byte.MaxValue) player = 0;
                        SendMessage(rolemsg, player);
                        return;
                }
            }

            foreach (var roledata in roleCommands)
            {
                var roleName = roledata.Key.ToString();
                var roleShort = roledata.Value;

                if (string.Compare(role, roleName, true) == 0 || string.Compare(role, roleShort, true) == 0)
                {
                    if (!Event.CheckRole(roledata.Key)) goto infosend;
                    var roleInfo = roledata.Key.GetRoleInfo();
                    if (roleInfo != null && roleInfo.Description != null)
                    {
                        SendMessage(roleInfo.Description.FullFormatHelp, sendTo: player, checkl: true);
                        var addhaverole = roleInfo.AddHaveRole?.Invoke();
                        if (addhaverole is not null and not CustomRoles.NotAssigned)
                        {
                            var addroleInfo = addhaverole.Value.GetRoleInfo();
                            if (addroleInfo != null && addroleInfo.Description != null)
                                SendMessage(addroleInfo.Description.FullFormatHelp, player, ColorString(GetRoleColor(roledata.Key), GetString("AddRoleInfoTitle")), checkl: true);
                        }
                    }
                    // RoleInfoがない役職は従来の処理
                    else
                    {
                        if (IAddon.IsAddon(roledata.Key) || roledata.Key.IsAddOn() || roledata.Key.IsLovers() || roledata.Key == CustomRoles.Amanojaku || roledata.Key.IsGhostRole()) SendMessage(GetAddonsHelp(roledata.Key), sendTo: player);
                        else SendMessage(ColorString(GetRoleColor(roledata.Key), "<b><line-height=2.0pic><size=150%>" + GetString(roleName) + "\n<line-height=1.8pic><size=90%>" + GetString($"{roleName}Info")) + "\n<line-height=1.3pic></b><size=60%>\n" + GetString($"{roleName}InfoLong"), sendTo: player);
                    }
                    return;
                }
            }

            if (GetRoleByInputName(role, out var hr, true))
            {
                if (hr is CustomRoles.Crewmate or CustomRoles.Impostor) SendMessage(msg, player);
                var roleInfo = hr.GetRoleInfo();
                if (roleInfo != null && roleInfo.Description != null)
                {
                    SendMessage(roleInfo.Description.FullFormatHelp, sendTo: player, checkl: true);
                    var addhaverole = roleInfo.AddHaveRole?.Invoke();
                    if (addhaverole is not null and not CustomRoles.NotAssigned)
                    {
                        var addroleInfo = addhaverole.Value.GetRoleInfo();
                        if (addroleInfo != null && addroleInfo.Description != null)
                            SendMessage(addroleInfo.Description.FullFormatHelp, player, ColorString(GetRoleColor(hr), GetString("AddRoleInfoTitle")), checkl: true);
                    }
                }
                // RoleInfoがない役職は従来の処理
                else
                {
                    if (hr.IsAddOn() || hr.IsLovers() || hr == CustomRoles.Amanojaku || hr.IsGhostRole()) SendMessage(GetAddonsHelp(hr), sendTo: player);
                    else SendMessage(ColorString(GetRoleColor(hr), "<b><line-height=2.0pic><size=150%>" + GetString($"{hr}") + "\n<line-height=1.8pic><size=90%>" + GetString($"{hr}Info")) + "\n<line-height=1.3pic></b><size=60%>\n" + GetString($"{hr}InfoLong"), sendTo: player);
                }

                if (hr is CustomRoles.SurviveKillerNormal)
                {
                    _ = new LateTask(() => SendMessage(SurviveKillerNormal.GetSlot(), player, "Slot".GetString()), 0.4f, $"Send Slot Msg_{hr}");
                }

                if (hr.GetRoleInfo()?.SplitSettings == true)
                {
                    _ = new LateTask(() =>
                    {
                        Options.CustomRoleSpawnChances.TryGetValue(hr, out var op);
                        var sb = new System.Text.StringBuilder();
                        ShowChildrenSettings(op, ref sb);
                        SendMessage("<size=50%>" + sb.ToString() + "</size>", player, "Settings".GetString());
                    }, 0.8f, $"Send Settings Msg_{hr}");
                }

                var logname = "No_Name";
                _ = new LateTask(() =>
                {
                    switch (hr)
                    {
                        case CustomRoles.Parasite:
                            logname = "HijackImpostor";
                            SendMessage(CustomRoles.HijackImpostor.GetRoleInfo().Description.FullFormatHelp, sendTo: player);
                            break;

                        case CustomRoles.HijackImpostor:
                            logname = "Parasite";
                            SendMessage(CustomRoles.Parasite.GetRoleInfo().Description.FullFormatHelp, sendTo: player);
                            break;

                        case CustomRoles.Angel:
                            logname = "Angel";
                            SendMessage(CustomRoles.FallenAngel.GetRoleInfo().Description.FullFormatHelp, sendTo: player);
                            SendMessage(CustomRoles.Wretch.GetRoleInfo().Description.FullFormatHelp, sendTo: player);
                            SendMessage(CustomRoles.Archangel.GetRoleInfo().Description.FullFormatHelp, sendTo: player);
                            break;

                        case CustomRoles.FallenAngel:
                            logname = "FallenAngel";
                            SendMessage(CustomRoles.Angel.GetRoleInfo().Description.FullFormatHelp, sendTo: player);
                            SendMessage(CustomRoles.Wretch.GetRoleInfo().Description.FullFormatHelp, sendTo: player);
                            SendMessage(CustomRoles.Archangel.GetRoleInfo().Description.FullFormatHelp, sendTo: player);
                            break;

                        case CustomRoles.Wretch:
                            logname = "Wretch";
                            SendMessage(CustomRoles.Angel.GetRoleInfo().Description.FullFormatHelp, sendTo: player);
                            SendMessage(CustomRoles.FallenAngel.GetRoleInfo().Description.FullFormatHelp, sendTo: player);
                            SendMessage(CustomRoles.Archangel.GetRoleInfo().Description.FullFormatHelp, sendTo: player);
                            break;

                        case CustomRoles.Archangel:
                            logname = "Archangel";
                            SendMessage(CustomRoles.Angel.GetRoleInfo().Description.FullFormatHelp, sendTo: player);
                            SendMessage(CustomRoles.FallenAngel.GetRoleInfo().Description.FullFormatHelp, sendTo: player);
                            SendMessage(CustomRoles.Wretch.GetRoleInfo().Description.FullFormatHelp, sendTo: player);
                            break;
                    }
                }, 1.2f, $"Send {logname} Desc");

                return;
            }
            goto infosend;

        infosend:
            msg += rolemsg;
            if (player == byte.MaxValue) player = 0;
            SendMessage(msg, player);
        }
        /// <summary>
        /// 複数登録するor特別な奴以外はしなくてよい。
        /// </summary>
        private static string FixRoleNameInput(string text)
        {
            return text.RemoveHtmlTags() switch
            {
                "GM" or "gm" or "ゲームマスター" => GetString("GM"),

                //インポスター
                "ボマー" or "爆弾魔" => GetString("Bomber"),
                "大狼" or "たいろう" or "大老" => GetString("Tairou"),
                "吸血鬼" or "ヴァンパイア" => GetString("Vampire"),
                "魔女" or "ウィッチ" => GetString("Witch"),
                "プロボウラー" or "プロボーラー" => GetString("ProBowler"),
                "一途な狼" or "一途" or "いちず" => GetString("EarnestWolf"),
                "ヴァイパー" or "バイパー" => GetString("Viper"),

                //マッドメイト
                "サイドキックマッドメイト" => GetString("SKMadmate"),

                //クルーメイト
                "ぽんこつ占い師" or "ポンコツ占い師" => GetString("PonkotuTeller"),
                "エンジニア" => GetString("Engineer"),
                "科学者" => GetString("Scientist"),
                "トラッカー" => GetString("Tracker"),
                "ノイズメーカー" => GetString("Noisemaker"),
                "裁判官" or "ジャッジ" => GetString("Judge"),
                "巫女" or "みこ" or "ふじょ" => GetString("ShrineMaiden"),
                "クルー" or "クルーメイト" => GetString("Crewmate"),
                "狼少年" or "オオカミ少年" or "おおかみ少年" => GetString("WolfBoy"),
                "ギャスプ" or "ギャプス" or "ギャスフ" => GetString("Gasp"),//これを許していいのか。

                //第3陣営
                "ラバーズ" or "リア充" or "恋人" => GetString("Lovers"),
                "片思い" or "片想い" => GetString("OneLove"),
                "シュレディンガーの猫" or "シュレ猫" => GetString("SchrodingerCat"),
                "ジャッカルドール" => GetString("Jackaldoll"),
                "きつね" or "ようこ" or "妖狐" => GetString("Fox"),
                "ヴァルチャー" or "バルチャー" => GetString("Vulture"),

                "ドライバーとブレイド" or "ドラブレ" => GetString("Driver"),
                "アサシンとマーリン" or "アサマリ" or "朝真理" or "麻真理" or "あさまり" => GetString("Assassin"),
                "愚か者と鵺" => GetString("Fool"),
                "" => GetString("Driver"),

                "織姫と彦星" => GetString("Vega"),
                // tohf!!
                "くらげ" or "海月" or "ゼリーフィッシュ" or "kurage" or "krg" => GetString("Jellyfish"),
                "霊媒" => GetString("SpiritualMedium"),
                "マッド霊媒師" or "マッド霊媒" or "狂った霊媒師" or "狂った霊媒" => GetString("MadMedium"),
                "低キング" or "卵かけご飯" => GetString("Taking"),
                "トイレ" => GetString("AddonToilet"),
                "ウェークリング" or "ウォークリング" or "雑魚" => GetString("Weakling"),
                "ディ銀具" => GetString("Digging"),
                "ファイラー" or "ふぉいらー" or "フォイラー" or "ふぁいらー" or "ふぇいらー" or "飛蘭" or "飛蘭ー" or "Fail" => GetString("Failure"),
                "ゴーストアロンが-" or "ゴーストアロンがー" or "ゴーストドラッカー" or "ゴーストドラッガー" => GetString("GhostDragger"),
                "ノンカウント" or "飲んカウント" or "ノンカ" or "ノンカウ" => GetString("NonCounting"),
                "ノンレポ" => GetString("NonReport"),
                "りんご売りの老婆" or "老婆" or "リンゴ売りの老婆" or "林五売りの老婆" or "林吾売りの老婆" => GetString("AppleGranny"),
                "例刻な狼" or "例刻" or "零国な狼" or "零国" or "零石な狼" or "零石" or "冷酷" => GetString("RuthlessWolf"),
                "イビレポ" => GetString("EvilReporter"),
                "ワカホリ" or "若堀" => GetString("Workaholic"),
                "ミーしぇり" or "ミーシェリ" => GetString("MeetingSheriff"),
                "ミーレポ" => GetString("MeetingReporter"),
                "パパラッチ" => GetString("Paparazzi"),
                "マッドマニピュ" => GetString("MadManipulator"),
                "イビルマニピュ" or "マニピュ" => GetString("EvilManipulator"),
                "レスポンサー" => GetString("Responder"),
                "タイムキーパー" or "タイムキープ" => GetString("TimeKeeping"),
                "Reverse" or "リバース" => GetString("NotAssigned"),
                "Ventoman" or "Ventman" or "ベントマン" => GetString("NotAssigned"),
                "ナイスエイリアン" => GetString("AllArounder"),
                "マッド占い師" => GetString("MadTeller"),
                "マッドまるたー" or "マッド丸太" or "丸太" or "マッド殉教" or "マッド殉教者" => GetString("MadMartyr"),
                "マルター" or "まるたー" or "イビルマルター" or "イビル丸太" or "殉教" => GetString("Martyr"),
                "フレキ" or "フレキラ" => GetString("FlameKiller"),
                "鹿" => GetString("Seeker"),
                "サバキ" or "サバキラ" or "サバイバーキラー" or "サバイブ" => GetString("SurviveKillerNormal"),
                "お化け" or "オバケ" or "悪戯好きのお化け" or "イタズラ好きのお化け" or "イタズラ好きのオバケ" or "悪戯" or "イタズラ" => GetString("MischievousGhost"),
                "Fin" => GetString("Finale"),
                "救世主" => GetString("Savior"),
                "ベンコネ" => GetString("VentConnecter"),
                "ゴボウ" or "ごぼう" or "牛蒡" or "御坊" => GetString("Ghostbuttoner"),
                "寄生" or "寄生虫" or "パラサイト" or "パラサイダー" or "サイダー" or "最多" or "最多ー" or "サイター" or "パラ最多ー" => GetString("Parasite"),
                "ハイジャックインポ" => GetString("HijackImpostor"),
                "救済" => GetString("Savior"),
                "ノヴォ" or "ノッヴォ" or "ノボ" or "ノッボ" => GetString("Notvoter"),
                "運転手" or "運転" or "しょーふぁー" => GetString("Chauffeur"),
                "ベトレイヤル" or "べトレイやる" or "べとれいやる" => GetString("BetrayalAddon"),

                _ => text,
            };
        }
        public static bool GetRoleByInputName(string input, out CustomRoles output, bool includeVanilla = false)
        {
            output = new();
            input = RegexHelper.GetRegex(@"[0-9]+").Replace(input, string.Empty);
            input = RegexHelper.GetRegex(@"\s").Replace(input, string.Empty);
            input = RegexHelper.GetRegex(@"[\x01-\x1F,\x7F]").Replace(input, string.Empty);
            input = input.ToLower().Trim().Replace("是", string.Empty);
            if (input == "" || input == string.Empty) return false;
            input = FixRoleNameInput(input).ToLower();
            foreach (CustomRoles role in EnumHelper.GetAllValues<CustomRoles>())
            {
                if (!includeVanilla && role.IsVanilla() && role is not CustomRoles.GuardianAngel and not CustomRoles.SpiritGuide) continue;
                if (input == GuessManager.ChangeNormal2Vanilla(role))
                {
                    output = role;
                    return true;
                }
            }
            return false;
        }
        private static void ConcatCommands(Dictionary<CustomRoles, string> commands, CustomRoleTypes roleType)
        {
            var roles = CustomRoleManager.AllRolesInfo.Values.Where(role => role.CustomRoleType == roleType);
            foreach (var role in roles)
            {
                if (role.ChatCommand is null) continue;
                commands[role.RoleName] = role.ChatCommand;
            }
        }
        public static void SetRoleLists()
        {
            //役職選定後に処理する奴。
            foreach (var pc in PlayerCatch.AllPlayerControls)
            {
                var role = pc.GetCustomRole();
                var roletype = role.GetCustomRoleTypes();
                var OneLovespace = pc.Is(CustomRoles.OneLove) ? ColorString(GetRoleColor(CustomRoles.OneLove), GetString("OneLove") + " ") : "";
                var color = Palette.CrewmateBlue;
                var roleClass = CustomRoleManager.GetByPlayerId(pc.PlayerId);
                switch (roletype)
                {
                    case CustomRoleTypes.Impostor or CustomRoleTypes.Madmate:
                        color = Palette.ImpostorRed;
                        break;
                    case CustomRoleTypes.Neutral:
                        color = GetRoleColor(role);
                        break;
                }
                UtilsGameLog.LastLog[pc.PlayerId] = "<b>" + ColorString(Main.PlayerColors[pc.PlayerId], Main.AllPlayerNames[pc.PlayerId] + "</b>");
                UtilsGameLog.LastLogRole[pc.PlayerId] = $"<b>{OneLovespace}" + ColorString(GetRoleColor(role), GetString($"{role}")) + "</b>";
                PlayerCatch.AllPlayerFirstTypes.Add(pc.PlayerId, roletype);

                //Addons
                var state = pc.GetPlayerState();
                if (pc.Is(CustomRoles.Guarding))
                {
                    var guardPower = Guarding.GuardPower.GetInt();
                    if (state.HaveGuard.TryGetValue(guardPower, out var current))
                        state.HaveGuard[guardPower] = current + Guarding.HaveGuard;
                    else
                        state.HaveGuard[guardPower] = Guarding.HaveGuard;
                }
                //RoleAddons
                if (RoleAddAddons.GetRoleAddon(role, out var data, pc, subrole: [CustomRoles.Guarding]))
                {
                    if (data.GiveGuarding.GetBool())
                {
                    var guardPower = data.GuardPower.GetInt();
                    if (state.HaveGuard.TryGetValue(guardPower, out var current))
                        state.HaveGuard[guardPower] = current + data.Guard.GetInt();
                    else
                        state.HaveGuard[guardPower] = data.Guard.GetInt();
                }
                }
                if (!Main.AllPlayerKillCooldown.ContainsKey(pc.PlayerId))
                    Main.AllPlayerKillCooldown.Add(pc.PlayerId, Options.DefaultKillCooldown);

                var rolebasetype = pc.GetCustomRole().GetRoleInfo()?.BaseRoleType.Invoke() ?? RoleTypes.GuardianAngel;
                if (rolebasetype is RoleTypes.GuardianAngel)
                {
                    rolebasetype = pc.Data.Role.Role;
                }
                state.NowRoleType = rolebasetype;
            }

            if (Lovers.OneLovePlayer.BelovedId != byte.MaxValue && GameModeManager.IsStandardClass())
            {
                UtilsGameLog.LastLogRole[Lovers.OneLovePlayer.BelovedId] += ColorString(GetRoleColor(CustomRoles.OneLove), "♡");
                if (Lovers.OneLovePlayer.doublelove) UtilsGameLog.LastLogRole[Lovers.OneLovePlayer.OneLove] += ColorString(GetRoleColor(CustomRoles.OneLove), "♡");
            }
        }
    }
}