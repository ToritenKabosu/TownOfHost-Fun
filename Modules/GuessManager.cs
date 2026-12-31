using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using TownOfHost.Attributes;
using TownOfHost.Modules;
using TownOfHost.Modules.ChatManager;
using TownOfHost.Roles.AddOns.Common;
using TownOfHost.Roles.AddOns.Impostor;
using TownOfHost.Roles.AddOns.Neutral;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Crewmate;
using TownOfHost.Roles.Impostor;
using TownOfHost.Roles.Madmate;
using UnityEngine;
using static TownOfHost.Translator;

namespace TownOfHost;

//参考→https://github.com/0xDrMoe/TownofHost-Enhanced/releases/tag/v1.0.1
//上手くいかない部分はこっちも参考にしました→https://github.com/AsumuAkaguma/TownOfHost_ForE/releases/tag/vBOMB!
public static class GuessManager
{
    public static Dictionary<byte, int> GuesserGuessed = new();
    public static Dictionary<byte, int> OneMeetingGuessed = new();

    [GameModuleInitializer]
    public static void Guessreset()
    {
        GuesserGuessed.Clear();
        OneMeetingGuessed.Clear();//ゲスでターン終了したらリセットされないので
    }
    public static void Reset()
    {
        OneMeetingGuessed.Clear();
    }

    private static bool ComfirmIncludeMsg(string msg, string key)
    {
        var keys = key.Split('|');
        for (int i = 0; i < keys.Length; i++)
        {
            if (msg.Contains(keys[i])) return true;
        }
        return false;
    }

    private static bool IsDedicatedGuesser(PlayerControl pc) =>
        pc.Is(CustomRoles.EvilGuesser) || pc.Is(CustomRoles.NiceGuesser) || pc.Is(CustomRoles.MadGuesser);

    private static bool CanGuessTeam(PlayerControl pc, CustomRoleTypes type)
    {
        // 個別設定がOFFのときは、隠れた子設定の値にかかわらず全陣営を推測できる
        if (pc.Is(CustomRoles.EvilGuesser) && !EvilGuesser.IndividualSettingOfCanGuessTeam.GetBool()) return true;
        if (pc.Is(CustomRoles.NiceGuesser) && !NiceGuesser.IndividualSettingOfCanGuessTeam.GetBool()) return true;
        if (pc.Is(CustomRoles.MadGuesser) && !MadGuesser.IndividualSettingOfCanGuessTeam.GetBool()) return true;

        return pc.GetCustomRole() switch
        {
            CustomRoles.EvilGuesser => (type switch
            {
                CustomRoleTypes.Impostor => EvilGuesser.CanGuessImpostor,
                CustomRoleTypes.Madmate => EvilGuesser.CanGuessMadmate,
                CustomRoleTypes.Crewmate => EvilGuesser.CanGuessCrewmate,
                CustomRoleTypes.Neutral => EvilGuesser.CanGuessNeutral,
                _ => null
            })?.GetBool() == true,
            CustomRoles.NiceGuesser => (type switch
            {
                CustomRoleTypes.Impostor => NiceGuesser.CanGuessImpostor,
                CustomRoleTypes.Madmate => NiceGuesser.CanGuessMadmate,
                CustomRoleTypes.Crewmate => NiceGuesser.CanGuessCrewmate,
                CustomRoleTypes.Neutral => NiceGuesser.CanGuessNeutral,
                _ => null
            })?.GetBool() == true,
            CustomRoles.MadGuesser => (type switch
            {
                CustomRoleTypes.Impostor => MadGuesser.CanGuessImpostor,
                CustomRoleTypes.Madmate => MadGuesser.CanGuessMadmate,
                CustomRoleTypes.Crewmate => MadGuesser.CanGuessCrewmate,
                CustomRoleTypes.Neutral => MadGuesser.CanGuessNeutral,
                _ => null
            })?.GetBool() == true,
            _ => false
        };
    }

