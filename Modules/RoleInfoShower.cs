using System.Collections.Generic;
using System.Linq;
using System.Text;
using HarmonyLib;
using Rewired.Utils;
using TMPro;
using TownOfHost.Roles.Core;
using TownOfHost.Templates;
using UnityEngine;
using static TownOfHost.Translator;

namespace TownOfHost;

class RoleInfoShower
{
    public static bool IsShowInfo = false;
    public static bool IsShowRoleInfo = false;
    public static SpriteRenderer RoleSprite { get; private set; }
    public static SpriteRenderer CustomBackground { get; private set; }//背景
    public static SpriteRenderer Fill { get; private set; }
    public static GameObject Scrollbargameobject;
    public static ToggleButtonBehaviour RightButton;
    public static ToggleButtonBehaviour LeftButton;
    public static TextMeshPro PagesText;
    public static TextMeshPro RoleInfo;
    public static float CloseButtonY;
    public static TabGroup? NowTab;
    public static PassiveButton AchievementPassiveButton;
    public static string AchievementText;
    public static Dictionary<CustomRoles, GameObject> buttons = new();
    static bool IsNull = false;

    // LINQのCountだと毎回デリゲートを確保するので
    static int CountLines(string text)
    {
        var count = 0;
        for (int i = 0; i < text.Length; i++) if (text[i] == '\n') count++;
        return count;
    }

