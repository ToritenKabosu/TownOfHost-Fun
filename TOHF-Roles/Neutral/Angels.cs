using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Roles.Neutral.Angel;

namespace TownOfHost.Roles.Neutral;

// 通常天使
public sealed class Angel : RoleBase, IAdditionalWinner
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Angel),
            player => new Angel(player),
            CustomRoles.Angel,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Neutral,
            10007000,
            SetupOptionItem,
            "agl",
            "#fff164",
            (5, 204),
            isTohfRole: true,
            Desc: () => string.Format("AngelDesc".GetString(), ChangeToFallenAngelExceedDeadPlayersCount.GetInt())
        );

    public Angel(PlayerControl player)
    : base(
        RoleInfo,
        player,
        () => HasTask.True
    )
    {
        deadPlayers = new();
        wretchFlag = false;

        CustomRoleManager.OnFixedUpdateOthers.Add(OnFixedUpdateOthers);
    }

    public override void OnDestroy() => CustomRoleManager.OnFixedUpdateOthers.Remove(OnFixedUpdateOthers);

    enum Op
    {
        ChangeToFallenAngelExceedDeadPlayersCount,
        FallenAngelKillCooldown,
        FallenAngelShowNotification,
        FallenAngelCanVent,
        FallenAngelCanUseSabotage,
        ArchangelKillCooldown,
        ArchangelSpeed
    }

    public static OptionItem
        ChangeToFallenAngelExceedDeadPlayersCount,
        FallenAngelKillCooldown,
        FallenAngelShowNotification,
        FallenAngelCanVent,
        FallenAngelCanUseSabotage,
        ArchangelKillCooldown,
        ArchangelSpeed
        ;

    HashSet<byte> deadPlayers;
    bool wretchFlag;

    private static void SetupOptionItem()
    {
        OverrideTasksData.Create(RoleInfo, 10, CustomRoles.Angel);

        SoloWinOption.Create(RoleInfo, 30, CustomRoles.FallenAngel, defo: 3);
        ChangeToFallenAngelExceedDeadPlayersCount = IntegerOptionItem.Create(RoleInfo, 31, Op.ChangeToFallenAngelExceedDeadPlayersCount, new(1, 15, 1), 4, false);

        ObjectOptionitem.Create(RoleInfo, 45, "FallenAngelSetting", true, null).SetOptionName(() => "Fallen Angel Setting").SetColor(FallenAngel.RoleInfo.RoleColor);
        FallenAngelKillCooldown = UtilsF.SkillCdOpt(RoleInfo, 32, Op.FallenAngelKillCooldown, 25);
        FallenAngelShowNotification = UtilsF.BoolOpt(RoleInfo, 33, Op.FallenAngelShowNotification, false);
        FallenAngelCanVent = UtilsF.BoolOpt(RoleInfo, 34, Op.FallenAngelCanVent, false);
        FallenAngelCanUseSabotage = UtilsF.BoolOpt(RoleInfo, 35, Op.FallenAngelCanUseSabotage, false);

        ObjectOptionitem.Create(RoleInfo, 46, "ArchangelSetting", true, null).SetOptionName(() => "Archangel Setting").SetColor(Archangel.RoleInfo.RoleColor);
        ArchangelKillCooldown = UtilsF.SkillCdOpt(RoleInfo, 40, Op.ArchangelKillCooldown);
        ArchangelSpeed = FloatOptionItem.Create(RoleInfo, 41, Op.ArchangelSpeed, new(0.3f, 3f, 0.1f), 2.5f, false);
        RoleAddAddons.Create(RoleInfo, 50, CustomRoles.Archangel);
    }

    /// (蘇生系が出来たらこっちにも処理を追加)
    public void OnFixedUpdateOthers(PlayerControl player)
    {
        if (!AmongUsClient.Instance.AmHost) return;
        if (Player != null)
        {
            if (Is(player)) return;
            if (!Player.IsAlive() || !Player.Is(CustomRoles.Angel)) return;
            if (wretchFlag) return; // なれはて予定なら堕天使にしない
            if (!player.IsAlive() && !deadPlayers.Contains(player.PlayerId))
            {
                deadPlayers.Add(player.PlayerId);
                if (deadPlayers.Count >= ChangeToFallenAngelExceedDeadPlayersCount.GetInt())
                {
                    LogInfo($"{Player.GetNetworkedPlayerInfo().GetLogPlayerName()}: Angel → FallenAngel");
                    Achievements.RpcCompleteAchievement(Player.PlayerId, 0, achievements[0]);
                    Player.RpcSetCustomRole(CustomRoles.FallenAngel, log: true);
                }
            }
        }
    }

    public override bool OnCompleteTask(uint taskid)
    {
        if (!AmongUsClient.Instance.AmHost) return true;
        if (Player.IsAlive() && Player.Is(CustomRoles.Angel) && MyTaskState.RemainingTasksCount == 0)
        {
            LogInfo($"{Player.GetNetworkedPlayerInfo().GetLogPlayerName()}: Angel → Archangel");
            Achievements.RpcCompleteAchievement(Player.PlayerId, 0, achievements[2]);
            Player.RpcChangeSpeed(ArchangelSpeed.GetFloat());
            Player.SwitchToDesyncImpostor(RoleTypes.Impostor, true);
            Player.RpcSetCustomRole(CustomRoles.Archangel, log: true);
        }
        return true;
    }

    public override bool OnCheckMurderAsTarget(MurderInfo info)
    {
        var (killer, target) = info.AttemptTuple;
        info.CanKill = false;
        info.DoKill = false;
        wretchFlag = true;
        killer.RpcProtectedMurderPlayer(target);
        LogInfo("なれはてフラグ");
        return false;
    }

    public override void AfterMeetingTasks()
    {
        if (wretchFlag && Player.IsAlive() && Player.Is(CustomRoles.Angel))
        {
            if (!AmongUsClient.Instance.AmHost) return;
            LogInfo($"{Player.GetNetworkedPlayerInfo().GetLogPlayerName()}: Angel → Wretch");
            Achievements.RpcCompleteAchievement(Player.PlayerId, 0, achievements[1]);
            Player.RpcSetCustomRole(CustomRoles.Wretch, log: true);
        }
    }

    public bool CheckWin(ref CustomRoles winnerRole) => Player.Is(CustomRoles.Angel) && winnerRole.IsCrewmate();
    public override void CheckWinner(GameOverReason reason)
    {
        if (Player.Is(CustomRoles.Angel) && CustomWinnerHolder.WinnerTeam == CustomWinner.Crewmate)
            Achievements.RpcCompleteAchievement(Player.PlayerId, 0, achievements[3]);
    }

    public static Dictionary<int, Achievement> achievements = new();
    [Attributes.DelayPluginModuleInitializer]
    public static void Load()
    {
        var a1 = new Achievement(RoleInfo, 0, 0, 0, Difficulty.Bronze);
        var a2 = new Achievement(RoleInfo, 1, 0, 0, Difficulty.Bronze);
        var a3 = new Achievement(RoleInfo, 2, 0, 0, Difficulty.Bronze);
        var a4 = new Achievement(RoleInfo, 3, 0, 0, Difficulty.Bronze);
        achievements.Add(0, a1);
        achievements.Add(1, a2);
        achievements.Add(2, a3);
        achievements.Add(3, a4);
    }
}