    public static bool GuesserMsg(PlayerControl pc, string msg)
    {
        if (!AmongUsClient.Instance.AmHost) return false;
        if (!GameStates.IsInGame || pc == null) return false;

        int operate = 0;
        string[] args = msg.Split(' ');
        if (args[0] != "/cmd" || args.Length <= 1)
        {
            return false;
        }
        args = args.Skip(1).ToArray();
        if (args[0].StartsWith("/") is false) args[0] = $"/{args[0]}";
        if (args[0].StartsWith("/bt")) operate = 2;
        else return false;


        if (operate == 2)
        {
            if (!pc.IsAlive())
            {
                Utils.SendMessage(GetString("DeadPlayerCantGuess"), pc.PlayerId, "<#e6b422>" + GetString("GuesserDeadTitle") + "</color>");
                return true;
            }
            var RoleTypes = pc.GetCustomRole().GetCustomRoleTypes();
            if (!Options.ExHideChatCommand.GetBool())
            {
                if (pc.IsAlive()) ChatManager.SendPreviousMessagesToAll();
            }
            //Notゲッサーはここで処理を止める。
            if (!IsDedicatedGuesser(pc)
                && !pc.Is(CustomRoles.Guesser)
                && !(pc.Is(CustomRoles.LastImpostor) && LastImpostor.giveguesser)
                && !(pc.Is(CustomRoles.LastNeutral) && LastNeutral.GiveGuesser.GetBool())
                && !(RoleAddAddons.GetRoleAddon(pc.GetCustomRole(), out var op, pc, subrole: CustomRoles.Guesser) && op.GiveGuesser.GetBool())
                )
            {
                Utils.SendMessage(GetString("NotGuesserError"), pc.PlayerId, Utils.ColorString(Palette.AcceptedGreen, GetString("NotGuesserErrortitle")));
                return true;
            }
            if (!MsgToPlayerAndRole(msg, out byte targetId, out CustomRoles role, out string error))
            {
                Utils.SendMessage(error, pc.PlayerId, "<#e6b422>" + GetString("GuessErrortitle") + "</color>");
                return true;
            }
            if (MadAvenger.Skill)//マッドアベンジャー中は処理しないぜ★
            {
                Utils.SendMessage(GetString("GuessErrorMadAvenger"), pc.PlayerId, $"<#ff1919>{GetString("GuessErrorMadAvengerTitle")}</color>");
                return true;
            }
            if (!SelfVoteManager.Canuseability())
            {
                return true;
            }
            if (GameStates.ExiledAnimate ||
            ((MeetingHud.Instance?.discussionTimer ?? 500) - Main.NormalOptions.DiscussionTime >= Main.NormalOptions.VotingTime - 3))
            {
                Utils.SendMessage(GetString("GuessErrorTuiho"), pc.PlayerId, $"<#ab80c2>{GetString("GuessErrorTuihoTitle")}</color>");
                return true;
            }
            if (Balancer.Id != 255 && !(Balancer.target1 == targetId || Balancer.target2 == targetId) && Balancer.OptionCanMeetingAbility.GetBool()) return true;

            var target = PlayerCatch.GetPlayerById(targetId);
            if (target != null)
            {
                bool guesserSuicide = false;
                if (!GuesserGuessed.ContainsKey(pc.PlayerId)) GuesserGuessed.Add(pc.PlayerId, 0);
                if (!OneMeetingGuessed.ContainsKey(pc.PlayerId)) OneMeetingGuessed.Add(pc.PlayerId, 0);

                var targetroleclass = target.GetRoleClass();
                if (targetroleclass?.CheckGuess(pc) == null && targetroleclass != null) return true;

                if (CheckShotLimit(pc)) return true;
                if (!IsDedicatedGuesser(pc) && RoleTypes == CustomRoleTypes.Impostor && role is CustomRoles.Egoist) return true;

                //推測可能な対象か判定する
                if (IsDedicatedGuesser(pc))
                {
                    if (GetDedicatedGuessResult(pc, target, role)) return true;
                }
                else
                {
                    switch (RoleTypes)
                    {
                        case CustomRoleTypes.Impostor:
                            if (GetImpostorGuessResult(pc, target, role)) return true;
                            break;
                        case CustomRoleTypes.Crewmate:
                            if (GetCrewmateGuessResult(pc, target, role)) return true;
                            break;
                        case CustomRoleTypes.Madmate:
                            if (GetMadmateGuessResult(pc, target, role)) return true;
                            break;
                        case CustomRoleTypes.Neutral:
                            if (GetNeutralGuessResult(pc, target, role)) return true;
                            break;
                    }
                }

                if (role == CustomRoles.GM || target.Is(CustomRoles.GM) || role.IsAddOn() || role.IsGhostRole())
                    return true;

                if (pc.Is(CustomRoles.Egoist) && target.Is(CustomRoleTypes.Impostor))
                {
                    var canGuess = IsDedicatedGuesser(pc) ? CanGuessTeam(pc, CustomRoleTypes.Impostor) : Guesser.ICanGuessNakama.GetBool();
                    if (canGuess) return true;
                }

                //↓ここから成功/失敗の処理。
                if (pc.PlayerId == target.PlayerId)
                {
                    Utils.SendMessage(GetString("Guesssuicide"), pc.PlayerId, Utils.ColorString(Color.cyan, GetString("Guesssuicidetitle")));
                    guesserSuicide = true;
                }
                else if (role.IsLovers(false) && target.IsLovers(false))
                {//ラバーズって打っててどれかのラバーズなら破滅★
                    guesserSuicide = false;
                }
                else if (role is CustomRoles.OneLove && target.Is(CustomRoles.OneLove))
                {
                    guesserSuicide = false;
                }
                else
                    if (targetroleclass?.CheckGuess(pc) == false)
                    {
                        guesserSuicide = true;
                    }

                //自殺が決まってないなら処理
                if (CheckTargetRoles(target, role) && !guesserSuicide)
                {
                    guesserSuicide = true;
                }
                Logger.Info($"{pc.GetNameWithRole().RemoveHtmlTags()} が {target.GetNameWithRole().RemoveHtmlTags()} をゲス", "Guesser");

                var dp = guesserSuicide ? pc : target;
                var tempDeathReason = CustomDeathReason.Guess;
                tempDeathReason = guesserSuicide ? CustomDeathReason.Misfire : CustomDeathReason.Guess;
                var dareda = target;
                target = dp;

                Logger.Info($"ゲッサー：{target.GetNameWithRole().RemoveHtmlTags()} ", "Guesser");

                string Name = dp.GetRealName();

                GuesserGuessed[pc.PlayerId]++;
                OneMeetingGuessed[pc.PlayerId]++;

                _ = new LateTask(() =>
                {
                    var playerState = PlayerState.GetByPlayerId(dp.PlayerId);
                    playerState.DeathReason = tempDeathReason;
                    dp.SetRealKiller(pc);
                    MeetingVoteManager.ResetVoteManager(dp.PlayerId);

                    //死者检查
                    if (!dp.IsModClient() && !dp.AmOwner) pc.RpcMeetingKill(dp);
                    CustomRoleManager.OnMurderPlayer(pc, target);

                    _ = new LateTask(() =>
                    {
                        foreach (var pl in PlayerCatch.AllPlayerControls)
                        {
                            Utils.SendMessage(UtilsName.GetPlayerColor(dp, true) + GetString("Meetingkill"), pl.PlayerId, GetString("MSKillTitle"));
                        }
                        ChatManager.OnDisconnectOrDeadPlayer(dp.PlayerId);
                    }, 0.1f, "Guess Msg");
                }, Main.LagTime, "Guesser Kill");

                if (pc == dp)
                {
                    UtilsGameLog.AddGameLog("Guess", string.Format(GetString("guessfall"), UtilsName.GetPlayerColor(pc, true) + $"(<b>{UtilsRoleText.GetTrueRoleName(pc.PlayerId, false)}</b>)", UtilsName.GetPlayerColor(dareda, true), GetString($"{role}").Color(UtilsRoleText.GetRoleColor(role))));
                }
                else
                {
                    UtilsGameLog.AddGameLog("Guess", string.Format(GetString("guesssuccess"), UtilsName.GetPlayerColor(pc, true) + $"(<b>{UtilsRoleText.GetTrueRoleName(pc.PlayerId, false)}</b>)", UtilsName.GetPlayerColor(dp, true) + $"(<b>{UtilsRoleText.GetTrueRoleName(dp.PlayerId, false)}</b>)"));
                }

                _ = new LateTask(() =>
                {
                    string send = "";
                    if (pc == dp)
                    {
                        send = string.Format(GetString("Rgobaku"), UtilsName.GetPlayerColor(pc, true), UtilsName.GetPlayerColor(dareda, true), GetString($"{role}").Color(UtilsRoleText.GetRoleColor(role)));
                    }
                    else
                    {
                        send = string.Format(GetString("RMeetingKill"), UtilsName.GetPlayerColor(pc, true), UtilsName.GetPlayerColor(dp, true));
                    }
                    foreach (var spl in PlayerCatch.AllPlayerControls.Where(pc => !pc.IsAlive())) Utils.SendMessage(send, spl.PlayerId, GetString("RMSKillTitle"));
                }, 2.0f, "Reikai Guess Msg");
            }
        }
        return true;
    }

