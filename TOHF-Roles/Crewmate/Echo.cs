// 考案: yukiさん
using System.Collections.Generic;
using AmongUs.GameOptions;
using TownOfHost.Roles.Core;

namespace TownOfHost.Roles.Crewmate;

public sealed class Echo : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Echo),
            player => new Echo(player),
            CustomRoles.Echo,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            10004500,
            SetupOptionItem,
            "eh",
            "#c8fff1",
            OptionSort: (5, 201),
            isTohfRole: true,
            SpritSettings: true,
            Desc: () => (AddGuard.GetBool() ? "EchoDesc2" : "EchoDesc").GetString()
        );

    public Echo(PlayerControl player)
    : base(
       RoleInfo,
       player
       )
    {
        CustomRoleManager.OnMurderPlayerOthers.Add(OnMurderPlayerOthers);
        isSuicide = false;
        haveGuards = (byte)(AddGuard.GetBool() ? GuardCount.GetInt() : 0);
    }

    public override void OnDestroy()
    {
        CustomRoleManager.OnMurderPlayerOthers.Remove(OnMurderPlayerOthers);
    }

    enum Opts
    {
        AddGuard,
        GuardCount,
        GuardPower,
        SympathizeSetIndividually,
        Sympathizes
    }

    static OptionItem AddGuard;
    static OptionItem GuardCount;
    static OptionItem GuardPower;
    static OptionItem SympathizeSetIndividually;
    static Dictionary<CustomDeathReason, OptionItem> Sympathizes;

    bool isSuicide;
    byte haveGuards;

    private static void SetupOptionItem()
    {
        AddGuard = UtilsF.BoolOpt(RoleInfo, 10, Opts.AddGuard, false);

        GuardCount = IntegerOptionItem.Create(RoleInfo, 11, Opts.GuardCount, new(1, 99, 1), 1, false, parent: AddGuard);

        GuardPower = Utils.CreateGuardPowerOption(RoleInfo, 12, Opts.GuardPower, 1, parent: AddGuard);

        SympathizeSetIndividually = UtilsF.BoolOpt(RoleInfo, 13, Opts.SympathizeSetIndividually, false);

        Sympathizes = new();
        byte offset = 14;
        foreach (var dr in EnumHelper.GetAllValues<CustomDeathReason>()
            .RemoveItems([CustomDeathReason.Evaporation, CustomDeathReason.FakeDeath, /*CustomDeathReason.KillHost, */CustomDeathReason.Firecrac, CustomDeathReason.Petrify, CustomDeathReason.Magic, CustomDeathReason.Predation])
            )
        {
            offset++;
            SetupSympathizesOption(dr, offset);
        }

        static void SetupSympathizesOption(CustomDeathReason reason, int offset)
        {
            var id = RoleInfo.ConfigId + offset;
            var parent = SympathizeSetIndividually;
            var reasonName = $"DeathReason.{(reason is CustomDeathReason.Counter ? "RevengeSheriff" : reason is CustomDeathReason.Revenge ? "RevengeVentHunter" : reason)}";
            Dictionary<string, string> replace = new()
            {
                { "%reason%", reasonName.GetString() }
            };
            Sympathizes[reason] = BooleanOptionItem.Create(id, Opts.Sympathizes + "%reason%", true, TabGroup.CrewmateRoles, false).SetParent(parent).SetParentRole(CustomRoles.Echo);
            Sympathizes[reason].ReplacementDictionary = replace;
        }
    }

    private void OnMurderPlayerOthers(MurderInfo info)
    {
        var (killer, target) = info.AttemptTuple;
        if (target.Is(Player) && haveGuards > 0)
        {
            info.GuardPower = GuardPower.GetInt();
            haveGuards--;
            return;
        }
        if (!Player.IsAlive()) return;
        if (Player.GetPlainShipRoom() != target.GetPlainShipRoom()) return;
        if (isSuicide) return;

        // 設定チェック
        if (!SympathizeSetIndividually.GetBool())
            Sympathize();
        else
        {
            if (Sympathizes.TryGetValue(target.GetCustomDeathReason(), out var opt) && opt.GetBool())
                Sympathize();
        }

        void Sympathize()
        {
            if (!GameStates.CalledMeeting)
            {
                isSuicide = true;
                Player.Suicide(Player, CustomDeathReason.Sympathize);
                UtilsGameLog.AddGameLogsub($"┗ {string.Format("GameLog.Sympathize".GetString(), ("DeathReason." + target.GetCustomDeathReason()).GetString())}");
                _ = new LateTask(() =>
                {
                    isSuicide = false;
                }, 0.2f, "isSuicide assign false");

                Achievements.RpcCompleteAchievement(Player.PlayerId, 0, achievements[0]);
            }
        }
    }

    public static Dictionary<int, Achievement> achievements = new();
    [Attributes.DelayPluginModuleInitializer]
    public static void Load()
    {
        var a1 = new Achievement(RoleInfo, 0, 0, 0, Difficulty.Silver);
        achievements.Add(0, a1);
    }
}
