#if DEBUG
using AmongUs.GameOptions;
using Hazel;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;

namespace TownOfHost.Roles.Impostor;

public sealed class TrickSpeaker : RoleBase, IImpostor
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(TrickSpeaker),
            player => new TrickSpeaker(player),
            CustomRoles.TrickSpeaker,
            () => RoleTypes.Impostor,
            CustomRoleTypes.Impostor,
            10000900,
            SetupOptionItem,
            "tsr",
            isTohfRole: true
        );
    public TrickSpeaker(PlayerControl player)
    : base(
        RoleInfo,
        player
    )
    {
        oneGameSkillCount = 0;
        oneMeetingSkillCount = 0;
    }

    enum Opts
    {

    }

    static OptionItem OneMtgSkillUsages;
    static OptionItem OneGameSkillUsages;

    static byte oneGameSkillCount; // 1ゲームのスキル使用回数
    static byte oneMeetingSkillCount; // 1会議のスキル使用回数
    static byte targetId; // ターゲットのId

    private static void SetupOptionItem()
    {
        OneGameSkillUsages = UtilsF.SkillMaximumCountsOpt_Game(RoleInfo, 10)
            .SetValueFormat(OptionFormat.Times);

        OneMtgSkillUsages = IntegerOptionItem.Create(RoleInfo, 11, UtilsF.OptsF.OneMeetingMaximumSkillUsages, new(1, 20, 1), 1, false)
            .SetValueFormat(OptionFormat.Times);

    }

    // Id表示
    public override string GetMark(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        if (!GameStates.IsMeeting) return "";
        return seen.PlayerId.ToString();
    }

    public void Speak(PlayerControl user, string targetIdText, string text)
    {
        /*
        // 使用できるかチェック
        if (oneMeetingSkillCount == OneMtgSkillUsages.GetInt() || oneGameSkillCount == OneGameSkillUsages.GetInt())
        {
            "ReachedMaximumNumberOfSkills".GetString().SendMessage(user.PlayerId);
            return;
        }
        if (!user.Is(CustomRoles.TrickSpeaker))
        {
            string.Format("OnlyCanUseThatCommand".GetString(), "TrickSpeaker".GetString()).SendMessage(user.PlayerId);
            return;
        }
        */
        // ターゲットのIdを取得
        try
        {
            targetId = byte.Parse(targetIdText);
        }
        catch
        {
            "InvalidValueMsg".GetString().SendMessage(user.PlayerId);
            return;
        }

        LogInfo($"{user.Data.GetLogPlayerName()}が{targetId.GetPlayerControl().Data.GetLogPlayerName()}に成りすまして発言");

        oneGameSkillCount++;
        oneMeetingSkillCount++;

        var sender = CustomRpcSender.Create("SendChat_TrickSpeaker", SendOption.None);
        sender.StartMessage(-1);
        {
            var target = targetId.GetPlayerControl();

            var targetOutfit = target.GetDefaultOutfit();
            var Tcolor = targetOutfit.ColorId;
            var PlayerOutfit = Player.GetDefaultOutfit();
            var PlayerName = Player.GetRealName();
            var Pcolor = PlayerOutfit.ColorId;

            foreach (var sendTo in PlayerCatch.AllPlayerControls)
            {
                //if (sendTo.PlayerId == targetId) continue;
                var sendToOutfit = sendTo.GetDefaultOutfit();
                var name = sendTo.GetRealName();
                // 見た目変更
                sendTo.RpcSetColor((byte)Tcolor);
                sendTo.RpcSetHat(targetOutfit.HatId);
                sendTo.RpcSetName(target.GetRealName());
                sendTo.RpcSetSkin(targetOutfit.SkinId);
                sendTo.RpcSetVisor(targetOutfit.VisorId);
                // 見た目変更終わり
                Utils.SendMessage(text, sendTo.PlayerId, targetOutfit.PlayerName);
                // 見た目戻す
                sendTo.RpcSetColor((byte)sendToOutfit.ColorId);
                sendTo.RpcSetHat(sendToOutfit.HatId);
                sendTo.RpcSetName(name);
                sendTo.RpcSetSkin(sendToOutfit.SkinId);
                sendTo.RpcSetVisor(sendToOutfit.VisorId);
                // 見た目戻す終わり
            }
        }
        sender.EndMessage();
        sender.SendMessage();
    }

    /*public static void SendChat(PlayerControl sendPC, PlayerControl sendTo, string text)
    {
        var writer = CustomRpcSender.Create("MessagesToSend", SendOption.None);

        var name = sendPC.GetRealName();

        // sendPC: 送る人
        // sendTo: 送られる人

        writer.StartMessage(sendTo.GetClientId());
        {
            // sendTo視点でsendPCの名前を変更
            writer.StartRpc(sendTo.NetId, (byte)RpcCalls.SetName)
                .Write(sendPC.Data.NetId)
                .Write(sendPC.GetRealName())
                .EndRpc();

            var outfit = sendPC.GetDefaultOutfit();
            ChangeOutfit();

            writer.StartRpc(sendTo.NetId, (byte)RpcCalls.SendChat)
                .Write(text)
                .EndRpc();

            writer.StartRpc(sendTo.NetId, (byte)RpcCalls.SetName)
                .Write(sendPC.Data.NetId)
                .Write(name)
                .EndRpc();
        }
        writer.EndMessage();
        writer.SendMessage();

        // 送られる人視点で送る人の見た目を変更
        void ChangeOutfit(NetworkedPlayerInfo.PlayerOutfit outfit)
        {
            var sender = CustomRpcSender.Create("TrickSpeaker_SendChat_ChangeOutfit", SendOption.Reliable);
            sender.StartMessage(sendTo.GetClientId());
            {
                sender.StartRpc(sendPC.NetId, RpcCalls.SetColor)
                .Write(sendPC.NetId)
                .Write(outfit.ColorId)
                .EndRpc();

                sender.StartRpc(sendPC.NetId, RpcCalls.SetHatStr)
                .Write(outfit.HatId)
                .Write(outfit.ColorId)
                .EndRpc();
                sender.StartRpc(sendPC.NetId, RpcCalls.SetSkinStr)
                .Write(outfit.SkinId)
                .Write(outfit.ColorId)
                .EndRpc();
                sender.StartRpc(sendPC.NetId, RpcCalls.SetVisorStr)
                .Write(outfit.VisorId)
                .Write(outfit.ColorId)
                .EndRpc();
            }
            sender.EndMessage();
            sender.SendMessage();
        }
    }*/

    public override void AfterMeetingTasks()
    {
        oneMeetingSkillCount = 0;
    }
}
#endif