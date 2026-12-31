using System;
using System.Collections;
using System.Linq;
using BepInEx.Unity.IL2CPP.Utils.Collections;
using HarmonyLib;
using InnerNet;
using TMPro;
using TownOfHost.Modules.ClientOptions;
using TownOfHost.Modules.Extensions;
using TownOfHost.Templates;
using UnityEngine;

namespace TownOfHost
{
    [HarmonyPatch(typeof(EnterCodeManager))]
    class EnterCodeManagerPatch
    {
        private static GameObject ModScreen;
        private static PassiveButton RestoreButton;
        private static PassiveButton DownloadButton;
        private static PassiveButton UnloadAndJoinButton;
        private static TextMeshPro VersionText;
        public static PassiveButton ServerList;
        private static ServerDropdown ServerListDrop;
        public static Checkbox vServerOnlyCheckBox;
        public static (IRegionInfo region, string code)? lastGameInfo = null;

        [HarmonyPatch(nameof(EnterCodeManager.ClickJoin)), HarmonyPrefix]
        public static void ClickJoinPrefix(EnterCodeManager __instance)
        {
            if (__instance.enterCodeField == null) return;
            var region = DestroyableSingleton<ServerManager>.Instance.CurrentRegion;
            SetLastGameInfo(__instance.enterCodeField.text, region);
        }

