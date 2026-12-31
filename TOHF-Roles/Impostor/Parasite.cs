using System;
using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using UnityEngine;

namespace TownOfHost.Roles.Impostor;

// 問題があればIKillerにしてみる
public sealed class Parasite : RoleBase, IImpostor, IUsePhantomButton, ISystemTypeUpdateHook
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Parasite),
            player => new Parasite(player),
            CustomRoles.Parasite,
            () => RoleTypes.Phantom,
            CustomRoleTypes.Impostor,
            10006000,
            SetupOptionItem,
            "pr",
            OptionSort: (6, 204),
            isTohfRole: true,
            Desc: () => string.Format("ParasiteDesc".GetString(), PercentageOfBuff.GetInt())
        );

    public Parasite(PlayerControl player)
    : base(
        RoleInfo,
        player
    )
    {
        parasitismTarget = 255;
        hijackImp = null;
        isCrewCount = false;
        canfixsabotage = true;

        gaveBuff = false;
    }

    enum Op
    {
        KillCDParasite,
        ParasiteCD,
        GiveNotvoterAfterParasitism,
        CantFixSabotageAfterParasitism,
        OverrideTasksAfterParasitism,
        PercentageOfBuff,
        KillCDHijackImpostor
    }

    public static OptionItem
        KillCD,
        AbilityCD,
        GiveNotvoterAfterParasitism,
        CantFixSabotageAfterParasitism,
        //OverrideTasksAfterParasitism,
        PercentageOfBuff,
        KillCDHijackImpostor
        ;

    byte parasitismTarget; // 寄生対象
    HijackImpostor hijackImp; // 寄生済み対象
    public bool isCrewCount;

    bool canfixsabotage;

    private static void SetupOptionItem()
    {
        KillCD = UtilsF.SkillCdOpt(RoleInfo, 10, Op.KillCDParasite, 40);
        AbilityCD = UtilsF.SkillCdOpt(RoleInfo, 11, Op.ParasiteCD, 30);
        GiveNotvoterAfterParasitism = UtilsF.BoolOpt(RoleInfo, 12, Op.GiveNotvoterAfterParasitism, false);
        CantFixSabotageAfterParasitism = UtilsF.BoolOpt(RoleInfo, 13, Op.CantFixSabotageAfterParasitism, false);
        //OverrideTasksAfterParasitism = UtilsF.BoolOpt(RoleInfo, 14, Op.OverrideTasksAfterParasitism, false);
        PercentageOfBuff = IntegerOptionItem.Create(RoleInfo, 15, Op.PercentageOfBuff, new(0, 100, 5), 80, false).SetValueFormat(OptionFormat.Percent);
        KillCDHijackImpostor = UtilsF.SkillCdOpt(RoleInfo, 16, Op.KillCDHijackImpostor, 35);
    }

    // 寄生前(インポスターモード)

    public override void ApplyGameOptions(IGameOptions opt)
    {
        AURoleOptions.PhantomCooldown = AbilityCD.GetFloat();
    }
    public float CalculateKillCooldown() => KillCD.GetFloat();

    public void OnClick(ref bool AdjustKillCooldown, ref bool? ResetCooldown)
    {
        var target = Player.GetKillTarget(true);
        if (target == null || parasitismTarget != 255)
        {
            AdjustKillCooldown = false;
            ResetCooldown = false;
            return;
        }
        parasitismTarget = target.PlayerId;
        Player.RpcProtectedMurderPlayer();
        Player.RpcProtectedMurderPlayer(target);
    }

    public override string MeetingAddMessage()
        => parasitismTarget != 255 ? "ParasiteParasirismMsg".GetString() : "";

    public override void AfterMeetingTasks()
    {
        if (parasitismTarget != 255)
        {
            var tar = parasitismTarget.GetPlayerControl();
            tar.RpcSetCustomRole(CustomRoles.HijackImpostor, log: true);
            _ = new LateTask(() =>
            {
                hijackImp = (HijackImpostor)tar.GetRoleClass();
                isCrewCount = true;

                // NotVoter付与で投票不可に
                if (GiveNotvoterAfterParasitism.GetBool() && !Player.Is(CustomRoles.Notvoter))
                    Player.RpcSetCustomRole(CustomRoles.Notvoter, log: true);

                canfixsabotage = !CantFixSabotageAfterParasitism.GetBool();

                // 0%だった場合即付与
                if (AmongUsClient.Instance.AmHost && PercentageOfBuff.GetInt() == 0)
                    GiveBuff();

                _ = new LateTask(() =>
                {
                    if (!Player || !GameStates.IsInGame) return;
                    var state = Player.GetState();
                    if (state == null) return;
                    state.taskState ??= new();
                    state.InitTask(Player);
                    if (AmongUsClient.Instance.AmHost)
                    {
                        Player.Data.RpcSetTasks(Array.Empty<byte>()); //タスクを再配布
                        Player.SyncSettings();
                    }
                    UtilsNotifyRoles.NotifyRoles();

                }, 3f, "RpcSetTasks");

            }, 0.8f, $"Parasitism_{tar}");
            LogInfo($"{tar.GetRealName()}に寄生完了");

            Achievements.RpcCompleteAchievement(Player.PlayerId, 0, achievements[0]);
            if (tar.GetCustomRole().IsMadmate()) Achievements.RpcCompleteAchievement(Player.PlayerId, 0, achievements[1]);
            if (tar.IsCanKillPlayer() && tar.GetCustomRole().IsCrewmate()) Achievements.RpcCompleteAchievement(Player.PlayerId, 0, achievements[2]);
        }
    }

    public override RoleTypes? AfterMeetingRole => isCrewCount || parasitismTarget != 255 ? RoleTypes.Crewmate : RoleTypes.Phantom;

    public override bool VotingResults(ref NetworkedPlayerInfo Exiled, ref bool IsTie, Dictionary<byte, int> vote, byte[] mostVotedPlayers, bool ClearAndExile)
    {
        if (Exiled == null) return false;
        if (Exiled.Is(Player)) return false;
        // 後追い
        if (Exiled.PlayerId == parasitismTarget)
        {
            Player.SetDeathReason(CustomDeathReason.FollowingSuicide);
            Player.RpcMeetingKill(Player);
            Player.SetRealKiller(Player);
            Player.SetDead();
            LogInfo($"{PlayerName}が後追い");
        }

        return false;
    }

    public override string GetAbilityButtonText()
        => "ParasiteAbilitytext".GetString();

    // 寄生後(クルーモード)

    bool gaveBuff;

    // サボタージュが直せない
    public bool UpdateReactorSystem(ReactorSystemType reactorSystem, byte amount) => canfixsabotage;
    public bool UpdateHeliSabotageSystem(HeliSabotageSystem heliSabotageSystem, byte amount) => canfixsabotage;
    public bool UpdateLifeSuppSystem(LifeSuppSystemType lifeSuppSystem, byte amount) => canfixsabotage;
    public bool UpdateHudOverrideSystem(HudOverrideSystemType hudOverrideSystem, byte amount) => canfixsabotage;
    public bool UpdateHqHudSystem(HqHudSystemType hqHudSystemType, byte amount) => canfixsabotage;
    public bool UpdateSwitchSystem(SwitchSystem switchSystem, byte amount) => canfixsabotage;

    // タスク完了時のバフ
    public override bool OnCompleteTask(uint taskid)
    {
        var percentage = ((float)MyTaskState.CompletedTasksCount / MyTaskState.AllTasksCount) * 100f;
        if (!gaveBuff && hijackImp != null && percentage > PercentageOfBuff.GetFloat())
            GiveBuff();
        return true;
    }

    void GiveBuff()
    {
        if (!AmongUsClient.Instance.AmHost) return;
        gaveBuff = true;
        var addons = EnumHelper.GetAllValues<CustomRoles>().Where(role => !hijackImp.Player.Is(role) && role.IsBuffAddon()).ToArray();
        if (addons.Count() <= 0)
        {
            LogInfo($"{hijackImp.PlayerName}はすべてのバフ属性を持っていたらしい....");
            return;
        }
        var addon = addons[IRandom.Instance.Next(addons.Count())];
        hijackImp.Player.RpcSetCustomRole(addon);
        LogInfo("バフ付与");
    }

    public override void OverrideDisplayRoleNameAsSeer(PlayerControl seen, ref bool enabled, ref Color roleColor, ref string roleText, ref bool addon)
    {
        if (seen.PlayerId == (hijackImp?.Player.PlayerId ?? 255))
        {
            enabled = true;
            var info = HijackImpostor.RoleInfo;
            roleColor = info.RoleColor;
            roleText = info.RoleName.GetStringV2();
            addon = false;
            return;
        }
    }

    public override bool GetTemporaryName(ref string name, ref bool NoMarker, bool isForMeeting, PlayerControl seer, PlayerControl seen = null)
    {
        seen ??= seer;
        if (seen.PlayerId == (hijackImp?.Player.PlayerId ?? 255))
            name = $"<color={HijackImpostor.RoleInfo.RoleColorCode}>{hijackImp.PlayerName}</color>";
        return false;
    }

    public override void OnExileWrapUp(NetInfo exiled, ref bool DecidedWinner)
    {
        if (Is(exiled.GetPlayerControl())) parasitismTarget = 255;
    }

    public static Dictionary<int, Achievement> achievements = new();
    [Attributes.DelayPluginModuleInitializer]
    public static void Load()
    {
        var a1 = new Achievement(RoleInfo, 0, 0, 0, Difficulty.Bronze);
        var a2 = new Achievement(RoleInfo, 1, 0, 0, Difficulty.Bronze);
        var a3 = new Achievement(RoleInfo, 2, 0, 0, Difficulty.Bronze);
        achievements.Add(0, a1);
        achievements.Add(1, a2);
        achievements.Add(2, a3);
    }
}
