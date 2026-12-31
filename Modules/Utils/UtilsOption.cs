using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Reflection;
using System.Text;
using AmongUs.GameOptions;
using TownOfHost.Modules;
using TownOfHost.Roles;
using TownOfHost.Roles.AddOns.Common;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Impostor;
using TownOfHost.Roles.Neutral;
using UnityEngine;
using static TownOfHost.Translator;
using static TownOfHost.Utils;
using static TownOfHost.UtilsRoleText;

namespace TownOfHost
{
    #region  ShowOption
    public static class UtilsShowOption
    {

        public static void ShowActiveSettingsHelp(byte PlayerId = byte.MaxValue)
        {
            if ((Options.HideGameSettings.GetBool() || (Options.HideSettingsDuringGame.GetBool() && GameStates.IsInGame)) && PlayerId != byte.MaxValue)
            {
                SendMessage(GetString("Message.HideGameSettings"), PlayerId);
                return;
            }
            SendMessage(GetString("CurrentActiveSettingsHelp") + ":", PlayerId);
            if (Options.CurrentGameMode == CustomGameMode.HideAndSeek)
            {
                SendMessage(GetString("HideAndSeekInfo"), PlayerId);
                if (CustomRoles.HASFox.IsEnable()) { SendMessage(GetRoleName(CustomRoles.HASFox) + GetString("HASFoxInfoLong"), PlayerId); }
                if (CustomRoles.HASTroll.IsEnable()) { SendMessage(GetRoleName(CustomRoles.HASTroll) + GetString("HASTrollInfoLong"), PlayerId); }
            }
            else
            {
                if (Options.DisableDevices.GetBool()) { SendMessage(GetString("DisableDevicesInfo"), PlayerId); }
                if (Options.SyncButtonMode.GetBool()) { SendMessage(GetString("SyncButtonModeInfo"), PlayerId); }
                if (Options.SabotageActivetimerControl.GetBool()) { SendMessage(GetString("SabotageActivetimerControlInfo"), PlayerId); }
                if (Options.RandomMapsMode.GetBool()) { SendMessage(GetString("RandomMapsModeInfo"), PlayerId); }
                if (Options.InsiderMode.GetBool()) { SendMessage(GetString("InsiderModeInfo"), PlayerId); }
                if (Options.CurrentGameMode is CustomGameMode.SuddenDeath) { SendMessage(GetString("SuddenDeathInfo"), PlayerId); }
                if (Options.IsStandardHAS) { SendMessage(GetString("StandardHASInfo"), PlayerId); }
                if (Options.EnableGM.GetBool()) { SendMessage(GetRoleName(CustomRoles.GM) + GetString("GMInfoLong"), PlayerId); }
                foreach (var role in CustomRolesHelper.AllStandardRoles)
                {
                    if (role.IsEnable())
                    {
                        if (role.GetRoleInfo()?.Description is { } description)
                        {
                            SendMessage(description.FullFormatHelp, PlayerId, checkl: true);

                            var addhaverole = role.GetRoleInfo()?.AddHaveRole?.Invoke();
                            if (addhaverole is not null and not CustomRoles.NotAssigned)
                            {
                                if (addhaverole.Value.IsEnable()) continue;
                                var addroleInfo = addhaverole.Value.GetRoleInfo();
                                if (addroleInfo != null && addroleInfo.Description != null)
                                    SendMessage(addroleInfo.Description.FullFormatHelp, PlayerId, ColorString(GetRoleColor(role), GetString("AddRoleInfoTitle")), checkl: true);
                            }
                        }
                        // RoleInfoがない役職は従来処理
                        else
                        {
                            SendMessage(GetRoleName(role) + "\n\n" + GetString(Enum.GetName(typeof(CustomRoles), role) + "InfoLong"), PlayerId, checkl: true);
                        }
                    }
                }
                foreach (var role in CustomRolesHelper.AllAddOns)
                    if (role.IsEnable())
                    {
                        SendMessage(GetAddonsHelp(role), PlayerId, checkl: true);
                    }
            }
            if (Options.NoGameEnd.GetBool()) { SendMessage(GetString("NoGameEndInfo"), PlayerId); }
        }
        public static void ShowActiveSettings(byte PlayerId = byte.MaxValue)
        {
            var mapId = Main.NormalOptions.MapId;
            if ((Options.HideGameSettings.GetBool() || (Options.HideSettingsDuringGame.GetBool() && GameStates.IsInGame)) && PlayerId != byte.MaxValue)
            {
                SendMessage(GetString("Message.HideGameSettings"), PlayerId);
                return;
            }
            var sb = new StringBuilder();

            switch (Options.CurrentGameMode)
            {
                case CustomGameMode.TaskBattle:
                    sb.Append($"<size=30%>{GetString("TaskBattleInfo")}</size>\n");
                    break;
                case CustomGameMode.HideAndSeek:
                    sb.Append($"<size=30%>{GetString("HideAndSeekInfo")}</size>\n");
                    break;
                case CustomGameMode.SuddenDeath:
                    sb.Append($"<size=30%>{GetString("SuddenDeathInfo")}</size>\n");
                    break;
                case CustomGameMode.StandardHAS:
                    sb.Append($"<size=30%>{GetString("StandardHASInfo")}</size>\n");
                    break;
            }

            sb.AppendFormat("<line-height={0}>", "75%");

            if (Options.CurrentGameMode == CustomGameMode.HideAndSeek)
            {
                sb.Append(GetString("Roles")).Append(':');
                if (CustomRoles.HASFox.IsEnable()) sb.AppendFormat("\n{0}:{1}", GetRoleName(CustomRoles.HASFox), CustomRoles.HASFox.GetCount());
                if (CustomRoles.HASTroll.IsEnable()) sb.AppendFormat("\n{0}:{1}", GetRoleName(CustomRoles.HASTroll), CustomRoles.HASTroll.GetCount());
                SendMessage(sb.ToString(), PlayerId);
                sb.Clear().Append(GetString("Settings")).Append(':');
                sb.Append(GetString("HideAndSeek"));
            }
            else
            {
                sb.Append("<size=100%>").Append(GetString("Settings")).Append('\n').Append("</size>");
                sb.AppendFormat("<size={0}>", ActiveSettingsSize);

                var nowcount = GetRoleTypesCountInt();

                sb.AppendFormat("\n【{0}: {1}】", RoleAssignManager.OptionAssignMode.GetName(true), RoleAssignManager.OptionAssignMode.GetString());

                var (impcheck, impmax, impmin) = RoleAssignManager.CheckRoleTypeCount(CustomRoleTypes.Impostor);
                var (madcheck, madmax, madmin) = RoleAssignManager.CheckRoleTypeCount(CustomRoleTypes.Madmate);
                var (crewcheck, crewmax, crewmin) = RoleAssignManager.CheckRoleTypeCount(CustomRoleTypes.Crewmate);
                var (neucheck, neumax, neumin) = RoleAssignManager.CheckRoleTypeCount(CustomRoleTypes.Neutral);
                if (nowcount.imp > 0) sb.Append(ColorString(Palette.ImpostorRed, "\n☆Impostors☆" + $"({nowcount.imp})" + (impcheck ? $"　[{impmin}～{impmax}]" : "") + "\n"));
                if (nowcount.mad > 0) sb.Append(ColorString(ModColors.MadMateOrenge, "\n☆MadMates☆" + $"({nowcount.mad})" + (madcheck ? $"　[{madmin}～{madmax}]" : "") + "\n"));
                if (nowcount.crew > 0) sb.Append(ColorString(Palette.Blue, "\n☆CrewMates☆" + $"({nowcount.crew})" + (crewcheck ? $"　[{crewmin}～{crewmax}]" : "") + "\n"));
                if (nowcount.neutral > 0) sb.Append(ColorString(ModColors.Gray, "\n☆Neutrals☆" + $"({nowcount.neutral})" + (neucheck ? $"　[{neumin}～{neumax}]" : "") + "\n"));
                if (nowcount.lovers > 0) sb.Append(ColorString(ModColors.Pink, "\n☆Lovers☆" + $"({nowcount.lovers})" + "\n"));
                if (nowcount.ghost > 0) sb.Append(ColorString(ModColors.GhostRoleColor, "\n☆GhostRole☆" + $"({nowcount.ghost})" + "\n"));
                if (nowcount.addon > 0) sb.Append(ColorString(ModColors.AddonsColor, "\n☆Add-Ons☆" + $"({nowcount.addon})" + "\n"));

                sb.Append("\n");
                if (Options.CustomRoleCounts.Where(x => x.Key.IsEnable()).Count() > 30)
                {
                    sb.Append(GetString("Warning.OverRole") + "\n");
                }
                else
                {
                    foreach (var roleop in Options.CustomRoleCounts)
                    {
                        var role = roleop.Key;
                        if (role is not CustomRoles.Jackaldoll || JackalDoll.GetSideKickCount() is 0)
                            if (!role.IsEnable()) continue;
                        if (role is CustomRoles.HASFox or CustomRoles.HASTroll) continue;

                        var mark = "";
                        if (role.IsCrewmate()) mark = "Ⓒ";
                        if (role.IsImpostor()) mark = "Ⓘ";
                        if (role.IsNeutral()) mark = "Ⓝ";
                        if (role.IsMadmate()) mark = "Ⓜ";
                        if (role.IsAddOn() || role is CustomRoles.Amanojaku or CustomRoles.Twins) mark = "Ⓐ";
                        if (role.IsGhostRole()) mark = "Ⓖ";
                        if (role.IsLovers()) mark = "Ⓛ";

                        sb.Append($"\n<{GetRoleColorCode(role, true)}>{mark}{UtilsRoleText.GetCombinationName(role, false)}</color>×{role.GetCount()}\n");
                        CheckPageChange(PlayerId, sb);
                        if (!(role is CustomRoles.Alien or CustomRoles.JackalAlien or CustomRoles.AllArounder)) ShowChildrenSettings(Options.CustomRoleSpawnChances[role], ref sb, 1);
                        CheckPageChange(PlayerId, sb);
                    }
                }
                //sb.Append("</line-hight><line-height=55%>");
                foreach (var opt in OptionItem.AllOptions.Where(x => x.GetBool() && x.Parent == null && x.Id >= 80000 && !x.IsHiddenOn(Options.CurrentGameMode) && x is not ObjectOptionitem))
                {
                    if (opt.Name is "RandomSpawn")
                    {
                        foreach (var randomOpt in opt.Children)
                        {
                            var Id = randomOpt.Id / 100;
                            //マップIDor6(カススポ)
                            if (Id % 10 != mapId && Id % 100 != 5 && Id % 10 != 9) continue;
                            //現在のマップのみ表示する
                            if (randomOpt.GetBool())
                            {
                                //Onの時は頭に改ページを入れる
                                CheckPageChange(PlayerId, sb, true);
                                sb.Append($"\n【{opt.GetName(false)}】");
                                sb.Append($"\n {randomOpt.GetName(true)}: {randomOpt.GetString().RemoveSN()}\n");

                                ShowChildrenSettings(randomOpt, ref sb, 1, getbool: true);
                            }
                            else
                            {
                                //オフならそのままで大丈夫
                                sb.Append($"\n☆{opt.GetName(false)}");
                                sb.Append($"\n {randomOpt.GetName(false)}: {randomOpt.GetString().RemoveSN()}\n");
                            }
                        }
                        CheckPageChange(PlayerId, sb);
                    }
                    else
                    {
                        var subsb = new StringBuilder();
                        ShowChildrenSettings(opt, ref subsb, 1, getbool: true);
                        if (subsb.ToString().RemoveHtmlTags() == "" && opt.Children.Count != 0) continue;
                        if (opt.Name is "RoleAssigningAlgorithm" or "LimitMeetingTime" or "LowerLimitVotingTime")
                            sb.Append($"\n▶{opt.GetName(true)}: {opt.GetString().RemoveSN()}\n");
                        else
                            if (opt.Name is "KillFlashDuration" or "DefaultShapeshiftCooldown" or "DefaultShapeshiftDuration" or "DefaultEngineerCooldown" or "DefaultEngineerInVentMaxTime")
                                sb.Append($"\n◇{opt.GetName(true)}: {opt.GetString().RemoveSN()}\n");
                            else
                                if (opt.Name is "KickModClient" or "KickPlayerFriendCodeNotExist" or "ApplyDenyNameList" or "ApplyBanList")
                                    sb.Append($"\n◆{opt.GetName(true)}\n");
                                else if (opt.Name is "TaskBattleSet" or "ONspecialMode" or "ExperimentalMode" or "MadmateOption" or "GhostRoleOptions"
                                        or "MapModification" or "TaskOption" or "Sabotage" or "RandomMapsMode" or "GhostOptions" or "MeetingAndVoteOpt" or "DevicesOption" or "ConvenientOptions")
                                    sb.Append($"\n■{opt.GetName(false)}\n");
                                else sb.Append($"\n・{opt.GetName(true)}\n");
                        ShowChildrenSettings(opt, ref sb, 1, getbool: true);
                        CheckPageChange(PlayerId, sb);
                    }
                }
            }
            SendMessage(sb.ToString(), PlayerId, checkl: true);
        }
        private static void CheckPageChange(byte PlayerId, StringBuilder sb, bool force = false, string title = "")
        {
            /*
            if (sb.ToString().RemoveHtmlTags() == "") return;
            //2Byte文字想定で600byt越えるならページを変える
            if (force || sb.Length > 600)
            {
                SendMessage(sb.ToString(), PlayerId, title);
                sb.Clear();
                sb.AppendFormat("<line-height=45%><size={0}>", ActiveSettingsSize);
            }*/
        }
        public static void ShowWinSetting(byte PlayerId = byte.MaxValue, bool IsMonochrome = false)
        {
            if ((Options.HideGameSettings.GetBool() || (Options.HideSettingsDuringGame.GetBool() && GameStates.IsInGame)) && PlayerId != byte.MaxValue)
            {
                SendMessage(GetString("Message.HideGameSettings"), PlayerId);
                return;
            }

            var sb = GetString("ShowwinSetting");
            Dictionary<CustomRoles, int> sort = new();
            foreach (var date in SoloWinOption.AllData)
            {
                if (date.Key.IsEnable() || date.Key is CustomRoles.Impostor or CustomRoles.Crewmate ||
                (date.Key is CustomRoles.MadonnaLovers && CustomRoles.Madonna.IsEnable()) ||
                // Tohf
                (date.Key is CustomRoles.AkujoHonmei && CustomRoles.Akujo.IsEnable()) ||
                (date.Key is CustomRoles.Jackal) && (CustomRoles.JackalAlien.IsEnable() || CustomRoles.JackalMafia.IsEnable() || CustomRoles.JackalWolf.IsEnable()))
                {
                    sort.Add(date.Key, date.Value.OptionWin.GetInt());
                }
            }
            foreach (var data in sort.OrderBy(x => x.Value))
            {
                sb += $"\n" + UtilsRoleText.GetCombinationName(data.Key, true) + $"{data.Value}";
            }
            if (Options.ExChatMonochrome.GetBool() || IsMonochrome) sb = sb.RemoveColorTags();
            SendMessage(sb, PlayerId, checkl: true);
        }
        public static void CopyCurrentSettings()
        {
            var sb = new StringBuilder();
            if ((Options.HideGameSettings.GetBool() || (Options.HideSettingsDuringGame.GetBool() && GameStates.IsInGame)) && !AmongUsClient.Instance.AmHost)
            {
                ClipboardHelper.PutClipboardString(GetString("Message.HideGameSettings"));
                return;
            }
            sb.Append($"━━━━━━━━━━━━【{GetString("Roles")}】━━━━━━━━━━━━");
            foreach (var role in Options.CustomRoleCounts)
            {
                if (!role.Key.IsEnable()) continue;
                sb.Append($"\n【{UtilsRoleText.GetCombinationName(role.Key)}×{role.Key.GetCount()}】\n");
                ShowChildrenSettings(Options.CustomRoleSpawnChances[role.Key], ref sb);
                var text = sb.ToString();
                sb.Clear().Append(text.RemoveHtmlTags());
            }
            sb.Append($"━━━━━━━━━━━━【{GetString("Settings")}】━━━━━━━━━━━━");
            foreach (var opt in OptionItem.AllOptions.Where(x => x.GetBool() && x.Parent == null && x.Id >= 80000 && !x.IsHiddenOn(Options.CurrentGameMode) && (x as ObjectOptionitem)?.IsHedderObject is not true))
            {
                if (opt.Name == "KillFlashDuration")
                    sb.Append($"\n【{opt.GetName(true)}: {opt.GetString().RemoveSN()}】\n");
                else
                    sb.Append($"\n【{opt.GetName(true)}】\n");
                ShowChildrenSettings(opt, ref sb);
                var text = sb.ToString();
                sb.Clear().Append(text.RemoveHtmlTags());
            }
            sb.Append($"━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
            ClipboardHelper.PutClipboardString(sb.ToString());
        }
        public static void ShowActiveRoles(byte PlayerId = byte.MaxValue, bool IsMonochrome = false, string only = "")
        {
            if ((Options.HideGameSettings.GetBool() || (Options.HideSettingsDuringGame.GetBool() && GameStates.IsInGame)) && PlayerId != byte.MaxValue)
            {
                Logger.Info($"HideGame送信", "UtilsOption_ShowActiveRoles");
                SendMessage(GetString("Message.HideGameSettings"), PlayerId);
                return;
            }
            var m = GetActiveRoleText(PlayerId, only);
            if (m.RemoveHtmlTags() != "")
            {
                if (Options.ExChatMonochrome.GetBool() || IsMonochrome) m = m.RemoveColorTags();
                SendMessage(m, PlayerId, checkl: true);
            }
        }

        /*
        public static string GetActiveRoleText(byte pc)
        {
            var sb = new StringBuilder().AppendFormat("<line-height={0}>", ActiveSettingsLineHeight);
            sb.AppendFormat("\n◆{0}:{1}", GetRoleName(CustomRoles.GM), Options.EnableGM.GetString());
            sb.Append("\n<size=100%>\n").Append(GetString("Roles")).Append("</size><line-height=82%>");
            CustomRoles[] roles = null;
            CustomRoles[] addons = null;
            if (GameModeManager.IsStandardClass()) roles = CustomRolesHelper.AllStandardRoles;
            if (GameModeManager.IsStandardClass()) addons = CustomRolesHelper.AllAddOns;
            if (Options.CurrentGameMode == CustomGameMode.HideAndSeek) roles = CustomRolesHelper.AllHASRoles;
            if (roles != null)
            {
                foreach (CustomRoles role in roles)
                {//Roles
                    if (role.IsEnable())
                    {
                        var longestNameByteCount = roles.Select(x => x.GetCombinationName().Length).OrderByDescending(x => x).FirstOrDefault();
                        var co = role.IsImpostor() ? ColorString(Palette.ImpostorRed, "Ⓘ") : (role.IsCrewmate() ? ColorString(Palette.CrewmateBlue, "Ⓒ") : (role.IsMadmate() ? "<#ff7f50>Ⓜ</color>" : ColorString(Palette.DisabledGrey, "Ⓝ")));
                        sb.AppendFormat("\n" + co + "{0}:{1}x{2}", role.GetCombinationName(), $"{role.GetChance()}%", role.GetCount());
                    }
                }
                //コンビ
                nowcount = 3;
                foreach (CustomRoles role in roles.Where(role => role.IsCombinationRole() && role.IsEnable()))
                {
                    if (nowcount is 3)
                    {
                        sb.Append($"<#f7c114>\n<b>☆Combinations</b>\n</color>");
                    }
                    nowcount++;
                    sb.AppendFormat($"{(nowcount is 1 ? "　" : (nowcount is 2 ? "\n" : ""))}" + "Ⓞ" + "{0}</color>:{1}", role.GetCombinationName(false), role.GetChance() is 100 ? role.GetCount() : $"{role.GetChance()}%x{role.GetCount()}");
                    if (nowcount > 1) nowcount = 0;
                }
                nowcount = 3;
                foreach (var info in SlotRoleAssign.SlotRoles.Where(info => info.AssignOption.GetBool()))
                {
                    if (nowcount is 3)
                    {
                        sb.Append($"<#efd87f>\n<b>☆SlotRoles</b>\n</color>");
                    }
                    nowcount++;
                    sb.AppendFormat($"{(nowcount is 1 ? "　" : (nowcount is 2 ? "\n" : ""))}" + "Ⓢ" + "{0}</color>", info.AssignChanceRolestring());
                    if (nowcount > 1) nowcount = 0;
                }
            }
            if (addons != null)
            {
                sb.Append("\n<size=100%>\n").Append(GetString("Addons")).Append("</size>");
                foreach (CustomRoles Addon in addons)
                {
                    var longestNameByteCount = addons.Select(x => x.GetCombinationName().Length).OrderByDescending(x => x).FirstOrDefault();
                    var pos = Math.Min(((float)longestNameByteCount / 2) + 1.5f, 11.5f);
                    if (Addon.IsEnable()) sb.AppendFormat("\n★{0}:{1}x{2}", GetRoleName(Addon).Color(GetRoleColor(Addon)), $"{Addon.GetChance()}%", Addon.GetCount());
                }
            }
            return sb.ToString();
        }
        */

        // /n r
        // 競合よくわからなかったからHEAD撮っておいた
        public static string GetActiveRoleText(byte pc, string only = "")
        {
            var sb = new StringBuilder().Append("<line-height=1.8>");
            sb.Append("<size=90%>");
            sb.AppendFormat("\n◆{0}:{1}", GetRoleName(CustomRoles.GM), Options.EnableGM.GetString());
            sb.Append("\n");

            CustomRoles[] roles = null;
            CustomRoles[] addons = null;
            if (Options.CurrentGameMode == CustomGameMode.Standard)
            {
                roles = CustomRolesHelper.AllStandardRoles;
                addons = CustomRolesHelper.AllAddOns;
            }
            if (Options.CurrentGameMode == CustomGameMode.HideAndSeek)
            {
                roles = CustomRolesHelper.AllHASRoles;
            }

            if (roles != null)
            {
                var roleType = CustomRoleTypes.Impostor;
                var first = true;
                var (imp, mad, crew, neu, addon, lover, gorst) = GetRoleTypesCountInt();

                foreach (CustomRoles role in roles)
                {
                    if (!role.IsEnable()) continue;
                    if (!string.IsNullOrEmpty(only) && !(only switch
                    {
                        "imp" => role.GetCustomRoleTypes() is CustomRoleTypes.Impostor,
                        "mad" => role.GetCustomRoleTypes() is CustomRoleTypes.Madmate,
                        "crew" => role.GetCustomRoleTypes() is CustomRoleTypes.Crewmate,
                        "neu" => role.GetCustomRoleTypes() is CustomRoleTypes.Neutral,
                        "combi" => role.IsCombinationRole(),
                        _ => false
                    })) continue;

                    if (first && (role.IsImpostor() || role is CustomRoles.RuthlessWolf or CustomRoles.StepShifter))
                    {
                        var maxtext = $"({imp})";
                        var (che, max, min) = RoleAssignManager.CheckRoleTypeCount(role.GetCustomRoleTypes());
                        if (che) maxtext += $"　[{min}～{max}]";
                        sb.Append(ColorString(Palette.ImpostorRed, $"\n<b>☆Impostors</b>{maxtext}\n"));
                        first = false;
                        roleType = CustomRoleTypes.Impostor;
                    }
                    else if (role.GetCustomRoleTypes() != roleType)
                    {
                        var s = "";
                        var c = 0;
                        var cor = Color.white;
                        switch (role.GetCustomRoleTypes())
                        {
                            case CustomRoleTypes.Crewmate: s = "<b>☆CrewMates</b>"; c = crew; cor = Palette.Blue; break;
                            case CustomRoleTypes.Madmate: s = "<b>☆MadMates</b>"; c = mad; cor = StringHelper.CodeColor("#ff7f50"); break;
                            case CustomRoleTypes.Neutral: s = "<b>☆Neutrals</b>"; c = neu; cor = Palette.DisabledGrey; break;
                        }

                        var maxtext = c > 0 ? $"({c})" : "";
                        var (che, max, min) = RoleAssignManager.CheckRoleTypeCount(role.GetCustomRoleTypes());
                        if (che) maxtext += $"　[{min}～{max}]";

                        sb.Append(ColorString(cor, $"\n\n{s}{maxtext}"));
                        roleType = role.GetCustomRoleTypes();
                    }

                    string icon = GetRoleIcon(role);
                    string iconColor = role is CustomRoles.RuthlessWolf or CustomRoles.StepShifter
                        ? "ff1919" // インポスター色
                        : role.IsCrewmate()
                        ? "00BFFF" // Crewmateは統一ブルー（少し濃いめ）
                        : ColorUtility.ToHtmlStringRGB(GetGenreColor(role.GetCustomRoleTypes()));

                    string roleColor = role.GetRoleInfo().RoleColorCode;
                    /* ColorUtility.ToHtmlStringRGB(GetRoleColor(role));*/

                    string roleName = role.GetCombinationName(false);
                    string countStr = role.GetChance() == 100 ? $"{role.GetCount()}" : $"{role.GetChance()}%x{role.GetCount()}";

                    sb.Append($"\n<color=#{iconColor}>{icon} ");
                    bool useRoleColor = roleColor != $"#{iconColor}";
                    if (useRoleColor) sb.Append($"<color={roleColor}>");
                    sb.Append(roleName);
                    if (useRoleColor) sb.Append("</color>");
                    sb.Append("</color>:");
                    sb.Append(countStr);
                }
            }

            if (addons != null && (string.IsNullOrEmpty(only) || only is "" or "addon" or "ghost") && addons.Length > 0 && addons.Any(a => a.IsEnable()))
            {
                sb.Append("\n<size=100%>\n").Append(GetString("Addons")).Append("</size>");
                foreach (CustomRoles Addon in addons.Where(a => a.IsEnable()))
                {
                    if (!string.IsNullOrEmpty(only) && !(only switch
                    {
                        "addon" => Addon.IsAddOn(),
                        "ghost" => Addon.IsGhostRole(),
                        _ => false
                    })) continue;

                    var m = AdditionalWinnerMark;
                    if (Addon.IsLovers()) m = ColorString(GetRoleColor(CustomRoles.Lovers), "♥");
                    if (Addon.IsDebuffAddon()) m = ColorString(Palette.DisabledGrey, "☆");
                    if (Addon.IsGhostRole()) m = "<#8989d9>■</color>";

                    string countStr = Addon.GetChance() == 100 ? $"{Addon.GetCount()}" : $"{Addon.GetChance()}%x{Addon.GetCount()}";
                    string roleColor = ColorUtility.ToHtmlStringRGB(GetRoleColor(Addon));
                    string roleName = $"<color=#{roleColor}>{GetRoleName(Addon)}</color>";

                    sb.AppendFormat("\n{0} {1}:{2}", m, roleName, countStr);
                }
            }

            return sb.ToString();


            string GetRoleIcon(CustomRoles role)
            {
                return role.IsImpostor() || role is CustomRoles.RuthlessWolf or CustomRoles.StepShifter ? "Ⓘ" :
                       role.IsCrewmate() ? "Ⓒ" :
                       role.IsMadmate() ? "Ⓜ" : "Ⓝ";
            }

            Color GetGenreColor(CustomRoleTypes type)
            {
                return type switch
                {
                    CustomRoleTypes.Impostor => Palette.ImpostorRed,
                    CustomRoleTypes.Crewmate => Palette.Blue,
                    CustomRoleTypes.Madmate => StringHelper.CodeColor("#ff7f50"),
                    CustomRoleTypes.Neutral => Palette.DisabledGrey,
                    _ => Color.white
                };
            }
        }

        public static void ShowSetting(byte PlayerId = byte.MaxValue)
        {
            var sb = new StringBuilder();
            if (RoleAssignManager.OptionAssignMode.GetBool())
            {
                sb.Append(GetString("AssignMode") + "<line-height=1.5pic><size=70%>\n");
                ShowChildrenSettings(RoleAssignManager.OptionAssignMode, ref sb);
                sb.Append('\n');
            }
            sb.Append("</line-height></size>" + GetString("Settings") + "\n<line-height=60%><size=70%>");
            sb.Append($"Mod:<{Main.ModColor}>" + $"{Main.ColorModName} v.{Main.PluginShowVersionWithDebugNumber} {(Main.DebugVersion ? $"☆{GetString("Debug")}☆" : "")}</color>\n");
            sb.Append($"Map:{(Main.NormalOptions.MapId != 7 ? Constants.MapNames[Main.NormalOptions.MapId] : "Submerged")}\n");
            sb.Append($"{GetString(StringNames.GameNumImpostors)}:{Main.NormalOptions.NumImpostors.ToString()}\n");
            sb.Append($"{GetString(StringNames.GameNumMeetings)}:{Main.NormalOptions.NumEmergencyMeetings.ToString()}\n");
            sb.Append($"{GetString(StringNames.GameEmergencyCooldown)}:{Main.NormalOptions.EmergencyCooldown.ToString()}s\n");
            if (!GameStates.IsLobby) sb.Append($"{GetString(StringNames.GameDiscussTime)}:{Main.MeetingTime.DiscussionTime.ToString()}s\n");
            if (Main.MeetingTime.DiscussionTime != Main.NormalOptions.DiscussionTime || GameStates.IsLobby) sb.Append($"{GetString("NowTime")}{GetString(StringNames.GameDiscussTime)}:{Main.NormalOptions.DiscussionTime.ToString()}s\n");
            if (!GameStates.IsLobby) sb.Append($"{GetString(StringNames.GameVotingTime)}:{Main.MeetingTime.VotingTime.ToString()}s\n");
            if (Main.MeetingTime.VotingTime != Main.NormalOptions.VotingTime || GameStates.IsLobby) sb.Append($"{GetString("NowTime")}{GetString(StringNames.GameVotingTime)}:{Main.NormalOptions.VotingTime.ToString()}s\n");
            sb.Append($"{GetString(StringNames.GamePlayerSpeed)}:{Main.NormalOptions.PlayerSpeedMod.ToString()}x\n");
            sb.Append($"{GetString(StringNames.GameCrewLight)}:{Main.NormalOptions.CrewLightMod.ToString()}x\n");
            sb.Append($"{GetString(StringNames.GameImpostorLight)}:{Main.NormalOptions.ImpostorLightMod.ToString()}x\n");
            sb.Append($"{GetString(StringNames.GameKillCooldown)}:{Options.DefaultKillCooldown.ToString()}s\n");
            sb.Append($"{GetString(StringNames.GameCommonTasks)}:{Main.NormalOptions.NumCommonTasks.ToString()}\n");
            sb.Append($"{GetString(StringNames.GameLongTasks)}:{Main.NormalOptions.NumLongTasks.ToString()}\n");
            sb.Append($"{GetString(StringNames.GameShortTasks)}:{Main.NormalOptions.NumShortTasks.ToString()}\n");

            SendMessage(sb.ToString(), PlayerId);
        }

        public static void ShowChildrenSettings(OptionItem option, ref StringBuilder sb, int deep = 0, bool Askesu = false, PlayerControl pc = null, bool getbool = false, bool IsOmitted = true)
        {
            foreach (var opt in option.Children.Select((v, i) => new { Value = v, Index = i + 1 }))
            {
                if ((opt.Value as ObjectOptionitem)?.IsHedderObject is true)
                {
                    if (opt.Value.ParentRole is CustomRoles.Guesser)
                    {
                        if (deep > 0)
                        {
                            sb.Append(string.Concat(Enumerable.Repeat("┃", Mathf.Max(deep - 1, 0))));
                            sb.Append(opt.Index == option.Children.Count ? "┗ " : "┣ ");
                        }
                        sb.Append($"{opt.Value.GetName()}\n");
                        ShowChildrenSettings(opt.Value, ref sb, deep + 1);
                    }
                    continue;
                }
                if (!opt.Value.IsEnabled()) continue;
                if (!opt.Value.GetBool())
                {
                    switch (opt.Value.Name)
                    {
                        case "GiveGuesser": continue;
                        case "GiveWatching": continue;
                        case "GiveManagement": continue;
                        case "GiveSeeing": continue;
                        case "GiveAutopsy": continue;
                        case "GiveTiebreaker": continue;
                        case "GiveMagicHand": continue;
                        case "GivePlusVote": continue;
                        case "GiveRevenger": continue;
                        case "GiveOpener": continue;
                        case "GiveAntiTeleporter": continue;
                        case "GiveLighting": continue;
                        case "GiveMoon": continue;
                        case "GiveElector": continue;
                        case "GiveInfoPoor": continue;
                        case "GiveNonReport": continue;
                        case "GiveTransparent": continue;
                        case "GiveNotvoter": continue;
                        case "GiveWater": continue;
                        case "GiveSpeeding": continue;
                        case "GiveGuarding": continue;
                        case "GiveClumsy": continue;
                        case "GiveSlacker": continue;
                        case "GiveSunglasses": continue;
                        default: if (getbool) continue; break;
                    }
                }
                if (!Options.IsActiveSkeld)
                {
                    switch (opt.Value.Name)
                    {
                        case "DisableSkeldDevices": continue;
                        case "SkeldReactorTimeLimit": continue;
                        case "SkeldO2TimeLimit": continue;
                    }
                }
                if (!Options.IsActiveMiraHQ)
                {
                    switch (opt.Value.Name)
                    {
                        case "MiraReactorTimeLimit": continue;
                        case "MiraO2TimeLimit": continue;
                        case "DisableMiraHQDevices": continue;
                    }
                }
                if (!Options.IsActivePolus)
                {
                    switch (opt.Value.Name)
                    {
                        case "DisablePolusDevices": continue;
                        case "PolusReactorTimeLimit": continue;
                    }
                }
                if (!Options.IsActiveAirship)
                {
                    switch (opt.Value.Name)
                    {
                        case "DisableAirshipDevices": continue;
                        case "AirshipReactorTimeLimit": continue;
                        case "AirShipVariableElectrical": continue;
                        case "DisableAirshipMovingPlatform": continue;
                        case "DisableAirshipViewingDeckLightsPanel": continue;
                        case "DisableAirshipCargoLightsPanel": continue;
                        case "DisableAirshipGapRoomLightsPanel": continue;
                    }
                }
                if (!Options.IsActiveFungle)
                {
                    switch (opt.Value.Name)
                    {
                        case "DisableFungleDevices": continue;
                        case "FungleReactorTimeLimit": continue;
                        case "FungleMushroomMixupDuration": continue;
                        case "DisableFungleSporeTrigger": continue;
                        case "CantUseZipLineTotop": continue;
                        case "CantUseZipLineTodown": continue;
                    }
                }
                if (opt.Value.Name is "Maximum" or "FixedRole") continue;
                if (opt.Value.Name == "ResetDoorsEveryTurns" && !(Options.IsActiveFungle || Options.IsActiveAirship || Options.IsActivePolus)) continue;
                if (opt.Value.Name == "ResetDoorsEveryTurns" && !(Options.IsActiveSkeld || Options.IsActiveMiraHQ || Options.IsActiveAirship || Options.IsActivePolus)) continue;
                if (Askesu && opt.Value.Name == "%roleTypes%Maximum") continue;
                if (opt.Value.ParentRole is CustomRoles.Alien or CustomRoles.JackalAlien or CustomRoles.AllArounder)
                {
                    if (IsOmitted && opt.Value.GetBool() is false) continue;
                    if (deep > 0) continue;
                }

                if (pc != null)
                {
                    if (!pc.Is(CustomRoleTypes.Crewmate))
                    {
                        if (opt.Value == Guesser.Crewmateset) continue;
                        if (opt.Value == Guesser.CCanGuessVanilla) continue;
                        if (opt.Value == Guesser.CCanGuessNakama) continue;
                        if (opt.Value == Guesser.CCanWhiteCrew) continue;
                    }
                    if (!pc.Is(CustomRoleTypes.Impostor))
                    {
                        if (opt.Value == Guesser.impset) continue;
                        if (opt.Value == Guesser.ICanGuessVanilla) continue;
                        if (opt.Value == Guesser.ICanGuessNakama) continue;
                        if (opt.Value == Guesser.ICanGuessTaskDoneSnitch) continue;
                        if (opt.Value == Guesser.ICanWhiteCrew) continue;
                    }
                    if (!pc.Is(CustomRoleTypes.Madmate))
                    {
                        if (opt.Value == Guesser.Madset) continue;
                        if (opt.Value == Guesser.MCanGuessVanilla) continue;
                        if (opt.Value == Guesser.MCanGuessNakama) continue;
                        if (opt.Value == Guesser.MCanGuessTaskDoneSnitch) continue;
                        if (opt.Value == Guesser.MCanWhiteCrew) continue;
                    }
                    if (!pc.Is(CustomRoleTypes.Neutral))
                    {
                        if (opt.Value == Guesser.Neuset) continue;
                        if (opt.Value == Guesser.NCanGuessVanilla) continue;
                        if (opt.Value == Guesser.NCanGuessTaskDoneSnitch) continue;
                        if (opt.Value == Guesser.NCanWhiteCrew) continue;
                    }
                }

                if (deep > 0)
                {
                    sb.Append(string.Concat(Enumerable.Repeat("┃", Mathf.Max(deep - 1, 0))));
                    sb.Append(opt.Index == option.Children.Count ? "┗ " : "┣ ");
                }
                sb.Append($"{opt.Value.GetName(true)}: {opt.Value.GetTextString().RemoveSN()}\n");
                if (opt.Value.GetBool()) ShowChildrenSettings(opt.Value, ref sb, deep + 1);
            }
        }
        public static string ShowAddonSet(OptionItem option, int deep = 0)
        {
            var sb = "";
            foreach (var opt in option.Children.Select((v, i) => new { Value = v, Index = i + 1 }))
            {
                if (opt.Value.Name == "Maximum") continue; //Maximumの項目は飛ばす
                if (opt.Value.Name == "FixedRole") continue;
                if (opt.Value.Name == "%roleTypes%Maximum") continue;

                if (deep > 0)
                {
                    sb += string.Concat(Enumerable.Repeat("┃", Mathf.Max(deep - 1, 0)));
                    sb += opt.Index == option.Children.Count ? "┗ " : "┣ ";
                }
                sb += $"{opt.Value.GetName(true).RemoveHtmlTags()}: {opt.Value.GetString().RemoveSN()}\n";
                if (opt.Value.GetBool()) ShowAddonSet(opt.Value, deep + 1);
            }
            return sb;
        }
        public static void SendRoleInfo(PlayerControl player)
        {
            var roleclas = player.GetRoleClass();
            var role = player.GetCustomRole();
            if (player.Is(CustomRoles.Amnesia)) role = player.Is(CustomRoleTypes.Crewmate) ? CustomRoles.Crewmate : CustomRoles.Impostor;
            if (player.GetMisidentify(out var missrole))
                role = missrole;

            if (role is CustomRoles.Amnesiac)
            {
                if (roleclas is Amnesiac amnesiac && !amnesiac.Realized)
                    role = Amnesiac.IsWolf ? CustomRoles.WolfBoy : CustomRoles.Sheriff;
            }

            if (role is CustomRoles.Crewmate or CustomRoles.Impostor)
            {
                var RoleTextData = GetRoleColorCode(role);
                //var SendRoleInfo = "";
                string RoleInfoTitleString = $"{GetString("RoleInfoTitle")}";
                string RoleInfoTitle = $"<{RoleTextData}>{RoleInfoTitleString}</color>";
                {
                    SendMessage("<b><line-height=2.0pic><size=150%>" + GetString(role.ToString()).Color(player.GetRoleColor()) + "</b>\n<size=60%><line-height=1.8pic>" + player.GetRoleDesc(true), player.PlayerId, RoleInfoTitle);
                }
                //addon(一回これで応急手当。)
                GetAddonsHelp(player);
                return;
            }

            if (role.GetRoleInfo()?.Description is { } description)
            {
                var RoleTextData = GetRoleColorCode(role);
                string RoleInfoTitleString = $"{GetString("RoleInfoTitle")}";
                string RoleInfoTitle = $"<{RoleTextData}>{RoleInfoTitleString}</color>";
                SendMessage(description.FullFormatHelp, player.PlayerId, title: RoleInfoTitle, checkl: true);
                GetAddonsHelp(player);
                return;
            }
            else
            {
                var RoleTextData = GetRoleColorCode(role);
                //var SendRoleInfo = "";
                string RoleInfoTitleString = $"{GetString("RoleInfoTitle")}";
                string RoleInfoTitle = $"<{RoleTextData}>{RoleInfoTitleString}</color>";
                {
                    SendMessage("<b><line-height=2.0pic><size=150%>" + GetString(role.ToString()).Color(player.GetRoleColor()) + "</b>\n<size=60%><line-height=1.8pic>" + player.GetRoleDesc(true), player.PlayerId, RoleInfoTitle);
                }
                //addon(一回これで応急手当。)
                GetAddonsHelp(player);
            }
        }
        public static void GetAddonsHelp(PlayerControl player)
        {
            var AddRoleTextData = GetRoleColorCode(player.GetCustomRole());
            if (player.Is(CustomRoles.Amnesia))
                AddRoleTextData = player.Is(CustomRoleTypes.Crewmate) ? "#8cffff" : (player.Is(CustomRoleTypes.Neutral) ? "#cccccc" : "#ff1919");
            if (player.GetMisidentify(out var missrole))
                AddRoleTextData = GetRoleColorCode(missrole);

            var AddRoleInfoTitleString = $"{GetString("AddonInfoTitle")}";
            var AddRoleInfoTitle = $"<{AddRoleTextData}>{AddRoleInfoTitleString}</color>";
            var sb = new StringBuilder();

            var juncture = "<line-height=2.0pic><size=100%>~~~~~~~~~~~~~~~~~~~~~~~~\n\n<size=150%><b>";
            //バフ
            CheckPageChange(player.PlayerId, sb, title: AddRoleInfoTitle);
            if ((player.Is(CustomRoles.Connecting) && !player.Is(CustomRoles.WolfBoy)) || (player.Is(CustomRoles.Connecting) && !player.IsAlive()))
                sb.Append(juncture + AddonInfo(CustomRoles.Connecting, "Ψ", pc: player) + "\n");
            //if (player.Is(CustomRoles.AntiTeleporter)) s.Append(k + AddonInfo(CustomRoles.AntiTeleporter, "t", From.RevolutionaryHostRoles, pc: player) + "\n");

            //デバフ

            // tohf
            //if (player.Is(CustomRoles.Reverse)) sb.Append(juncture + AddonInfo(CustomRoles.Reverse, "R", pc: player) + "\n");

            var addons = IAddon.GetAllAddons();
            foreach (var addon in addons.Where(addon => addon.Role != CustomRoles.Connecting))
            {
                if (player.Is(addon.Role))
                    sb.Append(juncture + AddonInfo(addon.Role, addon.SubRoleMark, pc: player) + "\n");
            }

            //第三
            var lover = player.GetLoverRole();
            if (lover != CustomRoles.NotAssigned) SendMessage(GetAddonsHelp(lover), player.PlayerId, AddRoleInfoTitle);
            //ラスト系
            if (player.Is(CustomRoles.LastImpostor)) SendMessage(GetAddonsHelp(CustomRoles.LastImpostor), player.PlayerId, AddRoleInfoTitle);
            if (player.Is(CustomRoles.LastNeutral)) SendMessage(GetAddonsHelp(CustomRoles.LastNeutral), player.PlayerId, AddRoleInfoTitle);
            if (player.Is(CustomRoles.Workhorse)) SendMessage(GetAddonsHelp(CustomRoles.Workhorse), player.PlayerId, AddRoleInfoTitle);
            if (player.Is(CustomRoles.OneWolf)) SendMessage(GetAddonsHelp(CustomRoles.OneWolf), player.PlayerId, AddRoleInfoTitle);
            if (player.Is(CustomRoles.Twins)) SendMessage(GetAddonsHelp(CustomRoles.Twins), player.PlayerId, AddRoleInfoTitle);
            if (lover is CustomRoles.AkujoKeep) SendMessage(GetAddonsHelp(player.IsAlive() ? CustomRoles.AkujoHonmei : CustomRoles.AkujoKeep), player.PlayerId, AddRoleInfoTitle);

            GetGhostRolesInfo(player);
        }
        public static void GetGhostRolesInfo(PlayerControl player)
        {
            if (player.IsAlive()) return;
            if (player == null) return;
            if (!player.IsGhostRole()) return;

            SendMessage(GetAddonsHelp(PlayerState.GetByPlayerId(player.PlayerId).GhostRole), player.PlayerId, $"<#8989d9>{GetString("GhostRolesIntoTitle")}</color>");
        }
        public static string GetAddonsHelp(CustomRoles role)
        {
            if (!(role.IsAddOn() || role.IsGhostRole() || role.IsLovers() || role is CustomRoles.Amanojaku || role is CustomRoles.Twins)) return "";
            var text = "";
            var juncture = "<line-height=2.0pic><size=150%>";

            var autoaddon = IAddon.GetAllAddons().FirstOrDefault(addon => (int)addon.Role == (int)role);
            var autoinfo = autoaddon != null ? AddonInfo(autoaddon.Role, autoaddon.SubRoleMark, autoaddon.From) : "";
            var info = autoinfo != "" ? autoinfo : (role switch
            {
                CustomRoles.Twins => AddonInfo(role, ""),
                //バフ
                //CustomRoles.AntiTeleporter => AddonInfo(role, "t", From.RevolutionaryHostRoles),
                //デバフ
                //第三属性
                CustomRoles.Amanojaku => AddonInfo(role),
                CustomRoles.Lovers or CustomRoles.RedLovers or CustomRoles.BlueLovers or CustomRoles.YellowLovers or CustomRoles.GreenLovers
                or CustomRoles.WhiteLovers or CustomRoles.PurpleLovers or CustomRoles.MadonnaLovers or CustomRoles.AkujoHonmei or CustomRoles.AkujoKeep => AddonInfo(role, "♥", role != CustomRoles.Lovers ? From.None : From.Love_Couple_Mod),
                CustomRoles.OneLove => AddonInfo(role),
                //ラスト系
                CustomRoles.LastImpostor => AddonInfo(role, from: From.TownOfHost),
                CustomRoles.LastNeutral => AddonInfo(role),
                CustomRoles.Workhorse => AddonInfo(role, from: From.TownOfHost),
                CustomRoles.OneWolf => AddonInfo(role),
                CustomRoles.Stack => AddonInfo(role),
                //幽霊役職
                CustomRoles.Ghostbuttoner => AddonInfo(role),
                CustomRoles.GhostNoiseSender => AddonInfo(role),
                CustomRoles.GhostReseter => AddonInfo(role),
                CustomRoles.GhostRumour => AddonInfo(role),
                CustomRoles.GuardianAngel => AddonInfo(role),
                CustomRoles.DemonicTracker => AddonInfo(role),
                CustomRoles.DemonicCrusher => AddonInfo(role),
                CustomRoles.DemonicSupporter => AddonInfo(role),
                CustomRoles.DemonicVenter => AddonInfo(role),
                CustomRoles.AsistingAngel => AddonInfo(role),
                CustomRoles.SpiritGuide => AddonInfo(role),
                // tohf Ghosts
                ///CustomRoles.GhostDragger => AddonInfo(role),
                CustomRoles.BlindGhost => AddonInfo(role),


                _ => $"{role}-{role.GetRoleInfo()?.ConfigId ?? -100}...?(´・ω・｀)"
            });
            return (text += juncture) + info;
        }
        public static string AddonInfo(CustomRoles role, string Mark = "", From from = From.None, PlayerControl pc = null)
        {
            var html = "\n<size=90%><line-height=1.8pic>";
            var Fromtext = $"\n{UtilsOption.GetFrom(from)}\n";
            var builder = new StringBuilder();
            var text = "";
            if (Mark != "") Mark = $" {Mark}";
            if (Options.CustomRoleSpawnChances.TryGetValue(role, out var op)) ShowChildrenSettings(op, ref builder, Askesu: true, pc: pc);
            if (builder.ToString().RemoveHtmlTags() != "") text = $"\n\n<size=45%>{builder}";
            if (UtilsOption.GetFrom(from).RemoveHtmlTags() == "") Fromtext = "";

            var info = ColorString(GetRoleColor(role), GetString($"{role}") + Mark + html + GetString($"{role}Info"));
            if (Mark == "") info = $"<b>{info}</b>";

            return info + $"\n</b></color><size=57%>{Fromtext}<line-height=1.3pic>" + GetString($"{role}InfoLong") + text;
        }
        public static string GetRoleTypesCount(bool shouryaku = true)
        {
            if (Options.CurrentGameMode != CustomGameMode.Standard) return "";
            var text = "";
            var (i, m, c, n, a, l, g) = (0, 0, 0, 0, 0, 0, 0);
            foreach (var role in RoleAssignManager.GetCandidateRoleList(10, true).OrderBy(x => Guid.NewGuid()))
            {
                if (role.IsImpostor()) i++;
                if (role.IsMadmate()) m++;
                if (role.IsCrewmate()) c++;
                if (role.IsNeutral()) n++;
            }
            List<CustomRoles> loverch = new();
            foreach (var subRole in CustomRolesHelper.AllAddOns)
            {
                var chance = subRole.GetChance();
                var count = subRole.GetCount();
                if (chance == 0) continue;
                if (subRole.IsAddOn() || subRole is CustomRoles.Amanojaku or CustomRoles.Twins) a += count;
                if (subRole.IsLovers() && !loverch.Contains(subRole)) l++;
                if (subRole.IsGhostRole()) g += count;
                if (!loverch.Contains(subRole)) loverch.Add(subRole);
            }
            if (shouryaku)
            {
                if (i != 0) text += $"<#ff1919>I:{i}  </color>";
                if (m != 0) text += $"<#ff7f50>M:{m}  </color>";
                if (c != 0) text += $"<#8cffff>C:{c}  </color>";
                if (n != 0) text += $"<#cccccc>N:{n}  </color>";
                if (a != 0) text += $"<#028760>A:{a}  </color>";
                if (l != 0) text += $"<#ff6be4>L:{l}  </color>";
                if (g != 0) text += $"<#8989d9>G:{g}  </color>";
            }
            else
            {
                if (i != 0) text += $"<#ff1919>Imp:{i}   </color>";
                if (m != 0) text += $"<#ff7f50>Mad:{m}   </color>";
                if (c != 0) text += $"<#8cffff>Crew:{c}   </color>";
                if (n != 0) text += $"<#cccccc>Neu:{n}   </color>";
                if (a != 0) text += $"<#028760>Add:{a}   </color>";
                if (l != 0) text += $"<#ff6be4>Love:{l}   </color>";
                if (g != 0) text += $"<#8989d9>Gost:{g}   </color>";
            }
            return text;
        }
        /// <summary>
        /// </summary>
        /// <returns>(imp , mad , crew , neutral , addon , lovers , ghost)</returns>
        public static (int imp, int mad, int crew, int neutral, int addon, int lovers, int ghost) GetRoleTypesCountInt(bool getcustomimpostor = true)
        {
            if (Options.CurrentGameMode != CustomGameMode.Standard) return (0, 0, 0, 0, 0, 0, 0);
            var (i, m, c, n, a, l, g) = (0, 0, 0, 0, 0, 0, 0);
            foreach (var role in RoleAssignManager.GetCandidateRoleList(10, true).OrderBy(x => Guid.NewGuid()))
            {
                if (role.IsImpostor()) i++;
                if (role.IsMadmate()) m++;
                if (role.IsCrewmate()) c++;
                if (role.IsNeutral()) n++;
            }
            if (Main.NormalOptions.NumImpostors <= i && getcustomimpostor) i = Main.NormalOptions.NumImpostors;
            List<CustomRoles> loverch = new();
            foreach (var subRole in CustomRolesHelper.AllAddOns)
            {
                var chance = subRole.GetChance();
                var count = subRole.GetCount();
                if (chance == 0) continue;
                if (subRole.IsAddOn() || subRole is CustomRoles.Amanojaku or CustomRoles.Twins) a += count;
                if (subRole.IsLovers() && !loverch.Contains(subRole)) l++;
                if (subRole.IsGhostRole()) g += count;
                if (!loverch.Contains(subRole)) loverch.Add(subRole);
            }
            return (i, m, c, n, a, l, g);
        }
        private const string ActiveSettingsSize = "60%";
        private const string ActiveSettingsLineHeight = "85%";
    }
    #endregion
    #region  Option
    public static class UtilsOption
    {
        public static string SetLobbyLimit(int count)
        {
            Logger.Info($"[SetLobbyLimit] 入力された人数: {count}", "SetLobbyLimit");

            int currentPlayers = PlayerControl.AllPlayerControls.Count;
            if (count < currentPlayers)
            {
                Logger.Info($"[SetLobbyLimit] 入力人数 {count} は現在の参加人数 {currentPlayers} より少ないためキャンセル", "SetLobbyLimit");
                return $"現在の参加人数 {currentPlayers} 人より少ない人数には設定できません。";
            }

            // 人数を4～15で制限
            count = Mathf.Clamp(count, 4, 15);
            Logger.Info($"[SetLobbyLimit] Clamp後の人数: {count}", "SetLobbyLimit");

            var options = GameOptionsManager.Instance.CurrentGameOptions;
            int currentMax = options.GetInt(Int32OptionNames.MaxPlayers);
            Logger.Info($"[SetLobbyLimit] 現在の最大人数: {currentMax}", "SetLobbyLimit");

            if (count != currentMax)
            {
                options.SetInt(Int32OptionNames.MaxPlayers, count);
                GameStartManager.Instance.LastPlayerCount = count;
                Logger.Info($"[SetLobbyLimit] 最大人数を {count} に設定", "SetLobbyLimit");

                PlayerGameOptionsSender.SetDirtyToAll();
                GameOptionsSender.RpcSendOptions();

                var menu = UnityEngine.Object.FindObjectOfType<GameOptionsMenu>();
                if (menu != null)
                {
                    var method = menu.GetType().GetMethod("UpdateValues", BindingFlags.Instance | BindingFlags.NonPublic);
                    method?.Invoke(menu, null);
                }

                SendMessage(string.Format("SetPlayersLimit_SetLobbyMaxPlayers".GetString(), count), byte.MaxValue);
                Logger.Info("[SetLobbyLimit] 全員にオプション同期完了", "SetLobbyLimit");


                // ダミー入退出で同期は無理そうです



                return "";
            }
            else
            {
                Logger.Info("[SetLobbyLimit] すでに指定人数に設定済み", "SetLobbyLimit");
                return $"すでに {count} 人に設定されています。";
            }
        }