        public static IEnumerator OnEnablePrefix(EnterCodeManager __instance)
        {
            if (__instance == null || __instance.joinGamePassiveButton == null) yield break;

            TextMeshPro[] serverTexts = [];

            __instance.capacityText.OnDestroy();

            if (ModScreen.IsDestroyedOrNull())
            {
                var joinGameButton = __instance.joinGamePassiveButton;
                ModScreen = new GameObject("Mod_Screen");
                ModScreen.transform.SetParent(joinGameButton.transform.parent);
                ModScreen.transform.localPosition = Vector3.zero;
            }
            yield return null;

            if (RestoreButton.IsDestroyedOrNull())
            {
                var joinGameButton = __instance.joinGamePassiveButton;
                var button = UnityEngine.Object.Instantiate(joinGameButton, ModScreen.transform);
                var text = button.buttonText;

                button.name = "Restore";
                button.transform.localPosition += new Vector3(2.5f, 0f);
                button.transform.localScale = new Vector3(0.4f, 0.4f, 1f);

                text.DestroyTranslator();
                text.text = Translator.GetString("RestorCode");

                button.OnClick = new();
                button.OnClick.AddListener((Action)(() =>
                {
                    if (!lastGameInfo.HasValue) return;

                    var (region, code) = lastGameInfo.Value;
                    __instance.enterCodeField.SetText(code);
                    __instance.enterCodeField.placeholderText.gameObject.SetActive(false);
                    DestroyableSingleton<ServerManager>.Instance.SetRegion(region);
                    SetCurrentServer();
                }));
                RestoreButton = button;
            }
            yield return null;

            if (DownloadButton.IsDestroyedOrNull())
            {
                var joinGameButton = __instance.joinGamePassiveButton;
                var button = UnityEngine.Object.Instantiate(joinGameButton, ModScreen.transform);
                var text = button.buttonText;

                button.name = "Download";
                button.transform.localPosition += new Vector3(2.5f, 0.25f);
                button.transform.localScale = new Vector3(0.4f, 0.4f, 1f);

                text.DestroyTranslator();
                text.text = Translator.GetString("DownloadMod");

                button.OnClick = new();

                DownloadButton = button;
                yield return ModUpdater.CheckReleaseCoroutine(all: true).SafeWrap().WrapToIl2Cpp();
            }
            yield return null;

            if (UnloadAndJoinButton.IsDestroyedOrNull())
            {
                var joinGameButton = __instance.joinGamePassiveButton;
                var button = UnityEngine.Object.Instantiate(joinGameButton, ModScreen.transform);
                var text = button.buttonText;

                button.name = "UnloadAndJoin";
                button.transform.localPosition += new Vector3(2.5f, 0.5f);
                button.transform.localScale = new Vector3(0.4f, 0.4f, 1f);

                text.DestroyTranslator();
                text.text = Translator.GetString("UnloadMod");

                button.OnClick = new();
                button.OnClick.AddListener((Action)(() =>
                {
                    ModUnloaderScreen.Unload();
                    joinGameButton.SetButtonEnableState(true);
                }));
                UnloadAndJoinButton = button;
            }
            yield return null;

            EnterCode_AdvInfoManager.Create(__instance, ModScreen);
            yield return null;

            if (VersionText.IsDestroyedOrNull())
            {
                VersionText = TMPTemplate.Create(
                    name: "HostVersionText",
                    alignment: TextAlignmentOptions.Center,
                    setActive: true,
                    parent: __instance.joinGamePassiveButton.transform.parent
                );

                VersionText.transform.localPosition += new Vector3(0.4f, -1.62f, -5);
            }
            yield return null;

            if (ServerList.IsDestroyedOrNull())
            {
                // 多分こうしないと非アクティブっぽいので取れない
                var moto = MainMenuManagerPatch.Instance.transform.Find("MainUI/AspectScaler/CreateGameScreen/ParentContent/Content/GeneralTab/ServerOption/ServerBox");
                ServerList = UnityEngine.Object.Instantiate(moto, __instance.joinGamePassiveButton.transform.parent).GetComponent<PassiveButton>();
                ServerList.name = "serverList";
                ServerList.OnClick = new();
                ServerList.OnClick.AddListener(new Action(() =>
                {
                    ServerListDrop?.gameObject?.SetActive(true);
                }));
                ServerList.transform.localPosition = new(-3f, -0.95f, -6f);
                ServerList.transform.localScale = new(0.5f, 0.5f, 1);
            }
            yield return null;

            if (ServerListDrop.IsDestroyedOrNull())
            {
                var moto = ObjectHelper.FindObjectsOfTypeAll<ServerDropdown>();
                ServerListDrop = UnityEngine.Object.Instantiate(moto, __instance.joinGamePassiveButton.transform.parent);
                ServerListDrop?.gameObject.SetActive(false);
                ServerListDrop.transform.localPosition = new(-2.0927f, 0.0991f, -15);
                ServerListDrop.transform.localScale = new(0.4f, 0.4f, 1);
            }
            yield return null;

            if (vServerOnlyCheckBox.IsDestroyedOrNull())
            {
                vServerOnlyCheckBox = UnityEngine.Object.Instantiate(ObjectHelper.FindObjectsOfTypeAll<Checkbox>(), __instance.joinGamePassiveButton.transform.parent);
                vServerOnlyCheckBox.transform.localPosition = new(-3.17f, -1.4f, -6f);
                vServerOnlyCheckBox.transform.localScale = new(0.75f, 0.75f, 1);
                var boxText = new GameObject("Text_TMP").AddComponent<TextMeshPro>();
                boxText.transform.SetParent(vServerOnlyCheckBox.transform, false);
                boxText.transform.localPosition = new(10.25f, 0f, 0f);

                boxText.alignment = TextAlignmentOptions.Left;
                boxText.fontSize = 1.5f;
            }
            yield return null;
            vServerOnlyCheckBox.transform.GetComponentInChildren<TextMeshPro>().text = "SercerOnlyCheckBoxText".GetString();

            VersionText.text = "";
            DownloadButton.SetButtonEnableState(false);
            UnloadAndJoinButton.SetButtonEnableState(false);
            CheckRestoreButton();
            yield return null;

            serverTexts = [
                ServerList.transform.FindChild("Inactive/ClassicText")?.GetComponent<TextMeshPro>(),
                ServerList.transform.FindChild("Highlight/ClassicText")?.GetComponent<TextMeshPro>(),
            ];

            SetCurrentServer();
            ServerListDrop.Initialize((Il2CppSystem.Action<string>)UpdateServerText, (Action)(() => { }));
            yield return null;

            void UpdateServerText(string text) => serverTexts.Do(x => x.text = text);

            void SetCurrentServer()
            {
                IRegionInfo currentRegion = DestroyableSingleton<ServerManager>.Instance.CurrentRegion;
                UpdateServerText(DestroyableSingleton<TranslationController>.Instance.GetStringWithDefault(currentRegion.TranslateName, currentRegion.Name));
            }
        }

