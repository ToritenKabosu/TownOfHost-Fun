// 考案: ごまさん
// ゲーム内credit(From)書いてねだって
using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using TownOfHost.Roles.Core;
using UnityEngine;

namespace TownOfHost.Roles.Crewmate;

public sealed class Signal : RoleBase, IPet
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Signal),
            player => new Signal(player),
            CustomRoles.Signal,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            10005900,
            SetupOptionItem,
            "sg",
            "#2121ff",
            OptionSort: (6, 200),
            isTohfRole: true,
            Desc: () => string.Format("SignalDesc".GetString(), SensorRange.GetFloat(), (AllPlayersKnowSensorPos.GetBool() ? "AllPlayers" : "Signal").GetString()),
            from: From.Goma
            );

    public Signal(PlayerControl player)
    : base(
       RoleInfo,
       player
       )
    {
        Sensors = new();
        //SensorObjects = new();
        signals.Add(this);

        count = (byte)SensorInstallationMax.GetInt();
        cd = SensorInstallationCD.GetFloat();

        CustomRoleManager.MarkOthers.Add(GetMarkOthers);
    }

    enum Op
    {
        SensorInstallationCD,
        SensorRange,
        DestroySensorWhenChangedRole,
        LeaveRemnantsWhenDestroyedSensor,
        AllPlayersKnowSensorPos
    }

    static OptionItem
        SensorInstallationMax,
        SensorInstallationCD,
        SensorRange,
        DestroySensorWhenChangedRole,
        AllPlayersKnowSensorPos//,
                               //LeaveRemnantsWhenDestroyedSensor
        ;


    HashSet<Vector2> Sensors;
    //HashSet<SignalSensorObject> SensorObjects;
    static HashSet<Signal> signals = new();
    byte count;
    float cd;

    private static void SetupOptionItem()
    {
        SensorInstallationMax = UtilsF.SkillMaximumCountsOpt_Game(RoleInfo, 10, 2);
        SensorInstallationCD = UtilsF.SkillCdOpt(RoleInfo, 11, Op.SensorInstallationCD, 35);
        SensorRange = FloatOptionItem.Create(RoleInfo, 12, Op.SensorRange, new(0f, 5f, 0.1f), 1.5f, false);
        DestroySensorWhenChangedRole = UtilsF.BoolOpt(RoleInfo, 13, Op.DestroySensorWhenChangedRole, false);
        AllPlayersKnowSensorPos = UtilsF.BoolOpt(RoleInfo, 14, Op.AllPlayersKnowSensorPos, false);
        //LeaveRemnantsWhenDestroyedSensor = UtilsF.BoolOpt(RoleInfo, 15, Op.DestroySensorWhenChangedRole, false, DestroySensorWhenChangedRole);
    }

    public override void OnDestroy()
    {
        CustomRoleManager.MarkOthers.Remove(GetMarkOthers);

        if (DestroySensorWhenChangedRole.GetBool())
            Sensors.Clear();

        signals.Remove(this);
    }


    public void OnPetButton(PlayerControl pc)
    {
        if (count == 0) return;
        if (0f < cd) return;
        var pos = pc.GetPos();
        Sensors.Add(pos);
        //SensorObjects.Add(new SignalSensorObject(pos));
        Player.RpcProtectedMurderPlayer();
        count--;
        cd = SensorInstallationCD.GetFloat();

        Achievements.RpcCompleteAchievement(Player.PlayerId, 0, achievements[0]);
        Logger.Info($"センサー追加: ({pos.x}, {pos.y})|残り使用回数: {count}", "Signal");
    }

    public override void AfterMeetingTasks() => Sensors.Clear();

    public static void UseAbility(MurderInfo info)
    {
        var tar = info.AttemptTarget;
        var pos = tar.GetPos();

        foreach (var signal in signals)
        {
            foreach (var sensor in signal.Sensors)
            {
                var dis = sensor.GetDis(pos);
                if (dis > SensorRange.GetFloat()) continue;

                {
                    if (AmongUsClient.Instance.AmHost)
                    {
                        foreach (var pc in PlayerCatch.AllPlayerControls)
                        {
                            if ((pc.GetRoleClass() as Psychic)?.Awakened is true) continue;

                            if (pc.IsLocalPlayer())
                                tar.StartCoroutine(tar.CoSetRole(RoleTypes.Noisemaker, true));
                            else
                                tar.RpcSetRoleDesync(RoleTypes.Noisemaker, pc.GetClientId());
                        }
                    }

                    tar.SyncSettings();

                    Achievements.RpcCompleteAchievement(info.AttemptTarget.PlayerId, 1, achievements[1]);
                }
                break;

            }
        }
    }

    public override void OnFixedUpdate(PlayerControl player)
    {
        if (0 < cd) cd -= Time.fixedDeltaTime;
        else if (cd != 0f) cd = 0f;
    }

    public string GetMarkOthers(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false)
    {
        seen ??= seer;
        if (!AllPlayersKnowSensorPos.GetBool() && !Is(seer)) return "";
        if (!seen.Is(seer)) return "";
        var pos = seer.GetPos();
        // 白の方が分かりやすかった(^q^)
        return (Sensors.Any(sensor => sensor.Is(pos)) ? $"(SIGNAL)" : (Sensors.Any(sensor => sensor.GetDis(Player) <= SensorRange.GetFloat()) ? "(signal)" : ""));
    }

    public override string GetProgressText(bool comms = false, bool GameLog = false)
        => $"<color={StringHelper.ColorCode(count != 0 ? Color.cyan : Color.gray)}>({count})</color>{(count != 0 && cd != 0f ? $"<color=#ffffff>{{{Mathf.Floor(cd)}}}</color>" : "")}";

    public bool GetPetButtonText(out string text)
    {
        text = "SignalPettext".GetString();
        return true;
    }

    public bool OverridePetButton(out string text)
    {
        text = "Shema.Signal_Pet";
        return true;
    }

    public static Dictionary<int, Achievement> achievements = new();
    [Attributes.DelayPluginModuleInitializer]
    public static void Load()
    {
        var a1 = new Achievement(RoleInfo, 0, 0, 0, Difficulty.Bronze);
        var a2 = new Achievement(RoleInfo, 1, 0, 0, Difficulty.Bronze);
        achievements.Add(0, a1);
        achievements.Add(1, a2);
    }
}