    public static void CreateMenu(MainMenuManager mainmenu)
    {
        if (CustomBackground == null)
        {
            buttons = new();
            IsShowInfo = true;
            IsShowRoleInfo = false;
            OptionsMenuBehaviour menuBehaviour = OptionsMenuBehaviourStartPatch.Instance;
            if (menuBehaviour == null)
            {
                InitializeAndCreateMenu();
                return;
            }
            bool IsError = false;
            try
            {
                if (menuBehaviour.IsOpen) menuBehaviour.Close();
            }
            catch
            {
                InitializeAndCreateMenu();
                IsError = true;
                return;
            }

            void InitializeAndCreateMenu()
            {
                // だいぶ長いけどこうしないと非アクティブ取れないので
                Object.FindObjectsByType<OptionsMenuBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault()
                    ?.Start();
                if (IsNull) return;
                IsNull = true;

                _ = new LateTask(() =>
                {
                    CreateMenu(mainmenu);
                    IsNull = false;
                }, 0.05f, "");
            }

            if (IsError is false)
            {
                try
                {
                    var mouseMoveToggle = menuBehaviour.DisableMouseMovement;

                    NowTab = TabGroup.MainSettings;
                    List<PassiveButton> tabbuttons = new();
                    if (CustomBackground == null)
                    {
                        CustomBackground = Object.Instantiate(menuBehaviour.Background, mainmenu.transform);
                        CustomBackground.name = "RoleInfoShowerBackground";
                        CustomBackground.GetComponent<SpriteRenderer>().size = new(7f, 5f);
                        CustomBackground.transform.localPosition = new Vector3(0, 0, -500);
                        CustomBackground.gameObject.SetActive(false);
                        CustomBackground.GetComponent<SpriteRenderer>().sortingOrder = 0;
                        Fill = Object.Instantiate(menuBehaviour.Background, mainmenu.transform);
                        Fill.name = "RoleInfoShowerBackground_Fill";
                        Fill.GetComponent<SpriteRenderer>().size = new(30f, 30f);
                        Fill.GetComponent<SpriteRenderer>().color = new(Fill.GetComponent<SpriteRenderer>().color.r, Fill.GetComponent<SpriteRenderer>().color.g, Fill.GetComponent<SpriteRenderer>().color.b, 0.7f);
                        Fill.transform.localPosition = new Vector3(0, 0, -490);
                        Fill.transform.parent = CustomBackground.transform;
                        Fill.gameObject.SetActive(true);
                        Fill.GetComponent<SpriteRenderer>().sortingOrder = 0;
                        RoleSprite = Object.Instantiate(menuBehaviour.Background, CustomBackground.transform);
                        RoleSprite.name = "RoleSprite";
                        RoleSprite.transform.localPosition = new(-3.3582f, -2.3309f, -1f);
                        RoleSprite.transform.localScale = new(0.7f, 0.7f, 1f);
                        RoleSprite.color = new(RoleSprite.color.r, RoleSprite.color.g, RoleSprite.color.b, 0.3f);
                        RoleSprite.gameObject.SetActive(false);
                        RoleSprite.GetComponent<SpriteRenderer>().sortingOrder = 0;

                        var achievementtext = TMPTemplate.Create("achievement"
                        , "", Color.white, 2, TextAlignmentOptions.TopLeft, true, CustomBackground.transform);
                        achievementtext.transform.localPosition = new(-0.05f, 2.23f, -50);
                        achievementtext.transform.localScale = new(0.85f, 0.85f, 1);
                        (int comp, int all) nomal = (0, 0);
                        (int comp, int all) Rare = (0, 0);
                        (int comp, int all) SRare = (0, 0);
                        (int comp, int all) URare = (0, 0);
                        (int comp, int all) All = (0, 0);
                        foreach (var achi in Achievement.AllAchievements.Values)
                        {
                            switch (achi.Difficulty)
                            {
                                case 0:
                                    nomal.comp += achi.IsCompleted ? 1 : 0;
                                    nomal.all++;
                                    break;
                                case 1:
                                    Rare.comp += achi.IsCompleted ? 1 : 0;
                                    Rare.all++;
                                    break;
                                case 2:
                                    SRare.comp += achi.IsCompleted ? 1 : 0;
                                    SRare.all++;
                                    break;
                                case 3:
                                    URare.comp += achi.IsCompleted ? 1 : 0;
                                    URare.all++;
                                    break;
                            }
                            All.all++;
                            All.comp += achi.IsCompleted ? 1 : 0;
                        }
                        achievementtext.text = $"{GetString("Achievement")}:<#674020>◎</color>{nomal.comp}/{nomal.all} <#aacbf7>◆</color>{Rare.comp}/{Rare.all} "
                        + $"<#ffea4e>★</color>{SRare.comp}/{SRare.all}  <#17f7aa>ф</color>{URare.comp}/{URare.all}  All:{All.comp}/{All.all}";

                        var pilldown = Object.Instantiate(mouseMoveToggle, CustomBackground.transform);
                        pilldown.transform.localPosition = new(2.54f, 2.17f, -100f);
                        pilldown.transform.localScale = new(0.7f, 0.7f, 1f);
                        pilldown.name = "pulldown";
                        pilldown.Text.text = "All Roles";
                        pilldown.Background.color = Palette.DisabledGrey;
                        var pilldownButton = pilldown.GetComponent<PassiveButton>();
                        pilldownButton.OnClick = new();
                        pilldownButton.OnClick.AddListener(new System.Action(() =>
                        {
                            if (tabbuttons.All(button => button.gameObject.active))
                            {
                                tabbuttons.Do(button => button.gameObject.SetActive(false));
                                return;
                            }
                            tabbuttons.Do(button => button.gameObject.SetActive(true));
                        }));

                        var closeButton = Object.Instantiate(mouseMoveToggle, CustomBackground.transform);
                        closeButton.transform.localPosition = new(-2.54f, 2.17f, -100f);
                        closeButton.transform.localScale = new(0.7f, 0.7f, 1f);
                        closeButton.name = "Close";
                        closeButton.Text.text = GetString("Close");
                        closeButton.Background.color = Palette.DisabledGrey;
                        var closePassiveButton = closeButton.GetComponent<PassiveButton>();
                        closePassiveButton.OnClick = new();
                        closePassiveButton.OnClick.AddListener(new System.Action(() =>
                        {
                            if (IsShowRoleInfo)
                            {
                                pilldown.gameObject.SetActive(true);
                                achievementtext.gameObject.SetActive(true);
                                try
                                {
                                    if (AchievementPassiveButton is not null)
                                    {
                                        GameObject.Destroy(AchievementPassiveButton.gameObject);
                                    }
                                }
                                catch (System.Exception ex)
                                {
                                    Logger.Exception(ex, "AchievementSaver_Load");
                                }
                            }
                            CallEsc();
                        }));

                        var alltab = EnumHelper.GetAllValues<TabGroup>().Where(tab => tab is not TabGroup.Lovers and not TabGroup.SlotOptions);
                        var loop = 0;
                        foreach (var tab in alltab)
                        {
                            var tabbutton = Object.Instantiate(mouseMoveToggle, CustomBackground.transform);
                            tabbutton.transform.localPosition = new(2.54f, 2.5689f + ((loop + 1) * -0.4f), -200f);
                            tabbutton.transform.localScale = new(0.7f, 0.7f, 1f);
                            tabbutton.name = $"{tab}";
                            tabbutton.Text.text = tab is TabGroup.MainSettings ? "All Roles" : GetString($"TabGroup.{tab}");
                            tabbutton.Background.color = Palette.DisabledGrey;
                            var tabbuttonPassiveButton = tabbutton.GetComponent<PassiveButton>();
                            OverrideOverOutAction(tabbuttonPassiveButton);
                            tabbuttonPassiveButton.OnClick = new();
                            tabbuttonPassiveButton.OnClick.AddListener(new System.Action(() =>
                            {
                                pilldown.Text.text = (tab is TabGroup.MainSettings ? "All Roles" : GetString($"TabGroup.{tab}"));
                                NowTab = tab;
                                tabbuttons.Do(button => button.gameObject.SetActive(false));
                            }));
                            tabbutton.gameObject.SetActive(false);
                            tabbuttons.Add(tabbuttonPassiveButton);

                            loop++;
                        }
                        //その他
                        {
                            var tabbutton = Object.Instantiate(mouseMoveToggle, CustomBackground.transform);
                            tabbutton.transform.localPosition = new(2.54f, 2.5689f + (((int)alltab.Count() + 1) * -0.4f), -200f);
                            tabbutton.transform.localScale = new(0.7f, 0.7f, 1f);
                            tabbutton.name = $"OtherAchievement";
                            tabbutton.Text.text = "<b><#e7959a>Achievement</b>";
                            tabbutton.Background.color = Palette.DisabledGrey;
                            var tabbuttonPassiveButton = tabbutton.GetComponent<PassiveButton>();
                            OverrideOverOutAction(tabbuttonPassiveButton);
                            tabbuttonPassiveButton.OnClick = new();
                            tabbuttonPassiveButton.OnClick.AddListener(new System.Action(() =>
                            {
                                pilldown.Text.text = "<#e7959a><b>Achievement";
                                NowTab = null;
                                tabbuttons.Do(button => button.gameObject.SetActive(false));
                            }));
                            tabbutton.gameObject.SetActive(false);
                            tabbuttons.Add(tabbuttonPassiveButton);
                        }
                        void OverrideOverOutAction(PassiveButton btn)
                        {
                            GameObject.Destroy(btn.transform.FindChild("ButtonHighlight").gameObject);
                            btn.OnMouseOver = new();
                            btn.OnMouseOver.AddListener((System.Action)(() =>
                            {
                                btn.GetComponent<ToggleButtonBehaviour>().Background.color = Palette.AcceptedGreen;
                            }));
                            btn.OnMouseOut = new();
                            btn.OnMouseOut.AddListener((System.Action)(() =>
                            {
                                btn.GetComponent<ToggleButtonBehaviour>().Background.color = Palette.DisabledGrey;
                            }));
                            btn.GetComponent<BoxCollider2D>().size = new(2.2f, 0.39f);
                        }
                        {
                            var tabbuttonsbackground = Object.Instantiate(mouseMoveToggle, CustomBackground.transform);
                            tabbuttonsbackground.transform.localPosition = new(2.53f, 0.565f, -199f);
                            tabbuttonsbackground.transform.localScale = new(0.8f, 0.8f, 1f);
                            tabbuttonsbackground.name = "TabButtonsBackground";
                            tabbuttonsbackground.Text.text = "";
                            tabbuttonsbackground.Background.color = Palette.DisabledGrey;
                            tabbuttonsbackground.Background.size = tabbuttonsbackground.GetComponent<BoxCollider2D>().size = new(2.2f, 4.6f);
                            var tabbuttonsbackgroundPassiveButton = tabbuttonsbackground.GetComponent<PassiveButton>();
                            tabbuttonsbackgroundPassiveButton.OnMouseOut = tabbuttonsbackgroundPassiveButton.OnMouseOver = tabbuttonsbackgroundPassiveButton.OnClick = new();
                            tabbuttonsbackgroundPassiveButton.HoverSound = null;
                            tabbuttonsbackgroundPassiveButton.ClickSound = null;
                            tabbuttonsbackground.gameObject.SetActive(false);
                            tabbuttons.Add(tabbuttonsbackgroundPassiveButton);

                            var tabbuttons_closeBg = Object.Instantiate(mouseMoveToggle, CustomBackground.transform);
                            tabbuttons_closeBg.transform.localPosition = new(2.4f, 0.125f, -195f);
                            tabbuttons_closeBg.transform.localScale = new(0.8f, 0.8f, 1f);
                            tabbuttons_closeBg.name = "TabButtons_CloseBackground";
                            tabbuttons_closeBg.Text.text = "";
                            tabbuttons_closeBg.Background.size = new(100f, 100f);
                            tabbuttons_closeBg.Background.color = new(0f, 0f, 0f, 0.5f);
                            tabbuttons_closeBg.GetComponent<BoxCollider2D>().size = new(100f, 100f);
                            var tabbuttons_closeBgPassiveButton = tabbuttons_closeBg.GetComponent<PassiveButton>();
                            tabbuttons_closeBgPassiveButton.OnMouseOut = tabbuttons_closeBgPassiveButton.OnMouseOver = tabbuttonsbackgroundPassiveButton.OnClick = new();
                            tabbuttons_closeBgPassiveButton.OnClick.AddListener((System.Action)(() =>
                            {
                                tabbuttons.Do(btn => btn.gameObject.SetActive(false));
                            }));
                            tabbuttons_closeBgPassiveButton.HoverSound = null;
                            tabbuttons_closeBgPassiveButton.ClickSound = null; tabbuttons_closeBg.gameObject.SetActive(false);
                            tabbuttons.Add(tabbuttons_closeBgPassiveButton);
                        }

                        CloseButtonY = closeButton.transform.position.y;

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
                        var generalTab = mouseMoveToggle.transform.parent.parent.parent;
                        var scrollbargameobjecttem = StoreMenu.Instance.Scroller.gameObject;

                        Scrollbargameobject = Object.Instantiate(scrollbargameobjecttem, mainmenu.transform);
                        var scrollbar = Scrollbargameobject.GetComponent<Scroller>;
                        Scrollbargameobject.GetComponentInParent<Scroller>().Inner.transform.DestroyChildren();
                        Scrollbargameobject.transform.localPosition = new(0.2043f, -0.343f, -540);
                        Scrollbargameobject.transform.GetChild(1).gameObject.SetActive(false);
                        Scrollbargameobject.transform.GetChild(2).gameObject.SetActive(false);
                        Scrollbargameobject.transform.GetChild(0).localPosition = new(2.1f, 2.6f, 2f);
                        Scrollbargameobject.transform.GetChild(0).localScale = new Vector3(0.7f, 1, 0);
                        Scrollbargameobject.transform.GetChild(3).SetLocalY(0);
                        Scrollbargameobject.GetComponentInParent<Scroller>().Inner.transform.localScale = new(1.4f, 0.8f, 1);
                        scrollbar.Invoke().ScrollPercentY(0.8f);
                        scrollbar.Invoke().Hitbox.transform.localPosition = new(-1.5358f, -0.7333f, 4f);
                        scrollbar.Invoke().Hitbox.transform.localScale = new(1.4f, 1.6f, 1);

                        var numItems = 0;
                        List<CustomRoles> rolelist = new();
                        CustomRoleManager.SortCustomRoles.DoIf(r => r.IsStartedRole() && !rolelist.Contains(r), r => rolelist.Add(r));
                        IAddon.GetAllAddons().DoIf(r => !rolelist.Contains(r.Role), r => rolelist.Add(r.Role));
                        var achievementmedal = UtilsSprite.LoadSprite(UtilsSprite.GetLabelPath("AchievementMedal"));
                        foreach (var customrole in rolelist.OrderBy(role => role.IsVanilla() is false))
                        {
                            if (!Event.CheckRole(customrole)) continue;
                            if (customrole is CustomRoles.Phantom) continue;
                            // ボタン生成
                            var ToggleButton = Object.Instantiate(mouseMoveToggle, Scrollbargameobject.GetComponentInParent<Scroller>().Inner.transform);
                            ToggleButton.transform.localPosition = new Vector3(
                                numItems % 4 == 0 ? -1.9f :
                                (numItems % 4 == 1 ? -0.7f :
                                (numItems % 4 == 2 ? 0.5f : 1.7f)), 2.4f - (0.5f * (numItems / 4)),
                                -6f);
                            ToggleButton.transform.localScale = new Vector3(0.5f, 1, 1);
                            ToggleButton.name = $"{customrole}";
                            ToggleButton.Text.text = $"<b>{UtilsRoleText.GetRoleColorAndtext(customrole)}</b>";
                            var passiveButton = ToggleButton.GetComponent<PassiveButton>();
                            ToggleButton.gameObject.AddComponent<UIScrollbarHelper>();
                            ToggleButton.Background.color =
                                Achievement.AllAchievements.Where(a => a.Value.role == customrole).Count() == 0
                                ? Palette.DisabledGrey
                                : (Achievement.AllAchievements.Any(a => a.Value.role == customrole && !a.Value.IsCompleted)
                                ? new Color(0.55f, 0.65f, 0.7f) // 未達成のものもある
                                : new Color(0.4f, 0.7f, 0.8f) // 全て達成済み
                                );
                            if (Achievement.AllAchievements.Any(a => a.Value.role == customrole && !a.Value.IsCompleted))
                            {
                                passiveButton.OnMouseOver.AddListener((System.Action)(() =>
                                {
                                    ToolTip.CustomShow(passiveButton, "UnachievedAchievement".GetString(), null, CustomBackground.transform, new(1.65f, 0.5f));
                                }));
                                passiveButton.OnMouseOut.AddListener((System.Action)(() =>
                                {
                                    ToolTip.HideC();
                                }));
                            }
                            passiveButton.OnClick = new();
                            passiveButton.OnClick.AddListener(new System.Action(() =>
                            {
                                achievementtext.gameObject.SetActive(false);
                                pilldown.gameObject.SetActive(false);
                                tabbuttons.Do(button => button.gameObject.SetActive(false));

                                var marksprite = UtilsSprite.LoadSprite(UtilsSprite.GetLabelPath(customrole.ToString())).TrimSprite();
                                if (customrole.IsVanilla())
                                {
                                    var roleb = RoleManager.Instance.AllRoles.ToArray().Where(x => x.Role == customrole.GetRoleTypes()).FirstOrDefault();
                                    if (roleb is not null) marksprite = roleb.RoleIconSolid;
                                }

                                marksprite = marksprite.SetOption(pivot: Vector2.zero);

                                if (marksprite is not null)
                                {
                                    RoleSprite.sprite = marksprite;
                                    RoleSprite.gameObject.SetActive(true);
                                }
                                IsShowRoleInfo = true;
                                buttons.Values.Do(button => button.gameObject.SetActive(false));
                                if (RoleInfo.IsNullOrDestroyed())
                                {
                                    RoleInfo = TMPTemplate.Create("RoleInfo"
                                    , "", Color.white, 3, TextAlignmentOptions.TopLeft, true, CustomBackground.transform);
                                    RoleInfo.transform.localPosition = new(-1.7f, 1.8867f, -50);
                                    RoleInfo.transform.localScale = new(0.8f, 0.8f, 1);
                                }
                                if (RightButton.IsNullOrDestroyed())
                                {
                                    RightButton = Object.Instantiate(mouseMoveToggle, RoleInfo.transform);
                                    RightButton.name = "RightButton";
                                    RightButton.Text.text = "<size=300%>⇨";
                                    RightButton.Background.color = Palette.DisabledGrey;
                                    RightButton.Background.size = new(0.6f, 0.6f);
                                    Object.Destroy(RightButton.transform.FindChild("ButtonHighlight").gameObject);
                                    RightButton.GetComponent<BoxCollider2D>().size = new(0.6f, 0.6f);
                                    RightButton.transform.localPosition = new(1.319f, 0.3228f, RightButton.transform.localPosition.z);

                                    var r_passive = RightButton.GetComponent<PassiveButton>();
                                    r_passive.OnMouseOver = new();
                                    r_passive.OnMouseOver.AddListener((System.Action)(() =>
                                    {
                                        RightButton.Background.color = Palette.AcceptedGreen;
                                    }));
                                    r_passive.OnMouseOut = new();
                                    r_passive.OnMouseOut.AddListener((System.Action)(() =>
                                    {
                                        RightButton.Background.color = Palette.DisabledGrey;
                                    }));

                                    LeftButton = Object.Instantiate(mouseMoveToggle, RoleInfo.transform);
                                    LeftButton.name = "LeftButton";
                                    LeftButton.Text.text = "<size=300%>⇦";
                                    LeftButton.Background.color = Palette.DisabledGrey;
                                    LeftButton.Background.size = new(0.6f, 0.6f);
                                    Object.Destroy(LeftButton.transform.FindChild("ButtonHighlight").gameObject);
                                    LeftButton.GetComponent<BoxCollider2D>().size = new(0.6f, 0.6f);
                                    LeftButton.transform.localPosition = new(0.5796f, 0.3228f, LeftButton.transform.localPosition.z);

                                    var l_passive = LeftButton.GetComponent<PassiveButton>();
                                    l_passive.OnMouseOver = new();
                                    l_passive.OnMouseOver.AddListener((System.Action)(() =>
                                    {
                                        LeftButton.Background.color = Palette.AcceptedGreen;
                                    }));
                                    l_passive.OnMouseOut = new();
                                    l_passive.OnMouseOut.AddListener((System.Action)(() =>
                                    {
                                        LeftButton.Background.color = Palette.DisabledGrey;
                                    }));

                                    PagesText = TMPTemplate.Create("PagesText", parent: RoleInfo.transform);
                                    PagesText.transform.localPosition = new(2.1f, 0.15f, PagesText.transform.localPosition.z);
                                }
                                else
                                {
                                    RightButton.transform.parent = RoleInfo.transform;
                                    LeftButton.transform.parent = RoleInfo.transform;
                                }
                                RightButton.gameObject.SetActive(false);
                                LeftButton.gameObject.SetActive(false);

                                // .textは代入ごとにメッシュ再生成が走るので最後にまとめて代入
                                var roleInfoSb = new StringBuilder();
                                roleInfoSb.Append("<size=160%><b>").Append(UtilsRoleText.GetRoleColorAndtext(customrole).RemoveDeltext("</color>"));
                                if (customrole.IsAddOn()) roleInfoSb.Append(' ').Append(UtilsRoleText.GetSubRoleMarks([customrole], CustomRoles.NotAssigned));
                                roleInfoSb.Append("\n<size=100%>").Append(customrole.IsVanilla() ? customrole.GetRoleInfo().Description.Blurb : GetString($"{customrole}Info"))
                                .Append("</color></b>");
                                if (customrole.GetRoleInfo() is not null)
                                {
                                    var info = customrole.GetRoleInfo();
                                    var count = info.CountType;
                                    var overrideRoleText = CustomRoles.NotAssigned;
                                    var countText = GetString(count.ToString());
                                    switch (count)
                                    {
                                        case CountTypes.Impostor: overrideRoleText = CustomRoles.Impostor; break;
                                        case CountTypes.Jackal: overrideRoleText = CustomRoles.Jackal; break;
                                        case CountTypes.Fox: overrideRoleText = CustomRoles.Fox; break;
                                        case CountTypes.GrimReaper: overrideRoleText = CustomRoles.GrimReaper; break;
                                        case CountTypes.Remotekiller: overrideRoleText = CustomRoles.Remotekiller; break;
                                        case CountTypes.MilkyWay: countText = Roles.Neutral.Vega.TeamText; break;
                                        default: overrideRoleText = CustomRoles.Crewmate; break;
                                    }

                                    var roleTeam = info.CustomRoleType == CustomRoleTypes.Madmate ? CustomRoleTypes.Impostor : info.CustomRoleType;
                                    if (overrideRoleText != CustomRoles.NotAssigned) countText = GetString(overrideRoleText.ToString());

                                    roleInfoSb.Append($"\n<size=65%>{GetString("Team")}:{GetString($"CustomRoleTypes.{roleTeam}")}  ").Append($"{GetString("Count")}:{countText}  ");
                                    roleInfoSb.Append($"{GetString("Basis")}:{GetString(info.BaseRoleType.Invoke().ToString())}");

                                    if (info.From != From.None) roleInfoSb.Append("    ").Append(UtilsOption.GetFrom(info, false).RemoveSizeTags()).Append('\n');

                                    if (customrole.IsVanilla())
                                    {
                                        roleInfoSb.Append($"\n<size=50%>{info.Description.Description.RemoveDeltext("。", "。\n")}\n");
                                    }
                                    else if (customrole is CustomRoles.MadAvenger)
                                    {
                                        var text = "";
                                        var i = 0;
                                        foreach (var desc in info.Description.Description.Split("\n"))
                                        {
                                            text += desc;
                                            i++;
                                            if (i % 2 == 1) text += "\n";
                                        }
                                        roleInfoSb.Append($"\n<size=50%>{text}\n");
                                    }
                                    else
                                        roleInfoSb.Append($"\n<size=50%>{info.Description.Description}\n");
                                }
                                else
                                {
                                    roleInfoSb.Append($"\n\n<size=50%>{GetString($"{customrole}InfoLong")}\n");
                                }
                                {
                                    try
                                    {
                                        var sb = new StringBuilder();
                                        if (Options.CustomRoleSpawnChances.TryGetValue(customrole, out var op)) UtilsShowOption.ShowChildrenSettings(op, ref sb, IsOmitted: false);
                                        else if (customrole is CustomRoles.Braid) UtilsShowOption.ShowChildrenSettings(Options.CustomRoleSpawnChances[CustomRoles.Driver], ref sb, IsOmitted: false);
                                        else if (customrole is CustomRoles.Altair) UtilsShowOption.ShowChildrenSettings(Options.CustomRoleSpawnChances[CustomRoles.Vega], ref sb, IsOmitted: false);
                                        else if (customrole is CustomRoles.Nue) UtilsShowOption.ShowChildrenSettings(Options.CustomRoleSpawnChances[CustomRoles.Nue], ref sb, IsOmitted: false);

                                        var settingsText = sb.ToString();
                                        if (settingsText != "")
                                        {
                                            roleInfoSb.Append($"\n<size=70%>{GetString("Settings")}</size>");
                                            var i = 0;
                                            foreach (var _text in settingsText.Split("\n"))
                                            {
                                                var text = _text;
                                                if (text == "") continue;
                                                text = text.RemoveDeltext("┗ ", "").RemoveDeltext("┣ ", "").RemoveDeltext("×", GetString("ColoredOff")).RemoveDeltext("○", GetString("ColoredOn"));
                                                roleInfoSb.Append(/*(i % 2 == 0) ? $"\n・{text}" : $"<pos=120%>・{text}"*/$"\n・{text}");
                                                i++;
                                            }
                                        }
                                    }
                                    catch (System.Exception ex)
                                    {
                                        roleInfoSb.Append($"\n<size=70%>{GetString("Settings")}</size>\n???");
                                        Logger.Error($"{ex}", "RoleInfoShower_Option");
                                    }
                                }
                                RoleInfo.text = roleInfoSb.ToString();
                                {
                                    List<CustomRoles> showlist = [customrole];
                                    switch (customrole)
                                    {
                                        case CustomRoles.JackalMafia:
                                        case CustomRoles.JackalAlien:
                                        case CustomRoles.JackalWolf:
                                            showlist.Add(CustomRoles.Jackal);
                                            break;
                                        case CustomRoles.SwitchSheriff:
                                            showlist.Add(CustomRoles.Sheriff);
                                            break;
                                        case CustomRoles.UnFortuner:
                                            showlist.Add(CustomRoles.Fortuner);
                                            break;
                                    }
                                    var AllAchievements = Achievement.AllAchievements.Where(x => showlist.Contains(x.Value.role));
                                    var text = "";
                                    AchievementText = "";
                                    (float c, float a) d = (0, 0);
                                    foreach (var achievementdata in AllAchievements)
                                    {
                                        var achievement = achievementdata.Value;
                                        var mark = "";
                                        var title = "";
                                        var constraint = "";
                                        var color = "";
                                        // 達成率が50%を超えるまでは未達成の隠し実績を隠す
                                        if (achievement.IsHidden && achievement.IsCompleted is false && (d.a <= 0 || 50 > d.c / d.a * 100)) continue;
                                        switch (achievement.Difficulty)
                                        {
                                            case 0: mark += "◎"; color = "<#674020>"; break;
                                            case 1: mark += "◆"; color = "<#aacbf7>"; break;
                                            case 2: mark += "★"; color = "<#ffea4e>"; break;
                                            case 3: mark += "ф"; color = "<#17f7aa>"; break;
                                        }
                                        if (achievement.IsHidden) mark = $"?{mark}";
                                        text += $"{(achievement.IsCompleted ? $"{color}{mark}" : $"<#888888>-{mark}")}" + "  ";

                                        if (achievement.IsHidden is false || achievement.IsCompleted)
                                        {
                                            title += $"～{Achievements.GetAchievementNames(achievement, "Title")}～</color>";
                                            if (achievement.step > 1) title += $"   ({achievement.states}/{achievement.step})";
                                            var infotext = Achievements.GetAchievementNames(achievement, "Info", 2);
                                            constraint = Achievements.GetAchievementNames(achievement, "Constraint", 2);
                                            if (achievement.IsCompleted is false)
                                            {
                                                infotext = Achievements.GetAchievementNames(achievement, "Info", 1);
                                                constraint = Achievements.GetAchievementNames(achievement, "Constraint", 1);
                                            }
                                            // 説明が無いと空行だけになってしまうので付けない
                                            if (infotext != "")
                                                title += $"<size=70%>             {infotext}</size></color>";
                                            if (constraint != "")
                                                title += $"<size=60%>\n<#cccccc>{constraint}</color></size>";
                                        }
                                        else
                                        {
                                            title += $"～{(Main.UsingJapanese ? "隠し実績..." : "Hide Achievement")}～</color>";
                                            if (achievement.step > 1) title += $"   ({achievement.states}/{achievement.step})";
                                            title += $"<size=50%>\n<#cccccc>{Achievements.GetAchievementNames(achievement, "Constraint", 1)}</color></size>";
                                        }

                                        text += title + "\n";
                                        if (achievement.IsHidden is false) d = (d.c + (achievement.IsCompleted ? 1 : 0), d.a + 1);
                                    }
                                    if (text.RemoveHtmlTags() != "")
                                    {
                                        bool nowachievement = false;
                                        var achievementButton = Object.Instantiate(mouseMoveToggle, CustomBackground.transform);
                                        achievementButton.transform.localPosition = new(3.05f, 2.1f, -100f);
                                        achievementButton.transform.localScale = new(0.3f, 1.5f, 1f);
                                        achievementButton.name = "Achievement";
                                        achievementButton.Text.text = " ";
                                        AchievementPassiveButton = achievementButton.GetComponent<PassiveButton>();
                                        AchievementPassiveButton.OnMouseOut = new();
                                        AchievementPassiveButton.OnMouseOver = new();
                                        AchievementPassiveButton.OnClick = new();
                                        AchievementPassiveButton.OnMouseOut.AddListener((System.Action)(() =>
                                        {
                                            achievementButton.Background.color = Palette.White;
                                            ToolTip.HideC();
                                        }));
                                        AchievementPassiveButton.OnMouseOver.AddListener((System.Action)(() =>
                                        {
                                            achievementButton.Background.color = Palette.AcceptedGreen;
                                            ToolTip.CustomShow(AchievementPassiveButton, $"AchievementMedal_{(nowachievement ? "RoleInfo" : "Achievement")}".GetString(), null, CustomBackground.transform);
                                        }));
                                        string roleinfotext = RoleInfo.text;
                                        AchievementPassiveButton.OnClick.AddListener((System.Action)(() =>
                                        {
                                            nowachievement = !nowachievement;
                                            if (nowachievement) RoleInfo.text = "<size=160%><b>"
                                                + UtilsRoleText.GetRoleColorAndtext(customrole).RemoveDeltext("</color>")
                                                + "\n<size=100%>"
                                                + (customrole.IsVanilla() ? customrole.GetRoleInfo().Description.Blurb : GetString($"{customrole}Info"))
                                                + "</color></b><size=80%>\n"
                                                + text;
                                            else RoleInfo.text = roleinfotext;

                                            if (CountLines(RoleInfo.text) > 14)
                                            {
                                                var basetext = RoleInfo.text;
                                                var baselines = basetext.Split('\n');
                                                var lbcount = baselines.Length;
                                                var maxpage = (lbcount + 15 - 1) / 15;
                                                RightButton.gameObject.SetActive(true);
                                                LeftButton.gameObject.SetActive(true);
                                                PagesText.gameObject.SetActive(true);

                                                RoleInfo.text = string.Join("\n", baselines.Take(15));

                                                var page = 0;
                                                RightButton.GetComponent<PassiveButton>().OnClick = new();
                                                RightButton.GetComponent<PassiveButton>().OnClick.AddListener((System.Action)(() =>
                                                {
                                                    if ((page + 1) * 15 < lbcount)
                                                    {
                                                        var text = string.Join("\n", baselines.Skip(15 * (page + 1)).Take(15));
                                                        RoleInfo.text = "<size=160%><b>" + UtilsRoleText.GetRoleColorAndtext(customrole).RemoveDeltext("</color>") +
                                                        "\n<size=100%>" + (customrole.IsVanilla() ? customrole.GetRoleInfo().Description.Blurb : GetString($"{customrole}Info")) +
                                                        "</color></b><size=50%>\n" + text;
                                                        page++;
                                                    }
                                                    UpdatePagesText();
                                                    /*void ResetPage()
                                                    {
                                                        RoleInfo.text = "<size=50%>" + string.Join("\n", baselines.Take(15));
                                                        page = 0;
                                                    }*/
                                                }));
                                                LeftButton.GetComponent<PassiveButton>().OnClick = new();
                                                LeftButton.GetComponent<PassiveButton>().OnClick.AddListener((System.Action)(() =>
                                                {
                                                    if (page > 0)
                                                    {
                                                        var text = string.Join('\n', baselines.Skip((page - 1) * 15).Take(15));

                                                        if (text != "")
                                                        {
                                                            RoleInfo.text =
                                                            (page == 1 ? "" : "<size=160%><b>" + UtilsRoleText.GetRoleColorAndtext(customrole).RemoveDeltext("</color>") +
                                                            "\n<size=100%>" + (customrole.IsVanilla() ? customrole.GetRoleInfo().Description.Blurb : GetString($"{customrole}Info")) +
                                                            "</color></b><size=50%>\n") + text;
                                                        }

                                                        page--;
                                                    }
                                                    else
                                                    {
                                                        page = 0;
                                                        RoleInfo.text = "<size=50%>" + string.Join("\n", baselines.Take(15));
                                                    }
                                                    UpdatePagesText();
                                                }));
                                                UpdatePagesText();

                                                void UpdatePagesText()
                                                {
                                                    PagesText.text = $"Pages: {page + 1}/{maxpage}";
                                                }
                                            }
                                            else
                                            {
                                                RightButton.gameObject.SetActive(false);
                                                LeftButton.gameObject.SetActive(false);
                                                PagesText.gameObject.SetActive(false);
                                            }

                                            ToolTip.CustomShow(AchievementPassiveButton, $"AchievementMedal_{(nowachievement ? "RoleInfo" : "Achievement")}".GetString(), null, CustomBackground.transform);
                                        }));
                                        AchievementText += $"<align=\"left\"><size=120%>{GetString("Achievement")}\n{text}";
                                        achievementButton.Background.GetComponent<SpriteRenderer>().sprite = achievementmedal;
                                    }
                                    RoleInfo.gameObject.SetActive(true);

                                    if (CountLines(RoleInfo.text) > 14)
                                    {
                                        var basetext = RoleInfo.text;
                                        var baselines = basetext.Split('\n');
                                        var lbcount = baselines.Length;
                                        var maxpage = (lbcount + 15 - 1) / 15;
                                        RightButton.gameObject.SetActive(true);
                                        LeftButton.gameObject.SetActive(true);
                                        PagesText.gameObject.SetActive(true);

                                        RoleInfo.text = string.Join("\n", baselines.Take(15));

                                        var page = 0;
                                        RightButton.GetComponent<PassiveButton>().OnClick = new();
                                        RightButton.GetComponent<PassiveButton>().OnClick.AddListener((System.Action)(() =>
                                        {
                                            if ((page + 1) * 15 < lbcount)
                                            {
                                                var text = string.Join("\n", baselines.Skip(15 * (page + 1)).Take(15));
                                                RoleInfo.text = "<size=160%><b>" + UtilsRoleText.GetRoleColorAndtext(customrole).RemoveDeltext("</color>") +
                                                "\n<size=100%>" + (customrole.IsVanilla() ? customrole.GetRoleInfo().Description.Blurb : GetString($"{customrole}Info")) +
                                                "</color></b><size=50%>\n" + text;
                                                page++;
                                            }
                                            UpdatePagesText();
                                            /*void ResetPage()
                                            {
                                                RoleInfo.text = "<size=50%>" + string.Join("\n", baselines.Take(15));
                                                page = 0;
                                            }*/
                                        }));
                                        LeftButton.GetComponent<PassiveButton>().OnClick = new();
                                        LeftButton.GetComponent<PassiveButton>().OnClick.AddListener((System.Action)(() =>
                                        {
                                            if (page > 0)
                                            {
                                                var text = string.Join('\n', baselines.Skip((page - 1) * 15).Take(15));

                                                if (text != "")
                                                {
                                                    RoleInfo.text =
                                                    (page == 1 ? "" : "<size=160%><b>" + UtilsRoleText.GetRoleColorAndtext(customrole).RemoveDeltext("</color>") +
                                                    "\n<size=100%>" + (customrole.IsVanilla() ? customrole.GetRoleInfo().Description.Blurb : GetString($"{customrole}Info")) +
                                                    "</color></b><size=50%>\n") + text;
                                                }

                                                page--;
                                            }
                                            else
                                            {
                                                page = 0;
                                                RoleInfo.text = "<size=50%>" + string.Join("\n", baselines.Take(15));
                                            }
                                            UpdatePagesText();
                                        }));
                                        UpdatePagesText();

                                        void UpdatePagesText()
                                        {
                                            PagesText.text = $"Pages: {page + 1}/{maxpage}";
                                        }
                                    }
                                }
                                Scrollbargameobject.GetComponentInParent<Scroller>().Inner.gameObject.SetActive(false);
                                Scrollbargameobject.GetComponentInParent<Scroller>().Hitbox.gameObject.SetActive(false);
                            }));
                            buttons.Add(customrole, ToggleButton.gameObject);
                            numItems++;
                        }
                        foreach (var type in EnumHelper.GetAllValues<NormalAchievementType>())
                        {
                            // ボタン生成
                            var ToggleButton = Object.Instantiate(mouseMoveToggle, Scrollbargameobject.GetComponentInParent<Scroller>().Inner.transform);

                            ToggleButton.transform.localScale = new Vector3(0.5f, 1, 1);
                            ToggleButton.name = $"{type}";
                            ToggleButton.Text.text = $"<b>{type.GetButtonName()}</b>";

                            var passiveButton = ToggleButton.GetComponent<PassiveButton>();
                            ToggleButton.gameObject.AddComponent<UIScrollbarHelper>();
                            ToggleButton.Background.color = Color.gray;
                            passiveButton.OnClick = new();
                            passiveButton.OnClick.AddListener(new System.Action(() =>
                            {
                                achievementtext.gameObject.SetActive(false);
                                pilldown.gameObject.SetActive(false);
                                tabbuttons.Do(button => button.gameObject.SetActive(false));
                                IsShowRoleInfo = true;
                                buttons.Values.Do(button => button.gameObject.SetActive(false));
                                if (RoleInfo.IsNullOrDestroyed())
                                {
                                    RoleInfo = TMPTemplate.Create("RoleInfo"
                                    , "", Color.white, 3, TextAlignmentOptions.TopLeft, true, CustomBackground.transform);
                                    RoleInfo.transform.localPosition = new(-1.7f, 1.8867f, -50);
                                    RoleInfo.transform.localScale = new(0.8f, 0.8f, 1);
                                }
                                if (RightButton.IsNullOrDestroyed())
                                {
                                    RightButton = Object.Instantiate(mouseMoveToggle, RoleInfo.transform);
                                    RightButton.name = "RightButton";
                                    RightButton.Text.text = "<size=300%>⇨";
                                    RightButton.Background.color = Palette.DisabledGrey;
                                    RightButton.Background.size = new(0.6f, 0.6f);
                                    Object.Destroy(RightButton.transform.FindChild("ButtonHighlight").gameObject);
                                    RightButton.GetComponent<BoxCollider2D>().size = new(0.6f, 0.6f);
                                    RightButton.transform.localPosition = new(1.319f, 0.3228f, RightButton.transform.localPosition.z);

                                    var r_passive = RightButton.GetComponent<PassiveButton>();
                                    r_passive.OnMouseOver = new();
                                    r_passive.OnMouseOver.AddListener((System.Action)(() =>
                                    {
                                        RightButton.Background.color = Palette.AcceptedGreen;
                                    }));
                                    r_passive.OnMouseOut = new();
                                    r_passive.OnMouseOut.AddListener((System.Action)(() =>
                                    {
                                        RightButton.Background.color = Palette.DisabledGrey;
                                    }));

                                    LeftButton = Object.Instantiate(mouseMoveToggle, RoleInfo.transform);
                                    LeftButton.name = "LeftButton";
                                    LeftButton.Text.text = "<size=300%>⇦";
                                    LeftButton.Background.color = Palette.DisabledGrey;
                                    LeftButton.Background.size = new(0.6f, 0.6f);
                                    Object.Destroy(LeftButton.transform.FindChild("ButtonHighlight").gameObject);
                                    LeftButton.GetComponent<BoxCollider2D>().size = new(0.6f, 0.6f);
                                    LeftButton.transform.localPosition = new(0.5796f, 0.3228f, LeftButton.transform.localPosition.z);

                                    var l_passive = LeftButton.GetComponent<PassiveButton>();
                                    l_passive.OnMouseOver = new();
                                    l_passive.OnMouseOver.AddListener((System.Action)(() =>
                                    {
                                        LeftButton.Background.color = Palette.AcceptedGreen;
                                    }));
                                    l_passive.OnMouseOut = new();
                                    l_passive.OnMouseOut.AddListener((System.Action)(() =>
                                    {
                                        LeftButton.Background.color = Palette.DisabledGrey;
                                    }));

                                    PagesText = TMPTemplate.Create("PagesText", parent: RoleInfo.transform);
                                    PagesText.transform.localPosition = new(2.1f, 0.15f, PagesText.transform.localPosition.z);
                                }
                                else
                                {
                                    RightButton.transform.parent = RoleInfo.transform;
                                    LeftButton.transform.parent = RoleInfo.transform;
                                }
                                {
                                    var AllAchievements = NormalAchievement.typeachievement[type];
                                    var text = "<line-height=130%>";
                                    AchievementText = "";
                                    (float c, float a) d = (0, 0);
                                    var i = 0;
                                    foreach (var achievement in AllAchievements)
                                    {
                                        var mark = "<size=65%>";
                                        var title = "";
                                        var constraint = "";
                                        var color = "";
                                        // 達成率が50%を超えるまでは未達成の隠し実績を隠す
                                        if (achievement.IsHidden && achievement.IsCompleted is false && (d.a <= 0 || 50 > d.c / d.a * 100)) continue;
                                        switch (achievement.Difficulty)
                                        {
                                            case 0: mark += "◎"; color = "<#674020>"; break;
                                            case 1: mark += "◆"; color = "<#aacbf7>"; break;
                                            case 2: mark += "★"; color = "<#ffea4e>"; break;
                                            case 3: mark += "ф"; color = "<#17f7aa>"; break;
                                        }
                                        if (achievement.IsHidden) mark = $"?{mark}";
                                        title += $"{(achievement.IsCompleted ? $"{color}{mark}" : $"<#888888>-{mark}")}" + "  ";

                                        if (achievement.IsHidden is false || achievement.IsCompleted)
                                        {
                                            title += $"～{Achievements.GetAchievementNames(achievement, "Title")}～</color>";
                                            if (achievement.step > 1) title += $"   ({achievement.states}/{achievement.step})";
                                            var infotext = Achievements.GetAchievementNames(achievement, "Info", 2);
                                            constraint = Achievements.GetAchievementNames(achievement, "Constraint", 2);
                                            if (achievement.IsCompleted is false)
                                            {
                                                infotext = Achievements.GetAchievementNames(achievement, "Info", 1);
                                                constraint = Achievements.GetAchievementNames(achievement, "Constraint", 1);
                                            }
                                            // 説明が無いと空行だけになってしまうので付けない
                                            if (infotext != "")
                                                title += $"<size=40%>             {infotext}</size></color>";
                                            if (constraint != "")
                                                title += $"<size=25%>\n<#cccccc>{constraint}</color></size>";
                                        }
                                        else
                                        {
                                            title += $"～{(Main.UsingJapanese ? "隠し実績..." : "Hide Achievement")}～</color>";
                                            if (achievement.step > 1) title += $"   ({achievement.states}/{achievement.step})";
                                            constraint = Achievements.GetAchievementNames(achievement, "Constraint", 1);
                                            if (constraint is not "") title += $"<size=25%>\n<#cccccc>{constraint}</color></size>";
                                        }

                                        text += $"{title}\n";
                                        if (achievement.IsHidden is false) d = (d.c + (achievement.IsCompleted ? 1 : 0), d.a + 1);
                                        i++;
                                    }
                                    RoleInfo.text = text;
                                    RoleInfo.gameObject.SetActive(true);
                                    if (RightButton.IsNullOrDestroyed())
                                    {
                                        RightButton = Object.Instantiate(mouseMoveToggle, RoleInfo.transform);
                                        RightButton.name = "RightButton";
                                        RightButton.Text.text = "<size=300%>⇨";
                                        RightButton.Background.color = Palette.DisabledGrey;
                                        RightButton.Background.size = new(0.6f, 0.6f);
                                        Object.Destroy(RightButton.transform.FindChild("ButtonHighlight").gameObject);
                                        RightButton.GetComponent<BoxCollider2D>().size = new(0.6f, 0.6f);
                                        RightButton.transform.localPosition = new(1.319f, 0.3228f, RightButton.transform.localPosition.z);

                                        var r_passive = RightButton.GetComponent<PassiveButton>();
                                        r_passive.OnMouseOver = new();
                                        r_passive.OnMouseOver.AddListener((System.Action)(() =>
                                        {
                                            RightButton.Background.color = Palette.AcceptedGreen;
                                        }));
                                        r_passive.OnMouseOut = new();
                                        r_passive.OnMouseOut.AddListener((System.Action)(() =>
                                        {
                                            RightButton.Background.color = Palette.DisabledGrey;
                                        }));

                                        LeftButton = Object.Instantiate(mouseMoveToggle, RoleInfo.transform);
                                        LeftButton.name = "LeftButton";
                                        LeftButton.Text.text = "<size=300%>⇦";
                                        LeftButton.Background.color = Palette.DisabledGrey;
                                        LeftButton.Background.size = new(0.6f, 0.6f);
                                        Object.Destroy(LeftButton.transform.FindChild("ButtonHighlight").gameObject);
                                        LeftButton.GetComponent<BoxCollider2D>().size = new(0.6f, 0.6f);
                                        LeftButton.transform.localPosition = new(0.5796f, 0.3228f, LeftButton.transform.localPosition.z);

                                        var l_passive = LeftButton.GetComponent<PassiveButton>();
                                        l_passive.OnMouseOver = new();
                                        l_passive.OnMouseOver.AddListener((System.Action)(() =>
                                        {
                                            LeftButton.Background.color = Palette.AcceptedGreen;
                                        }));
                                        l_passive.OnMouseOut = new();
                                        l_passive.OnMouseOut.AddListener((System.Action)(() =>
                                        {
                                            LeftButton.Background.color = Palette.DisabledGrey;
                                        }));

                                        PagesText = TMPTemplate.Create("PagesText", parent: RoleInfo.transform);
                                        PagesText.transform.localPosition = new(2.1f, 0.15f, PagesText.transform.localPosition.z);
                                    }

                                    if (CountLines(RoleInfo.text) > 11)
                                    {
                                        var basetext = RoleInfo.text;
                                        var baselines = basetext.Split('\n');
                                        var lbcount = baselines.Length;
                                        var maxpage = (lbcount + 11 - 1) / 11;
                                        RightButton.gameObject.SetActive(true);
                                        LeftButton.gameObject.SetActive(true);
                                        PagesText.gameObject.SetActive(true);

                                        RoleInfo.text = string.Join("\n", baselines.Take(11));

                                        var page = 0;
                                        RightButton.GetComponent<PassiveButton>().OnClick = new();
                                        RightButton.GetComponent<PassiveButton>().OnClick.AddListener((System.Action)(() =>
                                        {
                                            if ((page + 1) * 11 < lbcount)
                                            {
                                                var text = string.Join("\n", baselines.Skip(11 * (page + 1)).Take(11));
                                                RoleInfo.text = "<line-height=130%><size=65%>" + text;
                                                page++;
                                            }
                                            UpdatePagesText();
                                            /*void ResetPage()
                                            {
                                                RoleInfo.text = "<size=50%>" + string.Join("\n", baselines.Take(11));
                                                page = 0;
                                            }*/
                                        }));
                                        LeftButton.GetComponent<PassiveButton>().OnClick = new();
                                        LeftButton.GetComponent<PassiveButton>().OnClick.AddListener((System.Action)(() =>
                                        {
                                            if (page > 0)
                                            {
                                                var text = string.Join('\n', baselines.Skip((page - 1) * 11).Take(11));

                                                if (text != "")
                                                {
                                                    RoleInfo.text = (page == 1 ? "" : "<line-height=130%><size=65%>") + text;
                                                }

                                                page--;
                                            }
                                            UpdatePagesText();
                                        }));
                                        UpdatePagesText();

                                        void UpdatePagesText()
                                        {
                                            PagesText.text = $"Pages: {page + 1}/{maxpage}";
                                        }
                                    }
                                }
                            }));
                            buttons.Add((CustomRoles)((int)(type + 1) * -1), ToggleButton.gameObject);
                            numItems++;
                        }
                        Scrollbargameobject.GetComponentInParent<Scroller>().ContentYBounds.max = numItems > 9 ? 0.5f * (numItems / 4 - 9) : 0;
                        Scrollbargameobject.GetComponentInParent<Scroller>().Inner.localPosition = Vector3.zero;
                    }
                }
                catch (System.Exception ex) { Logger.Error($"{ex}", "RoleInfo"); }
            }
        }
        //Show 
        CustomBackground.gameObject.SetActive(true);
        Scrollbargameobject.gameObject.SetActive(true);
    }
    public static void CallEsc()
    {
        if (IsShowRoleInfo)
        {
            if (RoleInfo.IsNullOrDestroyed() is false)
            {
                IsShowRoleInfo = false;
                RoleInfo.gameObject.SetActive(false);
                if (RoleSprite != null) RoleSprite.gameObject.SetActive(false);
                if (RightButton != null) RightButton.gameObject.SetActive(false);
                if (LeftButton != null) LeftButton.gameObject.SetActive(false);
                if (PagesText != null) PagesText.gameObject.SetActive(false);
            }
            var scroller = Scrollbargameobject == null ? null : Scrollbargameobject.GetComponentInParent<Scroller>();
            if (scroller != null)
            {
                scroller.Inner.gameObject.SetActive(true);
                scroller.Hitbox.gameObject.SetActive(true);
            }
            return;
        }
        if (Scrollbargameobject != null) Object.Destroy(Scrollbargameobject.gameObject);
        if (CustomBackground != null) Object.Destroy(CustomBackground.gameObject);
        if (RoleSprite != null) Object.Destroy(RoleSprite.gameObject);

        IsShowInfo = false;
        CustomBackground = null;
        Scrollbargameobject = null;
        buttons = new();
    }
    public static void CloseOptionMenu()
    {
        IsShowInfo = false;
        IsShowRoleInfo = false;
        CustomBackground = null;
        Scrollbargameobject = null;
        buttons = new();
    }
}


