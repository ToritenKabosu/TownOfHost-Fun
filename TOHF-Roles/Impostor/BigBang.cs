using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using UnityEngine;

namespace TownOfHost.Roles.Impostor;

public sealed class BigBang : RoleBase, IImpostor, IUsePhantomButton
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(BigBang),
            player => new BigBang(player),
            CustomRoles.BigBang,
            () => RoleTypes.Phantom,
            CustomRoleTypes.Impostor,
            10000000,
            SetupOptionItem,
            "Bb",
            OptionSort: (3, 201),
            Desc: () =>
            !ShowWarn.GetBool() ?
            "BigBangInfoLong".GetString() :
            string.Format("BigBangDesc".GetString(), WarnTime.GetInt()),
            isTohfRole: true
        );
    public BigBang(PlayerControl player)
    : base(
        RoleInfo,
        player
    )
    {
        kRoom = null;
        warn = -10f;
        clicked = false;
    }

    enum Opts
    {
        BigBangCooldown,
        BigBangCanKillImp,
        BigBangCanKillMad,
        BigBangShowWarn,
        BigBangWarnTime,
        UnconditionalBigBang
    }

    static OptionItem Cooldown;
    static OptionItem CanKillImp;
    static OptionItem CanKillMad;
    static OptionItem UnconditionalKill;
    static OptionItem ShowWarn;
    static OptionItem WarnTime;

    PlainShipRoom kRoom; // ビッグバンがいる部屋
    float warn; // 警告残り時間
    bool clicked; // 連打する人がいたので(連打するとビッグバンが死なない

    private static void SetupOptionItem()
    {
        Cooldown = IntegerOptionItem.Create(RoleInfo, 10, Opts.BigBangCooldown, new(5, 60, 5), 35, false)
            .SetValueFormat(OptionFormat.Seconds);

        CanKillImp = BooleanOptionItem.Create(RoleInfo, 11, Opts.BigBangCanKillImp, true, false);

        CanKillMad = BooleanOptionItem.Create(RoleInfo, 12, Opts.BigBangCanKillMad, true, false);

        UnconditionalKill = UtilsF.BoolOpt(RoleInfo, 16, Opts.UnconditionalBigBang, false);

        ShowWarn = BooleanOptionItem.Create(RoleInfo, 13, Opts.BigBangShowWarn, true, false);

        WarnTime = UtilsF.DurationOpt(RoleInfo, 14, Opts.BigBangWarnTime, 2, ShowWarn);
    }

    public override void ApplyGameOptions(IGameOptions opt)
    {
        AURoleOptions.PhantomCooldown = Cooldown.GetFloat();
    }

    public override void AfterMeetingTasks()
    {
        base.AfterMeetingTasks();
    }

    public override string GetAbilityButtonText() => GetString("BigBangAblitytext");
    public void OnClick(ref bool resetkillcooldown, ref bool? fall)
    {
        fall = true;
        resetkillcooldown = true;
        if (clicked) return;
        clicked = true;
        if (!ShowWarn.GetBool())
            BigBangAbility();
        else
        {
            warn = WarnTime.GetFloat();
            kRoom = Player.GetPlainShipRoom();
            var kSpeed = Player.GetSpeed();
            Player.RpcChangeSpeed(Main.MinSpeed);
            _ = new LateTask(() =>
            {
                if (!GameStates.IsInTask || Player == null)
                {
                    Player?.RpcChangeSpeed(kSpeed);
                    return;
                }
                BigBangAbility();
                _ = new LateTask(() =>
                {
                    Player.RpcChangeSpeed(kSpeed);
                }, 1f, "Bigbang change speed");

            }, warn, "BigBang warn");
        }
    }
    private void BigBangAbility()
    {
        _ = new LateTask(() =>
        {
            if (!GameStates.IsInTask || Player == null) return;
            var roomMap = ShipStatus.Instance?.AllRooms;
            if (roomMap == null) return;

            var myRoom = roomMap.FirstOrDefault(r => r?.roomArea && Player.Collider.IsTouching(r.roomArea));
            if (myRoom == null)
            {
                LogWarn($"{Player.GetRealName()}の部屋を取得できませんでした");
                clicked = false;
                return;
            }

            LogInfo($"{Player.GetRealName()}の部屋は {myRoom?.RoomId} です");

            var killcount = 0;
            foreach (var pc in PlayerCatch.AllAlivePlayerControls)
            {
                var pcRoom = roomMap.FirstOrDefault(r => r?.roomArea && pc.Collider.IsTouching(r.roomArea));

                LogInfo($"{pc.GetRealName()}の部屋は {pcRoom?.RoomId} です => キル対象: {pcRoom == myRoom}");

                if (pcRoom != myRoom) continue;

                var role = pc.GetCustomRole();

                if (role.IsImpostor() &&
                !CanKillImp.GetBool() &&
                pc.PlayerId != Player.PlayerId) continue;

                if (role.IsMadmate() && !CanKillMad.GetBool()) continue;
                if (!pc.CheckIfCanKill() && !UnconditionalKill.GetBool()) continue;

                Player.Suicide(pc, CustomDeathReason.BigBang);

                UtilsGameLog.AddGameLog("BigBang", string.Format("GameLog.BigBang".GetString(), Utils.GetPlayerColor(pc, true), $"<color={pc.GetRoleColorCode()}>{pc.GetCustomRole().ToString()}</color>"));
                UtilsGameLog.AddGameLogsub($"\n\t⇐ {Utils.GetPlayerColor(Player, true)}");

                LogInfo($"{pc.GetRealName()} を巻き込んだ");

                killcount++;
                if (pc.GetCustomRole().IsImpostor()) Achievements.RpcCompleteAchievement(Player.PlayerId, 0, achievements[1]);
            }
            if (killcount == 1) Achievements.RpcCompleteAchievement(Player.PlayerId, 0, achievements[2]);
            Achievements.RpcCompleteAchievement(Player.PlayerId, 0, achievements[0]);

        }, 0.3f, "BigBang wait");
    }
    public override bool OverrideAbilityButton(out string text)
    {
        text = "ToritenAndKabosu.BigBang_Ability";
        return true;
    }

    public override void OnFixedUpdate(PlayerControl player)
    {
        if (warn <= 0) return;
        warn -= Time.fixedDeltaTime;
        if (warn < 0) warn = 0f;
        // 整数に近いかどうか
        if (Enumerable.Range(1, 200).Any(i => warn.IsCloseToInteger(i)))
        {
            foreach (var pc in PlayerControl.AllPlayerControls.ToArray().Where(p => p != null && p.IsAlive() && p.PlayerId <= 15 && p.Collider.IsTouching(kRoom.roomArea)))
            {
                pc.KillFlash();
            }
        }
    }

    public static Dictionary<int, Achievement> achievements = new();
    [Attributes.DelayPluginModuleInitializer]
    public static void Load()
    {
        var n1 = new Achievement(RoleInfo, 0, 0, 0, Difficulty.Bronze);
        var n2 = new Achievement(RoleInfo, 1, 0, 0, Difficulty.Bronze, true);
        var s1 = new Achievement(RoleInfo, 2, 0, 0, Difficulty.Silver, true);
        achievements.Add(0, n1);
        achievements.Add(1, n2);
        achievements.Add(2, s1);
    }
}