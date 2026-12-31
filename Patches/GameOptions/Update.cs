using System;
using System.Linq;
using HarmonyLib;
using TMPro;
using TownOfHost.Modules;
using TownOfHost.Roles.Core;
using UnityEngine;
using static TownOfHost.GameSettingMenuStartPatch;
using static TownOfHost.Translator;

namespace TownOfHost
{
    [HarmonyPatch(typeof(GameOptionsMenu), nameof(GameOptionsMenu.Update))]
    public class GameOptionsMenuUpdatePatch
    {
        private static float _timer = 1f;
        private static float _timer2 = float.MaxValue; // パフォーマンス向上のため

        // タブ名は固定なのでキャッシュしておく
        private static readonly TabGroup[] AllTabGroups = EnumHelper.GetAllValues<TabGroup>();
        private static readonly string[] AllTabStageNames = CreateTabStageNames();
        private static string[] CreateTabStageNames()
        {
            var names = new string[AllTabGroups.Length];
            for (int i = 0; i < AllTabGroups.Length; i++) names[i] = AllTabGroups[i] + "-Stg";
            return names;
        }

        private static GameOptionsMenu scrollerOwner;
        private static Scroller scrollerCache;
        private static Scroller GetScroller(GameOptionsMenu menu)
        {
            if (scrollerOwner != menu || scrollerCache == null)
            {
                scrollerOwner = menu;
                scrollerCache = menu.GetComponentInParent<Scroller>();
            }
            return scrollerCache;
        }

        // 見出しはタブだけで決まるのでキャッシュ
        private static CustomRoles roleTabTitleRole = CustomRoles.NotAssigned;
        private static string roleTabTitleCache;
        private static string GetRoleTabTitle()
        {
            var tab = NowRoleTab;
            if (roleTabTitleCache == null || roleTabTitleRole != tab)
            {
                roleTabTitleRole = tab;
                roleTabTitleCache = tab.IsBuffAddon() || tab.IsDebuffAddon() || tab.IsLovers() ||
                    tab is CustomRoles.Amanojaku or CustomRoles.Twins ? "<b>Assign Setting</b>" : "<b>Role Setting</b>";
                if (tab.IsCombinationRole()) roleTabTitleCache = $"<b>{tab} Setting</b>";
            }
            return roleTabTitleCache;
        }

