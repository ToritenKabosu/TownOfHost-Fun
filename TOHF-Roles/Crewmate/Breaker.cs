// 考案: ぷりんさん
using System.Collections.Generic;
using AmongUs.GameOptions;
using TownOfHost.Roles.Core;
using UnityEngine;

namespace TownOfHost.Roles.Crewmate;

internal class Breaker : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
    SimpleRoleInfo.Create(
    typeof(Breaker),
    player => new Breaker(player),
    CustomRoles.Breaker,
    () => UsingPet.GetBool() ? RoleTypes.Crewmate : RoleTypes.Engineer,
    CustomRoleTypes.Crewmate,
    10002700,
    SetupOptionItem,
    "br",
    "#e07e69",
    OptionSort: (10, 200),
    //from: From.Purin,
    introSound: () => GetIntroSound(RoleTypes.Shapeshifter),
    isTohfRole: true,
    Desc: () => string.Format("BreakerDesc".GetString(), (UsingPet.GetBool() ? "PettingButton" : "EngiEnterVent").GetString())
    );
    public Breaker(PlayerControl player)
    : base(
        RoleInfo,
        player
    )
    {
        cd = float.MinValue;
        count = 0;
        CustomRoleManager.LowerOthers.Add(GetLowerTextOthers);
        target = null;

        Awakened = !OptAwakening.GetBool();
    }

    public override void OnDestroy()
    {
        CustomRoleManager.LowerOthers.Remove(GetLowerTextOthers);
    }

    enum Opts
    {
        RequiredTasks,
        AffectNeutralRoles,
        BreakCooldown,
        RequiredTasksCount
    }

    static OptionItem RequiredTasks;
    static OptionItem RequiredTasksCount;
    static OptionItem MaxSkillUsage;
    static OptionItem AffectNeutralRoles;
    static OptionItem Cooldown;
    static OptionItem UsingPet;
    static OptionItem OptAwakening;
    static OptionItem OptAwakeningTaskcount;

    float cd;
    byte count;
    PlayerControl target;
    bool Awakened;

    private static void SetupOptionItem()
    {
        RequiredTasks = BooleanOptionItem.Create(RoleInfo, 10, Opts.RequiredTasks, true, false);
        RequiredTasksCount = IntegerOptionItem.Create(RoleInfo, 11, Opts.RequiredTasksCount, new(0, 30, 1), 6, false, parent: RequiredTasks);
        MaxSkillUsage = UtilsF.SkillMaximumCountsOpt_Game(RoleInfo, 12, 2);
        AffectNeutralRoles = BooleanOptionItem.Create(RoleInfo, 13, Opts.AffectNeutralRoles, true, false);
        Cooldown = UtilsF.SkillCdOpt(RoleInfo, 14, Opts.BreakCooldown, 35);
        OptAwakening = BooleanOptionItem.Create(RoleInfo, 15, GeneralOption.TaskAwakening, false, false);
        OptAwakeningTaskcount = IntegerOptionItem.Create(RoleInfo, 16, GeneralOption.AwakeningTaskcount, new(1, 255, 1), 5, false, OptAwakening);
        UsingPet = BooleanOptionItem.Create(RoleInfo, 17, UtilsF.OptsF.UsingPetVent, false, false);
    }

    public override void ApplyGameOptions(IGameOptions opt)
    {
        if (!UsingPet.GetBool())
        {
            AURoleOptions.EngineerCooldown = Cooldown.GetFloat();
            AURoleOptions.EngineerInVentMaxTime = 0.5f;
        }
    }
    public override bool OnEnterVent(PlayerPhysics physics, int ventId)
    {
        Break();
        return false;
    }

    public void OnPetButton(PlayerControl pc) => Break();

    public override bool CanVentMoving(PlayerPhysics physics, int ventId) => false;
    // cd管理
    public override void OnSpawn(bool initialState = false)
    {
        if (UsingPet.GetBool()) cd = Cooldown.GetFloat();
    }
    public override void OnStartMeeting()
    {
        cd = float.MinValue;
    }
    public override void OnFixedUpdate(PC player)
    {
        if (cd > 0)
        {
            cd -= Time.fixedDeltaTime;
            if (cd <= 0) cd = 0;
        }
    }

    private void Break()
    {
        if (!Awakened) return;
        if (cd > 0) return;
        if (RequiredTasks.GetBool() && !MyTaskState.HasCompletedEnoughCountOfTasks(RequiredTasksCount.GetInt())) return;
        if (count == MaxSkillUsage.GetInt()) return;

        var targetId = AffectNeutralRoles.GetBool() ? Player.GetNearestCanKillPlayer() : Player.GetNearestImpPlayer();
        if (targetId == 254)
        {
            Player.RpcProtectedMurderPlayer(Player);
            Player.RpcResetAbilityCooldown();
            LogInfo($"(アビリティクールリセット count: {count})");
            count++;
            return;
        }
        target = targetId.GetPlayerControl();

        if (target is null)
        {
            LogWarn($"targetがnull");
            return;
        }

        target.ResetKillCooldown();
        target.RpcResetAbilityCooldown();
        target.RpcProtectedMurderPlayer();

        Player.RpcProtectedMurderPlayer(Player);
        Player.RpcResetAbilityCooldown();
        LogInfo($"アビリティクールリセット count: {count}");
        count++;

        UtilsGameLog.AddGameLog("Break", string.Format("GameLog.Break".GetString(), Utils.GetPlayerColor(target, true), target.GetCustomRole(), target.GetRoleColorCode()));
        UtilsGameLog.AddGameLogsub($"\n\t⇐ {Utils.GetPlayerColor(Player, true)}");

        Achievements.RpcCompleteAchievement(Player.PlayerId, 0, achievements[0]);

        var _count = count;
        _ = new LateTask(() =>
        {
            // 連続で使われていた場合キャンセル
            if (_count != count) target = null;

        }, 8f, "Breaker notify deley");
    }
    public string GetLowerTextOthers(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false, bool isForHud = false)
    {
        if (seer == null && seen == null) return string.Empty;

        seen ??= seer;
        seer ??= seen;

        if (target == null || seen == null || seer == null) return string.Empty;

        if (seen.PlayerId != target.PlayerId || seer.PlayerId != seen.PlayerId) return string.Empty;

        return isForHud ? "" : "<size=50%>" + "BreakerBreakNotification".GetString() + "</size>";
    }

    public override string GetProgressText(bool comms = false, bool GameLog = false)
        => Utils.ColorString(MaxSkillUsage.GetInt() - count != 0 ? Color.cyan : Color.gray, $"({MaxSkillUsage.GetInt() - count})")
        + (UsingPet.GetBool() ? Utils.ColorString(cd > 0 ? Color.gray : Color.cyan, $"{{{Mathf.Floor(cd)}}}") : "");

    public override bool OverrideAbilityButton(out string text)
    {
        text = "Shema.Breaker_Ability";
        return true;
    }

    // 自覚設定
    public override CustomRoles Misidentify() => Awakened ? CustomRoles.NotAssigned : CustomRoles.Crewmate;
    public override bool OnCompleteTask(uint taskid)
    {
        if (MyTaskState.HasCompletedEnoughCountOfTasks(OptAwakeningTaskcount.GetInt()))
        {
            if (!Awakened)
                if (!Utils.RoleSendList.Contains(Player.PlayerId))
                    Utils.RoleSendList.Add(Player.PlayerId);
            Awakened = true;
        }
        return true;
    }

    public static Dictionary<int, Achievement> achievements = new();
    [Attributes.DelayPluginModuleInitializer]
    public static void Load()
    {
        var a1 = new Achievement(RoleInfo, 0, 0, 0, Difficulty.Bronze);
        achievements.Add(0, a1);
    }
}