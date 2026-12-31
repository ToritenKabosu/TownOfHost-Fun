// 移植: TheOtherRoles-GM 様
using System.Collections.Generic;
using System.Text;
using AmongUs.GameOptions;
using Hazel;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using UnityEngine;

namespace TownOfHost.Roles.Neutral;

// ワンクリックで本命、キルでキープ
public sealed class Akujo : RoleBase, IKiller, IUsePhantomButton, ICancelSchrodingerCat
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Akujo),
            player => new Akujo(player),
            CustomRoles.Akujo,
            () => RoleTypes.Phantom,
            CustomRoleTypes.Neutral,
            10003900,
            SetupOptionItem,
            "ak",
            "#e839b9",
            (5, 200),
            true,
            from: From.TOR_GM,
            Desc: () => GetDesc(),
            isTohfRole: true,
            assignInfo: new RoleAssignInfo(CustomRoles.Akujo, CustomRoleTypes.Neutral)
            {
                AssignCountRule = new(1, 1, 1)
            }
        );

    private static string GetDesc()
    {
        StringBuilder sb = new();
        sb.Append(string.Format("AkujoDescPrefix".GetString(), akujoMaxKeeps.GetInt()));

        if (akujoDieAlone.GetBool())
            sb.Append(string.Format("AkujoDescRoot1".GetString(), akujoTimeLimit.GetFloat()));
        if (akujoKnowsRoles.GetBool())
            sb.Append("AkujoDescRoot2".GetString());

        sb.Append(string.Format("AkujoDescSuffix".GetString(), akujoMaxKeeps.GetInt()));

        return sb.ToString();
    }

    public Akujo(PlayerControl player)
    : base(
        RoleInfo,
        player,
        () => HasTask.False
    )
    {
        honmeiId = 255;
        keepsId = new();
        turns = akujoTimeLimit.GetInt();

        honmeis = new();

        CustomRoleManager.MarkOthers.Add(GetMarkOthers);
    }

    // ゲーム中にAkujoHonmeiへ役職変化(Dispose)するため、破棄済みインスタンスのマーカーが残らないよう解除する
    public override void OnDestroy()
    {
        CustomRoleManager.MarkOthers.Remove(GetMarkOthers);
    }

    enum Opts
    {
        akujoHonmeiCD,
        akujoKeepCD,
        akujoDieAlone,
        akujoTimeLimit,
        akujoKnowsRoles,
        akujoMaxKeeps,
        akujoSheriffKillsHonmei,
        akujoChangeHeartMarkColor,
        IfHonmeiWasLover
    }

    enum HonmeiLoverActions : byte
    {
        AkujoSuicide, // 自爆
        LoverOverride,     // 上書き
    }

    static OptionItem akujoHonmeiCD;
    static OptionItem akujoKeepCD;
    static OptionItem akujoDieAlone;
    static OptionItem akujoTimeLimit;
    static OptionItem akujoKnowsRoles;
    static OptionItem akujoMaxKeeps;
    public static OptionItem akujoSheriffKillsHonmei; // シェリフの設定にしたほうがいいかも..?
    static OptionItem CanVent;
    static OptionItem IfHonmeiWasLover;
    static OptionItem AdvSettings;


    public static List<byte> honmeis;
    public byte honmeiId; // 本命のId。いないときは255
    List<byte> keepsId; // キープのId List

    int turns; // 孤独死までのターン数


    private static void SetupOptionItem()
    {
        SoloWinOption.Create(RoleInfo, 9, CustomRoles.Akujo, defo: 4);

        akujoHonmeiCD = UtilsF.SkillCdOpt(RoleInfo, 10, Opts.akujoHonmeiCD, 40f);

        akujoKeepCD = UtilsF.SkillCdOpt(RoleInfo, 11, Opts.akujoKeepCD, 35f);

        akujoDieAlone = UtilsF.BoolOpt(RoleInfo, 12, Opts.akujoDieAlone, true);

        akujoTimeLimit = IntegerOptionItem.Create(RoleInfo, 13, Opts.akujoTimeLimit, new(1, 99, 1), 3, false).SetParent(akujoDieAlone).SetValueFormat(OptionFormat.day);

        akujoMaxKeeps = UtilsF.SkillMaximumCountsOpt_Game(RoleInfo, 15, 2, Opts.akujoMaxKeeps);

        CanVent = UtilsF.BoolOpt(RoleInfo, 17, GeneralOption.CanVent, false);

        AdvSettings = UtilsF.BoolOpt(RoleInfo, 8, UtilsF.OptsF.AdvancedSettings, false);

        akujoKnowsRoles = UtilsF.BoolOpt(RoleInfo, 14, Opts.akujoKnowsRoles, false, AdvSettings);

        akujoSheriffKillsHonmei = UtilsF.BoolOpt(RoleInfo, 16, Opts.akujoSheriffKillsHonmei, true, AdvSettings);

        IfHonmeiWasLover = StringOptionItem.Create(RoleInfo, 19, Opts.IfHonmeiWasLover, EnumHelper.GetAllNames<HonmeiLoverActions>(), 0, false, AdvSettings);
    }

    public bool CanUseSabotageButton() => false;
    public override bool CanClickUseVentButton => CanVent.GetBool();
    public override void ApplyGameOptions(IGameOptions opt)
    {
        if (honmeiId == 255)
            AURoleOptions.PhantomCooldown = akujoHonmeiCD.GetFloat();
    }

    public float CalculateKillCooldown() => akujoKeepCD.GetFloat();



    public override void AfterMeetingTasks()
    {
        turns -= 1;
        if (akujoDieAlone.GetBool() && honmeiId == 255 && turns <= 0 && Player.IsAlive())
        {
            if (!AmongUsClient.Instance.AmHost) return;
            TimeLimit();
        }
    }

    // いつかターン数で死亡する設定も作る
    private void TimeLimit()
    {
        Player.Suicide(Player, CustomDeathReason.LonelyDeath);
        LogInfo($"{Player.Data?.GetLogPlayerName()}: タイムリミットに達したため孤独死");
    }


    public void OnCheckMurderAsKiller(MurderInfo info)
    {
        info.DoKill = false;
        if (keepsId.Count >= akujoMaxKeeps.GetInt() || honmeiId == info.AttemptTarget.PlayerId) return;
        Player.RpcProtectedMurderPlayer(info.AttemptTarget);
        Player.RpcProtectedMurderPlayer(Player);
        Keep(info.AttemptTarget.PlayerId, info.AttemptTarget.Data?.GetLogPlayerName());
    }

    public void OnClick(ref bool AdjustKillCooldown, ref bool? ResetCooldown)
    {
        ResetCooldown = false;
        var tar = Player.GetKillTarget(false);
        if (honmeiId != 255 || tar == null || keepsId.Contains(tar.PlayerId)) return;
        Player.RpcProtectedMurderPlayer(tar);
        Player.RpcProtectedMurderPlayer(Player);

        if (!tar.IsLovers())
            Honmei(tar.PlayerId, tar.Data?.GetLogPlayerName());
        else
            switch ((HonmeiLoverActions)IfHonmeiWasLover.GetValue())
            {
                case HonmeiLoverActions.AkujoSuicide:
                    Player.Suicide(Player, CustomDeathReason.Dumped);
                    break;

                case HonmeiLoverActions.LoverOverride:
                    tar.ExplosionLovers();
                    Honmei(tar.PlayerId, tar.Data?.GetLogPlayerName());
                    break;
            }
    }

    public void Honmei(byte tar, string name)
    {
        honmeiId = tar;
        honmeis.Add(tar);
        LogInfo($"{name}が{Player.PlayerId}の本命に");

        var target = tar.GetPlayerControl();
        target.RpcSetCustomRole(CustomRoles.AkujoHonmei);
        Player.RpcSetCustomRole(CustomRoles.AkujoHonmei);
        AkujoHonmei.AkujoLoversHonmeis.Add(Player);
        AkujoHonmei.AkujoLoversHonmeis.Add(target);

        Lovers.HaveLoverDontTaskPlayers.Add(Player.PlayerId);
        Lovers.HaveLoverDontTaskPlayers.Add(tar);

        AkujoHonmei.AkujoPlayer = Player;

        // SyncAkujoLovers
        if (AmongUsClient.Instance.AmHost)
        {
            MessageWriter writer = AmongUsClient.Instance.StartRpcImmediately(PlayerControl.LocalPlayer.NetId, (byte)CustomRPC.SetAkujoHonmei, SendOption.Reliable, -1);
            writer.Write(AkujoHonmei.AkujoLoversHonmeis.Count);
            foreach (PlayerControl p in AkujoHonmei.AkujoLoversHonmeis)
                writer.Write(p.PlayerId);
            writer.Write(Player.PlayerId);
            AmongUsClient.Instance.FinishRpcImmediately(writer);
        }

        UtilsNotifyRoles.NotifyRoles();

        UtilsGameLog.AddGameLog("Akujo", string.Format("GameLog.AkujoHonmei".GetString(), name));
        UtilsGameLog.AddGameLogsub($"\n\t┗{Player.GetRealName()}");
    }

    public void Keep(byte tar, string name)
    {
        keepsId.Add(tar);

        var target = tar.GetPlayerControl();

        UtilsGameLog.AddGameLog("Akujo", string.Format("GameLog.AkujoKeep".GetString(), name));
        UtilsGameLog.AddGameLogsub($"\n\t┗{Player.GetRealName()}");

        LogInfo($"{name}が{Player.PlayerId}のキープに");

        target.RpcSetCustomRole(CustomRoles.AkujoKeep);

        AkujoKeep.AkujoLoversKeeps.Add(Player);
        AkujoKeep.AkujoLoversKeeps.Add(target);

        Lovers.HaveLoverDontTaskPlayers.Add(tar);

        // SyncAkujoLovers
        if (AmongUsClient.Instance.AmHost)
        {
            MessageWriter writer = AmongUsClient.Instance.StartRpcImmediately(PlayerControl.LocalPlayer.NetId, (byte)CustomRPC.SetAkujoKeep, SendOption.Reliable, -1);
            writer.Write(AkujoKeep.AkujoLoversKeeps.Count);
            foreach (PlayerControl p in AkujoKeep.AkujoLoversKeeps)
                writer.Write(p.PlayerId);
            AmongUsClient.Instance.FinishRpcImmediately(writer);
        }

        UtilsNotifyRoles.NotifyRoles();
    }


    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        var id = seen.PlayerId;


        if (seer.Is(seen))
        {

            if (Is(seer))
                return $"<color={RoleInfo.RoleColorCode}>{(honmeiId != 255 ? "" : (keepsId.Count != 0 ? "♡" : ""))}</color>";


            if (keepsId.Contains(seer.PlayerId))
                return $"<color={RoleInfo.RoleColorCode}>♡</color>";

            return "";
        }

        if (Is(seer))
        {
            return $"<color={RoleInfo.RoleColorCode}>" + (keepsId.Contains(id) ? "♡" : "") + "</color>";
        }

        return "";
    }

    private string GetMarkOthers(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        if (Is(seer)) return "";
        if (keepsId.Contains(seer.PlayerId) && Is(seen))
            return $"<color={RoleInfo.RoleColorCode}>♥</color>";
        return "";
    }

    public override string GetLowerText(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false, bool isForHud = false)
    {
        if (AkujoHonmei.isAkujoLoversDead || !seer.Is(seen ?? seer) || !Player.IsAlive()) return "";
        var sb = new StringBuilder(isForHud ? "" : "<size=50%>");
        sb.AppendLine(honmeiId == 255 ? "OneClickButtonHonmei".GetString() : "");
        sb.AppendLine(keepsId.Count != akujoMaxKeeps.GetInt() ? "KillButtonKeep".GetString() : "");
        sb.AppendLine(akujoDieAlone.GetBool() && honmeiId == 255 ? string.Format("AkujoUntilLonelyDeath".GetString(), turns.ToString()) : "");
        sb.AppendLine(string.Format("RemainingKeeps".GetString(), akujoMaxKeeps.GetInt() - keepsId.Count));
        if (!isForHud) sb.Append("</size>");
        return sb.ToString();
    }


    public override void OverrideDisplayRoleNameAsSeer(PlayerControl seen, ref bool enabled, ref Color roleColor, ref string roleText, ref bool addon)
    {
        var id = seen.PlayerId;
        enabled = false;

        if (Is(seen))
        {
            enabled = true;
            roleColor = seen.GetRoleColor();
            roleText = seen.GetCustomRole().GetStringV2();
            addon = false;
            return;
        }

        // 設定がオフか本命でもキープでもない
        if (!akujoKnowsRoles.GetBool()) return;
        if (!keepsId.Contains(id) && honmeiId != id) return;

        enabled = true;
        roleColor = seen.GetRoleColor();
        roleText = seen.GetCustomRole().GetStringV2();
        addon = false;
    }


    // 勝利できないバグへの対応?
    public override void CheckWinner(GameOverReason reason)
    {
        // 悪女が生存しているかつ
        // 本命がいるかつ本命生存
        if (CustomWinnerHolder.WinnerTeam != CustomWinner.AkujoHonmei)
        {
            if (Player.IsAlive() && (honmeiId == 255 ? false : honmeiId.GetPlayerControl()?.IsAlive() ?? false))
            {
                CustomWinnerHolder.ResetAndSetAndChWinner(CustomWinner.AkujoHonmei, Player.PlayerId, true);
                CustomWinnerHolder.WinnerIds.Add(honmeiId);
                CustomWinnerHolder.CantWinPlayerIds.Remove(honmeiId);
            }
        }
        // 実績
        if (honmeiId != 255 && keepsId.Count != 0) Achievements.RpcCompleteAchievement(Player.PlayerId, 0, achievements[0]);
        if (honmeiId == 255) Achievements.RpcCompleteAchievement(Player.PlayerId, 0, achievements[1]);

        // 一途：本命のみを作成し、勝利する
        if (honmeiId != 255 && keepsId.Count == 0 && CustomWinnerHolder.WinnerIds.Contains(Player.PlayerId)) Achievements.RpcCompleteAchievement(Player.PlayerId, 0, achievements[2]);
    }


    public override string GetAbilityButtonText()
    {
        return "AkujoAbilitytext".GetString();
    }

    public bool OverrideKillButtonText(out string text)
    {
        text = "AkujoKilltext".GetString();
        return true;
    }

    public bool CancelTeamChange(ref bool cancelKill)
    {
        cancelKill = true;
        return true;
    }

    public static Dictionary<int, Achievement> achievements = new();
    [Attributes.DelayPluginModuleInitializer]
    public static void Load()
    {
        var a1 = new Achievement(RoleInfo, 0, 0, 0, Difficulty.Bronze);
        var a2 = new Achievement(RoleInfo, 1, 10, 0, Difficulty.Silver, true);
        var a3 = new Achievement(RoleInfo, 2, 10, 0, Difficulty.Silver, true);
        achievements.Add(0, a1);
        achievements.Add(1, a2);
        achievements.Add(2, a3);
    }
}