        public static void Postfix(GameOptionsMenu __instance)
        {
            _timer += Time.deltaTime;
            _timer2 += Time.deltaTime;
            if (_timer < 0.1f) return;
            _timer = 0f;

            try
            {
                if (search)
                {
                    //<<<<<<< HEAD
                    //priset.transform.localPosition = new Vector3(-2f, 3.17f);
                    //search.transform.localPosition = new Vector3(-2f, 3.47f);
                    //>>>>>>> fork_origin/main
                    search.transform.localScale = new Vector3(0.4f, 0.4f, 0f);
                    aiSearch.transform.localScale = new Vector3(0.4f, 0.4f, 0f);

                    //activeonly.transform.localPosition = new Vector3(-2.05f, 3.3f);
                    activeonly.transform.localPosition = new Vector3(-5.12f, 3.85f);
                    //activeonly.transform.localScale = new Vector3(0.6f, 0.6f, 0f);
                    activeonly.transform.localScale = new Vector3(0.55f, 0.55f, 0f);

                    searchtext.enabled = !TextBoxTMPGiveFocusPatch.searchfoucus && search.textArea.text == "";
                    aiSearchtext.enabled = !TextBoxTMPGiveFocusPatch.aiSearchfoucus && aiSearch.textArea.text == "";

                    var active = ModSettingsButton?.selected ?? false;

                    searchtext.gameObject.SetActive(active);
                    search.gameObject.SetActive(active);
                    aiSearchtext.gameObject.SetActive(active);
                    aiSearch.gameObject.SetActive(active);
                    activeonly.gameObject.SetActive(active);

                    if (searchOptionId != null) SearchTextUpdate(search, searchOptionId.Count);
                    if (aiSearchOptionId != null) SearchTextUpdate(aiSearch, aiSearchOptionId.Count);
                    void SearchTextUpdate(FreeChatInputField search, int listCount)
                    {
                        var chatsendbutton = search.transform.FindChild("ChatSendButton").gameObject;
                        var text = chatsendbutton.transform.FindChild("Text").gameObject;
                        text.DestroyTranslator();
                        text.GetComponent<TextMeshPro>().text = listCount != 0 ? "Clear".GetString() : GetString(StringNames.Send);
                        chatsendbutton.GetComponent<PassiveButton>().enabled = true;
                    }

                    PresetEditMenu.Update();
                    SlotButton.Update(active);
                }
                if (timer > 0)
                {
                    timer -= Time.fixedDeltaTime;
                }
                else if (timer > -10)
                {
                    timer = -100;

                    UtilsF.RandomChangeMenuText();
                }

                var isOnline = AmongUsClient.Instance.NetworkMode == NetworkModes.OnlineGame;
                var localString = DestroyableSingleton<TranslationController>.Instance.GetString(StringNames.LocalButton);

                if (InfoTimer) InfoTimer.text = isOnline ? GameStartManagerPatch.GetTimerString() : localString;
                if (InfoCount) InfoCount.text = GameStartManager._instance.PlayerCounter.text;
                if (_timer2 > 60f && GameStartManagerPatch.GameStartManagerUpdatePatch.CurrentTimeText_StgMenu)
                {
                    GameStartManagerPatch.GameStartManagerUpdatePatch.CurrentTimeText_StgMenu.text = System.DateTime.Now.ToString("MM/dd HH:mm");
                    _timer2 = 0f;
                }
                // タイマー初期化
                if (_timer2 is float.MaxValue) _timer2 = System.DateTime.Now.Second;
            }
            catch (System.Exception ex)
            {
                Logger.Exception(ex, "GameOptionsUpdate");
            }

            if (__instance?.transform?.name == "GAME SETTINGS TAB") return;

            if (ShowFilter.IsShowFilter)
            {
                foreach (var buttongameobject in ShowFilter.buttons.Values)
                {
                    if (buttongameobject is null) continue;
                    bool IsActive = true;
                    if ((buttongameobject.transform.position.y - roletaby) > 2.15f ||
                    (buttongameobject.transform.position.y - roletaby) < -1.8f)
                    //if ((buttongameobject.transform.position.y - ShowFilter.CloseButtonY) > -0.2f ||
                    //(buttongameobject.transform.position.y - ShowFilter.CloseButtonY) < -4.2f)
                    {
                        IsActive = false;
                    }
                    if (!buttongameobject.gameObject.active && IsActive)
                    {
                        buttongameobject.gameObject.SetActive(true);
                    }
                    else
                        if (buttongameobject.gameObject.active && !IsActive)
                        {
                            buttongameobject.gameObject.SetActive(false);
                        }
                }
                ShowFilter.FixUpdate();
            }

            if (NowRoleTab is not CustomRoles.NotAssigned)
            {
                float numItems = __instance.Children.Count;
                var offset = 2.7f;
                var y = 0.713f;
                // RoleOptionは毎回探さない
                OptionItem roleOptionHeaderItem = null;
                foreach (var option in OptionItem.AllOptions)
                {
                    if (option.CustomRole != NowRoleTab && option.ParentRole != NowRoleTab) continue;
                    if (option?.OptionBehaviour == null || option.OptionBehaviour.gameObject == null)
                    {
                        if (option?.OptionHedder is not null)
                        {
                            SetHedder(option);
                        }
                        continue;
                    }
                    var p = option;
                    var parentrole = option.ParentRole;
                    while (p.Parent != null)
                    {
                        p = p.Parent;
                    }
                    if (option.ParentRole == NowRoleTab)
                    {
                        if (!crOptions[NowRoleTab].Contains(p.OptionBehaviour))
                        {
                            p.OptionBehaviour.transform.parent = crlist[option.ParentRole].transform;
                            crOptions[NowRoleTab].Add(p.OptionBehaviour);
                            scOptions[p.Tab].Remove(p.OptionBehaviour);
                        }
                    }
                    if (!crOptions[NowRoleTab].Contains(option.OptionBehaviour) && option.Name == "Maximum")
                    {
                        option.OptionBehaviour.transform.parent = crlist[parentrole].transform;
                        crOptions[NowRoleTab].Add(option.OptionBehaviour);
                        scOptions[option.Tab].Remove(option.OptionBehaviour);
                    }

                    var enabled = true;
                    var parent = option.Parent;
                    var opt = option.OptionBehaviour.LabelBackground;
                    var isroleoption = option.CustomRole is not CustomRoles.NotAssigned;
                    /*if (isroleoption && rolebutton.TryGetValue(option.CustomRole, out var button))
                    {
                        button.gameObject.SetActive(false);
                    }*/
                    if (roleInfobutton.TryGetValue(option.CustomRole, out var infobutton))
                    {
                        if (!infobutton.isActiveAndEnabled)
                        {
                            infobutton.gameObject.SetActive(true);
                        }
                    }
                    if (roleInfoHelpbutton.TryGetValue(option.Id, out var helpbutton))
                    {
                        if (!helpbutton.isActiveAndEnabled)
                        {
                            helpbutton.gameObject.SetActive(true);
                        }
                    }
                    enabled = AmongUsClient.Instance.AmHost && !option.IsHiddenOn(Options.CurrentGameMode);
                    Color color = new Color32(200, 200, 200, 255);
                    Vector2 size = new(5.0f, 0.68f);

                    if (option.Tab is TabGroup.MainSettings or TabGroup.Combinations && (option.NameColor != Color.white || option.NameColorCode != "#ffffff"))
                    {
                        color = option.NameColor == Color.white ? StringHelper.CodeColor(option.NameColorCode) : option.NameColor;

                        color = color.ShadeColor(-6);
                    }
                    if (isroleoption)
                    {
                        color = option.NameColor.ShadeColor(-5);
                    }

                    Transform titleText = option.TitleTextTransform;
                    RectTransform titleTextRect = option.TitleTextRectTransform;

                    var i = 0;
                    while (parent != null && enabled)
                    {
                        i++;
                        enabled = parent.CustomRole is not CustomRoles.NotAssigned || parent.GetBool() || (parent.CustomRole.IsAddOn() && option.Name is not "%roleTypes%Maximum" and not "Maximum" and not "FixedRole");
                        parent = parent.Parent;
                    }
                    if (i > 0 && option.Name != "Maximum")
                    {
                        i--;
                        if (option.NameColor == Color.white || option.NameColorCode == "#ffffff")
                        {
                            color = UtilsRoleText.GetRoleColor(NowRoleTab, true).ShadeColor(2f).ShadeColor(-0.25f);
                        }
                    }
                    switch (i)
                    {
                        case 0:
                            break;
                        case 1:
                            color = new Color32(40, 50, 80, 255);
                            size = new(4.6f, 0.68f);
                            titleText.transform.localPosition = new Vector3(-1.8566f, 0f);
                            titleTextRect.sizeDelta = new Vector2(6.4f, 0.6f);
                            break;
                        case 2:
                            color = new Color32(20, 60, 40, 255);
                            size = new(4.4f, 0.68f);
                            titleText.transform.localPosition = new Vector3(-1.7566f, 0f);
                            titleTextRect.sizeDelta = new Vector2(6.35f, 0.6f);
                            break;
                        case 3:
                            color = new Color32(60, 20, 40, 255);
                            size = new(4.2f, 0.68f);
                            titleText.transform.localPosition = new Vector3(-1.6566f, 0f);
                            titleTextRect.sizeDelta = new Vector2(6.3f, 0.6f);
                            break;
                        case 4:
                            color = new Color32(60, 40, 10, 255);
                            size = new(4.0f, 0.68f);
                            titleText.transform.localPosition = new Vector3(-1.6566f, 0f);
                            titleTextRect.sizeDelta = new Vector2(6.25f, 0.6f);
                            break;
                    }

                    option.OptionBehaviour.gameObject.SetActive(enabled);
                    if (enabled)
                    {
                        opt.color = color;
                        opt.size = size;

                        offset -= option.IsHeader ? 0.68f : 0.45f;
                        option.OptionBehaviour.transform.localPosition = new Vector3(
                            option.OptionBehaviour.transform.localPosition.x,//0.952f,
                            offset - 1.5f,//y,
                            option.OptionBehaviour.transform.localPosition.z);//-120f);
                        y -= option.IsHeader ? 0.68f : 0.45f;

                        if (option.IsHeader)
                        {
                            numItems += 0.5f;
                        }
                    }
                    if (option.Name == "Maximum")
                    {
                        numItems += 0.5f;
                        offset -= 0.23f;
                        y -= 0.23f;
                        var optionrp = roleOptionHeaderItem ??= OptionItem.AllOptions.FirstOrDefault(op => op.Name == "RoleOption");
                        if (optionrp?.OptionHedder is not null)
                        {
                            optionrp.OptionHedder.transform.parent = option.OptionBehaviour.transform.parent;
                            SetHedder(optionrp);
                        }
                    }
                    else
                    {
                        numItems--;
                    }
                }
                void SetHedder(OptionItem option)
                {
                    var hi = 0;
                    var henabled = AmongUsClient.Instance.AmHost && !option.IsHiddenOn(Options.CurrentGameMode);
                    var heparent = option.Parent;
                    while (heparent != null && henabled)
                    {
                        hi++;
                        henabled = option.Name == "RoleOption" || heparent.CustomRole is not CustomRoles.NotAssigned || heparent.GetBool() || (heparent.CustomRole.IsAddOn() && option.Name is not "%roleTypes%Maximum" and not "Maximum" and not "FixedRole");
                        heparent = heparent.Parent;
                    }
                    var chm = option.OptionHedderMasked;
                    var roleColor = UtilsRoleText.GetRoleColor(NowRoleTab);
                    if (chm != null && chm.Background.color != roleColor) chm.Background.color = roleColor;
                    if (option.Name == "RoleOption")
                    {
                        // 変わっていなければ触らない
                        var roleTabTitle = GetRoleTabTitle();
                        if (chm != null && chm.Title.text != roleTabTitle) chm.Title.text = roleTabTitle;
                        if (henabled) offset -= -0.23f;
                    }
                    if (option.OptionHedder.gameObject.active != henabled) option.OptionHedder.gameObject.SetActive(henabled);
                    if (henabled)
                    {
                        offset -= option.IsHeader ? 0.68f : 0.45f;
                        option.OptionHedder.transform.localPosition = new Vector3(
                            option.OptionHedder.transform.localPosition.x,//0.952f,
                            offset - 1.5f,//y,
                            option.OptionHedder.transform.localPosition.z);//-120f);
                        y -= option.IsHeader ? 0.68f : 0.45f;
                        offset -= 0.23f;

                        if (option.IsHeader)
                        {
                            numItems += 0.5f;
                        }
                    }
                    else
                    {
                        numItems--;
                    }
                }
                var scroller = GetScroller(__instance);
                if (scroller != null) scroller.ContentYBounds.max = -offset + 0.75f;
                return;
            }

            {
                var errorNumber = 0;
                try
                {
                    #region  Tab
                    var instanceGameObjectName = __instance.gameObject.name;
                    for (int tabIndex = 0; tabIndex < AllTabGroups.Length; tabIndex++)
                    {
                        var tab = AllTabGroups[tabIndex];
                        if (instanceGameObjectName != AllTabStageNames[tabIndex]) continue;

                        float numItems = __instance.Children.Count;
                        var offset = 2.7f;
                        var y = 0.713f;

                        errorNumber = 1;

                        foreach (var option in OptionItem.AllOptions)
                        {
                            if (tab != option.Tab) continue;
                            if (!optionGenerated?.ContainsKey(option.Id) ?? false) continue;
                            var isroleoption = option.CustomRole is not CustomRoles.NotAssigned;
                            if (option?.OptionBehaviour == null || option.OptionBehaviour.gameObject == null)
                            {
                                if (!isroleoption && option.ParentRole is not CustomRoles.NotAssigned && option.Name is not "Maximum")
                                {
                                    option.OptionBehaviour?.gameObject?.SetActive(false);
                                    continue;
                                }
                                if (option?.OptionHedder is not null)
                                {
                                    if ((TabGroup)tab != option.Tab) continue;
                                    {
                                        errorNumber = 2;
                                        if (option?.OptionHedder is not null)
                                        {
                                            errorNumber = 3;
                                            var hi = 0;
                                            var henabled = AmongUsClient.Instance.AmHost && !option.IsHiddenOn(Options.CurrentGameMode);
                                            var heparent = option.Parent;
                                            while (option.Parent != null && henabled)
                                            {
                                                hi++;
                                                henabled = heparent?.GetBool() ?? false;
                                                heparent = heparent?.Parent;
                                            }
                                            errorNumber = 301;
                                            option.OptionHedder.gameObject.SetActive(henabled);
                                            if (henabled)
                                            {
                                                errorNumber = 302;
                                                offset -= option.IsHeader ? 0.68f : 0.45f;
                                                option.OptionHedder.transform.localPosition = new Vector3(
                                                    option.OptionHedder.transform.localPosition.x,//0.952f,
                                                    offset - 1.5f,//y,
                                                    option.OptionHedder.transform.localPosition.z);//-120f);
                                                y -= option.IsHeader ? 0.68f : 0.45f;
                                                errorNumber = 4;
                                                if (option.IsHeader)
                                                {
                                                    numItems += 0.5f;
                                                }
                                            }
                                            else
                                            {
                                                numItems--;
                                            }
                                        }
                                        continue;
                                    }
                                }
                                continue;
                            }
                            else
                            {
                                var enabled = true;
                                var parent = option.Parent;
                                errorNumber = 403;
                                enabled = AmongUsClient.Instance.AmHost && !option.IsHiddenOn(Options.CurrentGameMode);

                                errorNumber = 5;
                                if (option.CustomRole is not CustomRoles.NotAssigned)
                                {
                                    errorNumber = 6;
                                    var p = option;
                                    while (p.Parent != null)
                                    {
                                        p = p.Parent;
                                    }
                                    if (!(scOptions?.TryGetValue(option?.Tab ?? default, out var sclist) == true && sclist?.Contains(p?.OptionBehaviour) == true)
                                        && p != null
                                        && p.OptionBehaviour != null
                                        && p.OptionBehaviour.transform != null
                                        && list != null
                                        && option != null)
                                    {
                                        p.OptionBehaviour.transform.parent = list[option.Tab]?.transform;
                                        scOptions[option.Tab]?.Add(p.OptionBehaviour);
                                        crOptions[option.CustomRole]?.Remove(p.OptionBehaviour);
                                    }
                                }
                                else
                                {
                                    errorNumber = 7;
                                    if (scOptions != null && (!scOptions[option.Tab]?.Contains(option?.OptionBehaviour) ?? false) && option?.Name == "Maximum")
                                    {
                                        option.OptionBehaviour.transform.parent = list[option.Tab].transform;
                                        scOptions[option.Tab].Add(option.OptionBehaviour);
                                        crOptions[option.ParentRole].Remove(option.OptionBehaviour);
                                    }
                                }
                                if (!isroleoption && option.ParentRole is not CustomRoles.NotAssigned && option.Name is not "Maximum")
                                {
                                    errorNumber = 8;
                                    option.OptionBehaviour?.gameObject?.SetActive(false);
                                    continue;
                                }
                                errorNumber = 9;
                                //起動時以外で表示/非表示を切り替える際に使う
                                if (enabled)
                                {
                                    errorNumber = 10;
                                    if (searchOptionId.Count <= 0 && aiSearchOptionId.Count <= 0)
                                    {
                                        if (ActiveOnlyMode)
                                        {
                                            errorNumber = 11;
                                            if (isroleoption)
                                            {
                                                enabled = option.GetBool();
                                            }
                                            var vOption = OptionShower.Checkenabled(option);
                                            if (vOption is not true)
                                            {
                                                enabled = vOption is not null && option.GetBool();
                                            }
                                            if (option.Parent is not null)
                                            {
                                                var vParent = OptionShower.Checkenabled(option.Parent);
                                                if (vParent is not true)
                                                {
                                                    enabled = vParent is not null && option.Parent.GetBool();
                                                }
                                            }
                                        }
                                        errorNumber = 12;
                                        if (isroleoption && option.CustomRole.IsMainRole() && option.CustomRole.GetRoleInfo() != null)
                                        {
                                            if (tabActive?.TryGetValue((option.CustomRole.GetRoleInfo().CustomRoleType, option.CustomRole.GetRoleInfo().OptionSort.TabNumber), out bool _enabled) ?? false)
                                            {
                                                enabled &= _enabled;
                                                if (Options.CustomRoleCounts != null && Options.CustomRoleCounts?.TryGetValue(option.CustomRole, out var count) == true
                                                    && count != null && count.OptionBehaviour != null && !count.OptionBehaviour.IsDestroyedOrNull())
                                                {
                                                    count.OptionBehaviour.gameObject.SetActive(enabled);
                                                }
                                            }
                                        }
                                    }
                                    else
                                    {
                                        enabled = option.Parent != null || searchOptionId.Contains(option.Id) || aiSearchOptionId.Contains(option.Id);
                                        if (ActiveOnlyMode)
                                        {
                                            if (isroleoption)
                                            {
                                                enabled = option.GetBool();
                                            }
                                            var vOption = OptionShower.Checkenabled(option);
                                            if (vOption is not true)
                                            {
                                                enabled = vOption is not null && option.GetBool();
                                            }
                                            if (option.Parent is not null)
                                            {
                                                var vParent = OptionShower.Checkenabled(option.Parent);
                                                if (vParent is not true)
                                                {
                                                    enabled = vParent is not null && option.Parent.GetBool();
                                                }
                                            }
                                        }
                                    }
                                    errorNumber = 13;
                                    if (!Event.CheckRole(option.CustomRole))
                                    {
                                        enabled = false;
                                    }
                                    errorNumber = 14;
                                }
                                var opt = option.OptionBehaviour.LabelBackground;
                                if (isroleoption && rolebutton.TryGetValue(option.CustomRole, out var button))
                                {
                                    errorNumber = 13;
                                    // Headerクリックして表示非表示できるようにするとLabelBackgroundのpositionがズレちゃうから、
                                    // ここ消して、別の方法でボタン隠すしかないかも。
                                    //button.gameObject.SetActive(!(2f < (opt.transform.position.y - roletaby) ||
                                    //(opt.transform.position.y - roletaby) <= -2));

                                    button.gameObject.SetActive(!(2f < (opt.transform.position.y - roletaby) || (opt.transform.position.y - roletaby) <= -2));
                                    if (roleInfobutton.TryGetValue(option.CustomRole, out var infobutton))
                                    {
                                        if (!infobutton.isActiveAndEnabled) infobutton.gameObject.SetActive(true);
                                    }
                                }
                                errorNumber = 14;
                                Color color = new Color32(200, 200, 200, 255);
                                Vector2 size = new(5.0f, 0.68f);

                                if (option.Tab is TabGroup.MainSettings or TabGroup.Combinations && (option.NameColor != Color.white || option.NameColorCode != "#ffffff"))
                                {
                                    color = option.NameColor == Color.white ? StringHelper.CodeColor(option.NameColorCode) : option.NameColor;

                                    color = color.ShadeColor(-6);
                                }
                                if (isroleoption)
                                {
                                    color = option.NameColor.ShadeColor(-5);
                                }
                                errorNumber = 15;
                                Transform titleText = option.TitleTextTransform;
                                RectTransform titleTextRect = option.TitleTextRectTransform;

                                var i = 0;
                                while (parent != null && enabled)
                                {
                                    i++;
                                    enabled = parent.GetBool();
                                    parent = parent.Parent;
                                }
                                errorNumber = 16;
                                switch (i)
                                {
                                    case 0:
                                        break;
                                    case 1:
                                        color = new Color32(40, 50, 80, 255);
                                        size = new(4.6f, 0.68f);
                                        titleText.transform.localPosition = new Vector3(-1.8566f, 0f);
                                        titleTextRect.sizeDelta = new Vector2(6.4f, 0.6f);
                                        break;
                                    case 2:
                                        color = new Color32(20, 60, 40, 255);
                                        size = new(4.4f, 0.68f);
                                        titleText.transform.localPosition = new Vector3(-1.7566f, 0f);
                                        titleTextRect.sizeDelta = new Vector2(6.35f, 0.6f);
                                        break;
                                    case 3:
                                        color = new Color32(60, 20, 40, 255);
                                        size = new(4.2f, 0.68f);
                                        titleText.transform.localPosition = new Vector3(-1.6566f, 0f);
                                        titleTextRect.sizeDelta = new Vector2(6.3f, 0.6f);
                                        break;
                                    case 4:
                                        color = new Color32(60, 40, 10, 255);
                                        size = new(4.0f, 0.68f);
                                        titleText.transform.localPosition = new Vector3(-1.6566f, 0f);
                                        titleTextRect.sizeDelta = new Vector2(6.25f, 0.6f);
                                        break;
                                }
                                errorNumber = 17;
                                if (option.Name == "Maximum" && enabled)
                                {
                                    // 無理やり
                                    if (option.ParentRole is not (CustomRoles.NotAssigned or CustomRoles.HASFox or CustomRoles.HASTroll)
                                        && option.ParentRole.IsMainRole()
                                        && tabActive.TryGetValue((option.ParentRole.GetRoleInfo().CustomRoleType, option.ParentRole.GetRoleInfo().OptionSort.TabNumber), out bool _menabled))
                                    {
                                        enabled = _menabled;
                                    }
                                }

                                option.OptionBehaviour.gameObject.SetActive(enabled);
                                if (enabled)
                                {
                                    opt.color = color;
                                    opt.size = size;
                                    offset -= option.IsHeader ? 0.68f : 0.45f;
                                    option.OptionBehaviour.transform.localPosition = new Vector3(
                                        option.OptionBehaviour.transform.localPosition.x,//0.952f,
                                        offset - 1.5f,//y,
                                        option.OptionBehaviour.transform.localPosition.z);//-120f);
                                    y -= option.IsHeader ? 0.68f : 0.45f;

                                    if (option.IsHeader)
                                    {
                                        numItems += 0.5f;
                                    }
                                }
                                else
                                {
                                    numItems--;
                                }
                            }
                        }

                        errorNumber = 18;
                        var scroller = GetScroller(__instance);
                        if (scroller != null) scroller.ContentYBounds.max = -offset + 0.75f;
                    }
                    #endregion
                }
                catch (Exception ex)
                {
                    Logger.Exception(ex, "GameOptionsMenuUpdatePatch_Postfix_Tab");
                    Logger.Msg($"ErrorNumber: {errorNumber}", "GameOptionsMenuUpdatePatch_Postfix_Tab");
                }
            }
        }
    }
    [HarmonyPatch(typeof(GameOptionButton), nameof(GameOptionButton.SetInteractable))]
    class GameOptionButtonSetInteractablePatch
    {
        public static bool Prefix(GameOptionButton __instance)
        {
            __instance.isInteractable = true;
            return false;
        }
    }
    [HarmonyPatch(typeof(GameSettingMenu), nameof(GameSettingMenu.Update))]
    class GameSettingMenuUpdataPatch
    {
        public static void Postfix(GameSettingMenu __instance)
        {
            if (ModSettingsButton?.selected ?? false) __instance.MenuDescriptionText.text = GameSettingMenuChangeTabPatch.meg;
            var settingsButton = __instance.GameSettingsTab?.gameObject;
            var allButton = ModSettingsTab?.AllButton?.gameObject;
            if (settingsButton?.active == true && (ModSettingsButton?.selected ?? false) && __instance?.GameSettingsTab is not null)
            {
                __instance.GameSettingsTab?.gameObject?.SetActive(false);
            }
            if (allButton?.active == true)
                allButton?.SetActive(false);
        }
    }
    [HarmonyPatch(typeof(FreeChatInputField), nameof(FreeChatInputField.UpdateCharCount))]
    class BlockUpdateCharCount
    {
        public static bool Prefix(FreeChatInputField __instance)
        {
            if (__instance.transform.name is "SearchSet" or "AISearchSet" or "ChatField")
            {
                __instance.textArea.characterLimit = 20;
                __instance.charCountText.text = $"{__instance.textArea.text.Length}/20";
                return false;
            }
            return true;
        }
    }
    [HarmonyPatch(typeof(TextBoxTMP), nameof(TextBoxTMP.GiveFocus))]
    public static class TextBoxTMPGiveFocusPatch
    {
        public static bool searchfoucus = false;
        public static bool aiSearchfoucus = false;
        public static bool presetfoucus = false;
        public static void Postfix(TextBoxTMP __instance)
        {
            if (__instance.transform.parent.gameObject.name is "SearchSet")
            {
                searchfoucus = true;
            }
            else if (__instance.transform.parent.gameObject.name is "AISearchSet")
            {
                aiSearchfoucus = true;
            }
            else if (__instance.transform.parent.gameObject.name is "PresetSet")
            {
                presetfoucus = true;
            }
        }
    }
    [HarmonyPatch(typeof(TextBoxTMP), nameof(TextBoxTMP.LoseFocus))]
    public static class TextBoxTMPLoseFocusPatch
    {
        public static void Postfix(TextBoxTMP __instance)
        {
            if (__instance.transform.parent.gameObject.name is "SearchSet")
            {
                TextBoxTMPGiveFocusPatch.searchfoucus = false;
            }
            else if (__instance.transform.parent.gameObject.name is "AISearchSet")
            {
                TextBoxTMPGiveFocusPatch.aiSearchfoucus = false;
            }
            else if (__instance.transform.parent.gameObject.name is "PresetSet")
            {
                TextBoxTMPGiveFocusPatch.presetfoucus = false;
            }
        }
    }
}