// 堕天使
public sealed class FallenAngel : RoleBase, IKiller
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(FallenAngel),
            player => new FallenAngel(player),
            CustomRoles.FallenAngel,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Impostor,
            10007150,
            null,
            "fagl",
            "#4c0766",
            isTohfRole: true,
            countType: CountTypes.FallenAngel,
            Desc: () => string.Format("FallenAngelDesc".GetString(), FallenAngelShowNotification.GetBool() ? "FallenAngelRoot".GetString() : ""),
            isDesyncImpostor: true
        );

    public FallenAngel(PlayerControl player)
    : base(
        RoleInfo,
        player,
        () => HasTask.False
    )
    {

    }

    public override bool OnEnterVent(PlayerPhysics physics, int ventId) => FallenAngelCanVent.GetBool();
    public override bool CanVentMoving(PlayerPhysics physics, int ventId) => FallenAngelCanVent.GetBool();
    public override bool CanClickUseVentButton => FallenAngelCanVent.GetBool();
    public bool CanUseSabotageButton() => FallenAngelCanUseSabotage.GetBool();

    public override string MeetingAddMessage() => FallenAngelShowNotification.GetBool() ? $"<color={RoleInfo.RoleColorCode}>" + "FallenAngelNotification".GetString() + "</color>" : "";

    public override void CheckWinner(GameOverReason reason)
    {
        if (Player.IsAlive() && PlayerCatch.AllAlivePlayerControls.Where(p => p.GetCustomRole().IsCrewmate()).Count() == 0 && CustomWinnerHolder.WinnerTeam is not CustomWinner.Crewmate)
            CustomWinnerHolder.ResetAndSetAndChWinner(CustomWinner.FallenAngel, Player.PlayerId, false, CustomRoles.FallenAngel);
    }

    public static bool IsCounting() => PlayerCatch.AllAlivePlayerControls.Where(p => p.GetCustomRole().IsCrewmate()).Count() == 0;
}

