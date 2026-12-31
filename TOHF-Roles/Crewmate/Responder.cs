using System.Collections.Generic;
using AmongUs.GameOptions;
using TownOfHost.Roles.Core;
using UnityEngine;

namespace TownOfHost.Roles.Crewmate;

public sealed class Responder : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Responder),
            player => new Responder(player),
            CustomRoles.Responder,
            () => RoleTypes.Engineer,
            CustomRoleTypes.Crewmate,
            10004100,
            SetupOptionItem,
            "rs",
            "#c9a2ff",
            (5, 201),
            isTohfRole: true
        );
    public Responder(PlayerControl player)
    : base(
        RoleInfo,
        player
    )
    {
        duration = 0f;
        count = (byte)MaxResponds.GetInt();
        TimeDifference = (255, 255, 0f);

        CustomRoleManager.OnMurderPlayerOthers.Add(OnMurderPlayerAsOthers);
    }

    public override void OnDestroy()
    {
        CustomRoleManager.OnMurderPlayerOthers.Remove(OnMurderPlayerAsOthers);
    }

    enum Opts
    {
        RespondCooldown,
        RespondDuration,
        KillerIsAwareOfResponse,// レスポンド成功時、キラーにレスポンドの成功を通知
        ResponseTimeDifference,
        ResponderTimeDifference,
        ResponderRandomTimeDifference
    }

    public static OptionItem
        RespondCooldown,
        MaxResponds,
        RespondDuration,
        KillerIsAwareOfResponse,
        ResponseTimeDifference,
        ResponderTimeDifference,
        ResponderRandomTimeDifference;

    (byte killer, byte target, float time) TimeDifference;
    float duration;
    byte count;


    private static void SetupOptionItem()
    {
        RespondCooldown = UtilsF.SkillCdOpt(RoleInfo, 10, Opts.RespondCooldown, 35);

        MaxResponds = UtilsF.SkillMaximumCountsOpt_Game(RoleInfo, 11, 2);

        RespondDuration = UtilsF.DurationOpt(RoleInfo, 12, Opts.RespondDuration, 12);

        KillerIsAwareOfResponse = UtilsF.BoolOpt(RoleInfo, 13, Opts.KillerIsAwareOfResponse, false);

        ResponseTimeDifference = UtilsF.BoolOpt(RoleInfo, 14, Opts.ResponseTimeDifference, false);

        ResponderTimeDifference = UtilsF.DurationOpt(RoleInfo, 15, Opts.ResponderTimeDifference, 3, ResponseTimeDifference);

        ResponderRandomTimeDifference = UtilsF.DurationOpt(RoleInfo, 16, Opts.ResponderRandomTimeDifference, 3, ResponseTimeDifference);
    }

    public override void ApplyGameOptions(IGameOptions opt)
    {
        AURoleOptions.EngineerCooldown = RespondCooldown.GetFloat();
    }

    public override bool OnEnterVent(PlayerPhysics physics, int ventId)
    {
        if (count != 0 && duration == 0f)
        {
            duration = RespondDuration.GetFloat();
            count--;
            LogInfo("レスポンドモードに移行!!");
        }
        return false;
    }

    private void OnMurderPlayerAsOthers(MurderInfo info)
    {
        if (duration > 0f && TimeDifference.killer == 255 && TimeDifference.time <= 0f)
        {
            if (ResponseTimeDifference.GetBool())
            {
                var random = new System.Random();
                TimeDifference = (info.AttemptKiller.PlayerId, info.AttemptTarget.PlayerId, ResponderTimeDifference.GetFloat() + (ResponderRandomTimeDifference.GetFloat() * random.NextSingle()));
            }
            else
            {
                Response(info.AttemptKiller,  info.AttemptTarget);
            }
        }
    }
    void Response(PC killer, PC target)
    {
        ReportDeadBodyPatch.ExReportDeadBody(Player, target.Data, false);
        UtilsGameLog.AddGameLog("Respond", string.Format("GameLog.ResponderReport".GetString(), Utils.GetPlayerColor(target)));
        UtilsGameLog.AddGameLogsub($"\n\t┗ {Utils.GetPlayerColor(Player, true)}");

        if (KillerIsAwareOfResponse.GetBool())
        {
            _ = new LateTask(() =>
            {
                "ResponderRespondMsg".GetString().SendMessage(killer.PlayerId);
            }, 3f, "Responder RespondNotify");
        }

        Achievements.RpcCompleteAchievement(Player.PlayerId, 0, achievements[0]);
    }

    public override void OnFixedUpdate(PlayerControl player)
    {
        if (duration > 0f)
        {
            duration -= Time.fixedDeltaTime;
            if (duration <= 0f)
            {
                duration = 0f;
                Player.RpcResetAbilityCooldown();
                Player.RpcProtectedMurderPlayer(Player);
            }
        }
        if (TimeDifference.time > 0f)
        {
            TimeDifference.time -= Time.fixedDeltaTime;
            if (TimeDifference.time <= 0f)
            {
                var killer = TimeDifference.killer.GetPlayerControl();
                var target = TimeDifference.target.GetPlayerControl();
                if (killer != null && target != null)
                    Response(killer, target);
                TimeDifference = (255, 255, 0f);
            }
        }
    }

    public override string GetAbilityButtonText() => "ResponderAbilitytext".GetString();
    public override bool OverrideAbilityButton(out string text)
    {
        text = "ToritenAndKabosu.Responder_Ability";
        return true;
    }
    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        if (Is(seen))
        {
            return duration == 0f ? "" : $" {{{Mathf.Ceil(duration)}}}";
        }
        return "";
    }

    public override string GetProgressText(bool comms = false, bool GameLog = false)
        => Utils.ColorString(count != 0 ? Color.cyan : Color.gray, $"({count})");

    public static Dictionary<int, Achievement> achievements = new();
    [Attributes.DelayPluginModuleInitializer]
    public static void Load()
    {
        var a1 = new Achievement(RoleInfo, 0, 0, 0, Difficulty.Bronze);
        achievements.Add(0, a1);
    }
}