        public static string GetFrom(SimpleRoleInfo info) => GetFrom(info.From, info.RoleName);
        public static string GetFrom(SimpleRoleInfo info, bool isblock = true) => GetFrom(info.From, info.RoleName, isblock);
        public static string GetFrom(From from, CustomRoles role = CustomRoles.NotAssigned, bool isblock = true)
        {
            string Fromtext = $"<#{(isblock ? "000000" : "ffffff")}>From:</color>";
            switch (from)
            {
                case From.None: Fromtext = ""; break;
                case From.AmongUs: Fromtext += "<#ff1919>Among Us</color>"; break;
                case From.TheOtherRoles: Fromtext += $"<#ff0000>TheOtherRoles</color>"; break;
                case From.TOR_GM_Edition: Fromtext += $"<#ff0000>TOR GM Edition</color>"; break;
                case From.TOR_GM_Haoming_Edition: Fromtext += $"<#ff0000>TOR GM Haoming</color>"; break;
                case From.SuperNewRoles: Fromtext += "<#ffa500>Super</color><#ff0000>New</color><#00ff00>Roles</color>"; break;
                case From.ExtremeRoles: Fromtext += $"<#d3d3d3>{from}</color>"; break;
                case From.NebulaontheShip: Fromtext += $"<#191970>{from}</color>"; break;
                case From.au_libhalt_net: Fromtext += $"<#ffc0cb>au libhalt net</color>"; break;
                case From.FoolersMod: Fromtext += $"<#006400>{from}</color>"; break;
                case From.SheriffMod: Fromtext += $"<#f8cd46>{from}</color>"; break;
                case From.Jester: Fromtext += $"<#ec62a5>{from}</color>"; break;
                case From.TownOfUs: Fromtext += $"<#daa520>{from}</color>"; break;
                case From.TownOfHost: Fromtext += $"<#00bfff>{from}</color>"; break;
                case From.TownOfHost_Y: Fromtext += $"<#dddd00>TownOfHost_Y</color>"; break;
                case From.TownOfHost_for_E: Fromtext += $"<#18e744>TownOfHost for E</color>"; break;
                case From.TownOfHost_E: Fromtext += $"<#ffc0cb>TownOfHost E</color>"; break;
                case From.RevolutionaryHostRoles: Fromtext += $"<#3cb371>RevolutionaryHostRoles</color>"; break;
                case From.Love_Couple_Mod: Fromtext += "<#ff6be4>Love Couple Mod</color>"; break;
                case From.TownOfNext_TownOfHostEdited: Fromtext += "<#feced3>TownOfNext</color>"; break;
                case From.TOR_GM: Fromtext += "<#ff0000>TheOtherRoles-GM</color>"; break;
                case From.TownOfHost_K: Fromtext += "<color=" + UtilsF.TOHK_Color + ">" + UtilsF.TownOfHostK + "</color>"; break;
                default:
                    Fromtext = $"<#{(isblock ? "000000" : "ffffff")}>ConceptDesigner:</color>";
                    switch (from)
                    {
                        case From.Purin: Fromtext += "<#fedb75>Purin</color>"; break;
                        case From.Goma: Fromtext += "<#fffbae>Goma</color>"; break;

                        default:
                            Fromtext = $"<#{(isblock ? "000000" : "ffffff")}>Idea:</color>";
                            switch (from)
                            {
                                case From.IdeaTOHK: Fromtext += "<color=" + UtilsF.TOHK_Color + ">" + UtilsF.TownOfHostK + "</color>"; break;

                                default:
                                    Fromtext = $"<#{(isblock ? "000000" : "ffffff")}>Respect:</color>";
                                    switch (from)
                                    {
                                        case From.RespectSuperNewRoles: Fromtext += "<#ffa500>Super</color><#ff0000>New</color><#00ff00>Roles</color>"; break;
                                    }
                                    break;
                            }
                            break;
                    }
                    break;
            }
            if (role is CustomRoles.MadSuicide) Fromtext += "  <#000000>(<#ff1919>崇拝者</color>)</color>";
            return Fromtext;
        }
        public static void SetVision(this IGameOptions opt, bool HasImpVision)
        {
            if (HasImpVision)
            {
                opt.SetFloat(FloatOptionNames.CrewLightMod, Main.DefaultImpostorVision);
                opt.SetFloat(FloatOptionNames.ImpostorLightMod, Main.DefaultImpostorVision);
                if (IsActive(SystemTypes.Electrical))
                {
                    opt.SetFloat(FloatOptionNames.CrewLightMod, Main.DefaultImpostorVision * AURoleOptions.ElectricalCrewVision);
                }
                return;
            }
            else
            {
                opt.SetFloat(FloatOptionNames.ImpostorLightMod, Main.DefaultCrewmateVision);
                opt.SetFloat(FloatOptionNames.CrewLightMod, Main.DefaultCrewmateVision);
                if (IsActive(SystemTypes.Electrical))
                {
                    opt.SetFloat(FloatOptionNames.CrewLightMod, Main.DefaultCrewmateVision);
                    opt.SetFloat(FloatOptionNames.ImpostorLightMod, Main.DefaultCrewmateVision / 5);
                }
                return;
            }
        }
        public static void MarkEveryoneDirtySettings()
        {
            PlayerGameOptionsSender.SetDirtyToAll();
        }
        /// <summary>たぶんホスト以外が送信したらあぶないやつ</summary>
        public static void SyncAllSettings()
        {
            if (AmongUsClient.Instance.AmHost is false)
            {
                Logger.Warn("NotHost Send All Setting", "SyncAllSetting");
                return;
            }
            PlayerGameOptionsSender.SetDirtyToAll();
            GameOptionsSender.SendAllGameOptions();
        }
    }

    #endregion
}