    private static bool CheckTargetRoles(PlayerControl target, CustomRoles role)
    {
        bool result = !target.Is(role);

        switch (target.GetCustomRole())
        {
            case CustomRoles.Engineer:
                if (role == CustomRoles.Engineer) result = false;
                break;
            case CustomRoles.Scientist:
                if (role == CustomRoles.Scientist) result = false;
                break;
            case CustomRoles.Tracker:
                if (role == CustomRoles.Tracker) result = false;
                break;
            case CustomRoles.Noisemaker:
                if (role == CustomRoles.Noisemaker) result = false;
                break;
            case CustomRoles.Detective:
                if (role == CustomRoles.Detective) result = false;
                break;
            case CustomRoles.Impostor:
                if (role == CustomRoles.Impostor) result = false;
                break;
            case CustomRoles.Shapeshifter:
                if (role == CustomRoles.Shapeshifter) result = false;
                break;
            case CustomRoles.Phantom:
                if (role == CustomRoles.Phantom) result = false;
                break;
            case CustomRoles.Viper:
                if (role == CustomRoles.Viper) result = false;
                break;
            case CustomRoles.Judge:
                if (role == CustomRoles.Judge) result = false;
                break;
        }

        return result;
    }

    public static TextMeshPro NameText(this PlayerControl p) => p.cosmetics.nameText;
    public static TextMeshPro NameText(this PoolablePlayer p) => p.cosmetics.nameText;

