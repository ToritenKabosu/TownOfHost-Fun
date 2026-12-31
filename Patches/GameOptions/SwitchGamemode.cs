using AmongUs.GameOptions;
using HarmonyLib;

namespace TownOfHost
{
    [HarmonyPatch(typeof(GameOptionsManager), nameof(GameOptionsManager.SwitchGameMode))]
    class SwitchGameModePatch
    {
        public static void Postfix(GameModes gameMode)
        {
            Main.HnSFlag = false;
            if (gameMode == GameModes.HideNSeek)
            {
                Main.HnSFlag = true;
                if (!DebugModeManager.AmDebugger)
                {
                    // IL2CPPに登録できていない場合(他Modとの同時ロード等)は Instance が null
                    var errorText = ErrorText.Instance;
                    if (errorText != null)
                    {
                        errorText.HnSFlag = true;
                        errorText.AddError(ErrorCode.HnsUnload);
                    }
                    Harmony.UnpatchAll();
                    Main.Instance.Unload();
                }
            }
        }
    }
}