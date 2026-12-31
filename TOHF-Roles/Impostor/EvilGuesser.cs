using System.Collections.Generic;
using AmongUs.GameOptions;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;

namespace TownOfHost.Roles.Impostor;

public sealed class EvilGuesser : RoleBase, IImpostor
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(EvilGuesser),
            player => new EvilGuesser(player),
            CustomRoles.EvilGuesser,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Impostor,
            10006500,
            SetupOptionItem,
            "eg",
            OptionSort: (2, 201),
            isTohfRole: true,
            from: From.TheOtherRoles,
            useRoleHelpButton: true
        );

    public EvilGuesser(PlayerControl player)
        : base(RoleInfo, player)
    {
        ReloadedBullets ??= new();
    }
    public override void Add()
    {
        //毎ゲーム(または役職割当/変更)時に自身の弾数を初期化する
        ReloadedBullets[Player.PlayerId] = 0;
    }

    enum Op
    {
        CanGuessTime,
        OwnCanGuessTime,
        CanGuessVanilla,
        IndividualSettingOfCanGuessTeam,
        CanGuessImpostor,
        CanGuessMadmate,
        CanGuessCrewmate,
        CanGuessNeutral,
        CanWhiteCrew,
        CanGuessTaskDoneSnitch,

        BulletReloadAfterEachKill,
        EachKillCount,
        EachReloadCount,
        BulletReloadAfterKillCountExceeds,
        ExceedKillCount,
        ExceedReloadCount
    }

    public static OptionItem
        CanGuessTime,
        OwnCanGuessTime,
        CanGuessVanillaRole,
        IndividualSettingOfCanGuessTeam,
        CanGuessImpostor,
        CanGuessMadmate,
        CanGuessCrewmate,
        CanGuessNeutral,
        CanGuessWhiteCrew,
        CanGuessTaskDoneSnitch
        ,
        // 弾丸補充設定
        BulletReloadAfterEachKill,
        EachKillCount,
        EachReloadCount,
        BulletReloadAfterKillCountExceeds,
        ExceedKillCount,
        ExceedReloadCount
        ;

    public static Dictionary<byte, int> ReloadedBullets;

    private static void SetupOptionItem()
    {
        CanGuessTime = IntegerOptionItem.Create(RoleInfo, 10, Op.CanGuessTime, new(1, 15, 1), 3, false);
        OwnCanGuessTime = IntegerOptionItem.Create(RoleInfo, 11, Op.OwnCanGuessTime, new(1, 15, 1), 1, false);

        CanGuessVanillaRole = UtilsF.BoolOpt(RoleInfo, 12, Op.CanGuessVanilla, false);
        IndividualSettingOfCanGuessTeam = UtilsF.BoolOpt(RoleInfo, 13, Op.IndividualSettingOfCanGuessTeam, false);

        CanGuessImpostor = UtilsF.BoolOpt(RoleInfo, 14, Op.CanGuessImpostor, true, IndividualSettingOfCanGuessTeam);
        CanGuessMadmate = UtilsF.BoolOpt(RoleInfo, 15, Op.CanGuessMadmate, true, IndividualSettingOfCanGuessTeam);
        CanGuessCrewmate = UtilsF.BoolOpt(RoleInfo, 16, Op.CanGuessCrewmate, true, IndividualSettingOfCanGuessTeam);
        CanGuessNeutral = UtilsF.BoolOpt(RoleInfo, 17, Op.CanGuessNeutral, true, IndividualSettingOfCanGuessTeam);

        CanGuessWhiteCrew = UtilsF.BoolOpt(RoleInfo, 18, Op.CanWhiteCrew, false);
        CanGuessTaskDoneSnitch = UtilsF.BoolOpt(RoleInfo, 19, Op.CanGuessTaskDoneSnitch, false).SetRoleHelpButton(CustomRoles.Snitch);

        // 弾丸補充設定
        BulletReloadAfterEachKill = UtilsF.BoolOpt(RoleInfo, 20, Op.BulletReloadAfterEachKill, false).SetColorcode("#fff800");
        EachKillCount = IntegerOptionItem.Create(RoleInfo, 21, Op.EachKillCount, new(0, 20, 1), 2, false, BulletReloadAfterEachKill);
        EachReloadCount = IntegerOptionItem.Create(RoleInfo, 22, Op.EachReloadCount, new(0, 20, 1), 1, false, BulletReloadAfterEachKill);

        BulletReloadAfterKillCountExceeds = UtilsF.BoolOpt(RoleInfo, 23, Op.BulletReloadAfterKillCountExceeds, false).SetColorcode("#fff800");
        ExceedKillCount = IntegerOptionItem.Create(RoleInfo, 24, Op.ExceedKillCount, new(0, 20, 1), 5, false, BulletReloadAfterKillCountExceeds);
        ExceedReloadCount = IntegerOptionItem.Create(RoleInfo, 25, Op.ExceedReloadCount, new(0, 20, 1), 2, false, BulletReloadAfterKillCountExceeds);
    }

    public void OnMurderPlayerAsKiller(MurderInfo info)
    {
        if (BulletReloadAfterEachKill.GetBool())
        {
            if (MyState.GetKillCount() % EachKillCount.GetInt() == 0)
                ReloadedBullets[Player.PlayerId] += EachReloadCount.GetInt();
        }
        if (BulletReloadAfterKillCountExceeds.GetBool())
        {
            if (MyState.GetKillCount() == ExceedKillCount.GetInt())
                ReloadedBullets[Player.PlayerId] += ExceedReloadCount.GetInt();
        }
    }

    public override string GetMark(PC seer, PC seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        return isForMeeting ? $" <color=#fff800>{seen.PlayerId}</color>" : "";
    }
}