[HarmonyPatch(typeof(MainMenuManager), nameof(MainMenuManager.LateUpdate))]
class MainMenuManagerUpdatePatch
{
    public static void Postfix()
    {
        // 閉じている間は破棄済みボタンを走査してしまうので
        if (!RoleInfoShower.IsShowInfo) return;
        if (RoleInfoShower.IsShowRoleInfo) return;
        if (RoleInfoShower.CustomBackground == null || RoleInfoShower.Scrollbargameobject == null)
        {
            RoleInfoShower.CloseOptionMenu();
            return;
        }
        var numItems = 0;
        if ((RoleInfoShower.buttons?.Count ?? 0) == 0) return;
        var nowTab = RoleInfoShower.NowTab;
        var closeButtonY = RoleInfoShower.CloseButtonY;
        foreach (var buttongameobjectdata in RoleInfoShower.buttons)
        {
            var buttongameobject = buttongameobjectdata.Value;
            if (buttongameobject == null) continue;
            var role = buttongameobjectdata.Key;
            bool IsActive = nowTab switch
            {
                TabGroup.MainSettings => 0 <= (int)role,
                TabGroup.ImpostorRoles => role.IsImpostor(),
                TabGroup.MadmateRoles => role.IsMadmate(),
                TabGroup.NeutralRoles => role.IsNeutral(),
                TabGroup.CrewmateRoles => role.IsCrewmate(),
                TabGroup.GhostRoles => role.IsGhostRole(),
                TabGroup.Addons => role.IsAddOn(),
                TabGroup.Combinations => role.IsCombinationRole(),
                null => (int)role < 0,
                _ => false
            };
            var buttonTransform = buttongameobject.transform;
            if (IsActive)
            {
                var localPos = new Vector3(
                                numItems % 4 == 0 ? -1.9f :
                                (numItems % 4 == 1 ? -0.7f :
                                (numItems % 4 == 2 ? 0.5f : 1.7f)), 2.4f - (0.5f * (numItems / 4)),
                                -6f);
                // 変わっていないのに毎フレーム書き込むとTransformがdirtyになる
                var currentPos = buttonTransform.localPosition;
                if (currentPos.x != localPos.x || currentPos.y != localPos.y || currentPos.z != localPos.z)
                    buttonTransform.localPosition = localPos;
                numItems++;
            }
            var offsetY = buttonTransform.position.y - closeButtonY;
            if (offsetY > -0.4f || offsetY < -4.4f)
            {
                IsActive = false;
            }
            if (buttongameobject.active != IsActive)
            {
                buttongameobject.SetActive(IsActive);
            }
        }
        var scrollbargameobject = RoleInfoShower.Scrollbargameobject;
        if (scrollbargameobject == null) return;
        var scroller = scrollbargameobject.GetComponentInParent<Scroller>();
        if (scroller == null) return;
        scroller.ContentYBounds.max = numItems > 9 ? 0.5f * (numItems / 4 - 10) : 0;
    }
}