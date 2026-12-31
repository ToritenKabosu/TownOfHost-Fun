using HarmonyLib;

namespace TownOfHost
{
    [HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.OnDisconnected))]
    class OnDisconnectedPatch
    {
        public static void Postfix(AmongUsClient __instance)
        {
            Main.VisibleTasksCount = false;
            GameStates.InGame = false;
            GameStates.Intro = false;
            GameStates.AfterIntro = false;
            GameStates.CalledMeeting = false;
            GameStates.ExiledAnimate = false;
            GameStates.task = false;
            MeetingStates.Sending = false;
            MeetingStates.MeetingCalled = false;
            MeetingStates.ReportTarget = null;
            MeetingStates.DeadBodies = null;
        }
    }
}