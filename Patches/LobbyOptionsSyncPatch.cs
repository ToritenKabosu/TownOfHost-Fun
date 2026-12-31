/*

using System;
using Hazel;
using HarmonyLib;
using AmongUs.GameOptions;
using InnerNet;

//使うかはわからないが一応残しておく

namespace TownOfHost.Patches
{
    internal class LobbyOptionsSyncPatch
    {
        // GameManager.Serialize パッチ
        [HarmonyPatch(typeof(GameManager), nameof(GameManager.Serialize))]
        class GameManagerSerializeFix
        {
            public static bool Prefix(GameManager __instance, MessageWriter writer, bool initialState, ref bool __result)
            {
                
                
                bool flag = false;
                for (int i = 0; i < __instance.LogicComponents.Count; i++)
                {
                    var logicComponent = __instance.LogicComponents[i];

                    if (initialState || logicComponent.IsDirty)
                    {
                        flag = true;
                        writer.StartMessage((byte)i);
                        bool hasBody = logicComponent.Serialize(writer);
                        if (hasBody) writer.EndMessage();
                        else writer.CancelMessage();

                        
                        Logger.Info($"[GameManager.Serialize] LogicComponent {i} シリアライズ完了, initialState={initialState}", "SetLobbyLimit");

                        logicComponent.ClearDirtyFlag();
                    }
                }

                __instance.ClearDirtyBits();
                __result = flag;

                
                Logger.Info($"[GameManager.Serialize] 全コンポーネント処理完了, 送信フラグ={flag}", "SetLobbyLimit");

                return false; // 元の Serialize をスキップ
            }
        }

        // LogicOptions.Serialize パッチ
        [HarmonyPatch(typeof(LogicOptions), nameof(LogicOptions.Serialize))]
        class LogicOptionsSerializePatch
        {
            public static bool Prefix(LogicOptions __instance, MessageWriter writer, ref bool __result)
            {
                
               
                if (__instance.IsDirty)
                {
                    
                    Logger.Info($"[LogicOptions.Serialize] 送信対象: {__instance.GetType().Name}", "SetLobbyLimit");
                    __result = true;
                    return true;
                }

                __result = false;
                return false;
            }
        }
    }
}
*/
