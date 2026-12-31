/*
using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using TownOfHost.Roles.Core;
using static TownOfHost.Modules.SelfVoteManager;

namespace TownOfHost.Roles.Madmate;
public sealed class MadMedium : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
    SimpleRoleInfo.Create(
        typeof(MadMedium),
        player => new MadMedium(player),
        CustomRoles.MadMedium,
        () => RoleTypes.Crewmate,
        CustomRoleTypes.Madmate,
        10001500,
        SetupOptionItem,
        "mmm",
        OptionSort: (3, 201),
        isTohfRole: true
    );
    public MadMedium(PlayerControl player)
    : base(
        RoleInfo,
        player
    )
    {
        //OneGameSkillCount = 0;
        //OneMeetingSkillCount = 0;
        Sm = Player;

        OneGameSkillCounts = new();
        //OneGameSkillCounts.Clear();
        OneMeetingSkillCounts = new();
        //OneMeetingSkillCounts.Clear();

        OneGameSkillCounts[Player.PlayerId] = 0;
        OneMeetingSkillCounts[Player.PlayerId] = 0;

        IsSMMode = false;

        ShowIds = new Dictionary<byte, Dictionary<byte, byte>>();
    }

    enum Opts
    {
        ShowTeamsInsteadOfRoles
    }

    static OptionItem OneGameMaximumSkillUsages;
    static OptionItem OneMeetingMaximumSkillUsages;
    static OptionItem ShowTeamsInsteadOfRoles;

    static Dictionary<byte, byte> OneGameSkillCounts; // 1ゲームのスキル使用回数
    static Dictionary<byte, byte> OneMeetingSkillCounts; // 1会議のスキル使用回数

    //static byte OneGameSkillCount; // 1ゲームのスキル使用回数
    //static byte OneMeetingSkillCount; // 1会議のスキル使用回数
    static PlayerControl Sm; // 霊媒師
                             //static CustomRoles tRole; // ターゲットの役職
    static bool IsSMMode; // 霊媒モードかどうか

    // 霊媒先のIdを全プレイヤーに表示する用
    // 霊媒師、表示先プレイヤー、表示Id
    static Dictionary<byte, Dictionary<byte, byte>> ShowIds;

    private static void SetupOptionItem()
    {
        OneGameMaximumSkillUsages = UtilsF.SkillMaximumCountsOpt_Game(RoleInfo, 10);

        OneMeetingMaximumSkillUsages = UtilsF.SkillMaximumCountsOpt_Meeting(RoleInfo, 11);

        ShowTeamsInsteadOfRoles = BooleanOptionItem.Create(RoleInfo, 12, Opts.ShowTeamsInsteadOfRoles, false, false);
    }

    public override void AfterMeetingTasks()
    {
        OneMeetingSkillCounts[Sm.PlayerId] = 0;
    }

    public override bool CheckVoteAsVoter(byte votedForId, PlayerControl voter)
    {
        if (!CheckSpiritMedium(voter)) return true;
        if (CheckSelfVoteMode(Player, votedForId, out var s))
        {
            // セルフ: true
            // 通常投票: false
            // スキップ: null
            bool? Self = s is VoteStatus.Self ? true : s is VoteStatus.Vote ? false : null;
            // 霊媒モードでない
            if (!IsSMMode)
            {
                if (Self == true)
                    IsSMMode = true;

            }
            // 霊媒モードである
            else
            {
                // 生存していてIdが一番大きいプレイヤー
                var lastPC = PlayerCatch.AllAlivePlayerControls.Last();

                // Idが一番大きいプレイヤーに投票した
                if (Self == false && votedForId == lastPC.PlayerId)
                {
                    UpdateShowIds(voter);
                    return false;
                }
                else
                {
                    SpiritMedium(votedForId, voter);
                }
            }
        }
        return true;
    }

    private static void UpdateShowIds(PlayerControl pc)
    {
        byte last = ShowIds[pc.PlayerId].Last().Value;
        List<byte> keys = ShowIds[pc.PlayerId].Keys.ToList();
        ShowIds[pc.PlayerId].Clear();
        foreach (var key in keys)
        {
            last++;
            ShowIds[pc.PlayerId][key] = last;
        }
    }

    // 霊媒できるかチェック
    private static bool CheckSpiritMedium(PlayerControl pc)
    {
        var id = pc.PlayerId;
        if (OneGameSkillCounts[id] == OneGameMaximumSkillUsages.GetInt()
            || OneMeetingSkillCounts[id] == OneMeetingMaximumSkillUsages.GetInt()
            || !pc.IsAlive()) return false;

        return true;
    }
    private static void SpiritMedium(byte targetId, PlayerControl pc)
    {
        var target = targetId.GetPlayerControl();

        OneGameSkillCounts[pc.PlayerId]++;
        OneMeetingSkillCounts[pc.PlayerId]++;
        var tRole = target.GetCustomRole();

        // 役職表示
        if (!ShowTeamsInsteadOfRoles.GetBool())
        {
            Utils.SendMessage(string.Format(GetString("SpiritualMediumMsg"), target.GetRealName(), tRole, target.GetRoleColorCode()), pc.PlayerId, GetString("SpiritualMediumResults"));
        }
        // 陣営表示
        else
        {
            Utils.SendMessage(string.Format(GetString("SpiritualMediumTeamMsg")
                , target.GetRealName(), tRole.IsImpostor() ? GetString("ImpostorRoles") : tRole.IsCrewmate() ? GetString("CrewmateRoles") : tRole.IsNeutral() ? GetString("NeutralRoles") : tRole.IsMadmate() ? GetString("MadmateRoles") : GetString("OtherRoles")
                ), pc.PlayerId, GetString("SpiritualMediumResults"));
        }
    }
    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = true)
    {
        seen ??= seer;
        if (!GameStates.IsMeeting || !CheckSpiritMedium(seer) || !seen.IsAlive()) return "";
        return "<color=#ff1919>" + ShowIds[seer.PlayerId][seen.PlayerId].ToString() + "</color>";
    }
    public override string GetLowerText(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false, bool isForHud = false)
        => Is(seen ?? seer) ? "<color=#ff1919>" + "SelfVoteRoleInfoMeg".GetString() + "</color>" : "";
}

using System.Collections.Generic;
using System.Linq;
using System.Text;
using AmongUs.GameOptions;
using TownOfHost.Roles.Core;
using UnityEngine;
using static TownOfHost.Modules.SelfVoteManager;

namespace TownOfHost.Roles.Madmate;

public sealed class MadMedium : RoleBase, IMeetingShapeshift
{
    public static readonly SimpleRoleInfo RoleInfo =
    SimpleRoleInfo.Create(
        typeof(MadMedium),
        player => new MadMedium(player),
        CustomRoles.MadMedium,
        () => RoleTypes.Crewmate,
        CustomRoleTypes.Madmate,
        10001500,
        SetupOptionItem,
        "mmm",
        OptionSort: (3, 201),
        isTohfRole: true
    );
    public MadMedium(PlayerControl player)
    : base(
        RoleInfo,
        player
    )
    {
        gameCount = (byte)OneGameMaximumSkillUsages.GetInt();
        mtgCount = (byte)OneMeetingMaximumSkillUsages.GetInt();

        //IsSMMode = false;

        Pages = new();
        nowPage = 0;

        DeadPlayers = new();
        ChanneledPlayers = new();
    }

    enum Opts
    {
        ShowTeamsInsteadOfRoles
    }

    static OptionItem OneGameMaximumSkillUsages;
    static OptionItem OneMeetingMaximumSkillUsages;
    static OptionItem ShowTeamsInsteadOfRoles;

    byte gameCount;
    byte mtgCount;

    List<PlayerControl> DeadPlayers;
    bool breaked;
    // 霊媒先のIdを全プレイヤーに表示する用
    // ページ(最小0)、表示先、表示Id
    Dictionary<byte, Dictionary<byte, byte>> Pages;
    byte nowPage; // 今のページ

    HashSet<byte> ChanneledPlayers; // 霊媒したプレイヤー一覧
    bool isSMMode // 霊媒モードかどうか
    {
        get => Pages.Count != 0;
    }
    bool canUseAbility
    {
        get => gameCount != 0 && mtgCount != 0 && Player.IsAlive() && PlayerCatch.AllDeadPlayersCount != 0;
    }

    public bool showShapeshiftButton { get => canUseAbility; }

    private static void SetupOptionItem()
    {
        OneGameMaximumSkillUsages = UtilsF.SkillMaximumCountsOpt_Game(RoleInfo, 10);

        OneMeetingMaximumSkillUsages = UtilsF.SkillMaximumCountsOpt_Meeting(RoleInfo, 11);

        ShowTeamsInsteadOfRoles = BooleanOptionItem.Create(RoleInfo, 12, Opts.ShowTeamsInsteadOfRoles, false, false);
    }

    public override void OnStartMeeting()
    {
        if (canUseAbility)
        {
            DeadPlayers = PlayerCatch.AllDeadPlayerControls
                .OrderBy(pc => pc.PlayerId)
                .ToList();
        }
    }

    public override RoleTypes? AfterMeetingRole => RoleTypes.Crewmate;

    public override void AfterMeetingTasks()
    {
        if (canUseAbility)
        {
            Pages.Clear();
            DeadPlayers.Clear();
            nowPage = 0;
            mtgCount = (byte)OneMeetingMaximumSkillUsages.GetInt();
        }
    }

    public void OnMeetingShapeshift(PlayerControl target)
    {
        if (!canUseAbility) return;

        var targetId = target.PlayerId;
        // 最初のシェイプ
        if (!isSMMode)
        {
            LogInfo("初回シェイプ");
            PairingPages();
        }
        else
        {
            // 次のページへ進むなら
            if (Pages[nowPage][targetId] == 255)
            {
                // 死人がこれ以上いないなら実行しない(次のページへが押されないはずだけど一応)
                if (!breaked)
                {
                    LogInfo("次のページへ");
                    nowPage++;
                    PairingPages();
                }
            }
            // 確定
            else
            {
                // リストに存在するかチェック
                if (!Pages[nowPage].ContainsKey(targetId))
                {
                    LogInfo($"リストに存在しなかったため、キャンセルします");
                    return;
                }
                // 確定
                else
                {
                    LogInfo($"霊媒");
                    SpritualMedium(target);
                }
            }
        }

        UtilsNotifyRoles.NotifyRoles();
    }

    // 名前
    public override bool GetTemporaryName(ref string name, ref bool NoMarker, bool isForMeeting, PlayerControl seer, PlayerControl seen = null)
    {
        seen ??= seer;
        if (!GameStates.CalledMeeting || seen == null || !isSMMode) return false;

        NoMarker = true;
        if (!Pages[nowPage].ContainsKey(seen.PlayerId))
        {
            name = "";
            return true;
        }
        var targetId = Pages[nowPage][seen.PlayerId];
        name = targetId == 255 ? $"<color={RoleInfo.RoleColorCode}>" + "NextPage".GetString() + "</color>" : Utils.GetPlayerColor(targetId);

        return true;
    }

    public override string GetLowerText(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false, bool isForHud = false)
    {
        if (!GameStates.CalledMeeting || seen != null || !isSMMode) return "";
        return $"<color={RoleInfo.RoleColorCode}>{(isForHud ? "SMSkipCancel".GetString() : $"<size=75%>{"SMSkipCancel".GetString()}</size>")}</color>";
    }

    public override void OverrideDisplayRoleNameAsSeer(PlayerControl seen, ref bool enabled, ref Color roleColor, ref string roleText, ref bool addon)
    {
        if (!ChanneledPlayers.Contains(seen.PlayerId)) return;
        enabled = true;
        var role = seen.GetCustomRole();
        var info = role.GetRoleInfo();
        roleColor = !ShowTeamsInsteadOfRoles.GetBool() ? info.RoleColor : info.CustomRoleType switch
        {
            CustomRoleTypes.Impostor => ModColors.ImpostorRed,
            CustomRoleTypes.Madmate => ModColors.ImpostorRed,
            CustomRoleTypes.Crewmate => ModColors.CrewMateBlue,
            CustomRoleTypes.Neutral => ModColors.NeutralGray,
            _ => ModColors.CrewMateBlue
        };
        roleText = !ShowTeamsInsteadOfRoles.GetBool() ? UtilsRoleText.GetRoleName(role) : info.CustomRoleType.GetStringV2();
        addon = false;
    }

    // 投票
    public override bool CheckVoteAsVoter(byte votedForId, PlayerControl voter)
    {
        if (Is(voter))
        {
            var isSelfVote = CheckSelfVoteMode(voter, votedForId, out var status);
            // 自投票時、もう一度シェイプRpcを送る
            if (status is VoteStatus.Self && canUseAbility)
            {
                IMeetingShapeshift.SendDesyncShapeshifterRpc(Player);
                return false;
            }
            // スキップだった場合、霊媒をキャンセル
            if (status is VoteStatus.Skip && isSMMode)
            {
                Pages.Clear();
                return false;
            }
        }
        return true;
    }

    // アビリティボタン
    public override string GetAbilityButtonText() => "SpiritualMediumAbilitytext".GetString();


    // -------------------------------------------------------------------- //
    //                             メソッド                                 //
    // -------------------------------------------------------------------- //
    /// <summary>
    /// ページの初期化/アップデート(今後アップデートを分けてもいいかも
    /// </summary>
    private void PairingPages()
    {
        var loop = 0;
        breaked = false;

        if (Pages.ContainsKey(nowPage)) Pages.Remove(nowPage);

        foreach (var pc in PlayerCatch.AllAlivePlayerControls)
        {
            // 死人がこれ以上いない場合
            if (loop < 0 || loop >= DeadPlayers.Count)
            {
                breaked = true;
                break;
            }
            var innerDict = new Dictionary<byte, byte>();
            innerDict.Add(pc.PlayerId, DeadPlayers[loop].PlayerId);
            DeadPlayers.Remove(DeadPlayers[loop]); // アップデート用
            Pages.Add(nowPage, innerDict);
            loop++;
        }
        // 生存者の数 <= 死人の数
        if (!breaked)
        {
            // 最後のプレイヤーの名前を「次のページへ」にする(名前変更は別で)
            Pages[nowPage][(byte)Pages.Count] = 255;
        }
    }

    private void SpritualMedium(PlayerControl target)
    {
        var role = target.GetCustomRole();
        var name = target.GetRealName().RemoveHtmlTags();
        // 役職表示なら
        if (!ShowTeamsInsteadOfRoles.GetBool())
            Utils.SendMessage(string.Format("SpiritualMediumMsg".GetString(), name, UtilsRoleText.GetRoleName(role)), Player.PlayerId, "SpiritualMediumResults".GetString());
        else
            Utils.SendMessage(string.Format("SpiritualMediumTeamMsg".GetString(), name, role.GetRoleInfo().CustomRoleType.GetStringV2()), Player.PlayerId, "SpiritualMediumResults".GetString());

        ChanneledPlayers.Add(target.PlayerId);
        Pages.Clear();

        gameCount--;
        mtgCount--;
    }
}*/