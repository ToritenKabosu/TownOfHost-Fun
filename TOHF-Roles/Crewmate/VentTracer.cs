using System.Collections.Generic;
using System.Linq;
using System.Text;
using AmongUs.GameOptions;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using UnityEngine;
using static TownOfHost.Modules.SelfVoteManager;
using static TownOfHost.UtilsF;

namespace TownOfHost.Roles.Crewmate;

public sealed class VentTracer : RoleBase, ISelfVoter
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(VentTracer),
            player => new VentTracer(player),
            CustomRoles.VentTracer,
            () => RoleTypes.Engineer,
            CustomRoleTypes.Crewmate,
            10004700,
            SetupOptionItem,
            "vt",
            "#97b3ed",
            (3, 203),
            isTohfRole: true,
            introSound: () => GetIntrosound(RoleTypes.Engineer),
            Desc: () => string.Format("VentTracerDesc".GetString(), VentCount.GetInt())
        );

    public VentTracer(PlayerControl player)
    : base(
        RoleInfo,
        player
        )
    {
        count = (byte)MaxAbility.GetInt();
        ventIds = new();
        Awakened = !OptAwakening.GetBool();

        CustomRoleManager.OnEnterVentOthers.Add(OnEnterVentOthers);
    }

    public override void OnDestroy()
    {
        CustomRoleManager.OnEnterVentOthers.Remove(OnEnterVentOthers);
    }

    enum Opts
    {
        RequiredTasksCount,
        VentTracerVentCount
    }

    static OptionItem
        RequiredTasksCount,
        MaxAbility,
        VentCount
        ;

    static OptionItem OptAwakening;
    static OptionItem OptAwakeningTaskcount;

    byte count;
    Dictionary<int, byte> ventIds; // 今ターン使われたベントのId一覧
    bool Awakened;

    private static void SetupOptionItem()
    {
        RequiredTasksCount = IntegerOptionItem.Create(RoleInfo, 10, Opts.RequiredTasksCount, new(0, 30, 1), 4, false);

        MaxAbility = SkillMaximumCountsOpt_Game(RoleInfo, 11, 2);

        VentCount = CountOpt(RoleInfo, 12, Opts.VentTracerVentCount, 1);

        OptAwakening = BooleanOptionItem.Create(RoleInfo, 13, GeneralOption.TaskAwakening, false, false);
        OptAwakeningTaskcount = IntegerOptionItem.Create(RoleInfo, 14, GeneralOption.AwakeningTaskcount, new(1, 255, 1), 5, false, OptAwakening);
    }

    private bool OnEnterVentOthers(PlayerPhysics physics, int ventId)
    {
        if (!ventIds.ContainsKey(ventId)) ventIds.Add(ventId, 0);
        ventIds[ventId]++;
        return true;
    }

    public override bool CheckVoteAsVoter(byte votedForId, PlayerControl voter)
    {
        if (!Awakened) return true;

        if (Is(voter))
        {
            if (!Canuseability())
            {
                LogInfo("アビリティ使用不可");
                return true;
            }
            if (!MyTaskState.HasCompletedEnoughCountOfTasks(RequiredTasksCount.GetInt()))
            {
                LogInfo("タスク数が足りない");
                return true;
            }
            if (count == 0) return true;

            _ = CheckSelfVoteMode(Player, votedForId, out var s);
            string VoteStatusStr = (s is VoteStatus.Self) ? "セルフ" : (s is VoteStatus.Skip) ? "スキップ" : "通常投票";
            LogInfo($"CheckSelfVoteModeメソッドを使ったよ。Statusは{VoteStatusStr}だよ。");

            if (s is VoteStatus.Self)
            {
                count--;
                if (ventIds.Count == 0)
                {
                    LogInfo("使われたベントがない");
                    Utils.SendMessage("UsedVentNotFound".GetString(), Player.PlayerId, "VentTracerTitle".GetString());
                }
                else
                {
                    StringBuilder msg = new();
                    var allUsedVents = ventIds.Keys.Distinct().ToList();
                    for (int i = 0; i < VentCount.GetInt(); i++)
                    {
                        if (allUsedVents.Count == 0) break;
                        Shuffle(ref allUsedVents);
                        var result = allUsedVents[IRandom.Instance.Next(allUsedVents.Count)];
                        var translated = ("Vent." + $"{Main.NormalOptions.MapId.GetMapName()}." + result).GetString() + $"({ventIds.Count(id => id.Key == result)})" + '\n';
                        msg.Append(translated);
                        allUsedVents.Remove(result);
                    }

                    Utils.SendMessage(string.Format("VentTracerMsg".GetString(), msg.ToString()), Player.PlayerId, "VentTracerTitle".GetString());
                    LogInfo($"スキル使用 残り{MaxAbility.GetInt() - count}");
                }

                Achievements.RpcCompleteAchievement(Player.PlayerId, 0, achievements[0]);
                return false;
            }
        }
        return true;
    }

    public override void AfterMeetingTasks()
    {
        ventIds.Clear();
    }

    public override string GetLowerText(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false, bool isForHud = false)
    {
        seen ??= seer;
        if (!GameStates.IsMeeting || seen.PlayerId != seer.PlayerId) return "";
        return isForHud ? "" : "<size=50%>" + $"<color={RoleInfo.RoleColorCode}>{"SelfVoteRoleInfoMeg".GetString()}</color>" + "</size>";
    }

    public override string GetProgressText(bool comms = false, bool GameLog = false)
        => Utils.ColorString(count != 0 ? Color.cyan : Color.gray, $"({count})");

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
