using HarmonyLib;

namespace TownOfHost
{
    [HarmonyPatch(typeof(SoundManager), nameof(SoundManager.CrossFadeSound))]
    class SoundManagerCrossFadeSoundPatch
    {
        public static void Prefix(SoundManager __instance, [HarmonyArgument(0)] string name, [HarmonyArgument(2)] ref float maxVolume)
        {
            if (name == "MapTheme")
            {
                maxVolume = GameStates.canmusic ? Main.MapTheme.Value : 0;
            }
        }
        public static void Postfix(SoundManager __instance, [HarmonyArgument(0)] string name)
        {
            if (name != "MapTheme") return;

            var targetVolume = GameStates.canmusic ? Main.MapTheme.Value : 0f;
            var soundPlayers = __instance.soundPlayers;
            for (int i = 0; i < soundPlayers.Count; i++)
            {
                var soundPlayer = soundPlayers[i];
                if (soundPlayer == null) continue;
                if (soundPlayer.Name == "MapTheme")
                {
                    var crossFader = soundPlayer.TryCast<CrossFader>();
                    if (crossFader != null)
                    {
                        crossFader.MaxVolume = targetVolume;
                        break;
                    }
                }
            }
        }
    }
}
