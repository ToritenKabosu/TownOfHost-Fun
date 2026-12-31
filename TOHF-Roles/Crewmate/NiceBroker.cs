// 考案: yukiさん
using System.Linq;
using AmongUs.GameOptions;
using TownOfHost.Roles.Core;

namespace TownOfHost.Roles.Impostor;

public sealed class NiceBroker : RoleBase
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(NiceBroker),
            player => new NiceBroker(player),
            CustomRoles.NiceBroker,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            10007700,
            SetupOptionItem,
            "nb",
            OptionSort: (3, 200),
            isTohfRole: true,
            Desc: () => "BrokerInfoLong".GetString()
        );

    public NiceBroker(PlayerControl player)
    : base(
        RoleInfo,
        player
    )
    {
        remainingAbilityUsageCount = MaxAbilityUsageCountsEveryMeeting.GetByte();
    }

    static OptionItem
        MaxAbilityUsageCountsEveryMeeting
        ;

    byte remainingAbilityUsageCount;

    private static void SetupOptionItem()
    {
        MaxAbilityUsageCountsEveryMeeting = UtilsF.SkillMaximumCountsOpt_Meeting(RoleInfo, 10);
    }

    public override void OnStartMeeting()
    {
        remainingAbilityUsageCount = MaxAbilityUsageCountsEveryMeeting.GetByte();
    }

    // true => キャンセル
    // false => そのまま
    public static bool OnReceiveChat(PlayerControl pc, string[] args)
    {
        if (args[0] != "/cmd" || args.Length <= 1) return false;
        args = args.Skip(1).ToArray();
        if (args[0].StartsWith("/") is false) args[0] = $"/{args[0]}";
        if (args[0].StartsWith("/broker") || args[0].StartsWith("/bk"))
        {
            if (pc.GetRoleClass() is not NiceBroker broker) return false;
            if (args.Length > 1)
            {
                if (broker.remainingAbilityUsageCount > 0)
                {
                    var text = string.Join(" ", args.Skip(1)).Trim();
                    if (string.IsNullOrEmpty(text) is false)
                    {
                        broker.SendAnonymousMessage(text);
                    }
                }
                else
                {
                    Utils.SendMessage("BrokerMessageMaxUses".GetString(), pc.PlayerId);
                }
            }
            return true;
        }
        return false;
    }

    public void SendAnonymousMessage(string text)
    {
        remainingAbilityUsageCount--;
        Utils.SendMessage("<color=#888888>" + "BrokerMessagePrefix".GetString() + "</color>" + text, title: "<color=#888888>" + "BrokerMessageTitle".GetString() + "</color>");
    }
}