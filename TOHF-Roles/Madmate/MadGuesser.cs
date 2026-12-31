using System.Collections.Generic;
using AmongUs.GameOptions;
using TownOfHost.Roles.Core;

namespace TownOfHost.Roles.Impostor;

public sealed class MadGuesser : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(MadGuesser),
            player => new MadGuesser(player),
            CustomRoles.MadGuesser,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Madmate,
            10006700,
            SetupOptionItem,
            "mg",
            OptionSort: (3, 204),
            isTohfRole: true,
            from: From.TownOfHost_Y,
            useRoleHelpButton: true
        );

    public MadGuesser(PlayerControl player)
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

        // 弾丸補充設定
        BulletReloadAfterEachCompTask,
        EachCompTaskCount,
        EachReloadCount,
        BulletReloadAfterCompTaskCountExceeds,
        ExceedCompTaskCount,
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
        BulletReloadAfterEachCompTask,
        EachCompTaskCount,
        EachReloadCount,
        BulletReloadAfterCompTaskCountExceeds,
        ExceedCompTaskCount,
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
        BulletReloadAfterEachCompTask = UtilsF.BoolOpt(RoleInfo, 20, Op.BulletReloadAfterEachCompTask, false).SetColorcode("#fff800");
        EachCompTaskCount = IntegerOptionItem.Create(RoleInfo, 21, Op.EachCompTaskCount, new(0, 30, 1), 3, false, BulletReloadAfterEachCompTask);
        EachReloadCount = IntegerOptionItem.Create(RoleInfo, 22, Op.EachReloadCount, new(0, 20, 1), 1, false, BulletReloadAfterEachCompTask);

        BulletReloadAfterCompTaskCountExceeds = UtilsF.BoolOpt(RoleInfo, 23, Op.BulletReloadAfterCompTaskCountExceeds, false).SetColorcode("#fff800");
        ExceedCompTaskCount = IntegerOptionItem.Create(RoleInfo, 24, Op.ExceedCompTaskCount, new(0, 30, 1), 6, false, BulletReloadAfterCompTaskCountExceeds);
        ExceedReloadCount = IntegerOptionItem.Create(RoleInfo, 25, Op.ExceedReloadCount, new(0, 20, 1), 2, false, BulletReloadAfterCompTaskCountExceeds);
    }

    public override bool OnCompleteTask(uint taskid)
    {
        if (BulletReloadAfterEachCompTask.GetBool() && EachCompTaskCount.GetInt() > 0)
        {
            if (MyTaskState.CompletedTasksCount % EachCompTaskCount.GetInt() == 0)
                ReloadedBullets[Player.PlayerId] += EachReloadCount.GetInt();
        }
        if (BulletReloadAfterCompTaskCountExceeds.GetBool())
        {
            if (MyTaskState.CompletedTasksCount == ExceedCompTaskCount.GetInt())
                ReloadedBullets[Player.PlayerId] += ExceedReloadCount.GetInt();
        }
        return true;
    }

    public override string GetMark(PC seer, PC seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        return isForMeeting ? $" <color=#fff800>{seen.PlayerId}</color>" : "";
    }
}