// なれはて
public sealed class Wretch : RoleBase, IAdditionalWinner
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Wretch),
            player => new Wretch(player),
            CustomRoles.Wretch,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Neutral,
            10007200,
            null,
            "wth",
            "#5d3200",
            isTohfRole: true
        );

    public Wretch(PlayerControl player)
    : base(
        RoleInfo,
        player,
        () => HasTask.False
    )
    {

    }

    public override void OverrideDisplayRoleNameAsSeer(PlayerControl seen, ref bool enabled, ref UnityEngine.Color roleColor, ref string roleText, ref bool addon)
    {
        var role = seen.GetCustomRole();
        enabled = true;
        roleColor = role.GetRoleInfo().RoleColor;
        roleText = UtilsRoleText.GetRoleName(role);
        addon = false;
    }

    public override void OnStartMeeting()
    {
        if (!AmongUsClient.Instance.AmHost) return;
        if (Player.IsAlive()) Player.Suicide(deathReason: CustomDeathReason.Ascension);
    }

    public bool CheckWin(ref CustomRoles winnerRole) => Player.IsAlive() && winnerRole.IsCrewmate();
}

// 大天使
public sealed class Archangel : RoleBase, IKiller, ISchrodingerCatOwner
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Archangel),
            player => new Archangel(player),
            CustomRoles.Archangel,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Neutral,
            10007250,
            null,
            "arcl",
            "#9dd9ff",
            isTohfRole: true,
            Desc: () => string.Format("ArchangelDesc".GetString(), ArchangelSpeed.GetFloat()),
            isDesyncImpostor: true
        );

    public Archangel(PlayerControl player)
    : base(
        RoleInfo,
        player,
        () => HasTask.False
    )
    {

    }

    public ISchrodingerCatOwner.TeamType SchrodingerCatChangeTo => ISchrodingerCatOwner.TeamType.Crew;
    public bool CanUseSabotageButton() => false;
    public override bool CanClickUseVentButton => false;
    public override bool OnEnterVent(PlayerPhysics physics, int ventId) => false;
    public override bool CanVentMoving(PlayerPhysics physics, int ventId) => false;
    public bool CanUseKillButton() => true;
    public float CalculateKillCooldown() => ArchangelKillCooldown.GetFloat();

    public override void OverrideDisplayRoleNameAsSeen(PlayerControl seer, ref bool enabled, ref UnityEngine.Color roleColor, ref string roleText, ref bool addon)
    {
        enabled = true;
        roleColor = RoleInfo.RoleColor;
        roleText = UtilsRoleText.GetRoleName(CustomRoles.Archangel);
        addon = false;
    }

    public override void AfterMeetingTasks() => Main.AllPlayerSpeed[Player.PlayerId] = ArchangelSpeed.GetFloat();
    public override RoleTypes? AfterMeetingRole => RoleTypes.Impostor;
}