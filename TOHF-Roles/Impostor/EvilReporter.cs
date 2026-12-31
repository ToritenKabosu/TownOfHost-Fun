using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using UnityEngine;

namespace TownOfHost.Roles.Impostor;

public sealed class EvilReporter : RoleBase, IImpostor
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(EvilReporter),
            player => new EvilReporter(player),
            CustomRoles.EvilReporter,
            () => RoleTypes.Shapeshifter,
            CustomRoleTypes.Impostor,
            10000300,
            SetupOptionItem,
            "er",
            OptionSort: (6, 201),
            isTohfRole: true
        );
    public EvilReporter(PlayerControl player)
    : base(
        RoleInfo,
        player
    )
    {
        tuutityu = false;
        KillPlayersId.Clear();
        CustomRoleManager.OnMurderPlayerOthers.Add(OnMurderPlayer);
        skillUsages = OneGameMaximumSkillUsages.GetInt();
    }

    enum Opts
    {
        EvilReporterCooldown,
        MarkColor
    }

    // Alienで使用
    public enum MarkColors
    {
        ImpostorColor,
        KillerTeamColor,
        KillerRoleColor,
        KillerPlayerColor
    }

    static OptionItem Cooldown;
    static OptionItem OneGameMaximumSkillUsages;
    static OptionItem MarkColor;

    int skillUsages;
    List<byte> KillPlayersId = []; // キルしたプレイヤー一覧
    bool tuutityu;

    private static void SetupOptionItem()
    {
        Cooldown = IntegerOptionItem.Create(RoleInfo, 10, Opts.EvilReporterCooldown, new(5, 60, 5), 35, false)
            .SetValueFormat(OptionFormat.Seconds);

        OneGameMaximumSkillUsages = UtilsF.SkillMaximumCountsOpt_Game(RoleInfo, 11, 1);

        MarkColor = StringOptionItem.Create(RoleInfo, 12, Opts.MarkColor, EnumHelper.GetAllNames<MarkColors>().ToArray(), 0, false);
    }

    public override string GetAbilityButtonText() => GetString("ReporterAbilitytext");

    public override void ApplyGameOptions(IGameOptions opt)
    {
        AURoleOptions.ShapeshifterCooldown = Cooldown.GetFloat();
    }

    public override bool OverrideAbilityButton(out string text)
    {
        text = "ToritenAndKabosu.EvilReporter_Ability";
        return true;
    }

    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        if (KillPlayersId.Contains(seen.PlayerId))
        {
            var killer = seen.GetRealKiller();
            string color = "";
            if (killer != null)
            {
                var killerInfo = killer.GetCustomRole().GetRoleInfo();
                color = StringHelper.ColorCode((MarkColors)
                MarkColor.GetValue() switch
                {
                    MarkColors.ImpostorColor => ModColors.ImpostorRed,
                    MarkColors.KillerTeamColor => killerInfo.CustomRoleType switch
                    {
                        CustomRoleTypes.Impostor => ModColors.ImpostorRed,
                        CustomRoleTypes.Madmate => ModColors.ImpostorRed,
                        CustomRoleTypes.Crewmate => ModColors.CrewMateBlue,
                        CustomRoleTypes.Neutral => ModColors.NeutralGray,
                        _ => ModColors.CrewMateBlue
                    },
                    MarkColors.KillerRoleColor => killerInfo.RoleColor,
                    MarkColors.KillerPlayerColor => Main.PlayerColors[killer.PlayerId],
                    _ => ModColors.ImpostorRed
                });
            }
            else color = StringHelper.ColorCode(ModColors.ImpostorRed);

            return $"<color={color}> ●</color>";
        }

        return "";
    }

    public override string GetProgressText(bool comms = false, bool GameLog = false)
        => Utils.ColorString(skillUsages != 0 ? Color.cyan : Color.gray, $"({skillUsages})");

    public override bool CheckShapeshift(PlayerControl target, ref bool shouldAnimate)
    {
        if (skillUsages == 0) return false;
        if (target.IsAlive() || !KillPlayersId.Contains(target.PlayerId)) // ターゲットが生きているかキルされていないなら通知して終了(クールダウンリセット入れない)
        {
            tuutityu = true;
            UtilsNotifyRoles.NotifyRoles(ForceLoop: false, SpecifySeer: Player);
            LogInfo($"{target.GetRealName()}がキルされていなかった");
            _ = new LateTask(() =>
            {
                tuutityu = false;
                UtilsNotifyRoles.NotifyRoles(ForceLoop: false, SpecifySeer: Player);
            }, 3f);

            return false;
        }
        //if (target.IsAlive()) return false; // 一応

        shouldAnimate = false;
        ReportDeadBodyPatch.ExReportDeadBody(Player, target.GetNetworkedPlayerInfo(), false); // レポート

        UtilsGameLog.AddGameLog("RemoteReport", string.Format("GameLog.EvilReporterReport".GetString()
            , Utils.GetPlayerColor(target, true), target.GetCustomRole().ToString().GetString(), target.GetRoleColorCode()));
        UtilsGameLog.AddGameLogsub($"\n\t┗ {Utils.GetPlayerColor(Player, true)}");

        skillUsages--;
        LogInfo($"{target.GetRealName()}の死体をレポート");

        Achievements.RpcCompleteAchievement(Player.PlayerId, 0, achievements[0]);

        return true;
    }

    private void OnMurderPlayer(MurderInfo info)
    {
        KillPlayersId.Add(info.AttemptTarget.PlayerId);
    }

    public override void OnStartMeeting()
    {
        tuutityu = false;
        UtilsNotifyRoles.NotifyRoles(ForceLoop: false, SpecifySeer: Player);
        KillPlayersId.Clear();
    }

    public override bool GetTemporaryName(ref string name, ref bool NoMarker, bool isForMeeting, PlayerControl seer, PlayerControl seen = null)
    {
        seen ??= seer;
        if (seer == Player && !GameStates.CalledMeeting && !tuutityu) return false;
        if (seer == Player && Is(seen) && !GameStates.CalledMeeting)
        {
            name = GetString("ReporterDidNotDeadTheTarget");
            return true;
        }
        return false;
    }

    public override string GetLowerText(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false, bool isForHud = false)
    {
        seen ??= seer;
        if (seen.PlayerId != seer.PlayerId || isForMeeting || !Player.IsAlive() || !seer.Is(CustomRoles.EvilReporter)) return "";

        if (isForHud) return GetString("ShapeshiftButtonRemoteReport");
        return $"<size=50%>{GetString("ShapeshiftButtonRemoteReport")}</size>";
    }

    public static Dictionary<int, Achievement> achievements = new();
    [Attributes.DelayPluginModuleInitializer]
    public static void Load()
    {
        var n1 = new Achievement(RoleInfo, 0, 0, 0, Difficulty.Bronze);
        achievements.Add(0, n1);
    }
}
