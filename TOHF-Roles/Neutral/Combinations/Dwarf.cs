// 考案: たそさん
/*
using AmongUs.GameOptions;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using static TownOfHost.Roles.Neutral.SnowWhite;

namespace TownOfHost.Roles.Neutral;

internal class Dwarf : RoleBase, IKillFlashSeeable
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Dwarf),
            player => new Dwarf(player),
            CustomRoles.Dwarf,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Neutral,
            10003550,
            SetupOptionItems,
            "dw",
            "#bbbbbb",
            (8, 201),
            tab: TabGroup.Combinations,
            assignInfo: new RoleAssignInfo(CustomRoles.Dwarf, CustomRoleTypes.Impostor)
            {
                AssignCountRule = new(1, 1, 1),
                AssignUnitRoles = new CustomRoles[2] { CustomRoles.SnowWhite, CustomRoles.Dwarf }
            },
            combination: CombinationRoles.SnowWhiteandDwarf,
            countType: CountTypes.SnowWhites
        );
    public Dwarf(PlayerControl player)
    : base(
        RoleInfo,
        player
    )
    {
        DwarfPlayer = Player;
        TargetArrow.Add(DwarfPlayer.PlayerId, SnowWhitePlayer.PlayerId);
    }

    /// <summary>小人のプレイヤー</summary>
    public static PlayerControl DwarfPlayer;

    private static void SetupOptionItems()
    {

    }

    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
        => Is(seen ??= seer) && DwartCanUseAbility
        ? $"<color={SnowWhitePlayer.GetRoleColorCode()}>{TargetArrow.GetArrows(seer)}</color>"
        : "";

    public bool? CheckKillFlash(MurderInfo info) => /*info.AttemptKiller.PlayerId == SnowWhitePlayer.PlayerId;*/
/*DwartCanUseAbility;
}
*/