    public static bool MsgToPlayerAndRole(string msg, out byte id, out CustomRoles role, out string error)
    {
        id = byte.MaxValue;
        string[] args = msg.Split(' ');

        if (args[0] != "/cmd" || args.Length <= 1)
        {
            role = CustomRoles.NotAssigned;
            id = byte.MaxValue;
            error = "";
            return false;
        }
        args = args.Skip(1).ToArray();

        var result = args.Length < 2 ? "" : args[1];
        msg = args.Length < 3 ? "" : args[2];

        if (int.TryParse(result, out int num))
        {
            if (num >= byte.MinValue && num <= byte.MaxValue)
                id = Convert.ToByte(num);
        }
        else if (result.Contains("レッド") || result.Contains("レット") || result.Contains("赤") || result.Contains("red"))
        {
            foreach (var pc in PlayerCatch.AllPlayerControls)
            {
                if (pc.cosmetics.ColorId == (int)ModColors.PlayerColor.Red)
                    id = pc.PlayerId;
            }
        }
        else if (result.Contains("ブルー") || result.Contains("青") || result.ToLower().Contains("blue"))
        {
            foreach (var pc in PlayerCatch.AllPlayerControls)
            {
                if (pc.cosmetics.ColorId == (int)ModColors.PlayerColor.Blue)
                    id = pc.PlayerId;
            }
        }
        else if (result.Contains("ライム") || result.Contains("薄緑") || (result.Contains("黄緑") && result.Contains("緑")) || result.Contains("lime") || result.Contains("lightgreen"))
        {
            foreach (var pc in PlayerCatch.AllPlayerControls)
            {
                if (pc.cosmetics.ColorId == (int)ModColors.PlayerColor.Lime)
                    id = pc.PlayerId;
            }
        }
        else if (result.Contains("グリーン") || result.Contains("緑") || result.Contains("green"))
        {
            foreach (var pc in PlayerCatch.AllPlayerControls)
            {
                if (pc.cosmetics.ColorId == (int)ModColors.PlayerColor.Green)
                    id = pc.PlayerId;
            }
        }
        else if (result.Contains("ピンク") || result.Contains("桃") || result.ToLower().Contains("pink"))
        {
            foreach (var pc in PlayerCatch.AllPlayerControls)
            {
                if (pc.cosmetics.ColorId == (int)ModColors.PlayerColor.Pink)
                    id = pc.PlayerId;
            }
        }
        else if (result.Contains("オレンジ") || result.Contains("橙") || result.Contains("orange") || result.Contains("lightred"))
        {
            foreach (var pc in PlayerCatch.AllPlayerControls)
            {
                if (pc.cosmetics.ColorId == (int)ModColors.PlayerColor.Orange)
                    id = pc.PlayerId;
            }
        }
        else if (result.Contains("イエロー") || result.Contains("黄") || result.ToLower().Contains("yellow"))
        {
            foreach (var pc in PlayerCatch.AllPlayerControls)
            {
                if (pc.cosmetics.ColorId == (int)ModColors.PlayerColor.Yellow)
                    id = pc.PlayerId;
            }
        }
        else if (result.Contains("ブラック") || result.Contains("黒") || result.ToLower().Contains("black"))
        {
            foreach (var pc in PlayerCatch.AllPlayerControls)
            {
                if (pc.cosmetics.ColorId == (int)ModColors.PlayerColor.Black)
                    id = pc.PlayerId;
            }
        }
        else if (result.Contains("ホワイト") || result.Contains("白") || result.ToLower().Contains("white"))
        {
            foreach (var pc in PlayerCatch.AllPlayerControls)
            {
                if (pc.cosmetics.ColorId == (int)ModColors.PlayerColor.white)
                    id = pc.PlayerId;
            }
        }
        else if (result.Contains("紫") || result.Contains("purple") || result.Contains("パープル"))
        {
            foreach (var pc in PlayerCatch.AllPlayerControls)
            {
                if (pc.cosmetics.ColorId == (int)ModColors.PlayerColor.Purple)
                    id = pc.PlayerId;
            }
        }
        else if (result.Contains("ブラウン") || result.Contains("茶") || result.ToLower().Contains("brown"))
        {
            foreach (var pc in PlayerCatch.AllPlayerControls)
            {
                if (pc.cosmetics.ColorId == (int)ModColors.PlayerColor.Brown)
                    id = pc.PlayerId;
            }
        }
        else if (result.Contains("シアン") || result.Contains("水") || result.Contains("cyan") || result.Contains("lightblue"))
        {
            foreach (var pc in PlayerCatch.AllPlayerControls)
            {
                if (pc.cosmetics.ColorId == (int)ModColors.PlayerColor.Cyan)
                    id = pc.PlayerId;
            }
        }
        else if (result.Contains("小豆") || result.Contains("マルーン") || result.ToLower().Contains("maroon"))
        {
            foreach (var pc in PlayerCatch.AllPlayerControls)
            {
                if (pc.cosmetics.ColorId == (int)ModColors.PlayerColor.Maroon)
                    id = pc.PlayerId;
            }
        }
        else if (result.Contains("薄桃") || result.Contains("ローズ") || result.Contains("rose") || result.Contains("薄ピンク") || result.Contains("lightpink"))
        {
            foreach (var pc in PlayerCatch.AllPlayerControls)
            {
                if (pc.cosmetics.ColorId == (int)ModColors.PlayerColor.Rose)
                    id = pc.PlayerId;
            }
        }
        else if (result.Contains("ばなな") || result.Contains("ばなーな") || result.Contains("ばなぬ") || result.Contains("ばなーぬ") || result.Contains("banana") || result.Contains("bana-na") || result.Contains("バナナ"))
        {
            foreach (var pc in PlayerCatch.AllPlayerControls)
            {
                if (pc.cosmetics.ColorId == (int)ModColors.PlayerColor.Banana)
                    id = pc.PlayerId;
            }
        }
        else if (result.Contains("灰") || result.Contains("グレ－") || result.Contains("グレー") || result.Contains("gray"))
        {
            foreach (var pc in PlayerCatch.AllPlayerControls)
            {
                if (pc.cosmetics.ColorId == (int)ModColors.PlayerColor.Gray)
                    id = pc.PlayerId;
            }
        }
        else if (result.Contains("tan") || result.Contains("タン") || result.Contains("薄茶") || result.Contains("lightbrown"))
        {
            foreach (var pc in PlayerCatch.AllPlayerControls)
            {
                if (pc.cosmetics.ColorId == (int)ModColors.PlayerColor.Tan)
                    id = pc.PlayerId;
            }
        }
        else if (result.ToLower().Contains("coral") || result.Contains("珊瑚") || result.Contains("コーラル"))
        {
            foreach (var pc in PlayerCatch.AllPlayerControls)
            {
                if (pc.cosmetics.ColorId == (int)ModColors.PlayerColor.Coral)
                    id = pc.PlayerId;
            }
        }
        else
        {
            id = byte.MaxValue;
            error = GetString("GuessError1");
            role = new();
            return false;
        }

        //判断选择的玩家是否合理
        PlayerControl target = PlayerCatch.GetPlayerById(id);
        if (target == null || target.Data.IsDead)
        {
            error = GetString("GuessError2");
            role = new();
            return false;
        }

        if (!UtilsRoleInfo.GetRoleByInputName(msg, out role, true))
        {
            error = GetString("GuessError1");
            return false;
        }

        error = string.Empty;
        return true;
    }

