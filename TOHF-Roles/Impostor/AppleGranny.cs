// 考案: たそさん
using System.Collections.Generic;
using AmongUs.GameOptions;
using Hazel;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using UnityEngine;

namespace TownOfHost.Roles.Impostor;

public sealed class AppleGranny : RoleBase, IImpostor, IDoubleTrigger, IUsePhantomButton
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(AppleGranny),
            player => new AppleGranny(player),
            CustomRoles.AppleGranny,
            () => RoleTypes.Phantom,
            CustomRoleTypes.Impostor,
            10003300,
            SetupOptionItem,
            "ag",
            OptionSort: (3, 200),
            Desc: () => string.Format("AppleGrannyDesc".GetString(), RoundsUntilSelfDestruct.GetInt()),
            isTohfRole: true
        );
    public AppleGranny(PlayerControl player)
    : base(
        RoleInfo,
        player
    )
    {
        AppleList = new();
        AppleList.Clear();
        Kubatta = false;
        HandingAppleOneRoundCounts = 0;
        CorrodeCounts = 0;
        CorrodeOneRoundCounts = 0;
        CorrodeMeetingCounts = 0;
        MaxHandingAppleCounts_OneRound_value = (byte)MaxHandingAppleCounts_OneRound.GetInt();

        CustomRoleManager.OnMurderPlayerOthers.Add(OnMurderPlayerOthers);
    }

    static OptionItem KillCD;
    static OptionItem CorrodeCD;
    static OptionItem MaxHandingAppleCounts_OneRound;
    static OptionItem MaxCorrodeCounts;
    static OptionItem MaxCorrodeCounts_OneRound;
    static OptionItem RoundsUntilSelfDestruct;
    static OptionItem SingleClickKillAfterMaxUses;


    List<byte> AppleList; // 配ったプレイヤー一覧
    bool Kubatta; // このターンに配ったか
    byte HandingAppleOneRoundCounts; // 1ラウンドの配布カウント
    byte CorrodeCounts; // 1ゲームの腐食カウント
    byte CorrodeOneRoundCounts; // 1ラウンドの腐食カウント
    byte CorrodeMeetingCounts; // 腐食しなかったラウンドのカウント

    byte MaxHandingAppleCounts_OneRound_value;

    enum Opts
    {
        CorrodeCD,
        MaxHandingAppleCounts_OneRound,
        MaxCorrodeCounts,
        MaxCorrodeCounts_OneRound,
        RoundsUntilSelfDestruct,
        SingleClickKillAfterMaxUses
    }

    private static void SetupOptionItem()
    {
        KillCD = UtilsF.KillCdOpt(RoleInfo, 10, 40);

        CorrodeCD = UtilsF.SkillCdOpt(RoleInfo, 11, Opts.CorrodeCD, 60);

        MaxHandingAppleCounts_OneRound = UtilsF.SkillMaximumCountsOpt_Round(RoleInfo, 12, 3, Opts.MaxHandingAppleCounts_OneRound);

        MaxCorrodeCounts = UtilsF.SkillMaximumCountsOpt_Game(RoleInfo, 13, 2, Opts.MaxCorrodeCounts);

        MaxCorrodeCounts_OneRound = UtilsF.SkillMaximumCountsOpt_Round(RoleInfo, 14, 1, Opts.MaxCorrodeCounts_OneRound);

        RoundsUntilSelfDestruct = UtilsF.CountOpt(RoleInfo, 15, Opts.RoundsUntilSelfDestruct, 3, OptionFormat.day);

        SingleClickKillAfterMaxUses = UtilsF.BoolOpt(RoleInfo, 16, Opts.SingleClickKillAfterMaxUses, true);
    }

    public override void ApplyGameOptions(IGameOptions opt)
    {
        AURoleOptions.PhantomCooldown = CorrodeCD.GetFloat();
    }

    public float CalculateKillCooldown() => KillCD.GetFloat();

    public override void StartGameTasks()
    {
        DoubleTrigger.AddDoubleTrigger(Player);
        Player.AddDoubleTrigger();
    }

    public override void Add()
    {
        DoubleTrigger.AddDoubleTrigger(Player);
        Player.AddDoubleTrigger();
    }

    public override void AfterMeetingTasks()
    {
        Kubatta = false;
        HandingAppleOneRoundCounts = 0;
        CorrodeOneRoundCounts = 0;

        // 死んだ人は自動削除
        AppleList.RemoveAll(id =>
        {
            var pc = id.GetPlayerControl();
            return pc == null || !pc.IsAlive();
        });

        if (AppleList.Count != 0) // Clear状態のListのCountは0らしい
            CorrodeMeetingCounts++;
        else
            CorrodeMeetingCounts = 0;

        if (CorrodeMeetingCounts >= RoundsUntilSelfDestruct.GetInt() && Player.IsAlive())
        {
            Player.Suicide(Player, CustomDeathReason.Poison);
            LogInfo($"老婆が爆死したよ!!");
        }
    }

    public bool SingleAction(PlayerControl killer, PlayerControl target)
    {
        if (HandingAppleOneRoundCounts >= MaxHandingAppleCounts_OneRound_value) return SingleClickKillAfterMaxUses.GetBool();
        if (AppleList.Contains(target.PlayerId)) return false; // 追加済みであれば拒否
        // Add
        AppleList.Add(target.PlayerId);
        Kubatta = true;
        // シールド
        Player.RpcProtectedMurderPlayer(Player);
        target.RpcProtectedMurderPlayer(Player, target);
        // カウント
        HandingAppleOneRoundCounts++;
        // ログ
        UtilsGameLog.AddGameLog("HandingApple", string.Format("GameLog.HandingApple".GetString(), Utils.GetPlayerColor(target, true), $"<color={target.GetRoleColorCode()}>{target.GetCustomRole().GetStringV2()}</color>"));
        UtilsGameLog.AddGameLogsub($"\n\t⇐ {Utils.GetPlayerColor(target, false)}");
        // 同期
        SendSyncAppleListRpc(AppleList);

        achievements[0].states++;
        if (achievements[0].states >= achievements[0].step) Achievements.RpcCompleteAchievement(Player.PlayerId, 0, achievements[0]);

        return false;
    }

    public bool DoubleAction(PlayerControl killer, PlayerControl target) => true;

    public void OnMurderPlayerOthers(MurderInfo info)
    {
        if (info.AttemptKiller.GetCustomRole().IsImpostor() && AppleList.Contains(info.AttemptTarget.PlayerId))
            Achievements.RpcCompleteAchievement(Player.PlayerId, 0, achievements[1]);
    }

    public void OnClick(ref bool resetkillcooldown, ref bool? fall)
    {
        if (CorrodeCounts >= MaxCorrodeCounts.GetInt() || CorrodeOneRoundCounts >= MaxCorrodeCounts_OneRound.GetInt()) return;

        CorrodeCounts++;
        CorrodeOneRoundCounts++;

        UtilsGameLog.AddGameLog("Corrode", string.Format("GameLog.Corrode".GetString(), Utils.GetPlayerColor(Player, true), $"<color={Player.GetRoleColorCode()}>{Player.GetCustomRole().GetStringV2()}</color>"));

        foreach (var id in AppleList)
        {
            var pc = id.GetPlayerControl();
            if (pc == null || !pc.IsAlive()) continue;
            Player.Suicide(pc, CustomDeathReason.Poison);
        }
        AppleList.Clear();
        // 同期
        SendSyncAppleListRpc();
    }

    public override string MeetingAddMessage() => Kubatta ? "AppleGrannyMeetingMsg".GetString() : "";

    public bool OverrideKillButtonText(out string text)
    {
        text = "AppleGrannyKilltext".GetString();
        return true;
    }
    public override string GetAbilityButtonText() => "AppleGrannyAbilitytext".GetString();
    private int GetRemainingCorrodeCount()
    {
        int remaining = Mathf.Min(
            MaxCorrodeCounts.GetInt() - CorrodeCounts,
            MaxCorrodeCounts_OneRound.GetInt() - CorrodeOneRoundCounts);
        return remaining < 0 ? 0 : remaining;
    }
    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        if (AppleList.Contains(seen.PlayerId))
            return "⦿";
        if (Is(seen))
        {
            return $"[{GetRemainingCorrodeCount()}]";
        }
        return "";
    }
    public override string GetProgressText(bool comms = false, bool GameLog = false)
    {
        int remaining = GetRemainingCorrodeCount();
        return Utils.ColorString(remaining > 0 ? Color.cyan : Color.gray, $"({remaining})");
    }

    public bool OverrideKillButton(out string text)
    {
        text = "Shema.AppleGranny_Kill";
        return true;
    }
    public override bool OverrideAbilityButton(out string text)
    {
        text = "Shema.AppleGranny_Ability";
        return true;
    }

    private void SendSyncAppleListRpc(List<byte> list = null)
    {
        var sender = CreateSender();
        sender.Writer.Write(list == null);
        // Clearでない場合
        if (list != null)
        {
            sender.Writer.Write((byte)list.Count);
            foreach (var l in list)
                sender.Writer.Write(l);
        }
    }
    public override void ReceiveRPC(MessageReader reader)
    {
        var isClear = reader.ReadBoolean();
        if (isClear)
        {
            AppleList.Clear();
        }
        else
        {
            var count = reader.ReadByte();
            AppleList.Clear();
            for (byte b = 0; b < count; b++)
                AppleList.Add(reader.ReadByte());

        }
    }

    public static Dictionary<int, Achievement> achievements = new();
    [Attributes.DelayPluginModuleInitializer]
    public static void Load()
    {
        var n1 = new Achievement(RoleInfo, 0, 3, 0, Difficulty.Bronze);
        var s1 = new Achievement(RoleInfo, 1, 0, 0, Difficulty.Silver);
        achievements.Add(0, n1);
        achievements.Add(1, s1);
    }
}