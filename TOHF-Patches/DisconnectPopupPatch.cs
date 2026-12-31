using HarmonyLib;
using UnityEngine;

namespace TownOfHost
{
    public static class DisconnectPopupPatch
    {
        [HarmonyPatch(typeof(DisconnectPopup), nameof(DisconnectPopup.DoShow))]
        public static class DisconnectPopupDoShowPatch
        {
            public static void Postfix(DisconnectPopup __instance)
            {
                // テキストが表示されない/×を表示しなくてもよいものは最初に弾く
                if (AmongUsClient.Instance.LastDisconnectReason is DisconnectReasons.ExitGame) return;

                __instance.GetComponent<SpriteRenderer>().size = new(6, 4);
                __instance._textArea.fontSizeMin = 1.9f;
                __instance._textArea.enableWordWrapping = false;
                __instance.transform.FindChild("CloseButton").localPosition = new(-3.8f, 1.5f, -1f);

            }
        }
    }

    // CustomDisconnectReasonsに追加して、
    // string.csvにDisconnectReason.{値}の形で追加するだけ。
    public class CustomDisconnect
    {
        public enum CustomDisconnectReasons
        {
            MismatchedVersion,
            MismatchedCommitNumberOrBranch,
            DestroyLobby,
        }

        public CustomDisconnectReasons reason { get; private set; }
        public CustomDisconnect(CustomDisconnectReasons reason, string[] messageCustomFormats = null)
        {
            AmongUsClient.Instance.ExitGame(DisconnectReasons.Custom);

            string format = $"DisconnectReason.{reason}".GetString();
            string formattedMessage = messageCustomFormats != null
                ? string.Format(format, messageCustomFormats)
                : format;

            AmongUsClient.Instance.LastCustomDisconnect = formattedMessage;
            SceneChanger.ChangeScene("MainMenu");

            Logger.Info($"ゲームから切断しました reason: {reason}", "CustomDisconnect");
        }
    }
}