    public static string ChangeNormal2Vanilla(CustomRoles role)
    {
        switch (role)
        {
            case CustomRoles.Engineer:
                role = CustomRoles.Engineer;
                break;
            case CustomRoles.Scientist:
                role = CustomRoles.Scientist;
                break;
            case CustomRoles.Tracker:
                role = CustomRoles.Tracker;
                break;
            case CustomRoles.Noisemaker:
                role = CustomRoles.Noisemaker;
                break;
            case CustomRoles.Detective:
                role = CustomRoles.Detective;
                break;
            case CustomRoles.Impostor:
                role = CustomRoles.Impostor;
                break;
            case CustomRoles.Shapeshifter:
                role = CustomRoles.Shapeshifter;
                break;
            case CustomRoles.Phantom:
                role = CustomRoles.Phantom;
                break;
            case CustomRoles.Viper:
                role = CustomRoles.Viper;
                break;
            case CustomRoles.Judge:
                role = CustomRoles.Judge;
                break;
        }

        return GetString(Enum.GetName(typeof(CustomRoles), role)).TrimStart('*').ToLower().Trim().Replace(" ", string.Empty).RemoveHtmlTags();
    }
    private static int GetDedicatedShotLimit(PlayerControl pc)
    {
        return pc.GetCustomRole() switch
        {
            CustomRoles.EvilGuesser => EvilGuesser.CanGuessTime.GetInt() + EvilGuesser.ReloadedBullets[pc.PlayerId],
            CustomRoles.NiceGuesser => NiceGuesser.CanGuessTime.GetInt() + NiceGuesser.ReloadedBullets[pc.PlayerId],
            CustomRoles.MadGuesser => MadGuesser.CanGuessTime.GetInt() + MadGuesser.ReloadedBullets[pc.PlayerId],
            _ => 0
        };
    }
    private static int GetDedicatedOwnShotLimit(PlayerControl pc)
    {
        return pc.GetCustomRole() switch
        {
            CustomRoles.EvilGuesser => EvilGuesser.OwnCanGuessTime.GetInt(),
            CustomRoles.NiceGuesser => NiceGuesser.OwnCanGuessTime.GetInt(),
            CustomRoles.MadGuesser => MadGuesser.OwnCanGuessTime.GetInt(),
            _ => 1
        };
    }
    public static bool CheckShotLimit(PlayerControl pc)
    {
        CustomRoles role = pc.GetCustomRole();
        var roleaddon = RoleAddAddons.GetRoleAddon(role, out var data, pc, subrole: CustomRoles.Guesser);
        bool dedicated = IsDedicatedGuesser(pc);

        //全体
        var ShotLimit = 0;
        //1会議
        var OneMeetingShotLimit = 0;
        if (dedicated)
        {
            ShotLimit = GetDedicatedShotLimit(pc);
            OneMeetingShotLimit = GetDedicatedOwnShotLimit(pc);
        }
        else if (pc.Is(CustomRoles.Guesser))
        {
            ShotLimit = Guesser.CanGuessTime.GetInt();
            OneMeetingShotLimit = Guesser.CanGuessTime.GetInt();
        }
        if (roleaddon && data.GiveGuesser.GetBool())
        {
            if (data.AddShotLimit.GetBool()) ShotLimit += data.CanGuessTime.GetInt();
            else ShotLimit = data.CanGuessTime.GetInt();
            OneMeetingShotLimit = data.OwnCanGuessTime.GetInt();
        }
        if (pc.Is(CustomRoles.LastImpostor))
        {
            if (LastImpostor.AddShotLimit.GetBool() && pc.Is(CustomRoles.Guesser)) ShotLimit += LastImpostor.CanGuessTime.GetInt();
            if (!LastImpostor.AddShotLimit.GetBool() || !pc.Is(CustomRoles.Guesser)) ShotLimit = LastImpostor.CanGuessTime.GetInt();
            if (LastImpostor.giveguesser) OneMeetingShotLimit = LastImpostor.CanGuessTime.GetInt();
        }
        if (pc.Is(CustomRoles.LastNeutral))
        {
            if (LastNeutral.AddShotLimit.GetBool() && pc.Is(CustomRoles.Guesser)) ShotLimit += LastNeutral.CanGuessTime.GetInt();
            if (!LastNeutral.AddShotLimit.GetBool() || !pc.Is(CustomRoles.Guesser)) ShotLimit = LastNeutral.CanGuessTime.GetInt();
            if (LastNeutral.GiveGuesser.GetBool()) OneMeetingShotLimit = LastNeutral.CanGuessTime.GetInt();
        }

        if (GuesserGuessed[pc.PlayerId] >= ShotLimit)
        {
            Utils.SendMessage(GetString("GuessercountError"), pc.PlayerId, Utils.ColorString(Palette.AcceptedGreen, GetString("GuessercountErrorT")));
            return true;
        }
        if (OneMeetingGuessed[pc.PlayerId] >= OneMeetingShotLimit)
        {
            Utils.SendMessage(GetString("GuesserMTGcountError"), pc.PlayerId, Utils.ColorString(Palette.AcceptedGreen, GetString("GuesserMTGcountErrorT")));
            return true;
        }
        return false;
    }

