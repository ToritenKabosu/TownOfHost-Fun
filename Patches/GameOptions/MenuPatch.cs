using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using BepInEx.Unity.IL2CPP.Utils.Collections;
using HarmonyLib;
using Il2CppSystem.Linq;
using TMPro;
using TownOfHost.Modules;
using TownOfHost.Modules.ClientOptions;
using TownOfHost.Modules.Extensions;
using TownOfHost.Roles.Core;
using TownOfHost.Templates;
using UnityEngine;
using static TownOfHost.GameSettingMenuStartPatch;
using static TownOfHost.Translator;
using Object = UnityEngine.Object;

namespace TownOfHost
{
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.RpcSyncSettings))]
    public class RpcSyncSettingsPatch
    {
        public static void Postfix()
        {
            OptionShower.Update = true;
            OptionItem.SyncAllOptions();
        }
    }
    [HarmonyPatch(typeof(GameSettingMenu), nameof(GameSettingMenu.Close))]
    class GameSettingMenuClosePatch
    {
        public static bool Prefix()
        {
            if (ShowFilter.CallEsc(true)) return false;
            if (ShowRandomSpawnOption.CallEsc(true)) return false;
            if (PresetEditMenu.CallEsc(true)) return false;
            return true;
        }
        public static void Postfix(GameSettingMenu __instance)
        {
            if (ShowFilter.CallEsc()) return;
            if (ShowRandomSpawnOption.CallEsc()) return;
            if (PresetEditMenu.CallEsc()) return;

            HudManager.Instance.StartCoroutine(Close().SafeWrap().WrapToIl2Cpp());
            System.Collections.IEnumerator Close()
            {
                var taskdisplay = GameObject.Find("Main Camera/Hud/TaskDisplay");
                taskdisplay.SetActive(false);
                var taskpaneltext = taskdisplay.transform.FindChild("TaskPanel/Tab/TabText_TMP").GetComponent<TextMeshPro>();
                taskpaneltext.text = GetString(StringNames.Tasks);
                yield return null;

                var lobbynotificaitons = GameObject.Find("Main Camera").transform.FindChild("Hud/LobbyNotifications").gameObject;
                var ln_aspectpos = lobbynotificaitons.GetComponent<AspectPosition>();
                ln_aspectpos.DistanceFromEdge = new(ln_aspectpos.DistanceFromEdge.x + 0.04f, ln_aspectpos.DistanceFromEdge.y + 0.23f, ln_aspectpos.DistanceFromEdge.z + 200f);
                lobbynotificaitons.transform.localScale = new(0.9966f, 0.9966f, 0.9966f);
                yield return null;

                ModSettingsButton = null;
                ModSettingsTab = null;
                activeonly = null;
                ActiveOnlyMode = false;
                search = null;
                searchtext = null;
                aiSearch = null;
                aiSearchtext = null;
                menus = null;
                crmenus = null;
                list = null;
                scOptions = null;
                crlist = null;
                crOptions = null;
                roleopts = new();
                rolebutton = new();
                roleInfobutton = new();
                roleInfoHelpbutton = new();
                tabActive = new();
                searchOptionId = new();
                aiSearchOptionId = new();
                IsClick = false;
                ModoruTabu = (TabGroup.MainSettings, 0);
                timer = -100;
                tabGenerated = null;
                optionGenerated = null;
                SettingsHistoryManager.DestoryHistory();
                yield return null;

                ShowFilter.CloseOptionMenu();
                yield return null;

                ShowRandomSpawnOption.CloseOptionMenu();
                yield return null;

                SlotButton.Destroy();
                yield return null;

                VanillaOptionHolder.SetOptinItem();
                yield return null;

                StringOptionStartPatch.all?.Clear();
                NumberOptionStartPatch.all?.Clear();
                ToggleOptionStartPatch.all?.Clear();
                yield return null;

                // ここに置かせてください
                if (RequestSender.AllowPromotion && GameStates.IsOnlineGame && AmongUsClient.Instance != null && AmongUsClient.Instance.AmHost)
                {
                    var roleCount = UtilsF.GetRoleCounts();

                    yield return RequestSender.SendUpdateRequest(new RequestSender.RequestData
                    {
                        roomCode = UtilsF.GetRoomCode(),
                        hostName = (PlayerControl.LocalPlayer?.Data?.PlayerName ?? "").RemoveHtmlTags(),
                        status = RequestSender.RequestStatus.InLobby,
                        playerCount = PC.AllPlayerControls.Count,
                        maxPlayers = GameOptionsManager.Instance?.CurrentGameOptions?.MaxPlayers ?? 0,
                        role_impcount = roleCount.imp,
                        role_madcount = roleCount.mad,
                        role_crewcount = roleCount.crew,
                        role_neucount = roleCount.neu,
                        role_addoncount = roleCount.addon,
                    }).SafeWrap().WrapToIl2Cpp();
                }
            }
        }
    }

    [HarmonyPatch(typeof(GameOptionsMenu))]
    class GameOptionsMenuInitializePatch
    {
        public static bool CheckModMenu(GameOptionsMenu __instance) => __instance.name.IndexOf("-Stg", StringComparison.Ordinal) > 0;
        [HarmonyPrefix]
        [HarmonyPatch(nameof(GameOptionsMenu.Awake))]
        [HarmonyPatch(nameof(GameOptionsMenu.CloseMenu))]
        public static bool CheckPrefix(GameOptionsMenu __instance)
            => !CheckModMenu(__instance);

        [HarmonyPatch(nameof(GameOptionsMenu.Initialize)), HarmonyPrefix]
        public static bool InitializePrefix(GameOptionsMenu __instance)
        {
            if (!CheckModMenu(__instance)) return true;
            __instance.cachedData = GameOptionsManager.Instance.CurrentGameOptions;
            return false;
        }
    }

    [HarmonyPatch(typeof(GameSettingMenu), nameof(GameSettingMenu.Start))]
    class GameSettingMenuStartPatch
    {
        public static bool ShowModSetting;
        public static PassiveButton ModSettingsButton;
        public static RolesSettingsMenu ModSettingsTab;
        public static PassiveButton activeonly;
        public static bool ActiveOnlyMode;
        public static FreeChatInputField search;
        public static TMPro.TextMeshPro searchtext;
        public static FreeChatInputField aiSearch;
        public static TMPro.TextMeshPro aiSearchtext;
        public static Il2CppSystem.Collections.Generic.List<PassiveButton> tabButtons;
        public static CustomRoles NowRoleTab;
        public static CustomRoles Nowinfo;
        public static Dictionary<TabGroup, GameObject> menus;
        public static Dictionary<CustomRoles, GameObject> crmenus;
        public static Dictionary<TabGroup, GameOptionsMenu> list = new();
        public static Dictionary<TabGroup, Il2CppSystem.Collections.Generic.List<OptionBehaviour>> scOptions = new();
        public static Dictionary<CustomRoles, GameOptionsMenu> crlist = new();
        public static Dictionary<CustomRoles, HashSet<OptionItem>> crOptionItems = new();
        public static Dictionary<TabGroup, bool> crOptionItemsInitialized = new();
        public static Dictionary<CustomRoles, Il2CppSystem.Collections.Generic.List<OptionBehaviour>> crOptions = new();
        public static List<OptionItem> roleopts = new();
        public static Dictionary<CustomRoles, PassiveButton> rolebutton = new();
        public static Dictionary<CustomRoles, PassiveButton> roleInfobutton = new();
        public static (TabGroup, float) ModoruTabu;
        public static float timer;
        public static bool IsClick = false;
        public static TMPro.TextMeshPro InfoTimer;
        public static TMPro.TextMeshPro InfoCount;
        public static StringOption BaseOption;
        public static float roletaby;
        public static Dictionary<int, PassiveButton> roleInfoHelpbutton = new();
        public static Dictionary<(CustomRoleTypes type, int tabnumber), bool> tabActive = new();
        public static HashSet<int> searchOptionId = new();
        public static HashSet<int> aiSearchOptionId = new();
        public static HashSet<TabGroup> tabGenerated = new();
        public static Dictionary<int, OptionItem> optionGenerated = new();
        public static bool Visible = true;
        public static Dictionary<GameObject, bool> childStates = new();

        public static void Postfix(GameSettingMenu __instance)
        {
            PassiveButton settingsButton = null;
            __instance.StartCoroutine(CreateMenu().SafeWrap().WrapToIl2Cpp());

            System.Collections.IEnumerator CreateMenu()
            {
                var size = __instance.transform.localScale;
                __instance.transform.localScale = new(1, 1, 1);
                timer = -100;
                ModoruTabu = (TabGroup.MainSettings, 0);
                roleopts = new();
                rolebutton = new();
                roleInfobutton = new();
                roleInfoHelpbutton = new();
                tabActive = new();
                searchOptionId = new();
                aiSearchOptionId = new();
                NowRoleTab = CustomRoles.NotAssigned;
                tabGenerated = new();
                optionGenerated = new();
                SettingsHistoryManager.InitHistory();
                var taskdisplay = GameObject.Find("Main Camera/Hud/TaskDisplay");
                taskdisplay.SetActive(true);
                taskdisplay.transform.transform.position = new(taskdisplay.transform.transform.position.x, taskdisplay.transform.transform.position.y, -304f);
                var taskpaneltext = taskdisplay.transform.FindChild("TaskPanel/Tab/TabText_TMP").GetComponent<TextMeshPro>();
                taskpaneltext.gameObject.DestroyTranslator();
                taskpaneltext.text = GetString("OverView");
                var overlay = __instance.transform.FindChild("Background/Overlay").GetComponent<SpriteRenderer>();
                if (Event.April)
                {
                    overlay.sprite = UtilsSprite.LoadSprite(AprilManager.GetAprilMenubackgroundPath());
                    overlay.color = Color.green;
                }
                overlay.color = new(overlay.color.r, overlay.color.g, overlay.color.b, 0.6f);
                yield return null;

                if (HudManager.Instance?.TaskPanel?.open is true)
                {
                    HudManager.Instance.TaskPanel.ToggleOpen();
                }
                else if (HudManager.Instance?.TaskPanel?.open is null)
                {
                    Logger.Error("HudManagerがnull!", "OptionMenu");
                }
                ActiveOnlyMode = false;
                var GamePresetButton = __instance.GamePresetsButton;
                var GameSettingsButton = __instance.GameSettingsButton;
                var RoleSettingsButton = __instance.RoleSettingsButton;

                GamePresetButton.transform.localScale = new(0.45f, 0.45f);
                GamePresetButton.transform.localPosition = new Vector3(-3.76f, -0.62f, -2);

                GamePresetButton.OnClick = new();
                GamePresetButton.OnClick.AddListener((Action)(() =>
                {
                    IsClick = true;
                    __instance.ChangeTab(0, false);
                }));

                RoleSettingsButton.gameObject.SetActive(false);
                yield return null;

                ModSettingsButton = Object.Instantiate(RoleSettingsButton, RoleSettingsButton.transform.parent);
                ModSettingsButton.gameObject.SetActive(true);
                activeonly = Object.Instantiate(GamePresetButton, __instance.RoleSettingsTab.transform.parent);
                activeonly.gameObject.SetActive(false);

                ModSettingsButton.gameObject.name = $"{Main.ModName}Setting";
                ModSettingsButton.buttonText.text = Main.ModName;
                var activeSprite = ModSettingsButton.activeSprites.GetComponent<SpriteRenderer>();
                var selectedSprite = ModSettingsButton.selectedSprites.GetComponent<SpriteRenderer>();
                activeSprite.color = StringHelper.CodeColor(Main.ModColor).ShadeColor(-0.3f);
                selectedSprite.color = StringHelper.CodeColor(Main.ModColor);
                ModSettingsButton.buttonText.DestroyTranslator();//翻訳破壊☆

                ModSettingsButton.OnMouseOver.AddListener((Action)(() => { if (Controller.currentTouchType == Controller.TouchType.Joystick) __instance.ChangeTab(3, true); }));
                ControllerManager.Instance.CurrentUiState.SelectableUiElements.Add(ModSettingsButton);

                SlotButton.Create(GamePresetButton, __instance.RoleSettingsTab.transform.parent);
                yield return null;
                // ロビー通知
                {
                    var box = Object.Instantiate(__instance.transform.FindChild("What Is This?/Cube"), __instance.transform);
                    box.name = "LobbyNotificationBox";
                    box.transform.localPosition = new(-4.62f, -2.4364f, -5f);
                    box.transform.localScale = new(0.3f, 0.3f);
                    box.GetComponent<SpriteRenderer>().size = new(4.6599f, 2.443f);
                    var box_text = TMPTemplate.Create(
                        "BoxText",
                        "LobbyNotification".GetString(),
                        alignment: TextAlignmentOptions.Left,
                        setActive: true,
                        parent: box.transform
                        );
                    box_text.transform.localPosition = new(-0.16f, 0.9256f, 0f);

                    var lobbynotificaitons = __instance.transform.parent.FindChild("Hud/LobbyNotifications").gameObject;
                    var ln_aspectpos = lobbynotificaitons.GetComponent<AspectPosition>();
                    ln_aspectpos.DistanceFromEdge = new(ln_aspectpos.DistanceFromEdge.x - 0.04f, ln_aspectpos.DistanceFromEdge.y - 0.23f, ln_aspectpos.DistanceFromEdge.z - 200f);
                    lobbynotificaitons.transform.localScale = new(0.35f, 0.35f, 0.9966f);
                }
                yield return null;


                //ErrorNumber = 1;
                Logger.Info("ErrorNumber = 1", "OptionsMenu");
                if (activeonly)
                {
                    activeonly.buttonText.text = $"{GetString("ActiveOptionOnly")} <size=5>(OFF)</size>";
                    activeonly.gameObject.name = "ActiveOnly";

                    activeonly.inactiveSprites.GetComponent<SpriteRenderer>().color =
                    activeonly.activeSprites.GetComponent<SpriteRenderer>().color =
                    activeonly.selectedSprites.GetComponent<SpriteRenderer>().color = ModColors.bluegreen;
                    activeonly.buttonText.DestroyTranslator();
                }
                SlotButton.SettingButton();
                yield return null;

                //ErrorNumber = 2;
                Logger.Info("ErrorNumber = 2", "OptionsMenu");
                activeonly.OnClick = new();
                activeonly.OnClick.AddListener((Action)(() =>
                {
                    if (ModSettingsButton.selected)
                    {
                        ActiveOnlyMode = !ActiveOnlyMode;
                        activeonly.inactiveSprites.GetComponent<SpriteRenderer>().color =
                        activeonly.activeSprites.GetComponent<SpriteRenderer>().color =
                        activeonly.selectedSprites.GetComponent<SpriteRenderer>().color = ActiveOnlyMode ? ModColors.GhostRoleColor : ModColors.bluegreen;
                        var now = ActiveOnlyMode ? "ON" : "OFF";
                        activeonly.buttonText.text = $"{GetString("ActiveOptionOnly")} <size=5>({now})</size>";
                        activeonly.selected = false;
                        ModSettingsTab.scrollBar.velocity = Vector2.zero;
                        ModSettingsTab.scrollBar.Inner.localPosition = new Vector3(ModSettingsTab.scrollBar.Inner.localPosition.x, 0, ModSettingsTab.scrollBar.Inner.localPosition.z);
                        ModSettingsTab.scrollBar.ScrollRelative(Vector2.zero);
                    }
                }));
                activeonly.gameObject.SetActive(false);
                SlotButton.SetAction();
                yield return null;

                ModSettingsTab = Object.Instantiate(__instance.RoleSettingsTab, __instance.RoleSettingsTab.transform.parent);
                ModSettingsTab.name = "ModSettingTab";
                var backButton = ModSettingsTab.BackButton.Cast<PassiveButton>();
                backButton.OnClick = new();
                backButton.OnClick.AddListener((Action)(() => { ModSettingsTab.CloseMenu(); __instance.ChangeTab(3, true); }));
                roletaby = ModSettingsTab.transform.position.y;

                if (search == null)
                {
                    try
                    {
                        HudManager.Instance.Chat.freeChatField.gameObject.SetActive(false);
                        search = Object.Instantiate(HudManager.Instance.Chat.freeChatField, __instance.RoleSettingsTab.transform.parent);
                        search.gameObject.SetActive(false);
                        aiSearch = Object.Instantiate(HudManager.Instance.Chat.freeChatField, __instance.RoleSettingsTab.transform.parent);
                        aiSearch.gameObject.SetActive(false);

                        searchtext = Object.Instantiate(HudManager.Instance.TaskPanel.taskText, search.transform);
                        searchtext.text = $"<size=120%><#ffa826><b>{GetString("Search")}</b></color></size>";
                        searchtext.transform.localPosition = new Vector3(-2f, -1.05f);
                        searchtext.gameObject.SetActive(false);
                        search.name = "SearchSet";
                        aiSearchtext = Object.Instantiate(HudManager.Instance.TaskPanel.taskText, aiSearch.transform);
                        aiSearchtext.text = $"<size=120%><#ffa826><b>{GetString("AISearch")}</b></color></size>";
                        aiSearchtext.transform.localPosition = new Vector3(-2f, -1.05f);
                        aiSearchtext.gameObject.SetActive(false);
                        aiSearch.name = "AISearchSet";
                        var aiSearchPB = aiSearch.Background.GetComponent<PassiveButton>();
                        aiSearchPB.OnMouseOver.AddListener((Action)(() =>
                        {
                            ToolTip.Show(aiSearch, "aiSearchInfo".GetString(), null);
                        }));
                        aiSearchPB.OnMouseOut.AddListener((Action)(() =>
                        {
                            ToolTip.Hide();
                        }));

                        HudManager.Instance.Chat.freeChatField.gameObject.SetActive(true);
                    }
                    catch (Exception ex)
                    {
                        Logger.Exception(ex, "OptionsManager");
                    }
                }
                yield return null;

                //ErrorNumber = 3;
                Logger.Info("ErrorNumber = 3", "OptionsMenu");
                menus = new();
                crmenus = new();

                __instance?.GameSettingsTab?.gameObject?.SetActive(true);
                GameObject.Find("Main Camera/PlayerOptionsMenu(Clone)/MainArea/ModSettingTab/Gradient")?.SetActive(false);

                BaseOption = GameObject.Find("Main Camera/PlayerOptionsMenu(Clone)/MainArea/GAME SETTINGS TAB/Scroller/SliderInner/GameOption_String(Clone)")?.GetComponent<StringOption>();
                // タスクバー設定が削除された分、他の設定を上に上げる
                var scroller = GameObject.Find("Main Camera/PlayerOptionsMenu(Clone)/MainArea/GAME SETTINGS TAB/Scroller").GetComponent<Scroller>();
                var sliderinner = scroller.transform.FindChild("SliderInner");
                var taskheader = sliderinner.GetComponentsInChildren<CategoryHeaderMasked>().Last().transform;
                taskheader.SetY(taskheader.position.y - -0.45f);
                var taskopts = sliderinner.GetComponentsInChildren<UIScrollbarHelper>().TakeLast(4);
                foreach (var taskopt in taskopts)
                {
                    taskopt.transform.SetY(taskopt.transform.position.y - -0.9f);
                }
                scroller.ContentYBounds.max -= 1f;
                yield return null;

                //ErrorNumber = 4;
                Logger.Info("ErrorNumber = 4", "OptionsMenu");

                list = new();
                scOptions = new();
                crlist = new();
                if (crOptionItemsInitialized.Count == 0) crOptionItems = new();
                crOptions = new();

                var TabLength = EnumHelper.GetAllValues<TabGroup>().Length;

                //ErrorNumber = 5;
                Logger.Info("ErrorNumber = 5", "OptionsMenu");
                for (var i = 0; i < TabLength; i++)
                {
                    var tab = (TabGroup)i;
                    var optionsMenu = new GameObject($"{tab}-Stg").AddComponent<GameOptionsMenu>();
                    var transform = optionsMenu.transform;
                    transform.SetParent(ModSettingsTab.AdvancedRolesSettings.transform.parent);
                    transform.localPosition = new Vector3(0.7789f, -0.5101f);
                    list.Add(tab, optionsMenu);
                    scOptions[tab] = new();
                }
                foreach (var role in EnumHelper.GetAllValues<CustomRoles>())
                {
                    var optionsMenu = new GameObject($"{role}-Stg").AddComponent<GameOptionsMenu>();
                    var transform = optionsMenu.transform;
                    transform.SetParent(ModSettingsTab.AdvancedRolesSettings.transform.parent);
                    transform.localPosition = new Vector3(0.7789f, -0.5101f);
                    crlist.Add(role, optionsMenu);
                    crOptions[role] = new();
                }
                yield return null;

                //ErrorNumber = 6;
                Logger.Info("ErrorNumber = 6", "OptionsMenu");

                //ErrorNumber = 7;
                Logger.Info("ErrorNumber = 7", "OptionsMenu");
                var templateTabButton = ModSettingsTab.AllButton;
                {
                    Object.Destroy(templateTabButton.buttonText.gameObject);
                }

                ModSettingsTab.roleTabs = new();
                tabButtons = new();

                for (var i = 0; i < TabLength; i++)
                {
                    var tab = (TabGroup)i;
                    var tabs = list[tab];
                    Il2CppSystem.Collections.Generic.List<OptionBehaviour> options = new();
                    tabs.Children = scOptions[tab];
                    tabs.gameObject.SetActive(false);
                    tabs.enabled = true;
                    menus.Add(tab, tabs.gameObject);

                    var tabButton = Object.Instantiate(templateTabButton, templateTabButton.transform.parent);
                    tabButton.name = tab.ToString();
                    tabButton.transform.position = templateTabButton.transform.position + new Vector3((0.762f * i * 0.7f) + (0.762f * i * 0.2f), 0.05f, -300f);
                    tabButton.transform.localScale *= 0.9f;

                    if (tab is not TabGroup.SlotOptions)
                    {
                        tabButton.inactiveSprites.GetComponent<SpriteRenderer>().sprite = UtilsSprite.LoadSprite($"TownOfHost.Resources.Tab.TabIcon_{tab}.png", 60);
                        tabButton.activeSprites.GetComponent<SpriteRenderer>().sprite = UtilsSprite.LoadSprite($"TownOfHost.Resources.Tab.TabIcon_H_{tab}.png", 120);
                        tabButton.selectedSprites.GetComponent<SpriteRenderer>().sprite = UtilsSprite.LoadSprite($"TownOfHost.Resources.Tab.TabIcon_S_{tab}.png", 120);

                        var tabDescText =
                            TMPTemplate.Create(
                                tab.ToString() + "Text_TMP",
                                "<b>" + ("TabGroup." + tab + "_Desc").GetString() + "</b>",
                                fontSize: 1.0f,
                                parent: tabButton.transform
                                );
                        tabDescText.transform.SetX(tabButton.transform.position.x);
                        tabDescText.transform.SetLocalY(-0.395f);
                        tabDescText.gameObject.SetActive(true);
                    }
                    else
                    {
                        tabButton.enabled = false;
                        tabButton.gameObject.SetActive(false);
                    }

                    tabButtons.Add(tabButton);
                }
                //ErrorNumber = 8;
                Logger.Info("ErrorNumber = 8", "OptionsMenu");

                foreach (var role in EnumHelper.GetAllValues<CustomRoles>())
                {
                    var tabs = crlist[role];
                    Il2CppSystem.Collections.Generic.List<OptionBehaviour> options = new();
                    tabs.Children = crOptions[role];
                    tabs.gameObject.SetActive(false);
                    tabs.enabled = true;
                    crmenus.Add(role, tabs.gameObject);
                }
                yield return null;

                //ErrorNumber = 9;
                Logger.Info("ErrorNumber = 9", "OptionsMenu");
                //一旦全部作ってから
                for (var i = 0; i < TabLength; i++)
                {
                    var tab = (TabGroup)i;
                    var tabButton = tabButtons[i];
                    if (tabButton == null) continue;

                    tabButton.OnClick = new();

                    tabButton.OnClick.AddListener((Action)(() =>
                    {
                        __instance.StartCoroutine(OpenTab(TabLength, tab).SafeWrap().WrapToIl2Cpp());
                        SettingsHistoryManager.NavigateTo($"ModTab.{tab}.{ModSettingsTab.scrollBar.Inner.localPosition.y}");
                    }));

                    ModSettingsTab.roleTabs.Add(tabButton);
                }

                yield return null;


                //ErrorNumber = 10;
                Logger.Info("ErrorNumber = 10", "OptionsMenu");
                if (search)
                {
                    search.transform.localPosition = new Vector3(0f, 3.2f);
                    search.transform.localScale = new Vector3(0.4f, 0.4f, 0f);
                    search?.gameObject?.SetActive(true);
                    search.submitButton.OnPressed = (Action)(() =>
                    {
                        if (searchOptionId.Count != 0)
                        {
                            searchOptionId.Clear();
                        }
                        else
                        {
                            searchOptionId.Clear();

                            foreach (var op in OptionItem.AllOptions.Where(o => (o as ObjectOptionitem)?.IsHedderObject is not true))
                            {
                                var name = op.GetName().RemoveHtmlTags();

                                if (name == search.textArea.text)
                                {
                                    searchOptionId.Add(op.Id);
                                }

                                if (name.Contains(search.textArea.text))
                                {
                                    searchOptionId.Add(op.Id);
                                }
                            }
                        }
                    });
                }
                if (aiSearch)
                {
                    aiSearch.transform.localPosition = new Vector3(0f, 3.2f + 0.3f);
                    aiSearch.transform.localScale = new Vector3(0.4f, 0.4f, 0f);
                    aiSearch?.gameObject?.SetActive(false); // aiSearchは一旦非アクティブで隠す
                    aiSearch.submitButton.OnPressed = (Action)(() =>
                    {
                        var AISearchObj = new GameObject("AISearch");
                        AISearchObj.transform.parent = __instance.transform;
                        AISearchObj.transform.position = new(0f, 0f, -850f);
                        Coroutine textupdate = null;
                        var text_str = "";
                        if (aiSearchOptionId.Count == 0)
                        {
                            var fill = Object.Instantiate(__instance.transform.FindChild("MainArea/PRESETS TABS/ConfirmPopUp/Fill").gameObject, AISearchObj.transform);
                            fill.name = "AISerachFill";
                            fill.gameObject.SetActive(true);
                            var text = TMPTemplate.Create("AISearchText",
                                "",
                                alignment: TextAlignmentOptions.Top,
                                setActive: true,
                                parent: AISearchObj.transform
                                );
                            text.transform.localPosition = new(-1.7091f, 2.2291f, 0f);
                            text.transform.localScale = new(3f, 3f, 1f);
                            textupdate = __instance.StartCoroutine(AISearchTextUpdate().SafeWrap().WrapToIl2Cpp());

                            System.Collections.IEnumerator AISearchTextUpdate()
                            {
                                string lastText = null;
                                while (text != null)
                                {
                                    if (text_str != lastText)
                                    {
                                        text.text = text_str;
                                        lastText = text_str;
                                    }
                                    yield return null;
                                }
                            }
                        }
                        __instance.StartCoroutine(RunAndCleanup().SafeWrap().WrapToIl2Cpp());

                        System.Collections.IEnumerator RunAndCleanup()
                        {
                            yield return __instance.StartCoroutine(OnSubmit().SafeWrap().WrapToIl2Cpp());
                            if (textupdate != null) __instance.StopCoroutine(textupdate);
                            Object.Destroy(AISearchObj);
                        }

                        System.Collections.IEnumerator OnSubmit()
                        {
                            if (aiSearchOptionId.Count != 0)
                            {
                                aiSearchOptionId.Clear();
                            }
                            else
                            {
                                text_str = "PreparingPrompt".GetString();
                                aiSearchOptionId.Clear();
                                var lines = AIApiClient.roleListInfoAllText.Split('\n');
                                const string regex = @"^([^:]+):[^:]*:";
                                var nowTabGroup = menus.FirstOrDefault(menu => menu.Value.activeSelf).Key;
                                StringBuilder sb = new();
                                foreach (var line in lines)
                                {
                                    var match = Regex.Match(line, regex);
                                    if (!match.Success) continue;

                                    var tab = match.Groups[1].Value;
                                    if (!Enum.TryParse(typeof(TabGroup), tab, out object tabGroup) || tabGroup == null) continue;
                                    if ((TabGroup)tabGroup != nowTabGroup) continue;

                                    sb.AppendLine(line);
                                }
                                text_str = "WaitingResponse".GetString();
                                var response = "";
                                yield return AIApiClient.GeminiApiClient.SendQuery(sb.ToString(), aiSearch.textArea.text, (result) =>
                                {
                                    response = result;
                                });
                                text_str = "AftermathProcessing".GetString();

                                Logger.Info($"response: {response}", "MenuPatch");
                                Logger.seeingame(response);

                                if (response.StartsWith("APIエラー") ||
                                    response.StartsWith("通信エラー") ||
                                    response == "Empty")
                                    yield break;

                                string Normalize(string s) => s?.Replace('　', ' ').Trim().Normalize(NormalizationForm.FormC);

                                var rawRoles = response.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                                                       .Select(r => Normalize(r))
                                                       .Where(r => !string.IsNullOrEmpty(r));

                                var roles = rawRoles.Select(r => GetKeyByValue(r).GetString())
                                    .Where(k => !string.IsNullOrWhiteSpace(k))
                                    .Select(k => Normalize(k))
                                    .Distinct(StringComparer.OrdinalIgnoreCase)
                                    .ToArray();

                                var roleSet = new HashSet<string>(roles, StringComparer.OrdinalIgnoreCase);
                                var roleList = roles.ToList();

                                Logger.Info($"Parsed roles: {string.Join(", ", roles)}", "MenuPatch");
                                Logger.Info($"AllOptions count: {OptionItem.AllOptions?.Count ?? 0}", "MenuPatch");

                                aiSearchOptionId.Clear();
                                foreach (var op in OptionItem.AllOptions.Where(o => (o as ObjectOptionitem)?.IsHedderObject is not true))
                                {
                                    var name = Normalize(op.GetName().RemoveHtmlTags());
                                    if (string.IsNullOrEmpty(name)) continue;

                                    if (roleSet.Contains(name))
                                    {
                                        aiSearchOptionId.Add(op.Id);
                                        continue;
                                    }

                                    foreach (var role in roleList)
                                    {
                                        if (name.IndexOf(role, StringComparison.OrdinalIgnoreCase) >= 0)
                                        {
                                            aiSearchOptionId.Add(op.Id);
                                            break;
                                        }
                                    }
                                }

                                Logger.Info($"Matched option ids: {string.Join(',', aiSearchOptionId)}", "MenuPatch");
                            }

                            yield break;
                        }

                    });
                }
                yield return null;
                //ErrorNumber = 11;
                Logger.Info("ErrorNumber = 11", "OptionsMenu");

                ModSettingsButton.OnClick = new();
                ModSettingsButton.OnClick.AddListener((Action)(() =>
                {
                    __instance.ChangeTab(3, false);

                    if (ShowModSetting)
                    {
                        _ = new LateTask(() =>
                        {
                            if (!(ModSettingsTab?.gameObject?.active ?? false)) return;
                            ShowModSetting = false;
                            if (tabButtons[0] != null)
                                tabButtons[0].OnClick.Invoke();
                        }, 0.05f, "", true);
                    }
                }));

                //ErrorNumber = 12;
                Logger.Info("ErrorNumber = 12", "OptionsMenu");
                __instance.GameSettingsTab.gameObject.SetActive(false);

                settingsButton = HudManager.Instance.SettingsButton.GetComponent<PassiveButton>();

                // ボタン生成
                CreateButton("OptionReset", Color.red, new(-4.55f, 2.49f), new Action(() =>
                {
                    OptionItem.AllOptions.Where(x => x.Id > 0 && x.Id is not 2 and not 3 && x.CurrentValue != x.DefaultValue).Do(x => x.SetValue(x.DefaultValue, false, false));
                    var pr = OptionItem.AllOptions.First(op => op.Id == 0);
                    switch (pr.CurrentValue)
                    {
                        case 0: Main.Preset1.Value = GetString("Preset_1"); break;
                        case 1: Main.Preset2.Value = GetString("Preset_2"); break;
                        case 2: Main.Preset3.Value = GetString("Preset_3"); break;
                        case 3: Main.Preset4.Value = GetString("Preset_4"); break;
                        case 4: Main.Preset5.Value = GetString("Preset_5"); break;
                        case 5: Main.Preset6.Value = GetString("Preset_6"); break;
                        case 6: Main.Preset7.Value = GetString("Preset_7"); break;
                    }
                    GameSettingMenuChangeTabPatch.meg = GetString("OptionResetMeg");
                    timer = 3;
                    VanillaOptionHolder.ResetVanilla();
                    OptionItem.SyncAllOptions();
                    OptionSaver.Save();
                }), UtilsSprite.LoadSprite("TownOfHost.Resources.RESET-STG.png", 170f), UtilsSprite.LoadSprite("TownOfHost.Resources.RESET-STG-HOVER.png", 170f), UtilsSprite.LoadSprite("TownOfHost.Resources.RESET-STG-SELECTED.png", 170f));
                CreateButton("OptionCopy", Color.green, new(-3.9f, 2.49f), new Action(() =>
                {
                    OptionSerializer.SaveToClipboard();
                    GameSettingMenuChangeTabPatch.meg = GetString("OptionCopyMeg");
                    timer = 3;
                }), UtilsSprite.LoadSprite("TownOfHost.Resources.COPY-STG.png", 170f), UtilsSprite.LoadSprite("TownOfHost.Resources.COPY-STG-HOVER.png", 170f), UtilsSprite.LoadSprite("TownOfHost.Resources.COPY-STG-SELECTED.png", 170f));
                CreateButton("OptionLoad", Color.green, new(-3.25f, 2.49f), new Action(() =>
                {
                    OptionSerializer.LoadFromClipboard();
                    GameSettingMenuChangeTabPatch.meg = GetString("OptionLoadMeg");
                    timer = 3;
                }), UtilsSprite.LoadSprite("TownOfHost.Resources.LOAD-STG.png", 170f), UtilsSprite.LoadSprite("TownOfHost.Resources.LOAD-STG-HOVER.png", 170f), UtilsSprite.LoadSprite("TownOfHost.Resources.COPY-STG-SELECTED.png", 170f));
                PassiveButton setVisible = null;
                var setVisibleSprite = UtilsSprite.LoadSprite("TownOfHost.Resources.SET-VISIBLE-STG.png", 170f);
                var setVisibleHoverSprite = UtilsSprite.LoadSprite("TownOfHost.Resources.SET-VISIBLE-STG-HOVER.png", 170f);
                var setVisibleSelectedSprite = UtilsSprite.LoadSprite("TownOfHost.Resources.SET-VISIBLE-STG-SELECTED.png", 170f);
                var setInvisibleSprite = UtilsSprite.LoadSprite("TownOfHost.Resources.SET-INVISIBLE-STG.png", 170f);
                var setInvisibleHoverSprite = UtilsSprite.LoadSprite("TownOfHost.Resources.SET-INVISIBLE-STG-HOVER.png", 170f);
                var setInvisibleSelectedSprite = UtilsSprite.LoadSprite("TownOfHost.Resources.SET-INVISIBLE-STG-SELECTED.png", 170f);
                setVisible = CreateButton("OptionController_Visible", Color.green, new(5.15f, -2.65f), new Action(() =>
                {
                    Visible = !Visible;

                    var gameSettingMenu = GameObject.Find("Main Camera/PlayerOptionsMenu(Clone)");
                    if (gameSettingMenu == null) return;
                    if (!Visible)
                    {
                        setVisible.inactiveSprites.GetComponent<SpriteRenderer>().sprite = setInvisibleSprite;
                        setVisible.activeSprites.GetComponent<SpriteRenderer>().sprite = setInvisibleHoverSprite;
                        setVisible.selectedSprites.GetComponent<SpriteRenderer>().sprite = setInvisibleSelectedSprite;

                        gameSettingMenu.ForEachChild(
                            (Il2CppSystem.Action<GameObject>)(child =>
                            {
                                if (child == null || child.IsDestroyedOrNull())
                                    return;

                                childStates[child] = child.activeSelf;
                                // Background or OptionVisibleのみ表示
                                child.SetActive(child.name is "Background" || child.name.StartsWith("OptionController_"));
                            }));
                    }
                    else
                    {
                        setVisible.inactiveSprites.GetComponent<SpriteRenderer>().sprite = setVisibleSprite;
                        setVisible.activeSprites.GetComponent<SpriteRenderer>().sprite = setVisibleHoverSprite;
                        setVisible.selectedSprites.GetComponent<SpriteRenderer>().sprite = setVisibleSelectedSprite;

                        foreach (var pair in childStates)
                        {
                            if (pair.Key != null && !pair.Key.IsDestroyedOrNull())
                                pair.Key.SetActive(pair.Value);
                        }
                        childStates.Clear();
                    }
                }), setVisibleSprite, setVisibleHoverSprite, setVisibleSelectedSprite, scale: new(0.4f, 0.4f));
                CreateButton("OptionController_GoForward", Color.green, new(4.81f, -2.65f), new Action(() =>
                {
                    SettingsHistoryManager.GoForward();

                }), UtilsSprite.LoadSprite("TownOfHost.Resources.FORWARD-STG.png", 170f), UtilsSprite.LoadSprite("TownOfHost.Resources.FORWARD-STG-HOVER.png", 170f), UtilsSprite.LoadSprite("TownOfHost.Resources.FORWARD-STG-SELECTED.png", 170f), scale: new(0.4f, 0.4f));
                CreateButton("OptionController_GoBack", Color.green, new(4.53f, -2.65f), new Action(() =>
                {
                    SettingsHistoryManager.GoBack();

                }), UtilsSprite.LoadSprite("TownOfHost.Resources.BACK-STG.png", 170f), UtilsSprite.LoadSprite("TownOfHost.Resources.BACK-STG-HOVER.png", 170f), UtilsSprite.LoadSprite("TownOfHost.Resources.BACK-STG-SELECTED.png", 170f), scale: new(0.4f, 0.4f));
                //ErrorNumber = 13;
                Logger.Info("ErrorNumber = 13", "OptionsMenu");
                yield return null;

                CreateLobbyInfo();
                yield return null;

                //ErrorNumber = 14;
                Logger.Info("ErrorNumber = 14", "OptionsMenu");
                __instance.transform.localScale = size;

                __instance.ChangeTab(1, false);

                yield break;
            }

            PassiveButton CreateButton(string text, Color color, Vector2 pos, Action action, Sprite sprite = null, Sprite hoversprite = null, Sprite selectedsprite = null, Vector2? scale = null)
            {
                settingsButton ??= HudManager.Instance.SettingsButton.GetComponent<PassiveButton>();
                var ToggleButton = Object.Instantiate(settingsButton, __instance.transform);

                if (scale == null) ToggleButton.transform.localScale -= new Vector3(0.25f, 0.25f);
                else ToggleButton.transform.localScale = new(scale?.x ?? 0f, scale?.y ?? 0f, ToggleButton.transform.localScale.z);
                ToggleButton.name = text;
                if (sprite != null)
                {
                    ToggleButton.inactiveSprites.GetComponent<SpriteRenderer>().sprite = sprite;
                    ToggleButton.activeSprites.GetComponent<SpriteRenderer>().sprite = hoversprite ?? sprite;
                    ToggleButton.selectedSprites.GetComponent<SpriteRenderer>().sprite = selectedsprite ?? hoversprite ?? sprite;

                    ToggleButton.inactiveSprites.transform.localPosition
                        = ToggleButton.activeSprites.transform.localPosition
                        = ToggleButton.selectedSprites.transform.localPosition
                        = new(0f, 0.01f);
                }

                ToggleButton.OnClick = new();
                ToggleButton.OnClick.AddListener(action);

                ToggleButton.OnMouseOut.AddListener((Action)ToolTip.Hide);
                ToggleButton.OnMouseOver.AddListener((Action)(() => ToolTip.Show(ToggleButton, GetString($"{text}Info"), new Vector3(-4f, ToolTip.GetMoucePos().y - 0.35f, -255))));
                var gamesettingsbutton = __instance.transform.FindChild("LeftPanel/GameSettingsButton").GetComponent<PassiveButton>();
                ToggleButton.HoverSound = gamesettingsbutton.HoverSound;
                ToggleButton.ClickSound = gamesettingsbutton.ClickSound;

                var aspectPosition = ToggleButton.GetComponent<AspectPosition>();
                aspectPosition.DistanceFromEdge = new Vector3(pos.x, pos.y, -200f);
                aspectPosition.Alignment = AspectPosition.EdgeAlignments.Center;

                /*var textTMP = new GameObject("Text_TMP").AddComponent<TMPro.TextMeshPro>();
                textTMP.text = Utils.ColorString(color, GetString(text));
                textTMP.transform.SetParent(ToggleButton.transform);
                textTMP.transform.localPosition = new Vector3(0.8f, 0.8f);
                textTMP.transform.localScale = new Vector3(0, -0.5f);
                textTMP.alignment = TMPro.TextAlignmentOptions.Top;
                textTMP.fontSize = 10f;*/

                return ToggleButton;
            }

            void CreateLobbyInfo()
            {
                if (ModFeatures.CustomizeLobbyInfoPanel.IsEnabled())
                {
                    var baseTimer = GameStartManager._instance.RulesPresetText.transform.parent;
                    var baseCount = GameStartManager._instance.PlayerCounter.transform.parent;
                    var baseCt = GameStates.IsOnlineGame ? GameStartManagerPatch.GameStartManagerUpdatePatch.CurrentTimeText.transform.parent : GameStartManager._instance.RulesPresetText.transform.parent;

                    var timer = GameObject.Instantiate(baseTimer, __instance.transform);
                    var count = GameObject.Instantiate(baseCount, __instance.transform);
                    var ct = GameObject.Instantiate(baseCt, __instance.transform);

                    timer.transform.localPosition = new(-1.7905f, 3.9055f, -200f);
                    count.transform.localPosition = new(-2.35f, 2.6545f, -200f);
                    ct.transform.localPosition = new(-1.7905f, 4.49f, -200f);

                    Vector3 scele = new(0.45f, 0.45f, 1);
                    timer.transform.localScale = scele;
                    count.transform.localScale = scele;
                    ct.transform.localScale = scele;

                    InfoTimer = timer.transform.GetComponentInChildren<TMPro.TextMeshPro>();
                    InfoCount = count.transform.GetComponentInChildren<TMPro.TextMeshPro>();
                    GameStartManagerPatch.GameStartManagerUpdatePatch.CurrentTimeText_StgMenu = ct.transform.GetComponentInChildren<TMPro.TextMeshPro>();
                }
            }
        }

        public static System.Collections.IEnumerator OpenTab(int TabLength, TabGroup tab)
        {
            for (var i = 0; i < TabLength; i++)
            {
                var n = (TabGroup)i;
                var _tabButton = tabButtons[i];
                if (tab != n) menus[n].SetActive(false);
                _tabButton.SelectButton(false);
                _tabButton.selectedSprites.GetComponent<SpriteRenderer>().sprite = UtilsSprite.LoadSprite($"TownOfHost.Resources.Tab.TabIcon_{n}.png", 120);
            }
            crmenus[NowRoleTab].SetActive(false);
            NowRoleTab = CustomRoles.NotAssigned;
            var tabButton = tabButtons[(int)tab];
            tabButton.SelectButton(true);
            tabButton.selectedSprites.GetComponent<SpriteRenderer>().sprite = UtilsSprite.LoadSprite($"TownOfHost.Resources.Tab.TabIcon_S_{tab}.png", 120);
            menus[tab].SetActive(true);
            var tabTitle = ModSettingsTab.quotaHeader;
            CategoryHeaderEditRole[] tabSubTitle = tabTitle.transform.parent.GetComponentsInChildren<CategoryHeaderEditRole>();
            tabTitle.Title.DestroyTranslator();
            tabTitle.Title.text = GetString("TabGroup." + tab);

            tabTitle.Background.color = ModColors.Gray;
            tabTitle.Title.color = Color.white;

            ModSettingsTab.scrollBar.velocity = Vector2.zero;
            ModSettingsTab.scrollBar.Inner.localPosition = new Vector3(ModSettingsTab.scrollBar.Inner.localPosition.x, 0, ModSettingsTab.scrollBar.Inner.localPosition.z);
            ModSettingsTab.scrollBar.ScrollRelative(Vector2.zero);
            foreach (var sub in tabSubTitle)
            {
                Object.Destroy(sub.gameObject);
            }
            SlotButton.SlotOptionButton.SelectButton(false);
            if (Translator.GetKeyByValue(GameSettingMenuChangeTabPatch.meg) == "SlotSettingsInfo") UtilsF.RandomChangeMenuText();
            yield return CreateOptions(tab, menus, crmenus, GameSettingMenu.Instance.RoleSettingsTab.transform.parent);
        }

        public static System.Collections.IEnumerator CreateOptions(TabGroup tab, Dictionary<TabGroup, GameObject> menus, Dictionary<CustomRoles, GameObject> crmenus, Transform tabtransfrom)
        {
            if (tabGenerated.Contains(tab)) yield break;
            var template = GetTeamplate();
            if (template == null) yield break;
            var LabelBackgroundSprite = UtilsSprite.LoadSprite($"TownOfHost.Resources.Label.LabelBackground.png");
            var LabelBackgroundToolSprite = UtilsSprite.LoadSprite($"TownOfHost.Resources.Label.LabelBackgroundTool.png");
            var ShowOptionSprite = UtilsSprite.LoadSprite($"TownOfHost.Resources.ShowOption.png");
            var PresetEditSprite = UtilsSprite.LoadSprite($"TownOfHost.Resources.PresetEdit.png");
            var index = 0; // オプション生成数

            foreach (var option in OptionItem.AllOptions)
            {
                if (option.Tab != tab) continue;
                // 役職設定は後回しにする。役職設定画面を開いた際に生成
                if (option.ParentRole != CustomRoles.NotAssigned && option.Name != "Maximum")
                {
                    if (!crOptionItemsInitialized.ContainsKey(tab))
                    {
                        if (crOptionItems.ContainsKey(option.ParentRole)) crOptionItems[option.ParentRole].Add(option);
                        else crOptionItems.Add(option.ParentRole, new() { option });
                    }
                    continue;
                }

                // 生成済み(同じタブのコルーチンが多重起動した場合など)はスキップし、待機カウントにも含めない
                if (!CreateOption(option, template, LabelBackgroundSprite, LabelBackgroundToolSprite, ShowOptionSprite, PresetEditSprite, tabtransfrom)) continue;

                // 設定を3個作ったら1フレーム待たせる
                index++;
                if (index % 3 == 0)
                {
                    index = 0;
                    yield return null;
                }
            }

            tabGenerated.Add(tab);
            Object.Destroy(template.gameObject);
        }

        /// <summary>
        /// オプション1つ分のUIを生成する。
        /// </summary>
        /// <returns>新しく生成した場合true、生成済みでスキップした場合false</returns>
        private static bool CreateOption(OptionItem option, StringOption template, Sprite LabelBackgroundSprite, Sprite LabelBackgroundToolSprite, Sprite ShowOptionSprite, Sprite PresetEditSprite, Transform tabtransfrom)
        {
            if (optionGenerated.ContainsKey(option.Id)) return false;

            var parentrole = option.ParentRole;

            if (option.OptionBehaviour == null)
            {
                //タブの場合
                if ((option as ObjectOptionitem)?.IsHedderObject is true)
                {
                    var tabtitle = CreateObjectOption(option, parentrole);
                    // 5fくらい
                    _ = new LateTask(() => tabtitle.gameObject.SetActive(true), Time.fixedDeltaTime * 5, NoLog: true);
                    optionGenerated.Add(option.Id, option);
                    return true;
                }

                //役職設定の場合
                if (parentrole is not CustomRoles.NotAssigned && option.CustomRole is CustomRoles.NotAssigned)
                    CreateRoleOption(option, parentrole, template, option.Tooltip.Invoke() == "" ? LabelBackgroundSprite : LabelBackgroundToolSprite, tabtransfrom);
                // その他
                else CreateNormalOption(option, template, LabelBackgroundSprite, LabelBackgroundToolSprite, ShowOptionSprite, PresetEditSprite, tabtransfrom);
            }

            option.OptionBehaviour.gameObject.SetActive(false);
            optionGenerated.Add(option.Id, option);
            return true;
        }

        /// <summary>
        /// 役職設定以外の通常オプション(役職の確率設定を含む)のUIを生成する。
        /// </summary>
        private static void CreateNormalOption(OptionItem option, StringOption template, Sprite LabelBackgroundSprite, Sprite LabelBackgroundToolSprite, Sprite ShowOptionSprite, Sprite PresetEditSprite, Transform tabtransfrom)
        {
            float subButtonOffset = -0.1f;
            var parentrole = option.ParentRole;

            var optionsMenu = list[option.Tab];
            var stringOption = Object.Instantiate(template, optionsMenu.transform);
            scOptions[option.Tab].Add(stringOption);
            stringOption.TitleText.text = $"<b>{option.GetName()}</b>";
            stringOption.Value = stringOption.oldValue = option.CurrentValue;
            stringOption.ValueText.text = "読み込み中..";
            stringOption.name = option.Name;

            stringOption.LabelBackground.sprite = option.Tooltip.Invoke() == "" ? LabelBackgroundSprite : LabelBackgroundToolSprite;

            if (option.IsHeader)
            {
                var marksprite = UtilsSprite.LoadSprite(UtilsSprite.GetLabelPath(option.Name));
                if (UtilsRoleInfo.GetRoleByInputName(GetString(option.Name), out var role, true) && role.IsVanilla())
                {
                    var roleb = RoleManager.Instance.AllRoles.ToArray().Where(x => x.Role == role.GetRoleTypes()).FirstOrDefault();

                    if (roleb is not null)
                    {
                        marksprite = roleb.RoleIconSolid;
                    }
                }
                if (marksprite is not null)
                {
                    var mark = Object.Instantiate(stringOption.LabelBackground, stringOption.transform);
                    mark.sprite = marksprite;
                    mark.transform.localPosition = new Vector3(0.53f, -0.062f, -10.1f);
                    mark.transform.localScale = new Vector3(0.26f, 0.85f, 1);
                }
            }
            if (option.HideValue)
            {
                stringOption.PlusBtn.transform.localPosition = new Vector3(100, 100, 100);
                stringOption.MinusBtn.transform.localPosition = new Vector3(100, 100, 100);
            }
            // フィルターオプション、属性設定なら
            if (option is FilterOptionItem or AssignOptionItem)
            {
                stringOption.MinusBtn.OnClick = new();
                stringOption.MinusBtn.OnClick.AddListener((System.Action)(() =>
                {
                    if (option is FilterOptionItem filterOptionItem) filterOptionItem.SetRoleValue(parentrole);
                    if (option is AssignOptionItem assignoptionitem) assignoptionitem.SetRoleValue(new());
                }));
                stringOption.MinusBtn.transform.FindChild("Text_TMP").GetComponent<TMPro.TextMeshPro>().text = "<size=80%>←";
                stringOption.PlusBtn.transform.FindChild("Text_TMP").GetComponent<TMPro.TextMeshPro>().text = "<rotate=-20>ρ";
                stringOption.PlusBtn.OnClick = new();
                stringOption.PlusBtn.OnClick.AddListener((System.Action)(() =>
                {
                    CustomRoles[] notAssign = [];
                    var (imp, mad, crew, neu, addon) = (true, true, true, true, true);
                    if (option is FilterOptionItem filterOptionItem)
                    {
                        notAssign = filterOptionItem.NotAssin?.Invoke() ?? [];
                        (imp, mad, crew, neu, addon) = filterOptionItem.roles;
                    }
                    if (option is AssignOptionItem assignoptionitem)
                    {
                        notAssign = assignoptionitem.NotAssin?.Invoke() ?? [];
                        (imp, mad, crew, neu, addon) = assignoptionitem.roles;

                        ShowFilter.NowOption = option;
                        ShowFilter.CreateFilterOptionMenu(tabtransfrom, assignoptionitem.RoleValues[AssignOptionItem.Getpresetid()], notAssign, (imp, mad, crew, neu, addon));
                        return;
                    }
                    ShowFilter.NowOption = option;
                    ShowFilter.CreateFilterOptionMenu(tabtransfrom, null, notAssign, (imp, mad, crew, neu, addon));
                }));
            }
            if (option.CustomRole is not CustomRoles.NotAssigned and not CustomRoles.GM)
            {
                var buttonobj = Object.Instantiate(stringOption.MinusBtn, stringOption.transform.FindChild("LabelBackground")).gameObject;
                // GameOptionButtonとPassiveButtonの入れ替え
                Object.Destroy(buttonobj.GetComponent<GameOptionButton>());
                var button = buttonobj.AddComponent<PassiveButton>();
                var boxcollider = buttonobj.GetComponent<BoxCollider2D>();
                boxcollider.size = new Vector3(0.45f, 0.44f, 1f);

                button.inactiveSprites?.GetComponent<SpriteRenderer>()?.sprite =
                button.selectedSprites?.GetComponent<SpriteRenderer>()?.sprite = null;
                button.OnClick = new();
                var buttonText = button.transform.FindChild("Text_TMP").GetComponent<TextMeshPro>();
                buttonText.DestroyTranslator();
                buttonText.text = " ";
                button.gameObject.name = $"{option.Name}OptionButton";
                button.transform.localPosition = new Vector3(-0.72f, 0.00f, -2f);
                button.transform.localScale = new Vector3(7.89f, 1.52f, 1f);
                button.transform.FindChild("ButtonSprite").GetComponent<SpriteRenderer>().sprite = LabelBackgroundSprite;
                var transparent = new Color(0, 0, 0, 0);
                button.transform.FindChild("ButtonSprite").GetComponent<SpriteRenderer>().color = transparent;

                button.HoverSound = tabButtons[0].HoverSound;
                button.ClickSound = stringOption.MinusBtn.ClickSound;
                button.OnMouseOver = new();
                button.OnMouseOver.AddListener((Action)(() =>
                {
                    button.transform.FindChild("ButtonSprite").GetComponent<SpriteRenderer>().color = UtilsRoleText.GetRoleColor(option.CustomRole).ShadeColor(0.2f).SetAlpha(0.35f);
                    ToolTip.Show(button, "ShowRoleSetting".GetString(), null);
                }));
                button.OnMouseOut = new();
                button.OnMouseOut.AddListener((Action)(() =>
                {
                    button.transform.FindChild("ButtonSprite").GetComponent<SpriteRenderer>().color = transparent;
                    ToolTip.Hide();
                }));
                button.OnClick.AddListener((System.Action)(() =>
                {
                    OpenRoleSettings(option, option.CustomRole, option.Tab, button, stringOption, LabelBackgroundSprite, LabelBackgroundToolSprite, tabtransfrom);
                }));

                rolebutton.Add(option.CustomRole, button);

                {
                    var infobutton = CreateOptionSubButton(stringOption, $"{option.Name}-InfoButton", "?", ref subButtonOffset, onClick: () =>
                    {
                        var oldinfo = Nowinfo;
                        Nowinfo = option.CustomRole;

                        if (HudManager.Instance.TaskPanel.open)
                        {
                            bool hitted = true;

                            switch (oldinfo)
                            {
                                case CustomRoles.Assassin when Nowinfo is CustomRoles.Assassin:
                                    Nowinfo = CustomRoles.Merlin;
                                    break;

                                case CustomRoles.Merlin when Nowinfo is CustomRoles.Assassin:
                                    Nowinfo = CustomRoles.Assassin;
                                    break;

                                case CustomRoles.Driver when Nowinfo is CustomRoles.Driver:
                                    Nowinfo = CustomRoles.Braid;
                                    break;

                                case CustomRoles.Braid when Nowinfo is CustomRoles.Driver:
                                    Nowinfo = CustomRoles.Driver;
                                    break;

                                case CustomRoles.Vega when Nowinfo is CustomRoles.Vega:
                                    Nowinfo = CustomRoles.Altair;
                                    break;

                                case CustomRoles.Altair when Nowinfo is CustomRoles.Vega:
                                    Nowinfo = CustomRoles.Vega;
                                    break;

                                case CustomRoles.Fool when Nowinfo is CustomRoles.Nue:
                                    Nowinfo = CustomRoles.Nue;
                                    break;

                                case CustomRoles.Nue when Nowinfo is CustomRoles.Nue:
                                    Nowinfo = CustomRoles.Fool;
                                    break;

                                // Tohf
                                case CustomRoles.Angel when Nowinfo is CustomRoles.Angel:
                                    Nowinfo = CustomRoles.FallenAngel;
                                    break;

                                case CustomRoles.FallenAngel when Nowinfo is CustomRoles.Angel:
                                    Nowinfo = CustomRoles.Wretch;
                                    break;

                                case CustomRoles.Wretch when Nowinfo is CustomRoles.Angel:
                                    Nowinfo = CustomRoles.Archangel;
                                    break;

                                case CustomRoles.Archangel when Nowinfo is CustomRoles.Angel:
                                    Nowinfo = CustomRoles.Angel;
                                    break;

                                default:
                                    hitted = false;
                                    break;
                            }

                            if (hitted) return;
                        }

                        if (HudManager.Instance.TaskPanel.open is false || Nowinfo == oldinfo)
                            HudManager.Instance.TaskPanel.ToggleOpen();
                    }, tooltip: "ShowRoleInfoHelp");
                    roleInfobutton.Add(option.CustomRole, infobutton);
                }
                {
                    var showOptionButton = CreateOptionSubButton(stringOption, $"{option.Name}-SetOption", "", ref subButtonOffset, ShowOptionSprite, onClick: () =>
                    {
                        button.OnClick.Invoke();
                    }, tooltip: "ShowRoleSetting");
                }
            }
            if ((option as ObjectOptionitem)?.ClickActionkey is not null)
            {
                stringOption.MinusBtn.transform.FindChild("Text_TMP").GetComponent<TMPro.TextMeshPro>().text = "<rotate=-20>ρ";
                stringOption.PlusBtn.transform.localPosition = new Vector3(100, 100, 100);
                stringOption.MinusBtn.OnClick = new();
                stringOption.MinusBtn.OnClick.AddListener((Action)(() =>
                {
                    SetAction((option as ObjectOptionitem)?.ClickActionkey, tabtransfrom);
                }));
            }
            if (option.Tooltip.Invoke() is not "")
            {
                stringOption.LabelBackground.gameObject.AddComponent<PassiveButton>();
                stringOption.LabelBackground.gameObject.AddComponent<BoxCollider2D>().autoTiling = true;
                var passive = stringOption.LabelBackground.gameObject.GetComponent<PassiveButton>();
                passive.OnMouseOut = new();
                passive.OnMouseOver = new();
                passive.OnClick = new();
                passive.OnMouseOut.AddListener((Action)(() => ToolTip.Hide()));
                passive.OnMouseOver.AddListener((Action)(() => ToolTip.Show(passive, option.Tooltip.Invoke(), null)));
            }

            var transform = stringOption.ValueText.transform;
            var pos = transform.localPosition;
            transform.localPosition = new Vector3((pos.x + 0.7322f), pos.y, pos.z);
            stringOption.SetClickMask(optionsMenu.ButtonClickMask);
            option.OptionBehaviour = stringOption;
            option.InvalidateTitleTextCache();

            if (stringOption.name == "Preset")
            {
                var presetEditButton = CreateOptionSubButton(stringOption, $"{option.Name}-PresetEdit", "", ref subButtonOffset, PresetEditSprite, onClick: () =>
                {
                    PresetEditMenu.CreatePresetEditMenu(tabtransfrom);
                }, tooltip: "SetPresetName");
            }
        }

        private static void CreateRoleOption(OptionItem option, CustomRoles defaultParentRole, StringOption defaultTamplate, Sprite labelSprite, Transform tabtransfrom, StringOption temp = null, CustomRoles parentRole = CustomRoles.NotAssigned)
        {
            var optionsMenu = crlist[parentRole != CustomRoles.NotAssigned ? parentRole : defaultParentRole];
            var stringOption = Object.Instantiate(temp != null ? temp : defaultTamplate, optionsMenu.transform);
            crOptions[defaultParentRole].Add(stringOption);
            roleopts.Add(option);
            stringOption.TitleText.text = $"<b>{option.GetName()}</b>";
            stringOption.Value = stringOption.oldValue = option.CurrentValue;
            stringOption.ValueText.text = "読み込み中..";
            stringOption.name = option.Name;
            stringOption.LabelBackground.sprite = labelSprite;
            if (option.HideValue)
            {
                stringOption.PlusBtn.transform.localPosition = new Vector3(100, 100, 100);
                stringOption.MinusBtn.transform.localPosition = new Vector3(100, 100, 100);
            }
            // フィルターオプション、属性設定なら
            if (option is FilterOptionItem or AssignOptionItem)
            {
                stringOption.MinusBtn.OnClick = new();
                stringOption.MinusBtn.OnClick.AddListener((System.Action)(() =>
                {
                    if (option is FilterOptionItem filterOptionItem) filterOptionItem.SetRoleValue(defaultParentRole);
                    if (option is AssignOptionItem assignoptionitem) assignoptionitem.SetRoleValue(new());
                }));
                stringOption.MinusBtn.transform.FindChild("Text_TMP").GetComponent<TMPro.TextMeshPro>().text = "<size=80%>←";
                stringOption.PlusBtn.transform.FindChild("Text_TMP").GetComponent<TMPro.TextMeshPro>().text = "<rotate=-20>ρ";
                if (option is AssignOptionItem aoi)
                {
                    stringOption.LabelBackground.gameObject.AddComponent<PassiveButton>();
                    stringOption.LabelBackground.gameObject.AddComponent<BoxCollider2D>().autoTiling = true;
                    var passive = stringOption.LabelBackground.gameObject.GetComponent<PassiveButton>();
                    passive.OnMouseOut = new();
                    passive.OnMouseOver = new();
                    passive.OnClick = new();
                    passive.OnMouseOut.AddListener((Action)(() => ToolTip.Hide()));
                    passive.OnMouseOver.AddListener((Action)(() =>
                    {
                        StringBuilder sb = new("");
                        byte size = 100;
                        int i = 1;
                        foreach (var role in aoi.GetNowRoleValue())
                        {
                            sb.Append($"<color={role.GetRoleInfo().RoleColorCode}>{role.GetStringV2()}</color>");
                            if (i % 4 == 0)
                            {
                                sb.AppendLine();
                                size -= 1;
                            }
                            else
                            {
                                sb.Append("   ");
                            }
                            i++;
                        }
                        ToolTip.Show(passive, $"<size={size}%>" + sb.ToString() + "</size>", null, 0.6f);
                    }));
                }
                stringOption.PlusBtn.OnClick = new();
                stringOption.PlusBtn.OnClick.AddListener((System.Action)(() =>
                {
                    CustomRoles[] notAssign = [];
                    var (imp, mad, crew, neu, addon) = (true, true, true, true, true);
                    if (option is FilterOptionItem filterOptionItem)
                    {
                        notAssign = filterOptionItem.NotAssin?.Invoke() ?? [];
                        (imp, mad, crew, neu, addon) = filterOptionItem.roles;
                        ShowFilter.NowOption = option;
                        ShowFilter.CreateFilterOptionMenu(tabtransfrom, null, notAssign, (imp, mad, crew, neu, addon));
                        return;
                    }
                    if (option is AssignOptionItem assignoptionitem)
                    {
                        notAssign = assignoptionitem.NotAssin?.Invoke() ?? [];
                        (imp, mad, crew, neu, addon) = assignoptionitem.roles;

                        ShowFilter.NowOption = option;
                        ShowFilter.CreateFilterOptionMenu(tabtransfrom, assignoptionitem.RoleValues[AssignOptionItem.Getpresetid()], notAssign, (imp, mad, crew, neu, addon));
                        return;
                    }
                }));
            }
            if ((option as ObjectOptionitem)?.ClickActionkey is not null)
            {
                stringOption.MinusBtn.transform.FindChild("Text_TMP").GetComponent<TMPro.TextMeshPro>().text = "<rotate=-20>ρ";
                stringOption.PlusBtn.transform.localPosition = new Vector3(100, 100, 100);
                stringOption.MinusBtn.OnClick = new();
                stringOption.MinusBtn.OnClick.AddListener((Action)(() =>
                {
                    SetAction((option as ObjectOptionitem)?.ClickActionkey, tabtransfrom);
                }));
            }
            if (option.Tooltip.Invoke() is not "")//一旦こういう実装にしているが、？マークをどこかに設置してでもいいかも?
            {
                stringOption.LabelBackground.gameObject.AddComponent<PassiveButton>();
                stringOption.LabelBackground.gameObject.AddComponent<BoxCollider2D>().autoTiling = true;
                var passive = stringOption.LabelBackground.gameObject.GetComponent<PassiveButton>();
                passive.OnMouseOut = new();
                passive.OnMouseOver = new();
                passive.OnClick = new();
                passive.OnMouseOut.AddListener((Action)(() => ToolTip.Hide()));
                passive.OnMouseOver.AddListener((Action)(() => ToolTip.Show(passive, option.Tooltip.Invoke(), null)));
            }
            // RoleHelp
            if (option.RoleInfoHelp != CustomRoles.NotAssigned)
            {
                var infobutton = Object.Instantiate(stringOption.MinusBtn, stringOption.transform);
                {
                    infobutton.gameObject.name = $"{option.Name}-InfoHelpButton";
                    infobutton.transform.FindChild("Text_TMP").GetComponent<TMPro.TextMeshPro>().text = "?";

                    infobutton.OnClick = new();
                    infobutton.OnClick.AddListener((Action)(() =>
                    {
                        var oldinfo = Nowinfo;
                        Nowinfo = option.RoleInfoHelp;

                        if (HudManager.Instance.TaskPanel.open is false || Nowinfo == oldinfo)
                            HudManager.Instance.TaskPanel.ToggleOpen();
                    }));
                    infobutton.gameObject.transform.SetLocalX(-0.1f);
                    infobutton.gameObject.transform.SetLocalZ(-50);

                    if (roleInfoHelpbutton.ContainsKey(option.Id))
                    {
                        Logger.Error($"RoleInfoHelpbuttonにIDの重複がありました: {option.Id}({option.Name})", "MenuPatch");
                    }
                    else
                    {
                        roleInfoHelpbutton.Add(option.Id, infobutton);
                    }
                }
            }

            var transform = stringOption.ValueText.transform;
            var pos = transform.localPosition;
            transform.localPosition = new Vector3(pos.x + 0.7322f, pos.y, pos.z);
            stringOption.SetClickMask(optionsMenu.ButtonClickMask);
            option.OptionBehaviour = stringOption;
            option.InvalidateTitleTextCache();
        }

        private static Transform CreateObjectOption(OptionItem option, CustomRoles defaultParentRole, CustomRoles parentRole = CustomRoles.NotAssigned)
        {
            var role = parentRole != CustomRoles.NotAssigned ? parentRole : defaultParentRole;
            var optionsMenu = role is not CustomRoles.NotAssigned && option.CustomRole is CustomRoles.NotAssigned ? crlist[role] : list[option.Tab];
            var defotabtitle = ModSettingsTab.transform.FindChild("Scroller/SliderInner/ChancesTab");
            var tabtitle = Object.Instantiate(defotabtitle, optionsMenu.transform);
            tabtitle.gameObject.SetActive(false);
            var chm = tabtitle.transform.FindChild("CategoryHeaderMasked").GetComponent<CategoryHeaderMasked>();
            chm.gameObject.SetActive(false);
            CategoryHeaderEditRole[] tabsubtitle = chm.transform.parent.GetComponentsInChildren<CategoryHeaderEditRole>();
            chm.Title.DestroyTranslator();
            chm.Title.text = $"<b>{option.GetName(false)}</b>";
            option.OptionHedder = chm;
            tabtitle.name = option.Name;
            tabtitle.transform.localPosition = new Vector3(-0.7789f, -0.15f, -10);
            if ((option as ObjectOptionitem).OnClickAction != null || option.Tooltip.Invoke() != "")
            {
                var parent = tabtitle.FindChild("CategoryHeaderMasked/LabelSprite");
                var colliders = new GameObject("BoxColliders");
                colliders.transform.SetParent(parent);
                colliders.transform.position = new(600f, -37f, -130f);
                colliders.transform.localPosition = new(1.6f, 0f, -120f);
                var spriterenderer = parent.GetComponent<SpriteRenderer>();
                var collider = colliders.gameObject.AddComponent<BoxCollider2D>();
                collider.size = new(2.06f, 0.3f);
                collider.isTrigger = true;
                var passivebtn = colliders.gameObject.AddComponent<PassiveButton>();

                passivebtn.OnMouseOver = new();
                passivebtn.OnMouseOut = new();
                passivebtn.OnClick = new();
                var maintab = tabButtons.ToArray().First();
                passivebtn.HoverSound = maintab.HoverSound;
                passivebtn.ClickSound = maintab.ClickSound;
                // デバッグ用
                /*passivebtn.OnMouseOver.AddListener((Action)(() =>
                {
                    spriterenderer.gameObject.SetActive(false);
                }));
                passivebtn.OnMouseOut.AddListener((Action)(() =>
                {
                    spriterenderer.gameObject.SetActive(true);
                }));*/
                if ((option as ObjectOptionitem).OnClickAction != null)
                {
                    passivebtn.OnClick.AddListener((Action)(() =>
                    {
                        (option as ObjectOptionitem).OnClickAction.Invoke();
                        chm.Title.text = $"<b>{option.GetName(false)}</b>";
                    }));
                    passivebtn.OnClick.Invoke();
                }
                if (option.Tooltip.Invoke() != "")
                {
                    passivebtn.OnMouseOver.AddListener((Action)(() =>
                    {
                        ToolTip.Show(passivebtn, option.Tooltip.Invoke(), null);
                    }));
                    passivebtn.OnMouseOut.AddListener((Action)(() =>
                    {
                        ToolTip.Hide();
                    }));
                }

                if (role is not CustomRoles.NotAssigned && option.CustomRole is CustomRoles.NotAssigned)
                {
                    roleopts.Add(option);
                }
            }
            return tabtitle;
        }

        private static PassiveButton CreateOptionSubButton(StringOption stringOption, string name, string text, ref float localX, Sprite sprite = null, System.Action onClick = null, string tooltip = null)
        {
            var button = Object.Instantiate(stringOption.MinusBtn, stringOption.transform);

            button.gameObject.name = name;
            button.transform.FindChild("Text_TMP").GetComponent<TMPro.TextMeshPro>().text = text;

            if (sprite != null)
                button.buttonSprite.sprite = sprite;

            button.OnClick = new();
            if (onClick != null)
                button.OnClick.AddListener(onClick);
            button.OnClick.AddListener((Action)(() =>
            {
                _ = new LateTask(() => button.transform.FindChild("ButtonSprite").GetComponent<SpriteRenderer>().color = Color.white, 0.1f, NoLog: true);
            }));

            if (!string.IsNullOrEmpty(tooltip))
            {
                button.OnMouseOver.AddListener((System.Action)(() =>
                {
                    ToolTip.Show(button, tooltip.GetString(), null);
                }));

                button.OnMouseOut.AddListener((System.Action)(() =>
                {
                    ToolTip.Hide();
                }));
            }

            button.gameObject.transform.SetLocalX(localX);
            button.gameObject.transform.SetLocalZ(-50);

            localX -= 0.5f;

            return button;
        }

        public static void OpenRoleSettings(OptionItem option, CustomRoles role, TabGroup tab, PassiveButton button, StringOption stringOption, Sprite LabelBackgroundSprite, Sprite LabelBackgroundToolSprite, Transform tabtransfrom)
        {
            if (NowRoleTab is not CustomRoles.NotAssigned)
            {
                var atabtitle = ModSettingsTab.transform.FindChild("Scroller/SliderInner/ChancesTab/CategoryHeaderMasked").GetComponent<CategoryHeaderMasked>();
                CategoryHeaderEditRole[] stabsubtitle = atabtitle.transform.parent.GetComponentsInChildren<CategoryHeaderEditRole>();
                atabtitle.Title.DestroyTranslator();
                atabtitle.Title.text = GetString("TabGroup." + ModoruTabu.Item1);

                atabtitle.Background.color = ModColors.Gray;
                atabtitle.Title.color = Color.white;
                NowRoleTab = CustomRoles.NotAssigned;
                menus[ModoruTabu.Item1].SetActive(true);
                crmenus[role].SetActive(false);
                foreach (var sub in stabsubtitle)
                {
                    Object.Destroy(sub.gameObject);
                }
                ModSettingsTab.scrollBar.velocity = Vector2.zero;
                ModSettingsTab.scrollBar.ScrollRelative(Vector2.zero);
                ModSettingsTab.scrollBar.Inner.localPosition = new Vector3(ModSettingsTab.scrollBar.Inner.localPosition.x, ModoruTabu.Item2, ModSettingsTab.scrollBar.Inner.localPosition.z);

                SettingsHistoryManager.NavigateTo($"ModTab.{ModoruTabu.Item1}.{ModoruTabu.Item2}");
                return;
            }
            if (crOptionItems.ContainsKey(role))
            {
                var temp = GetTeamplate();
                foreach (var opt in crOptionItems[role])
                {
                    if (optionGenerated.ContainsKey(opt.Id)) continue;
                    if ((opt as ObjectOptionitem)?.IsHedderObject is true)
                    {
                        var role_tabtitle = CreateObjectOption(opt, role);
                        role_tabtitle.gameObject.SetActive(true);
                    }
                    else CreateRoleOption(opt, CustomRoles.NotAssigned, null, opt.Tooltip.Invoke() == "" ? LabelBackgroundSprite : LabelBackgroundToolSprite, tabtransfrom, temp, role);

                    optionGenerated.Add(opt.Id, opt);
                }
                Object.Destroy(temp.gameObject);
            }

            button.selected = false;
            NowRoleTab = role;
            ModoruTabu = (tab, ModSettingsTab.scrollBar.Inner.localPosition.y);

            menus[tab].SetActive(false);
            crmenus[role].SetActive(true);
            var tabtitle = ModSettingsTab.transform.FindChild("Scroller/SliderInner/ChancesTab/CategoryHeaderMasked").GetComponent<CategoryHeaderMasked>();
            CategoryHeaderEditRole[] tabsubtitle = tabtitle.transform.parent.GetComponentsInChildren<CategoryHeaderEditRole>();
            tabtitle.Title.DestroyTranslator();
            Color.RGBToHSV(UtilsRoleText.GetRoleColor(role, true), out var h, out var s, out var v);
            if (v < 0.6f)
            {
                v = 0.6f;
            }
            var rolecolor = Color.HSVToRGB(h, s, v);
            tabtitle.Title.text = Utils.ColorString(rolecolor, GetString(role.ToString()));
            tabtitle.Title.color = Color.white;
            var type = role.GetCustomRoleTypes();
            Color color = ModColors.CrewMateBlue;

            switch (type)
            {
                case CustomRoleTypes.Impostor: color = ModColors.ImpostorRed; break;
                case CustomRoleTypes.Madmate: color = ModColors.MadMateOrenge; break;
                case CustomRoleTypes.Neutral: color = ModColors.NeutralGray; break;
                case CustomRoleTypes.Crewmate:
                    color = ModColors.CrewMateBlue;
                    if (role.IsAddOn()) color = ModColors.AddonsColor;
                    if (role.IsGhostRole()) color = ModColors.GhostRoleColor;
                    if (role.IsLovers()) color = UtilsRoleText.GetRoleColor(role);
                    break;
            }

            tabtitle.Background.color = color.ShadeColor(0.7f);

            ModSettingsTab.scrollBar.velocity = Vector2.zero;
            ModSettingsTab.scrollBar.Inner.localPosition = new Vector3(ModSettingsTab.scrollBar.Inner.localPosition.x, 0, ModSettingsTab.scrollBar.Inner.localPosition.z);
            ModSettingsTab.scrollBar.ScrollRelative(Vector2.zero);
            foreach (var sub in tabsubtitle)
            {
                Object.Destroy(sub.gameObject);
            }

            Nowinfo = option.CustomRole;
            if (HudManager.Instance.TaskPanel.open is false)
                HudManager.Instance.TaskPanel.ToggleOpen();

            _ = new LateTask(() =>
            {
                if (stringOption == null || !roleInfobutton.TryGetValue(option.CustomRole, out var infoBtnObj) || infoBtnObj == null) return;
                var labelColor = stringOption.LabelBackground.color;
                var defocolor = Color.Lerp(labelColor, Color.white, 0.8f);

                var infobutton = infoBtnObj.GetComponent<GameOptionButton>();
                if (infobutton == null) return;
                var buttonSprite = infobutton.transform.FindChild("ButtonSprite")?.GetComponent<SpriteRenderer>();
                if (buttonSprite != null) buttonSprite.color = defocolor;
                infobutton.interactableColor = defocolor;
                infobutton.interactableHoveredColor = Color.Lerp(labelColor, Color.white, 0.5f);
                infobutton.interactableClickColor = Color.Lerp(labelColor, Color.white, 0.2f);
            }, 5f, NoLog: true);

            SettingsHistoryManager.NavigateTo($"RoleSettings.{option.CustomRole}.{option.Id}");
        }

        public static StringOption GetTeamplate()
        {
            var template = Object.Instantiate(BaseOption);
            Vector3 pos = new();
            Vector3 scale = new();

            template.stringOptionName = AmongUs.GameOptions.Int32OptionNames.TaskBarMode;
            //Background
            var label = template.LabelBackground.transform;
            {
                label.localScale = new Vector3(1.3f, 1.14f, 1f);
                label.SetLocalX(-2.2695f);
            }
            //プラスボタン
            var plusButton = template.PlusBtn.transform;
            {
                pos = plusButton.localPosition;
                scale = plusButton.localScale;
                plusButton.localScale = new Vector3(scale.x, scale.y);
                plusButton.localPosition = new Vector3((pos.x + 1.1434f), pos.y, pos.z);
            }
            //マイナスボタン
            var minusButton = template.MinusBtn.transform;
            {
                pos = minusButton.localPosition;
                scale = minusButton.localScale;
                minusButton.localPosition = new Vector3((pos.x + 0.3463f), (pos.y), pos.z);
                minusButton.localScale = new Vector3(scale.x, scale.y);
            }
            //値を表示するテキスト
            var valueTMP = template.ValueText.transform;
            {
                pos = valueTMP.localPosition;
                // これ削除しないとテキストの位置がバグる + 削除しても問題が無かったのでコメントアウト
                //valueTMP.localPosition = new Vector3((pos.x + 2.5f), pos.y, pos.z);
                scale = valueTMP.localScale;
                valueTMP.localScale = new Vector3(scale.x, scale.y, scale.z);
            }
            //上のテキストを囲む箱(ﾀﾌﾞﾝ)
            var valueBox = template.transform.FindChild("ValueBox");
            {
                pos = valueBox.localPosition;
                valueBox.localPosition = new Vector3((pos.x + 0.7322f), pos.y, pos.z);
                scale = valueBox.localScale;
                valueBox.localScale = new Vector3((scale.x + 0.2f), scale.y, scale.z);
            }
            //タイトル(設定名)
            var titleText = template.TitleText;
            {
                var transform = titleText.transform;
                pos = transform.localPosition;
                transform.localPosition = new Vector3((pos.x + -1.096f), pos.y, pos.z);
                scale = transform.localScale;
                transform.localScale = new Vector3(scale.x, scale.y, scale.z);
                titleText.rectTransform.sizeDelta = new Vector2(6.5f, 0.37f);
                titleText.alignment = TMPro.TextAlignmentOptions.MidlineLeft;
                titleText.SetOutlineColor(Color.black);
                titleText.SetOutlineThickness(0.125f);
            }
            template.OnValueChanged = new System.Action<OptionBehaviour>((o) => { });
            return template;
        }
        static void SetAction(string actionkey, Transform parent)
        {
            switch (actionkey)
            {
                case "ShowSleld": ShowRandomSpawnOption.CreateSpawanOptionMenu(parent, CustomMapNames.Skeld); break;
                case "ShowMira": ShowRandomSpawnOption.CreateSpawanOptionMenu(parent, CustomMapNames.MiraHQ); break;
                case "ShowPolus": ShowRandomSpawnOption.CreateSpawanOptionMenu(parent, CustomMapNames.Polus); break;
                case "ShowAirship": ShowRandomSpawnOption.CreateSpawanOptionMenu(parent, CustomMapNames.Airship); break;
                case "ShowFungle": ShowRandomSpawnOption.CreateSpawanOptionMenu(parent, CustomMapNames.Fungle); break;
            }
        }
    }

    [HarmonyPatch(typeof(StringOption), nameof(StringOption.FixedUpdate))]
    class PrisetNamechengePatch
    {
        public static void Postfix(StringOption __instance)
        {
            if (ModSettingsTab == null) return;

            var option = PresetOptionItem.Preset;
            if (option == null) return;
            if (option.OptionBehaviour != __instance) return;

            __instance.ValueText.text = option.GetString();
        }
    }
    [HarmonyPatch(typeof(GameSettingMenu), nameof(GameSettingMenu.Start))]
    class Prisetkesu
    {
        public static void Postfix(GameSettingMenu __instance)
        {
            __instance.ChangeTab(1, false);
            GameSettingMenuChangeTabPatch.ClickCount = 0;
        }
    }

    [HarmonyPatch(typeof(RolesSettingsMenu), nameof(RolesSettingsMenu.Update))]
    class ModSettingsMenuUpdatePatch
    {
        public static bool Prefix(RolesSettingsMenu __instance)
        {
            if (__instance != ModSettingsTab) return true;

            if (!(ControllerManager.Instance.CurrentUiState.MenuName == __instance.name))
                return false;
            Rewired.Player player = Rewired.ReInput.players.GetPlayer(0);
            bool flag = false;
            if (__instance.selectedRoleTab > 0 && player.GetButtonDown(35))
            {
                --__instance.selectedRoleTab;
                flag = true;
            }
            if (__instance.selectedRoleTab < __instance.roleTabs.Count - 1 && player.GetButtonDown(34))
            {
                ++__instance.selectedRoleTab;
                flag = true;
            }
            if (flag)
            {
                __instance.roleTabs[__instance.selectedRoleTab].OnClick.Invoke();
            }
            __instance.glyphL.color = __instance.selectedRoleTab <= 0 ? __instance.glyphUnavailableColor : Color.white;
            if (__instance.selectedRoleTab < __instance.roleTabs.Count - 1)
                __instance.glyphR.color = Color.white;
            else
                __instance.glyphR.color = __instance.glyphUnavailableColor;
            return false;
        }
    }
}