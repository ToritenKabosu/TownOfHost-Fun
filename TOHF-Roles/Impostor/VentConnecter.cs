// 考案: ぷりんさん
using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using Hazel;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using UnityEngine;

namespace TownOfHost.Roles.Impostor;

public sealed class VentConnecter : RoleBase, IImpostor, IUsePhantomButton
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(VentConnecter),
            player => new VentConnecter(player),
            CustomRoles.VentConnecter,
            () => RoleTypes.Phantom,
            CustomRoleTypes.Impostor,
            10005700,
            SetupOptionItem,
            "vc",
            OptionSort: (6, 205),
            isTohfRole: true,
            Desc: () => string.Format("VentConnecterDesc".GetString(), ((CommsSabotageModes)CommsSabotageMode.GetValue()).GetStringV2())
        );

    public VentConnecter(PlayerControl player)
    : base(
        RoleInfo,
        player
    )
    {
        isConnectMode = false;
        vent1 = 255;
        vent2 = 255;
    }

    enum Op
    {
        CommsSabotageMode,
        DisableUnconnectedVentsAfterConnection
    }

    enum CommsSabotageModes
    {
        DefaultVentMode,
        VentConnectMode,
        NowMode
    }

    static OptionItem CommsSabotageMode,
        DisableUnconnectedVentsAfterConnection;

    bool isConnectMode;

    byte vent1;
    byte vent2;

    private static void SetupOptionItem()
    {
        CommsSabotageMode = StringOptionItem.Create(RoleInfo, 10, Op.CommsSabotageMode, EnumHelper.GetAllNames<CommsSabotageModes>(), 0, false);
        DisableUnconnectedVentsAfterConnection = UtilsF.BoolOpt(RoleInfo, 11, Op.DisableUnconnectedVentsAfterConnection, false);
    }

    public override void ApplyGameOptions(IGameOptions opt)
    {
        AURoleOptions.PhantomCooldown = 0.02f;
    }

    private void SendRPC()
    {
        if (!AmongUsClient.Instance.AmHost) return;
        using var sender = CreateSender();
        sender.Writer.Write(isConnectMode);
        sender.Writer.Write(vent1);
        sender.Writer.Write(vent2);
    }

    public override void ReceiveRPC(MessageReader reader)
    {
        isConnectMode = reader.ReadBoolean();
        vent1 = reader.ReadByte();
        vent2 = reader.ReadByte();
    }

    public void OnClick(ref bool AdjustKillCooldown, ref bool? ResetCooldown)
    {
        AdjustKillCooldown = false;
        ResetCooldown = false;
        if (((CommsSabotageModes)CommsSabotageMode.GetValue() is not CommsSabotageModes.NowMode && !Utils.IsActive(SystemTypes.Comms)) && (vent1 == 255 || vent2 == 255))
        {
            isConnectMode = !isConnectMode;
            SendRPC();
            UtilsNotifyRoles.NotifyRoles();
        }
        else if (vent1 != 255 && vent2 != 255)
        {
            vent1 = 255;
            vent2 = 255;
            SendRPC();
            UtilsNotifyRoles.NotifyRoles();
        }
    }

    public override bool OnEnterVent(PlayerPhysics physics, int ventId)
    {
        if (isConnectMode)
        {
            // ベント1が空
            if (vent1 == 255)
            {
                vent1 = (byte)ventId;
                SendRPC();
                UtilsNotifyRoles.NotifyRoles();
                return false;
            }
            // ベント2が空
            else if (vent2 == 255)
            {
                // 同じﾍﾞﾝﾄでない
                if (ventId != vent1)
                {
                    vent2 = (byte)ventId;
                    isConnectMode = false;
                    SendRPC();
                    UtilsNotifyRoles.NotifyRoles();
                }
                Achievements.RpcCompleteAchievement(Player.PlayerId, 0, achievements[0]);
                return false;
            }
        }
        // コネクト済み
        if (ventId == vent1)
        {
            TP(vent2);
        }
        else if (ventId == vent2)
        {
            TP(vent1);
        }

        // ベントにテレポート
        void TP(byte id)
        {
            _ = new LateTask(() =>
            {
                if (!GameStates.IsInTask || Player == null) return;
                var pos = ShipStatus.Instance.AllVents.FirstOrDefault(v => v.Id == id).transform.position + new Vector3(0f, 0.1f);
                Player.RpcSnapToForced(pos);

                if (Patches.ISystemType.VentilationSystemUpdateSystemPatch.NowVentId.ContainsKey(Player.PlayerId))
                    Patches.ISystemType.VentilationSystemUpdateSystemPatch.NowVentId[Player.PlayerId] = id;

                if (!achievements[1].IsCompleted)
                {
                    var pl_pos = Player.GetTruePosition();
                    foreach (var pc in PlayerCatch.AllAlivePlayerControls.Where(pc => !pc.GetCustomRole().IsImpostor()))
                    {
                        var dis = Vector2.Distance(pl_pos, pc.GetTruePosition());
                        if (dis > pc.GetVision())
                        {
                            Achievements.RpcCompleteAchievement(Player.PlayerId, 0, achievements[1]);
                            break;
                        }
                    }
                }

            }, 0.8f, $"VentConnecter_TP to {id}");
        }
        var cancel = !(
            DisableUnconnectedVentsAfterConnection.GetBool() && // 設定がオンで、
            vent1 != 255 && vent2 != 255 && // コネクト済みで、
            vent1 != ventId && vent2 != ventId // 使用ベントがコネクトされていない場合キャンセル
            );

        return cancel;
    }

    public override bool CanVentMoving(PlayerPhysics physics, int ventId)
    {
        if (ventId == vent1 || ventId == vent2) return false;
        return !(
            DisableUnconnectedVentsAfterConnection.GetBool() && // 設定がオンで、
            vent1 != 255 && vent2 != 255 && // コネクト済みで、
            vent1 != ventId && vent2 != ventId // 使用ベントがコネクトされていない場合
            );
    }

    public override bool OnSabotage(PlayerControl player, SystemTypes systemType)
    {
        if (systemType == SystemTypes.Comms)
        {
            if ((CommsSabotageModes)CommsSabotageMode.GetValue() is CommsSabotageModes.DefaultVentMode)
                isConnectMode = false;
            else if ((CommsSabotageModes)CommsSabotageMode.GetValue() is CommsSabotageModes.VentConnectMode)
                isConnectMode = true;

            SendRPC();
            UtilsNotifyRoles.NotifyRoles();
        }
        return true;
    }

    public override string GetProgressText(bool comms = false, bool GameLog = false)
    {
        var str = $"<color={RoleInfo.RoleColorCode}>" + (isConnectMode ? "[Connect]" : "[Default]");

        if (vent1 != 255 && vent2 == 255)
            str += "□";
        else if (vent1 != 255 && vent2 != 255)
            str += "■";

        str += "</color>";

        return str;
    }

    public override string GetLowerText(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false, bool isForHud = false)
    {
        if (seen != null) return "";
        var str = isForHud ? "" : "<size=50%>" + (vent1 == 255 || vent2 == 255 ? "VentConnecterVentConnect".GetString() + "\n" : "") + (vent1 != 255 && vent2 != 255 ? "VentConnecterPhantomReset" : "VentConnecterPhantomSwitchingMode").GetString() + "</size>";
        return str;
    }

    public override void AfterMeetingTasks()
    {
        vent1 = 255;
        vent2 = 255;
        SendRPC();
    }

    public override string GetAbilityButtonText()
        => ("VentConnecterAbilitytext" + (vent1 != 255 && vent2 != 255 ? '2' : '1')).GetString();

    public override string GetImpostorVentButtonText()
        => isConnectMode ? "VentConnecterVenttext".GetString() : Translator.GetString(StringNames.VentLabel);

    public bool OverrideImpVentButton(out string text)
    {
        text = "Shema.VentConnecter_Ability";
        return isConnectMode;
    }

    public static Dictionary<int, Achievement> achievements = new();
    [Attributes.DelayPluginModuleInitializer]
    public static void Load()
    {
        var a1 = new Achievement(RoleInfo, 0, 0, 0, Difficulty.Bronze);
        var a2 = new Achievement(RoleInfo, 1, 0, 0, Difficulty.Silver);
        achievements.Add(0, a1);
        achievements.Add(1, a2);
    }
}
