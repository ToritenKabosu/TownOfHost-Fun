using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using TMPro;
using TownOfHost.Roles.Core;
using UnityEngine;
using static TownOfHost.Translator;

namespace TownOfHost;

class ShowFilter
{
    public static bool IsShowFilter = false;
    public static OptionItem NowOption;//迴ｾ蝨ｨ縺ｮ繧ｪ繝励す繝ｧ繝ｳ
    public static SpriteRenderer CustomBackground { get; private set; }//閭梧勹
    public static GameObject Fill { get; private set; }
    public static GameObject Scrollbargameobject;
    public static float CloseButtonY;
    public static Dictionary<CustomRoles, ToggleButtonBehaviour> buttons = new();
    public static List<CustomRoles> Activeroles = new();
    static float lastscrollpos;
    public static TabGroup NowTab;

    public static void CreateFilterOptionMenu(Transform tabtransform
    , List<CustomRoles> activeroles, CustomRoles[] NotAssign, (bool imp, bool mad, bool crew, bool neu, bool addon) role, bool combi = true)
    {
        if (CustomBackground is null)
        {
            Activeroles = activeroles;
            buttons = new();
            IsShowFilter = true;
            OptionsMenuBehaviour menuBehaviour = HudManager.Instance.GameMenu;
            {
                int ErrorCode = 0;
                try
                {
                    if (Activeroles is null) Activeroles = new();
                    var mouseMoveToggle = menuBehaviour.DisableMouseMovement;
                    int numItems = 0;

                    NowTab = TabGroup.MainSettings;
                    List<PassiveButton> tabbuttons = new();
                    if (CustomBackground is null)
                    {
                        ErrorCode = 3;
                        var showFilter = new GameObject("ShowFilter");
                        showFilter.transform.parent = tabtransform.parent;
                        showFilter.transform.localPosition = new(-0.13f, 0.13f, 50f);

                        ErrorCode = 4;
                        CustomBackground = Object.Instantiate(GameObject.Find("Main Camera/PlayerOptionsMenu(Clone)/PanelSprite").GetComponent<SpriteRenderer>(), showFilter.transform);
                        CustomBackground.name = "RoleSetBackground";
                        CustomBackground.transform.localScale = new(0.53f, 0.62f, 1f);
                        CustomBackground.transform.localPosition = new Vector3(0, 0, -500);
                        CustomBackground.gameObject.SetActive(false);
                        var leftSideTint = CustomBackground.transform.FindChild("LeftSideTint");
                        leftSideTint.localPosition = new(0f, -0.45f, CustomBackground.transform.FindChild("LeftSideTint").localPosition.z);
                        leftSideTint.localScale = new(2.845f, 0.8f, 1f);
                        leftSideTint.GetComponent<SpriteRenderer>().sortingOrder = 23;
                        CustomBackground.GetComponent<SpriteRenderer>().sortingOrder = 22;

                        ErrorCode = 5;
                        Fill = Object.Instantiate(GameObject.Find("Main Camera/PlayerOptionsMenu(Clone)/MainArea/PRESETS TABS/ConfirmPopUp/Fill"), CustomBackground.transform);
                        Fill.transform.SetLocalZ(20f);

                        ErrorCode = 6;
                        var spriterenedrers = new HashSet<SpriteRenderer>();
                        var tmps = new HashSet<TextMeshPro>();
                        ErrorCode = 7;
                        var closeButton = Object.Instantiate(mouseMoveToggle, CustomBackground.transform);
                        closeButton.transform.localPosition = new(-6.8945f, 3.4636f, -6f);
                        closeButton.transform.localScale = new(1 / 0.5f / 3 * 2, 1.5f / 0.9f / 3 * 2, 1f);
                        closeButton.name = "Close";
                        closeButton.Text.text = GetString("Close");
                        closeButton.Background.color = Palette.DisabledGrey;
                        ErrorCode = 8;
                        var closePassiveButton = closeButton.GetComponent<PassiveButton>();
                        closePassiveButton.OnClick = new();
                        closePassiveButton.OnClick.AddListener(new System.Action(() =>
                        {
                            CallEsc();
                        }));

                        ErrorCode = 9;
                        ToggleButtonBehaviour impostorButton = null;
                        ToggleButtonBehaviour madmateButton = null;
                        ToggleButtonBehaviour crewmateButton = null;
                        ToggleButtonBehaviour neutralButton = null;
                        ToggleButtonBehaviour showallButton = null;
                        ToggleButtonBehaviour hideallButton = null;
                        ToggleButtonBehaviour allonButton = null;
                        ToggleButtonBehaviour alloffButton = null;
                        if (role.imp) impostorButton = Object.Instantiate(mouseMoveToggle, CustomBackground.transform);
                        if (role.mad) madmateButton = Object.Instantiate(mouseMoveToggle, CustomBackground.transform);
                        if (role.crew) crewmateButton = Object.Instantiate(mouseMoveToggle, CustomBackground.transform);
                        if (role.neu) neutralButton = Object.Instantiate(mouseMoveToggle, CustomBackground.transform);
                        ErrorCode = 11;
                        if (impostorButton != null)
                        {
                            impostorButton.transform.localPosition = new(-0.2055f, 3.2636f, -6f);
                            impostorButton.transform.localScale = new(1 / 0.5f / 3 * 2 * 0.8f, 1.5f / 0.9f / 3 * 2 * 0.8f, 1f);
                            impostorButton.name = "ImpostorButton";
                            impostorButton.Text.text = GetString("ImpostorRoles");
                            impostorButton.Background.color = Palette.AcceptedGreen;
                            var impostorButtonPassiveButton = impostorButton.GetComponent<PassiveButton>();
                            impostorButtonPassiveButton.OnClick = new();
                            impostorButtonPassiveButton.OnClick.AddListener(new System.Action(() =>
                            {
                                role.imp = !role.imp;
                                DestroyButtons();
                                CreateButtons(mouseMoveToggle, activeroles, NotAssign, role, combi);
                                UpdateYBounds();
                                impostorButton.Background.color = !role.imp ? Palette.DisabledGrey : Palette.AcceptedGreen;

                            }));

                        }
                        ErrorCode = 12;
                        if (madmateButton != null)
                        {
                            madmateButton.transform.localPosition = new(2.2945f, 3.2636f, -6f);
                            madmateButton.transform.localScale = new(1 / 0.5f / 3 * 2 * 0.8f, 1.5f / 0.9f / 3 * 2 * 0.8f, 1f);
                            madmateButton.name = "MadmateButton";
                            madmateButton.Text.text = GetString("MadmateRoles");
                            madmateButton.Background.color = Palette.AcceptedGreen;
                            var madmateButtonPassiveButton = madmateButton.GetComponent<PassiveButton>();
                            madmateButtonPassiveButton.OnClick = new();
                            madmateButtonPassiveButton.OnClick.AddListener(new System.Action(() =>
                            {
                                role.mad = !role.mad;
                                DestroyButtons();
                                CreateButtons(mouseMoveToggle, activeroles, NotAssign, role, combi);
                                UpdateYBounds();
                                madmateButton.Background.color = !role.mad ? Palette.DisabledGrey : Palette.AcceptedGreen;

                            }));

                        }
                        ErrorCode = 13;
                        if (crewmateButton != null)
                        {
                            crewmateButton.transform.localPosition = new(4.7945f, 3.2636f, -6f);
                            crewmateButton.transform.localScale = new(1 / 0.5f / 3 * 2 * 0.8f, 1.5f / 0.9f / 3 * 2 * 0.8f, 1f);
                            crewmateButton.name = "CrewmateButton";
                            crewmateButton.Text.text = GetString("CrewmateRoles");
                            crewmateButton.Background.color = Palette.AcceptedGreen;
                            var crewmateButtonPassiveButton = crewmateButton.GetComponent<PassiveButton>();
                            crewmateButtonPassiveButton.OnClick = new();
                            crewmateButtonPassiveButton.OnClick.AddListener(new System.Action(() =>
                            {
                                role.crew = !role.crew;
                                DestroyButtons();
                                CreateButtons(mouseMoveToggle, activeroles, NotAssign, role, combi);
                                UpdateYBounds();
                                crewmateButton.Background.color = !role.crew ? Palette.DisabledGrey : Palette.AcceptedGreen;

                            }));

                        }
                        ErrorCode = 14;
                        if (neutralButton != null)
                        {
                            neutralButton.transform.localPosition = new(7.2945f, 3.2636f, -6f);
                            neutralButton.transform.localScale = new(1 / 0.5f / 3 * 2 * 0.8f, 1.5f / 0.9f / 3 * 2 * 0.8f, 1f);
                            neutralButton.name = "NeutralButton";
                            neutralButton.Text.text = GetString("NeutralRoles");
                            neutralButton.Background.color = Palette.AcceptedGreen;
                            var neutralButtonPassiveButton = neutralButton.GetComponent<PassiveButton>();
                            neutralButtonPassiveButton.OnClick = new();
                            neutralButtonPassiveButton.OnClick.AddListener(new System.Action(() =>
                            {
                                role.neu = !role.neu;
                                DestroyButtons();
                                CreateButtons(mouseMoveToggle, activeroles, NotAssign, role, combi);
                                UpdateYBounds();
                                neutralButton.Background.color = !role.neu ? Palette.DisabledGrey : Palette.AcceptedGreen;

                            }));
                        }
                        ErrorCode = 15;
                        {
                            showallButton = Object.Instantiate(mouseMoveToggle, CustomBackground.transform);
                            showallButton.transform.localPosition = new(-0.2055f, 3.6636f, -6f);
                            showallButton.transform.localScale = new(1 / 0.5f / 3 * 2 * 0.8f, 1.5f / 0.9f / 3 * 2 * 0.8f, 1f);
                            showallButton.name = "ShowAll";
                            showallButton.Text.text = $"Show All";
                            showallButton.Background.color = Palette.Orange;

                            var defoimp = role.imp;
                            var defomad = role.mad;
                            var defocrew = role.crew;
                            var defoneu = role.neu;
                            var showallPassiveButton = showallButton.GetComponent<PassiveButton>();
                            showallPassiveButton.OnMouseOver.AddListener((System.Action)(() => ToolTip.Show(showallButton, GetString("SlotOption_ShowAllTooltip"), null, 0.4f)));
                            showallPassiveButton.OnMouseOut.AddListener((System.Action)(() => ToolTip.Hide()));
                            showallPassiveButton.OnClick = new();
                            showallPassiveButton.OnClick.AddListener(new System.Action(() =>
                            {
                                role.imp = defoimp;
                                role.mad = defomad;
                                role.crew = defocrew;
                                role.neu = defoneu;
                                impostorButton?.Background.color = Palette.AcceptedGreen;
                                madmateButton?.Background.color = Palette.AcceptedGreen;
                                crewmateButton?.Background.color = Palette.AcceptedGreen;
                                neutralButton?.Background.color = Palette.AcceptedGreen;
                                DestroyButtons();
                                CreateButtons(mouseMoveToggle, activeroles, NotAssign, role, combi);
                                UpdateYBounds();

                            }));

                        }
                        ErrorCode = 16;
                        {
                            hideallButton = Object.Instantiate(mouseMoveToggle, CustomBackground.transform);
                            hideallButton.transform.localPosition = new(2.2945f, 3.6636f, -6f);
                            hideallButton.transform.localScale = new(1 / 0.5f / 3 * 2 * 0.8f, 1.5f / 0.9f / 3 * 2 * 0.8f, 1f);
                            hideallButton.name = "HideAll";
                            hideallButton.Text.text = $"Hide All";
                            hideallButton.Background.color = Palette.Blue;
                            var hideallButtonPassiveButton = hideallButton.GetComponent<PassiveButton>();
                            hideallButtonPassiveButton.OnMouseOver.AddListener((System.Action)(() => ToolTip.Show(hideallButton, GetString("SlotOption_HideAllTooltip"), null, 0.4f)));
                            hideallButtonPassiveButton.OnMouseOut.AddListener((System.Action)(() => ToolTip.Hide()));
                            hideallButtonPassiveButton.OnClick = new();
                            hideallButtonPassiveButton.OnClick.AddListener(new System.Action(() =>
                            {
                                role.imp = false;
                                role.mad = false;
                                role.crew = false;
                                role.neu = false;
                                impostorButton?.Background.color = Palette.DisabledGrey;
                                madmateButton?.Background.color = Palette.DisabledGrey;
                                crewmateButton?.Background.color = Palette.DisabledGrey;
                                neutralButton?.Background.color = Palette.DisabledGrey;
                                DestroyButtons();
                                CreateButtons(mouseMoveToggle, activeroles, NotAssign, role, combi);
                                UpdateYBounds();

                            }));

                        }
                        ErrorCode = 17;
                        {
                            allonButton = Object.Instantiate(mouseMoveToggle, CustomBackground.transform);
                            allonButton.transform.localPosition = new(4.7945f, 3.6636f, -6f);
                            allonButton.transform.localScale = new(1 / 0.5f / 3 * 2 * 0.8f, 1.5f / 0.9f / 3 * 2 * 0.8f, 1f);
                            allonButton.name = "AllON";
                            allonButton.Text.text = $"All ON";
                            allonButton.Background.color = ModColors.Cyan;
                            var allonButtonPassiveButton = allonButton.GetComponent<PassiveButton>();
                            allonButtonPassiveButton.OnMouseOver.AddListener((System.Action)(() => ToolTip.Show(allonButton, GetString("SlotOption_AllONTooltip"), null, 0.4f)));
                            allonButtonPassiveButton.OnMouseOut.AddListener((System.Action)(() => ToolTip.Hide()));
                            allonButtonPassiveButton.OnClick = new();
                            allonButtonPassiveButton.OnClick.AddListener(new System.Action(() =>
                            {
                                foreach (var button in buttons)
                                {
                                    if (!activeroles.Contains(button.Key))
                                        button.Value.GetComponent<PassiveButton>().OnClick.Invoke();
                                }

                            }));

                        }
                        ErrorCode = 18;
                        {
                            alloffButton = Object.Instantiate(mouseMoveToggle, CustomBackground.transform);
                            alloffButton.transform.localPosition = new(7.2945f, 3.6636f, -6f);
                            alloffButton.transform.localScale = new(1 / 0.5f / 3 * 2 * 0.8f, 1.5f / 0.9f / 3 * 2 * 0.8f, 1f);
                            alloffButton.name = "AllOFF";
                            alloffButton.Text.text = $"All OFF";
                            alloffButton.Background.color = ModColors.Red;
                            var alloffButtonPassiveButton = alloffButton.GetComponent<PassiveButton>();
                            alloffButtonPassiveButton.OnMouseOver.AddListener((System.Action)(() => ToolTip.Show(alloffButton, GetString("SlotOption_AllOFFTooltip"), null, 0.4f)));
                            alloffButtonPassiveButton.OnMouseOut.AddListener((System.Action)(() => ToolTip.Hide()));
                            alloffButtonPassiveButton.OnClick = new();
                            alloffButtonPassiveButton.OnClick.AddListener(new System.Action(() =>
                            {
                                foreach (var button in buttons)
                                {
                                    if (activeroles.Contains(button.Key))
                                        button.Value.GetComponent<PassiveButton>().OnClick.Invoke();
                                }

                            }));

                        }
                        ErrorCode = 19;
                        closeButton.GetComponentsInChildren<SpriteRenderer>()?.Do(sr => spriterenedrers.Add(sr));
                        impostorButton?.GetComponentsInChildren<SpriteRenderer>()?.Do(sr => spriterenedrers.Add(sr));
                        madmateButton?.GetComponentsInChildren<SpriteRenderer>()?.Do(sr => spriterenedrers.Add(sr));
                        crewmateButton?.GetComponentsInChildren<SpriteRenderer>()?.Do(sr => spriterenedrers.Add(sr));
                        neutralButton?.GetComponentsInChildren<SpriteRenderer>()?.Do(sr => spriterenedrers.Add(sr));
                        showallButton?.GetComponentsInChildren<SpriteRenderer>()?.Do(sr => spriterenedrers.Add(sr));
                        hideallButton?.GetComponentsInChildren<SpriteRenderer>()?.Do(sr => spriterenedrers.Add(sr));
                        allonButton?.GetComponentsInChildren<SpriteRenderer>()?.Do(sr => spriterenedrers.Add(sr));
                        alloffButton?.GetComponentsInChildren<SpriteRenderer>()?.Do(sr => spriterenedrers.Add(sr));
                        closeButton.GetComponentsInChildren<TextMeshPro>()?.Do(tmp => tmps.Add(tmp));
                        impostorButton?.GetComponentsInChildren<TextMeshPro>()?.Do(tmp => tmps.Add(tmp));
                        madmateButton?.GetComponentsInChildren<TextMeshPro>()?.Do(tmp => tmps.Add(tmp));
                        crewmateButton?.GetComponentsInChildren<TextMeshPro>()?.Do(tmp => tmps.Add(tmp));
                        neutralButton?.GetComponentsInChildren<TextMeshPro>()?.Do(tmp => tmps.Add(tmp));
                        showallButton?.GetComponentsInChildren<TextMeshPro>()?.Do(tmp => tmps.Add(tmp));
                        hideallButton?.GetComponentsInChildren<TextMeshPro>()?.Do(tmp => tmps.Add(tmp));
                        allonButton?.GetComponentsInChildren<TextMeshPro>()?.Do(tmp => tmps.Add(tmp));
                        alloffButton?.GetComponentsInChildren<TextMeshPro>()?.Do(tmp => tmps.Add(tmp));
                        ErrorCode = 20;
                        foreach (var sr in spriterenedrers)
                        {
                            sr.sortingOrder = 24;
                        }
                        ErrorCode = 21;
                        foreach (var tmp in tmps)
                        {
                            tmp.sortingOrder = 24;
                        }

                        CloseButtonY = closeButton.transform.position.y;

                        ErrorCode = 22;
                        UiElement[] selectableButtons = menuBehaviour.ControllerSelectable.ToArray();
                        PassiveButton leaveButton = null;
                        PassiveButton returnButton = null;
                        for (int i = 0; i < selectableButtons.Length; i++)
                        {
                            var button = selectableButtons[i];
                            if (button == null)
                            {
                                continue;
                            }

                            if (button.name == "LeaveGameButton")
                            {
                                leaveButton = button.GetComponent<PassiveButton>();
                            }
                            else if (button.name == "ReturnToGameButton")
                            {
                                returnButton = button.GetComponent<PassiveButton>();
                            }
                        }
                    }
                    ErrorCode = 23;
                    var modsettingstab = GameObject.Find("Main Camera/PlayerOptionsMenu(Clone)/MainArea/ModSettingTab").transform;
                    var scrollbargameobjecttem = modsettingstab.FindChild("Scroller").gameObject;
                    lastscrollpos = scrollbargameobjecttem.GetComponentInParent<Scroller>().Inner.localPosition.y;

                    ErrorCode = 24;
                    Scrollbargameobject = Object.Instantiate(scrollbargameobjecttem, tabtransform.parent.FindChild("ShowFilter"));
                    var scrollbar = Scrollbargameobject.GetComponent<Scroller>;
                    var parentscrollbar = Scrollbargameobject.GetComponentInParent<Scroller>();
                    parentscrollbar.Inner.transform.DestroyChildren();
                    Scrollbargameobject.transform.localPosition = new(0.2043f, -0.143f, -540);
                    parentscrollbar.Inner.transform.localScale = new(1.4f, 0.8f, 1);
                    scrollbar.Invoke().ScrollPercentY(0.8f);
                    scrollbar.Invoke().Hitbox.transform.localPosition = new(-1.5358f, -0.7333f, 4f);
                    scrollbar.Invoke().Hitbox.transform.localScale = new(1.4f, 1.6f, 1);

                    ErrorCode = 25;
                    numItems = CreateButtons(mouseMoveToggle, activeroles, NotAssign, role, combi);

                    parentscrollbar.ContentYBounds.max = numItems > 9 ? 0.4f * (numItems / 4 - 9) : 0;
                    parentscrollbar.Inner.localPosition = Vector3.zero;
                    
                    Scrollbargameobject.transform.FindChild("MaskBg").GetComponent<SpriteRenderer>().sortingOrder = 25;

                    ErrorCode = 26;
                    // UI_Scrollbar
                    var ui_scrollbarobject = modsettingstab.FindChild("UI_Scrollbar").gameObject;
                    var ui_scrollbargameobj = Object.Instantiate(ui_scrollbarobject, Scrollbargameobject.transform);
                    ui_scrollbargameobj.transform.SetX(ui_scrollbargameobj.transform.position.x + 0.2f);

                    ErrorCode = 27;
                    var ui_scrollbartrackobject = modsettingstab.FindChild("UI_ScrollbarTrack").gameObject;
                    var ui_scrollbartrackgameobj = Object.Instantiate(ui_scrollbartrackobject, Scrollbargameobject.transform);
                    ui_scrollbartrackgameobj.transform.SetX(ui_scrollbartrackgameobj.transform.position.x + 0.2f);
                    ui_scrollbartrackgameobj.transform.SetY(ui_scrollbartrackgameobj.transform.position.y - 0.08f);
                    ui_scrollbartrackgameobj.transform.localScale = new(ui_scrollbartrackgameobj.transform.localScale.x, ui_scrollbartrackgameobj.transform.localScale.y + 0.9f, ui_scrollbartrackgameobj.transform.localScale.z);
                    // Sync
                    ErrorCode = 28;
                    var ui_scrollbar = ui_scrollbargameobj.GetComponent<Scrollbar>();
                    ui_scrollbar.parent = scrollbar.Invoke();
                    scrollbar.Invoke().ScrollbarY = ui_scrollbar;
                    scrollbar.Invoke().ScrollbarYBounds.max += 0.25f;
                    scrollbar.Invoke().ScrollbarYBounds.min -= 0.45f;
                    scrollbar.Invoke().UpdateScrollBars();

                    void UpdateYBounds()
                    {
                        Scrollbargameobject.GetComponentInParent<Scroller>().ContentYBounds.max = numItems > 9 ? 0.4f * (numItems / 4 - 9) : 0;
                        Scrollbargameobject.GetComponentInParent<Scroller>().Update();
                        Scrollbargameobject.GetComponentInParent<Scroller>().UpdateScrollBars();
                    }

                    ErrorCode = 100;
                }
                catch (System.Exception ex)
                {
                    Logger.Exception(ex, "ShowFilter_CreateFilterOptionMenu");
                }
                finally
                {
                    if (ErrorCode != 100)
                    {
                        Logger.Error($"フィルター画面作成中にエラー! {ErrorCode}", "ShowFilter_CreateFilterOptionMenu");
                    }
                }
            }
        }
        //Show 
        CustomBackground.gameObject.SetActive(true);
        Scrollbargameobject.gameObject.SetActive(true);

        int CreateButtons(ToggleButtonBehaviour mouseMoveToggle
            , List<CustomRoles> activeroles, CustomRoles[] NotAssign, (bool imp, bool mad, bool crew, bool neu, bool addon) role, bool combi = true)
        {
            var numItems = 0;
            bool IsFilterOption = NowOption is not AssignOptionItem;
            List<CustomRoles> rolelist = new();
            Options.CustomRoleSpawnChances.Keys.Do(r =>
            {
                if (role.addon is false)
                {
                    if (r.IsImpostor() && !rolelist.Contains(CustomRoles.Impostor))
                    {
                        rolelist.Add(CustomRoles.Impostor);
                    }
                    if (r.IsMadmate() && !rolelist.Contains(CustomRoles.Braid))
                    {
                        if (combi is true) rolelist.Add(CustomRoles.Braid);
                    }
                    if (r.IsCrewmate() && !rolelist.Contains(CustomRoles.Crewmate))
                    {
                        rolelist.Add(CustomRoles.Crewmate);
                        if (combi is true) rolelist.Add(CustomRoles.Merlin);
                    }
                    if (r.IsNeutral() && !rolelist.Contains(CustomRoles.Fool))
                    {
                        if (combi is true) rolelist.Add(CustomRoles.Fool);
                    }

                }
                rolelist.Add(r);
            });
            foreach (var customrole in rolelist)
            {
                if (customrole.IsMainRole() is false && !role.addon) continue;
                if (customrole is CustomRoles.SKMadmate or CustomRoles.Emptiness or CustomRoles.HASFox or CustomRoles.HASTroll) continue;
                if (IsFilterOption is false && !role.addon)
                {
                    if ((customrole is CustomRoles.Merlin && CustomRoles.Assassin.IsEnable()) ||
                        (customrole is CustomRoles.Braid && CustomRoles.Driver.IsEnable()) ||
                        (customrole is CustomRoles.Fool && CustomRoles.Nue.IsEnable())
                        )
                    { }
                    else
                    {
                        if (customrole.IsEnable() is false && !(customrole is CustomRoles.Crewmate or CustomRoles.Impostor) &&
                                !activeroles.Contains(customrole)) continue;
                    }
                }
                if (NotAssign.Contains(customrole)) continue;
                if (!customrole.IsAddOn())
                {
                    var roletype = customrole.GetCustomRoleTypes();
                    if (roletype is CustomRoleTypes.Impostor && role.imp is false) continue;
                    if (roletype is CustomRoleTypes.Madmate && role.mad is false) continue;
                    if (roletype is CustomRoleTypes.Crewmate && role.crew is false) continue;
                    if (roletype is CustomRoleTypes.Neutral && role.neu is false) continue;
                    if (!Event.CheckRole(customrole)) continue;
                }
                // 繝懊ち繝ｳ逕滓・
                var ToggleButton = Object.Instantiate(mouseMoveToggle, Scrollbargameobject.GetComponentInParent<Scroller>().Inner.transform);
                ToggleButton.transform.localPosition = new Vector3(
                    numItems % 4 == 0 ? -1.9f :
                    (numItems % 4 == 1 ? -0.7f :
                    (numItems % 4 == 2 ? 0.5f : 1.7f)), 2.2f - (0.5f * (numItems / 4)),
                    -6f);
                ToggleButton.transform.localScale = new Vector3(0.5f, 1, 1);
                ToggleButton.name = $"{customrole}";
                ToggleButton.Text.text = UtilsRoleText.GetRoleColorAndtext(customrole);
                var passiveButton = ToggleButton.GetComponent<PassiveButton>();
                ToggleButton.gameObject.AddComponent<UIScrollbarHelper>();
                ToggleButton.GetComponentsInChildren<SpriteRenderer>().Do(sr => sr.sortingOrder = 25);
                ToggleButton.GetComponentsInChildren<TextMeshPro>().Do(tmp => tmp.sortingOrder = 25);
                passiveButton.OnClick = new();
                passiveButton.OnClick.AddListener(new System.Action(() =>
                {
                    if (NowOption is FilterOptionItem filterOptionItem)
                    {
                        filterOptionItem.SetRoleValue(customrole);
                        CallEsc();
                    }
                    {
                        var color = IsFilterOption ? Color.white : (Activeroles.Contains(customrole) ? Color.grey : Color.green);
                        ToggleButton.Background.color = color;
                        if (ToggleButton.Rollover != null)
                        {
                            ToggleButton.Rollover.ChangeOutColor(color);
                        }
                    }
                    if (NowOption is AssignOptionItem assignOptionItem)
                    {
                        if (Activeroles.Contains(customrole))
                        {
                            Activeroles.Remove(customrole);
                        }
                        else Activeroles.Add(customrole);
                    }
                }));
                {
                    var color = IsFilterOption ? Color.white : (Activeroles.Contains(customrole) ? Color.green : Color.grey);
                    ToggleButton.Background.color = color;
                    if (ToggleButton.Rollover != null)
                    {
                        ToggleButton.Rollover.ChangeOutColor(color);
                    }
                }
                buttons.Add(customrole, ToggleButton);
                numItems++;
            }
            return numItems;
        }
    }
    public static bool CallEsc(bool IsPrefix = false)
    {
        if (GameSettingMenuStartPatch.ModSettingsTab.isActiveAndEnabled)
        {
            GameObject.Find("Main Camera/PlayerOptionsMenu(Clone)/MainArea/ModSettingTab/Scroller")
                .GetComponentInParent<Scroller>().Inner.SetLocalY(lastscrollpos);
            lastscrollpos = 0f;
        }

        if (Scrollbargameobject?.gameObject is not null) Object.Destroy(Scrollbargameobject?.gameObject);
        if (CustomBackground?.gameObject is not null) Object.Destroy(CustomBackground.gameObject);

        if (NowOption is AssignOptionItem SetRoleValue)
        {
            SetRoleValue.SetRoleValue(Activeroles);
        }

        NowOption = null;
        CustomBackground = null;
        Scrollbargameobject = null;
        buttons = new();
        Activeroles = new();
        var old = IsShowFilter;
        if (IsPrefix is false) IsShowFilter = false;
        return old;
    }
    private static void DestroyButtons()
    {
        foreach (var button in buttons)
        {
            GameObject.Destroy(button.Value.gameObject);
        }
        buttons = new();
    }
    public static void CloseOptionMenu()
    {
        NowOption = null;
        CustomBackground = null;
        Scrollbargameobject = null;
        buttons = new();
        Activeroles = new();
    }
    public static void FixUpdate()
    {
        /*var numItems = 0;
        foreach (var buttongameobjectdata in buttons)
        {
            var buttongameobject = buttongameobjectdata.Value;
            if (buttongameobject is null) continue;
            bool IsActive = NowTab switch
            {
                TabGroup.MainSettings => true,
                TabGroup.ImpostorRoles => buttongameobjectdata.Key.IsImpostor(),
                TabGroup.MadmateRoles => buttongameobjectdata.Key.IsMadmate(),
                TabGroup.NeutralRoles => buttongameobjectdata.Key.IsNeutral(),
                TabGroup.CrewmateRoles => buttongameobjectdata.Key.IsCrewmate(),
                TabGroup.GhostRoles => buttongameobjectdata.Key.IsGhostRole(),
                TabGroup.Addons => buttongameobjectdata.Key.IsAddOn(),
                TabGroup.Combinations => buttongameobjectdata.Key.IsCombinationRole(),
                _ => false
            };
            if (IsActive)
            {
                buttongameobject.transform.localPosition = new Vector3(
                                numItems % 4 == 0 ? -1.9f :
                                (numItems % 4 == 1 ? -0.7f :
                                (numItems % 4 == 2 ? 0.5f : 1.7f)), 2.4f - (0.5f * (numItems / 4)),
                                -6f);
                numItems++;
            }
            if ((buttongameobject.transform.position.y - CloseButtonY) > -0.2f ||
            (buttongameobject.transform.position.y - CloseButtonY) < -4.2f)
            {
                IsActive = false;
            }
            if (!buttongameobject.gameObject.active && IsActive)
            {
                buttongameobject.gameObject.SetActive(true);
            }
            else if (buttongameobject.gameObject.active && !IsActive)
            {
                buttongameobject.gameObject.SetActive(false);
            }
        }
        if (Scrollbargameobject is null) return;
        var numItems = buttons.Where(x => x.Value.gameObject.activeSelf).Count();
        Scrollbargameobject.GetComponentInParent<Scroller>().ContentYBounds.min = - + numItems > 9 ? 20f * (numItems / 4 - 9) : 0;*/
    }
}