    private static bool GetDedicatedGuessResult(PlayerControl pc, PlayerControl target, CustomRoles guessrole)
    {
        if (!CanGuessTeam(pc, target.GetCustomRole().GetCustomRoleTypes())) return true;
        var role = pc.GetCustomRole();
        var roleaddon = RoleAddAddons.GetRoleAddon(role, out var data, pc, subrole: CustomRoles.Guesser);

        bool canGuessSnitch;
        bool canGuessWhiteCrew;
        bool canGuessVanilla;
        switch (role)
        {
            case CustomRoles.EvilGuesser:
                canGuessSnitch = EvilGuesser.CanGuessTaskDoneSnitch.GetBool();
                canGuessWhiteCrew = EvilGuesser.CanGuessWhiteCrew.GetBool();
                canGuessVanilla = EvilGuesser.CanGuessVanillaRole.GetBool();
                break;
            case CustomRoles.NiceGuesser:
                canGuessSnitch = NiceGuesser.CanGuessTaskDoneSnitch.GetBool();
                canGuessWhiteCrew = NiceGuesser.CanGuessWhiteCrew.GetBool();
                canGuessVanilla = NiceGuesser.CanGuessVanillaRole.GetBool();
                break;
            case CustomRoles.MadGuesser:
                canGuessSnitch = MadGuesser.CanGuessTaskDoneSnitch.GetBool();
                canGuessWhiteCrew = MadGuesser.CanGuessWhiteCrew.GetBool();
                canGuessVanilla = MadGuesser.CanGuessVanillaRole.GetBool();
                break;
            default:
                return false;
        }
        if (roleaddon && data.GiveGuesser.GetBool())
        {
            canGuessSnitch = data.ICanGuessTaskDoneSnitch.GetBool();
            canGuessWhiteCrew = data.ICanWhiteCrew.GetBool();
            canGuessVanilla = data.ICanGuessVanilla.GetBool();
        }
        if (pc.Is(CustomRoles.LastImpostor) && LastImpostor.giveguesser)
        {
            canGuessSnitch = LastImpostor.ICanGuessTaskDoneSnitch.GetBool();
            canGuessWhiteCrew = LastImpostor.ICanWhiteCrew.GetBool();
            canGuessVanilla = LastImpostor.ICanGuessVanilla.GetBool();
        }

        // スニッチ
        if (guessrole is CustomRoles.Snitch && target.AllTasksCompleted() && !canGuessSnitch)
        {
            Utils.SendMessage(string.Format(GetString("GuessSnitch"), GetString("Impostor")), pc.PlayerId, Utils.ColorString(Palette.ImpostorRed, GetString("GuessSnitchTitle")));
            return true;
        }
        //各白を打ち抜けるか
        if (guessrole.IsWhiteCrew() && !canGuessWhiteCrew)
        {
            Utils.SendMessage(string.Format(GetString("GuessWhiteRole"), GetString("Impostor")), pc.PlayerId, Utils.ColorString(UtilsRoleText.GetRoleColor(CustomRoles.UltraStar), GetString("GuessWhiteRoleTitle")));
            return true;
        }
        //バニラを撃ちぬけるか
        if (guessrole.IsVanilla() && !canGuessVanilla)
        {
            Utils.SendMessage(GetString("GuessVanillaRoleTitle"), pc.PlayerId, Utils.ColorString(UtilsRoleText.GetRoleColor(guessrole), GetString("GuessVanillaRole")));
            return true;
        }
        return false;
    }

