// 予告編的なの用
//Kのアプデのやつは未追加です
/*
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using TownOfHost.Roles.Core;
using static TownOfHost.Roles.Core.CustomRoles;

namespace TownOfHost
{
    public static class StreamHelper
    {
        public static CustomRoles[] roles =
        [
    Chauffeur,
    EvilReporter,
    EvilManipulator,
    RemoteBomber,
    BigBang,
    Scavenger,
    PetMaster,
    AppleGranny,
    StepShifter, // インポスター多い...
    Firecracker,
    FlameKiller,
    Martyr,
    SurviveKillerNormal,
    Finale,
    VentConnecter,
    Parasite,
    HijackImpostor,
    MadManipulator,
    MadScapegoater,
    MadMedium,
    MadMartyr,
    MadAddoer,
    Responder,
    SpiritualMedium,
    Savior,
    Breaker,
    MeetingReporter,
    NicePetMaster,
    Resetter,
    VoteCharger,
    CountSheriff,
    Echo,
    BugSheriff,
    Signal,
    VentTracer,
    Baku,
    Yandere,
    Jellyfish,
    Paparazzi,
    Akujo,
    Seeker,

        ];
        public static Dictionary<int, CustomRoles> TOHFRoles;
        public static int nowCount;
        public static CustomRoles now
        {
            get => TOHFRoles[nowCount];
        }
        public static void Init()
        {

        }
        [Attributes.GameModuleInitializer]
        public static void Start()
        {
            //Main.HostRole = now;
        }

        public static void Join()
        {
            float late = 0f;
            if (TOHFRoles == null)
            {
                late = 3.5f;
                _ = new LateTask(() =>
                {
                    TOHFRoles = new();
                    var loop = 1;

                    foreach (var role in EnumHelper.GetAllValues<CustomRoles>().Where(role => roles.Contains(role)).ToList())
                    {
                        Main.Logger.LogInfo($"{loop}: {role}");
                        TOHFRoles.Add(loop, role);
                        loop++;
                    }

                    nowCount = 0;
                }, 3f);
            }
            _ = new LateTask(() =>
            {
                if (TOHFRoles.Count != nowCount)
                {
                    nowCount++;

                    GameStartManager.Instance.BeginGame();
                    GameStartManager.Instance.countDownTimer = 1f;
                }
                else
                    Logger.seeingame("最大だよ!!", true);
            }, late);
        }

        public static void Spawn()
        {
            _ = new LateTask(() =>
            {
                GameManager.Instance.enabled = false;
                CustomWinnerHolder.WinnerTeam = CustomWinner.Draw;
                GameManager.Instance.RpcEndGame(GameOverReason.ImpostorDisconnect, false);

            }, 2f, "Haison 2");
        }
    }
}
*/