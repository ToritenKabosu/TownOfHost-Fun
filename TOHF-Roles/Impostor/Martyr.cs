using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using TownOfHost.Modules;
using TownOfHost.Modules.ChatManager;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Modules.SelfVoteManager;

namespace TownOfHost.Roles.Impostor;

public sealed class Martyr : RoleBase, ISelfVoter, ICustomizeRoleHint
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Martyr),
            player => new Martyr(player),
            CustomRoles.Martyr,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Impostor,
            10004900,
            SetupOptionItem,
            "mr",
            OptionSort: (6, 203),
            isTohfRole: true,
            Desc: () => string.Format("MartyrDesc".GetString(), ((ImpersonationRoles)ImpersonationRole.GetValue() + "MartyrDesc").GetString())
        );

    public Martyr(PlayerControl player)
    : base(
        RoleInfo,
        player
    )
    {

    }

    public string GetRoleHint() => string.Format("MartyrCHint".GetString(), ((ImpersonationRoles)ImpersonationRole.GetValue() + "MartyrDesc").GetString());

    enum Opts
    {
        ImpersonationRole
    }

    enum ImpersonationRoles
    {
        Guesser,
        MeeSherri,
        FortuneTellerFox,
        GuesserMisfire
    }

    static OptionItem ImpersonationRole;

    private static void SetupOptionItem()
    {
        ImpersonationRole = StringOptionItem.Create(RoleInfo, 10, Opts.ImpersonationRole, EnumHelper.GetAllNames<ImpersonationRoles>(), 0, false);
    }

    public override bool CheckVoteAsVoter(byte votedForId, PlayerControl voter)
    {
        if (Is(voter))
        {
            if (!Canuseability())
            {
                LogInfo("アビリティ使用不可");
                return true;
            }

            _ = CheckSelfVoteMode(Player, votedForId, out var s);
            string VoteStatusStr = (s is VoteStatus.Self) ? "セルフ" : (s is VoteStatus.Skip) ? "スキップ" : "通常投票";
            LogInfo($"CheckSelfVoteModeメソッドを使ったよ。Statusは{VoteStatusStr}だよ。");

            if (s is VoteStatus.Self)
            {
                LogInfo($"{Player.GetRealName()}が自殺");
                switch ((ImpersonationRoles)ImpersonationRole.GetValue())
                {
                    case ImpersonationRoles.Guesser:
                        Player.SetDeathReason(CustomDeathReason.Guess);
                        Player.SetRealKiller(Player);
                        MeetingVoteManager.ResetVoteManager(Player.PlayerId);
                        if (!Player.IsModClient() && !Player.AmOwner)
                            Player.RpcMeetingKill(Player);
                        CustomRoleManager.OnMurderPlayer(Player, Player);

                        _ = new LateTask(() =>
                        {
                            foreach (var pl in PlayerCatch.AllPlayerControls)
                            {
                                Utils.SendMessage(UtilsName.GetPlayerColor(Player, true) + GetString("Meetingkill"), pl.PlayerId, GetString("MSKillTitle"));
                            }
                            ChatManager.OnDisconnectOrDeadPlayer(Player.PlayerId);
                        }, 0.1f, "Martyr Guess Msg");

                        _ = new LateTask(() =>
                        {
                            foreach (var spl in PlayerCatch.AllPlayerControls.Where(pc => !pc.IsAlive()))
                            {
                                Utils.SendMessage(string.Format("RMeetingkillMartyr".GetString(), Utils.GetPlayerColor(Player)), spl.PlayerId, GetString("RMSKillTitle"));
                            }
                        }, 2f, "Reikai Martyr Guess Msg");
                        break;

                    case ImpersonationRoles.MeeSherri:
                        Player.RpcExileV2();
                        Player.SetDeathReason(CustomDeathReason.Kill);
                        Player.SetDead();

                        Utils.SendMessage(UtilsName.GetPlayerColor(Player) + GetString("Meetingkill"), title: GetString("MSKillTitle"));
                        foreach (var go in PlayerCatch.AllPlayerControls.Where(pc => pc != null && !pc.IsAlive()))
                        {
                            Utils.SendMessage(string.Format("RMeetingkillMartyr".GetString(), Utils.GetPlayerColor(Player)), go.PlayerId, GetString("RMSKillTitle"));
                        }

                        MeetingVoteManager.ResetVoteManager(Player.PlayerId);
                        break;

                    case ImpersonationRoles.FortuneTellerFox:
                        Player.RpcExileV2();
                        Player.SetDeathReason(CustomDeathReason.Spell);
                        Player.SetDead();

                        Utils.SendMessage(UtilsName.GetPlayerColor(Player) + GetString("Meetingkill"), title: GetString("MSKillTitle"));
                        foreach (var go in PlayerCatch.AllPlayerControls.Where(pc => pc != null && !pc.IsAlive()))
                        {
                            Utils.SendMessage(string.Format("RMeetingkillMartyr".GetString(), Utils.GetPlayerColor(Player)), go.PlayerId, GetString("RMSKillTitle"));
                        }

                        MeetingVoteManager.ResetVoteManager(Player.PlayerId);
                        break;

                    case ImpersonationRoles.GuesserMisfire:
                        Player.SetDeathReason(CustomDeathReason.Misfire);
                        Player.SetRealKiller(Player);
                        MeetingVoteManager.ResetVoteManager(Player.PlayerId);
                        if (!Player.IsModClient() && !Player.AmOwner)
                            Player.RpcMeetingKill(Player);
                        CustomRoleManager.OnMurderPlayer(Player, Player);

                        _ = new LateTask(() =>
                        {
                            foreach (var pl in PlayerCatch.AllPlayerControls)
                            {
                                Utils.SendMessage(UtilsName.GetPlayerColor(Player, true) + GetString("Meetingkill"), pl.PlayerId, GetString("MSKillTitle"));
                            }
                            ChatManager.OnDisconnectOrDeadPlayer(Player.PlayerId);
                        }, 0.1f, "Martyr Guess Misfire Msg");

                        _ = new LateTask(() =>
                        {
                            foreach (var spl in PlayerCatch.AllPlayerControls.Where(pc => !pc.IsAlive()))
                            {
                                Utils.SendMessage(string.Format("RMeetingkillMartyr".GetString(), Utils.GetPlayerColor(Player)), spl.PlayerId, GetString("RMSKillTitle"));
                            }
                        }, 2f, "Reikai Martyr Guess Misfire Msg");
                        break;
                }
                UtilsGameLog.AddGameLog("Martyr", string.Format("MartyrSuicideMsg".GetString(), Utils.GetPlayerColor(Player)));

                Achievements.RpcCompleteAchievement(Player.PlayerId, 0, achievements[0]);
                return false;
            }
        }
        return true;
    }

    public static Dictionary<int, Achievement> achievements = new();
    [Attributes.DelayPluginModuleInitializer]
    public static void Load()
    {
        var s1 = new Achievement(RoleInfo, 0, 0, 0, Difficulty.Bronze);
        achievements.Add(0, s1);
    }
}
