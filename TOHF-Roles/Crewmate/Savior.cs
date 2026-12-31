// 考案: ぷりんさん
using System.Collections.Generic;
using AmongUs.GameOptions;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using UnityEngine;

namespace TownOfHost.Roles.Crewmate;

public sealed class Savior : RoleBase, IKiller
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Savior),
            player => new Savior(player),
            CustomRoles.Savior,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            10002500,
            SetupOptionItem,
            "sv",
            "#f3fbd8",
            (11, 200),
            true,
            isTohfRole: true
        );
    public Savior(PlayerControl player)
    : base(
        RoleInfo,
        player
    )
    {
        Counts = 0;
        SaviorMode = false;
        canOverrideKillButton = true;
    }

    enum Opts
    {
        SalvationCooldown,
        MaximumSalvationCounts,
        CanSaveLovers
    }

    public static OptionItem SaveCooldown;
    public static OptionItem MaximumSalvationCounts;
    static OptionItem CanSaveLovers;



    byte Counts;
    bool SaviorMode;
    bool canOverrideKillButton;

    private static void SetupOptionItem()
    {
        SaveCooldown = FloatOptionItem.Create(RoleInfo, 10, Opts.SalvationCooldown, new(0f, 180f, 1f), 35f, false)
            .SetValueFormat(OptionFormat.Seconds);

        MaximumSalvationCounts = IntegerOptionItem.Create(RoleInfo, 11, Opts.MaximumSalvationCounts, new(1, 10, 1), 1, false);

        CanSaveLovers = UtilsF.BoolOpt(RoleInfo, 12, Opts.CanSaveLovers, true);

        OverrideTasksData.Create(RoleInfo, 13);
    }

    public bool CanUseKillButton() => Player.IsAlive() && IsTaskFinished;

    public override bool OnInvokeSabotage(SystemTypes systemType) => false;
    public override bool CanClickUseVentButton => false;
    public bool CanUseSabotageButton() => false;
    public override void ApplyGameOptions(IGameOptions opt) => opt.SetVision(false);
    public float CalculateKillCooldown() => SaveCooldown.GetFloat();
    public override void OnFixedUpdate(PlayerControl player)
    {
        if (SaviorMode) return;
        if (IsTaskFinished)
        {
            Player.RpcProtectedMurderPlayer();
            SaviorMode = true;

            SwitchImpostor();

            LogInfo($"全タスクを終わらせた");
        }
    }
    /*
    public override bool OnCompleteTask(uint taskid)
    {
        
        _ = new LateTask(() =>
        {
            if (SaviorMode[Player.PlayerId]) return;

            if (MyTaskState.AllTasksCount - MyTaskState.RemainingTasksCount != 0 && !SaviorMode[Player.PlayerId])
            {
                Player.RpcProtectedMurderPlayer();
                SaviorMode[Player.PlayerId] = true;
                SwitchImpostor();
                LogInfo($"全タスクを終わらせた");
                
            }

        }, 0.2f, "");
        return true;

    }
    */
    public override bool OnEnterVent(PlayerPhysics physics, int ventId)
    {
        return false;
    }
    public void OnCheckMurderAsKiller(MurderInfo info)
    {
        if (!Is(info.AttemptKiller) || !IsTaskFinished) return;

        info.DoKill = false;

        if (Counts >= MaximumSalvationCounts.GetInt())
        {
            LogInfo("救済回数上限に達しています");
            return;
        }

        var target = info.AttemptTarget;

        if (target.GetCustomRole().IsCrewmate() || (target.IsLovers() && !CanSaveLovers.GetBool()))
        {
            Player.Suicide(Player, CustomDeathReason.Rebound);
            LogInfo($"{Player.GetRealName().RemoveHtmlTags()}が{target.GetRealName().RemoveHtmlTags()}を救済しようとしたがクルーだったので自爆");
            Achievements.RpcCompleteAchievement(Player.PlayerId, 0, achievements[1]);
            return;
        }

        Save(target);
    }

    // 救済処理
    private void Save(PlayerControl target)
    {
        Counts++;

        if (target.IsLovers())
        {
            target.ExplosionLovers();
            target.RpcSetCustomRole(CustomRoles.Crewmate);
        }
        else
        {
            target.RpcSetCustomRole(CustomRoles.Crewmate);
        }

        Player.RpcProtectedMurderPlayer(Player, target);
        Player.RpcProtectedMurderPlayer(Player);

        Achievements.RpcCompleteAchievement(Player.PlayerId, 0, achievements[0]);

        LogInfo($"{Player.GetRealName().RemoveHtmlTags()}が{target.GetRealName().RemoveHtmlTags()}を救済した！");
    }

    private void SwitchImpostor()
    {
        RoleTypes type = RoleTypes.Impostor;

        foreach (var pc in PlayerCatch.AllAlivePlayerControls)
        {
            var role = pc.GetCustomRole();
            if (Is(pc))
                pc.RpcSetRoleDesync(type, Player.GetClientId());
            if (!Is(pc))
                pc.RpcSetRoleDesync(RoleTypes.Scientist, Player.GetClientId());
        }

        if (Is(PlayerControl.LocalPlayer))
        {
            PlayerControl.LocalPlayer.StartCoroutine(PlayerControl.LocalPlayer.CoSetRole(type, Main.SetRoleOverride));
            RoleManager.Instance.SetRole(PlayerControl.LocalPlayer, type);
        }
    }
    public override void OnSpawn(bool initialState = false)
    {
        _ = new LateTask(() =>
        {
            if (IsTaskFinished)
                SwitchImpostor();
            canOverrideKillButton = true;
        }, 2f);
    }

    public override string GetProgressText(bool comms = false, bool GameLog = false)
        => Utils.ColorString(MaximumSalvationCounts.GetInt() - Counts != 0 ? Color.cyan : Color.gray, $"({MaximumSalvationCounts.GetInt() - Counts})");

    public override void OnStartMeeting() => canOverrideKillButton = false;

    public override bool OverrideAbilityButton(out string text)
    {
        text = "ToritenAndKabosu.Savior_Ability";
        return IsTaskFinished && canOverrideKillButton;
    }

    public static Dictionary<int, Achievement> achievements = new();
    [Attributes.DelayPluginModuleInitializer]
    public static void Load()
    {
        var a1 = new Achievement(RoleInfo, 0, 0, 0, Difficulty.Bronze);
        var a2 = new Achievement(RoleInfo, 1, 0, 0, Difficulty.Bronze);
        achievements.Add(0, a1);
        achievements.Add(1, a2);
    }
}