    public static bool GetImpostorGuessResult(PlayerControl pc, PlayerControl target, CustomRoles guessrole)
    {
        var roleaddon = RoleAddAddons.GetRoleAddon(pc.GetCustomRole(), out var data, pc, subrole: CustomRoles.Guesser);

        if (guessrole is CustomRoles.Snitch && target.AllTasksCompleted())
        {
            var CanGuessSnich = Guesser.ICanGuessTaskDoneSnitch.GetBool();
            if (roleaddon && data.GiveGuesser.GetBool()) CanGuessSnich = data.ICanGuessTaskDoneSnitch.GetBool();
            if (pc.Is(CustomRoles.LastImpostor) && LastImpostor.giveguesser) CanGuessSnich = LastImpostor.ICanGuessTaskDoneSnitch.GetBool();
            if (!CanGuessSnich)
            {
                Utils.SendMessage(string.Format(GetString("GuessSnitch"), GetString("Impostor")), pc.PlayerId, Utils.ColorString(Palette.ImpostorRed, GetString("GuessSnitchTitle")));
                return true;
            }
        }
        //仲間を撃ちぬけるか
        if (guessrole.IsImpostor() && target.Is(CustomRoleTypes.Impostor))
        {
            var Nakama = Guesser.ICanGuessNakama.GetBool();
            if (roleaddon && data.GiveGuesser.GetBool()) Nakama = data.ICanGuessNakama.GetBool();
            if (pc.Is(CustomRoles.LastImpostor) && LastImpostor.giveguesser) Nakama = LastImpostor.ICanGuessNakama.GetBool();
            if (!Nakama)
            {
                Utils.SendMessage(GetString("GuessTeamMate"), pc.PlayerId, Utils.ColorString(UtilsRoleText.GetRoleColor(CustomRoles.Impostor), GetString("GuessTeamMateTitle")));
                return true;
            }
        }
        //各白を打ち抜けるか
        if (guessrole.IsWhiteCrew())
        {
            var CanGuessWhiteCrew = Guesser.ICanWhiteCrew.GetBool();
            if (roleaddon && data.GiveGuesser.GetBool()) CanGuessWhiteCrew = data.ICanWhiteCrew.GetBool();
            if (pc.Is(CustomRoles.LastImpostor) && LastImpostor.giveguesser) CanGuessWhiteCrew = LastImpostor.ICanWhiteCrew.GetBool();
            if (!CanGuessWhiteCrew)
            {
                Utils.SendMessage(string.Format(GetString("GuessWhiteRole"), GetString("Impostor")), pc.PlayerId, Utils.ColorString(UtilsRoleText.GetRoleColor(CustomRoles.UltraStar), GetString("GuessWhiteRoleTitle")));
                return true;
            }
        }
        //バニラを撃ちぬけるか
        if (guessrole.IsVanilla())
        {
            var CanGuessVanillaRole = Guesser.ICanGuessVanilla.GetBool();
            if (roleaddon && data.GiveGuesser.GetBool()) CanGuessVanillaRole = data.ICanGuessVanilla.GetBool();
            if (pc.Is(CustomRoles.LastImpostor) && LastImpostor.giveguesser) CanGuessVanillaRole = LastImpostor.ICanGuessVanilla.GetBool();
            if (!CanGuessVanillaRole)
            {
                Utils.SendMessage(GetString("GuessVanillaRoleTitle"), pc.PlayerId, Utils.ColorString(UtilsRoleText.GetRoleColor(guessrole), GetString("GuessVanillaRole")));
                return true;
            }
        }
        return false;
    }
    public static bool GetNeutralGuessResult(PlayerControl pc, PlayerControl target, CustomRoles guessrole)
    {
        var roleaddon = RoleAddAddons.GetRoleAddon(pc.GetCustomRole(), out var data, pc, subrole: CustomRoles.Guesser);

        //スニッチを撃ちぬけるか
        if (guessrole is CustomRoles.Snitch && target.AllTasksCompleted())
        {
            var CanGuessSnich = Guesser.NCanGuessTaskDoneSnitch.GetBool();
            if (roleaddon && data.GiveGuesser.GetBool()) CanGuessSnich = data.ICanGuessTaskDoneSnitch.GetBool();
            if (pc.Is(CustomRoles.LastNeutral) && LastNeutral.GiveGuesser.GetBool()) CanGuessSnich = LastNeutral.ICanGuessTaskDoneSnitch.GetBool();
            if (!CanGuessSnich)
            {
                Utils.SendMessage(string.Format(GetString("GuessSnitch"), GetString("Neutral")), pc.PlayerId, Utils.ColorString(Palette.DisabledGrey, GetString("GuessSnitchTitle")));
                return true;
            }
        }
        //各白を打ち抜けるか
        if (guessrole.IsWhiteCrew())
        {
            var CanGuessWhiteCrew = Guesser.NCanWhiteCrew.GetBool();
            if (roleaddon && data.GiveGuesser.GetBool()) CanGuessWhiteCrew = data.ICanWhiteCrew.GetBool();
            if (pc.Is(CustomRoles.LastNeutral) && LastNeutral.GiveGuesser.GetBool()) CanGuessWhiteCrew = LastNeutral.ICanWhiteCrew.GetBool();
            if (!CanGuessWhiteCrew)
            {
                Utils.SendMessage(string.Format(GetString("GuessWhiteRole"), GetString("Neutral")), pc.PlayerId, Utils.ColorString(UtilsRoleText.GetRoleColor(CustomRoles.UltraStar), GetString("GuessWhiteRoleTitle")));
                return true;
            }
        }
        //バニラを撃ちぬけるか
        if (guessrole.IsVanilla())
        {
            var CanGuessVanillaRole = Guesser.NCanGuessVanilla.GetBool();
            if (roleaddon && data.GiveGuesser.GetBool()) CanGuessVanillaRole = data.ICanGuessVanilla.GetBool();
            if (pc.Is(CustomRoles.LastNeutral) && LastNeutral.GiveGuesser.GetBool()) CanGuessVanillaRole = LastNeutral.ICanGuessVanilla.GetBool();
            if (!CanGuessVanillaRole)
            {
                Utils.SendMessage(GetString("GuessVanillaRoleTitle"), pc.PlayerId, Utils.ColorString(UtilsRoleText.GetRoleColor(guessrole), GetString("GuessVanillaRole")));
                return true;
            }
        }
        return false;
    }
    public static bool GetMadmateGuessResult(PlayerControl pc, PlayerControl target, CustomRoles guessrole)
    {
        var roleaddon = RoleAddAddons.GetRoleAddon(pc.GetCustomRole(), out var data, pc, subrole: CustomRoles.Guesser);

        if (guessrole is CustomRoles.Snitch && target.AllTasksCompleted())
        {
            var CanGuessSnich = Guesser.MCanGuessTaskDoneSnitch.GetBool();
            if (roleaddon && data.GiveGuesser.GetBool()) CanGuessSnich = data.ICanGuessTaskDoneSnitch.GetBool();
            if (!CanGuessSnich)
            {
                Utils.SendMessage(string.Format(GetString("GuessSnitch"), GetString("Madmate")), pc.PlayerId, Utils.ColorString(ModColors.MadMateOrenge, GetString("GuessSnitchTitle")));
                return true;
            }
        }
        //仲間を撃ちぬけるか
        if (guessrole.IsImpostorTeam())
        {
            var Nakama = Guesser.MCanGuessNakama.GetBool();
            if (roleaddon && data.GiveGuesser.GetBool()) Nakama = data.ICanGuessNakama.GetBool();
            if (!Nakama)
            {
                Utils.SendMessage(GetString("GuessTeamMate"), pc.PlayerId, Utils.ColorString(ModColors.MadMateOrenge, GetString("GuessTeamMateTitle")));
                return true;
            }
        }
        //各白を打ち抜けるか
        if (guessrole.IsWhiteCrew())
        {
            var CanGuessWhiteCrew = Guesser.MCanWhiteCrew.GetBool();
            if (roleaddon && data.GiveGuesser.GetBool()) CanGuessWhiteCrew = data.ICanWhiteCrew.GetBool();
            if (!CanGuessWhiteCrew)
            {
                Utils.SendMessage(string.Format(GetString("GuessWhiteRole"), GetString("Madmate")), pc.PlayerId, Utils.ColorString(UtilsRoleText.GetRoleColor(CustomRoles.UltraStar), GetString("GuessWhiteRoleTitle")));
                return true;
            }
        }
        //バニラを撃ちぬけるか
        if (guessrole.IsVanilla())
        {
            var CanGuessVanillaRole = Guesser.MCanGuessVanilla.GetBool();
            if (roleaddon && data.GiveGuesser.GetBool()) CanGuessVanillaRole = data.ICanGuessVanilla.GetBool();
            if (!CanGuessVanillaRole)
            {
                Utils.SendMessage(GetString("GuessVanillaRoleTitle"), pc.PlayerId, Utils.ColorString(UtilsRoleText.GetRoleColor(guessrole), GetString("GuessVanillaRole")));
                return true;
            }
        }
        return false;
    }
    public static bool GetCrewmateGuessResult(PlayerControl pc, PlayerControl target, CustomRoles guessrole)
    {
        var roleaddon = RoleAddAddons.GetRoleAddon(pc.GetCustomRole(), out var data, pc, subrole: CustomRoles.Guesser);

        //仲間を撃ちぬけるか
        if (guessrole.IsCrewmate())
        {
            var Nakama = Guesser.CCanGuessNakama.GetBool();
            if (roleaddon && data.GiveGuesser.GetBool()) Nakama = data.ICanGuessNakama.GetBool();
            if (!Nakama)
            {
                Utils.SendMessage(GetString("GuessTeamMate"), pc.PlayerId, Utils.ColorString(UtilsRoleText.GetRoleColor(CustomRoles.Crewmate), GetString("GuessTeamMateTitle")));
                return true;
            }
        }
        //各白を打ち抜けるか
        if (guessrole.IsWhiteCrew())
        {
            var CanGuessWhiteCrew = Guesser.CCanWhiteCrew.GetBool();
            if (roleaddon && data.GiveGuesser.GetBool()) CanGuessWhiteCrew = data.ICanWhiteCrew.GetBool();
            if (!CanGuessWhiteCrew)
            {
                Utils.SendMessage(string.Format(GetString("GuessWhiteRole"), GetString("Crewmate")), pc.PlayerId, Utils.ColorString(UtilsRoleText.GetRoleColor(CustomRoles.UltraStar), GetString("GuessWhiteRoleTitle")));
                return true;
            }
        }
        //バニラを撃ちぬけるか
        if (guessrole.IsVanilla())
        {
            var CanGuessVanillaRole = Guesser.CCanGuessVanilla.GetBool();
            if (roleaddon && data.GiveGuesser.GetBool()) CanGuessVanillaRole = data.ICanGuessVanilla.GetBool();
            if (!CanGuessVanillaRole)
            {
                Utils.SendMessage(GetString("GuessVanillaRoleTitle"), pc.PlayerId, Utils.ColorString(UtilsRoleText.GetRoleColor(guessrole), GetString("GuessVanillaRole")));
                return true;
            }
        }
        return false;
    }
}