        [HarmonyPatch(nameof(EnterCodeManager.FindGameResult)), HarmonyPostfix]
        public static void FindGameResultPostfix(EnterCodeManager __instance)
        {
            if (__instance.enterCodeField != null)
                SetLastGameInfo(__instance.enterCodeField.text, DestroyableSingleton<ServerManager>.Instance.CurrentRegion);
            CheckRestoreButton();

            if (VersionText == null) return;

            VersionText.text = "";
            VersionText.fontSize =
            VersionText.fontSizeMin = 1.8f;
            VersionText.color = Color.red;
            DownloadButton?.SetButtonEnableState(false);
            UnloadAndJoinButton?.SetButtonEnableState(true);

            var hostVersion = CheckHostVersion(__instance?.gameFound);

            if (hostVersion != null)
            {
                if (!MatchVersions(hostVersion))
                {
                    VersionText.fontSize =
                    VersionText.fontSizeMin = 1f;
                    VersionText.text = $"{string.Format(Translator.GetString("Warning.MismatchedHostVersion"), $"<color={Main.ModColor}>{hostVersion.forkId}v{hostVersion.version}</color>")}";
                    var version = ModUpdater.releases.FirstOrDefault(x => hostVersion.version.ToString() == x.TagName.TrimStart('v')?.Trim('S')?.Trim('s'));
                    if (hostVersion.forkId == Main.ForkId && version != null)
                    {
                        DownloadButton.OnClick = new();
                        DownloadButton.OnClick.AddListener((Action)(() =>
                        {
                            ModScreen?.gameObject.SetActive(false);
                            ModUpdater.StartUpdate(version.DownloadUrl);
                        }));
                        DownloadButton?.SetButtonEnableState(true);
                    }
                }
            }
            else
            {
                VersionText.text = Translator.GetString("Warning.NoModHost");
                __instance.joinGamePassiveButton.SetButtonEnableState(false);
            }
        }

        private static void CheckRestoreButton()
            => RestoreButton?.SetButtonEnableState(lastGameInfo.HasValue);
        private static void SetLastGameInfo(string id, IRegionInfo info)
            => lastGameInfo = id.IsNullOrWhiteSpace() || info == null ? lastGameInfo : (info, id);
        public static bool MatchVersions(PlayerVersion version)
            => Main.ForkId == version.forkId
            && Main.version.CompareTo(version.version) == 0;
        public static PlayerVersion CheckHostVersion(GameListing gameFound)
        {
            if (gameFound == null || gameFound.HostPlatformName == null) return null;
            var text = gameFound.HostPlatformName;

            try
            {
                var matches = text.Split("%$");
                if (matches.Length < 3) return null;

                string id = matches[1];
                string ver = matches[2];
                return new PlayerVersion(ver, "", id);
            }
            catch (Exception ex)
            {
                Logger.Exception(ex, "EnterCodeCheckHostver");
                return null;
            }
        }
    }


    [HarmonyPatch(typeof(PlatformSpecificData), nameof(PlatformSpecificData.Serialize))]
    class PlatformSpecificDataSerializePatch
    {
        public static string backupPlatformName = "";
        private static void Prefix(PlatformSpecificData __instance)
        {
            // if (!AmongUsClient.Instance.AmHost) return;
            backupPlatformName = __instance.PlatformName;
            __instance.PlatformName +=
                $"<size=0>%${Main.ForkId}%${Main.version}%$" +
                $"{(GameStates.IsLobby || GameStates.IsCountDown ? "InLobby" : (GameStates.IsInGame ? "InGame" : (GameStates.IsOutro ? "InOutro" : "???")))}" +
                $"%$</size>";
        }
        private static void Postfix(PlatformSpecificData __instance)
        {
            //if (!AmongUsClient.Instance.AmHost) return;
            __instance.PlatformName = backupPlatformName;
        }
    }
}