// 考案: たそさん
/*
using AmongUs.GameOptions;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;

using static TownOfHost.Roles.Neutral.Dwarf;

namespace TownOfHost.Roles.Neutral;

internal class SnowWhite : RoleBase, ILNKiller, IKillFlashSeeable
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(SnowWhite),
            player => new SnowWhite(player),
            CustomRoles.SnowWhite,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Neutral,
            10003500,
            SetupOptionItems,
            "sw",
            "#bbbbbb",
            (8, 202),
            tab: TabGroup.Combinations,
            assignInfo: new RoleAssignInfo(CustomRoles.SnowWhite, CustomRoleTypes.Impostor)
            {
                AssignCountRule = new(1, 1, 1),
                AssignUnitRoles = new CustomRoles[2] { CustomRoles.SnowWhite, CustomRoles.Dwarf }
            },
            combination: CombinationRoles.SnowWhiteandDwarf,
            countType: CountTypes.SnowWhites
        );
    public SnowWhite(PlayerControl player)
    : base(
        RoleInfo,
        player
    )
    {
        SnowWhitePlayer = Player;
        UglyPlayer = null;
        DwartCanUseAbility = true;
    }

    static OptionItem CanUseSabotage;

    enum Opts
    {

    }
    /// <summary>白雪姫のプレイヤー</summary>
    public static PlayerControl SnowWhitePlayer;
    /// <summary>指定されたプレイヤー</summary>
    public static PlayerControl UglyPlayer;
    /// <summary>小人がスキルを使用できるか</summary>
    public static bool DwartCanUseAbility;

    private static void SetupOptionItems()
    {
        CanUseSabotage = BooleanOptionItem.Create(RoleInfo, 10, GeneralOption.CanUseSabotage, true, false);
    }


    public bool CanUseSabotageButton() => CanUseSabotage.GetBool();

    public override void OnSpawn(bool initialState)
    {
        GetUglyPlayer();
    }

    private void GetUglyPlayer()
    {
        UglyPlayer = UtilsF.RandomAlivePlayer([Player, DwarfPlayer]);
    }

    public void OnCheckMurderAsKiller(MurderInfo info)
    {
        DwartCanUseAbility = info.AttemptTarget.PlayerId == UglyPlayer.PlayerId;
    }

    public override string GetLowerText(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false, bool isForHud = false)
           // seenがnullだったらseerの値を使う、でなければseenの値を使う
        => Is(seen ??= seer) && UglyPlayer.IsAlive()
        ? string.Format("UglyPlayerNotify".GetString(), Utils.GetPlayerColor(UglyPlayer, true))
        : "";

    public bool? CheckKillFlash(MurderInfo info) => DwartCanUseAbility;
}
*/