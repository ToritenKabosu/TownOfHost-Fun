using System;
using HarmonyLib;
using TMPro;
using TownOfHost.Templates;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TownOfHost.Modules.ClientOptions;

public class ClientActionItem
{
    // バニラ
    public static ToggleButtonBehaviour VanillaOptionsButton { get; private set; }
    public static SpriteRenderer VanillaOptionBackground { get; private set; }
    public static TextMeshPro VanillaText { get; private set; }

    // Mod
    public ToggleButtonBehaviour ToggleButton { get; private set; }
    public Action OnClickAction { get; protected set; }
    public static ToggleButtonBehaviour ModOptionsButton { get; private set; }
    public static SpriteRenderer CustomBackground { get; private set; }
    private static int numItems = 0;
    private bool showTooltip;

    protected ClientActionItem(
        string name,
        OptionsMenuBehaviour optionsMenuBehaviour,
        bool debugOnly,
        bool showTooltip)
    {
        var mouseMoveToggle = optionsMenuBehaviour.DisableMouseMovement;
        var generalTab = mouseMoveToggle.transform.parent.parent.parent;
        UiElement[] selectableButtons = optionsMenuBehaviour.ControllerSelectable.ToArray();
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
                returnButton.GetComponent<PassiveButton>().OnMouseOver.AddListener((Action)(() =>
                {
                    returnButton.transform.FindChild("Text_TMP").GetComponent<TextMeshPro>().color = StringHelper.CodeColor("#00ff00");
                }));
                returnButton.GetComponent<PassiveButton>().OnMouseOut.AddListener((Action)(() =>
                {
                    returnButton.transform.FindChild("Text_TMP").GetComponent<TextMeshPro>().color = Color.white;
                }));
            }
        }
        // 閉じる時、色々隠す
        if (leaveButton != null)
        {
            UnityEngine.UI.Button.ButtonClickedEvent action = leaveButton.OnClick;
            leaveButton.OnClick = new();
            leaveButton.OnClick.AddListener((Action)(() =>
            {
                CustomBackground?.gameObject.SetActive(false);
                VanillaOptionBackground?.gameObject.SetActive(false);
                ModOptionsButton?.gameObject.SetActive(false);
                VanillaOptionsButton?.gameObject.SetActive(false);
                SoundSettingsScreen.Music?.gameObject.SetActive(false);
                SoundSettingsScreen.Sound?.gameObject.SetActive(false);
                SoundSettingsScreen.Ambience?.gameObject.SetActive(false);
                SoundSettingsScreen.MapTheme?.gameObject.SetActive(false);
                optionsMenuBehaviour.gameObject.SetActive(false);

                action.Invoke();
            }));
        }

        var inGame = GameStates.IsLobby || GameStates.IsInGame || GameStates.Intro || GameStates.IsFreePlay;
        var closestr = inGame ? "CloseBackground" : "IgnoreClose";
        try
        {
            // 1つ目のボタンの生成時に背景も生成
            if (CustomBackground == null)
            {
                numItems = 0;
                CustomBackground = Object.Instantiate(optionsMenuBehaviour.Background, optionsMenuBehaviour.transform);
                CustomBackground.name = "CustomBackground";
                CustomBackground.transform.localScale = new(0.9f, 0.9f, 1f);
                CustomBackground.transform.localPosition += Vector3.back * 8;
                CustomBackground.gameObject.SetActive(false);
                //CustomBackground.GetComponent<BoxCollider2D>().size = new(0.9f, 0.9f);

                var closeButton = Object.Instantiate(mouseMoveToggle, CustomBackground.transform);
                closeButton.transform.localPosition = new(1.3f, -2.3f, -6f);
                closeButton.name = "Close";
                closeButton.Text.text = Translator.GetString("Close");
                closeButton.Background.color = Palette.DisabledGrey;
                var closePassiveButton = closeButton.GetComponent<PassiveButton>();
                closePassiveButton.OnClick = new();
                closePassiveButton.OnClick.AddListener(new Action(() =>
                {
                    CustomBackground.gameObject.SetActive(false);
                }));

                var custombackgroundpassivebutton = CustomBackground.transform.FindChild(closestr).GetComponent<PassiveButton>();
                custombackgroundpassivebutton.OnClick = new();
                custombackgroundpassivebutton.OnClick.AddListener((Action)(() =>
                {
                    VanillaOptionBackground.gameObject.SetActive(false);
                }));

                ModOptionsButton = Object.Instantiate(mouseMoveToggle, generalTab);
                ModOptionsButton.transform.localPosition = leaveButton?.transform?.localPosition ?? new(1.2f, -2.4f, 1f);
                ModOptionsButton.name = "TOH-FOptions";
                ModOptionsButton.Text.text = string.Format(Translator.GetString("ModOptions"), Main.ForkId);
                if (ColorUtility.TryParseHtmlString(Main.ModColor, out var modColor))
                {
                    ModOptionsButton.Background.color = modColor;
                }
                var modOptionsPassiveButton = ModOptionsButton.GetComponent<PassiveButton>();
                modOptionsPassiveButton.OnClick = new();
                modOptionsPassiveButton.OnClick.AddListener(new Action(() =>
                {
                    CustomBackground.gameObject.SetActive(true);
                    if (VanillaOptionBackground != null)
                    {
                        VanillaOptionBackground.gameObject.SetActive(false);
                    }
                    // 分割量設定の初期テキストのセット
                    // 2回呼ぶ必要がある
                    /*SplitSettingsScreen.OnChangeValue();
                    _ = new LateTask(() => SplitSettingsScreen.OnChangeValue(), 0.1f);*/

                    // SortingOrderを変更
                    CustomBackground.GetComponentsInChildren<SpriteRenderer>().Do(sr => sr.sortingOrder = 40);
                    CustomBackground.GetComponentsInChildren<TextMeshPro>().Do(tmp => tmp.sortingOrder = 40);

                }));

                if (leaveButton != null)
                {
                    leaveButton.transform.localPosition = new(-1.35f, -2.411f, -1f);
                }
                if (returnButton != null)
                {
                    returnButton.transform.localPosition = new(1.35f, -2.411f, -1f);
                }
            }
            // ボタン生成
            ToggleButton = Object.Instantiate(mouseMoveToggle, CustomBackground.transform);
            if (debugOnly)
            {
                ToggleButton.transform.localScale = new(0.6f, 0.6f, ToggleButton.transform.localScale.z);
                ToggleButton.transform.localPosition = new Vector3(
                   // 左、右
                   numItems % 2 == 0 ? -1.9f : -0.5f,
                   0f - (0.3f * (numItems / 2)),
                    -6f);
            }
            else
            {
                ToggleButton.transform.localPosition = new Vector3(
                    // 現在のオプション数を基に位置を計算
                    numItems % 2 == 0 ? -1.3f : 1.3f,
                    2.2f - (0.5f * (numItems / 2)),
                    -6f);
            }
            ToggleButton.name = name;
            ToggleButton.Text.text = Translator.GetString(name);
            var passiveButton = ToggleButton.GetComponent<PassiveButton>();
            passiveButton.OnClick = new();
            passiveButton.OnClick.AddListener((Action)OnClick);
            if (showTooltip)
            {
                passiveButton.OnMouseOver.AddListener((Action)(() => ToolTip.Show2(passiveButton, Translator.GetString($"{name}Info"), null, 0.1f)));
                passiveButton.OnMouseOut.AddListener((Action)ToolTip.Hide2);
            }
        }
        finally
        {
            numItems++;
        }

        // バニラ設定
        try
        {
            if (VanillaOptionBackground == null)
            {
                VanillaOptionBackground = Object.Instantiate(optionsMenuBehaviour.Background, optionsMenuBehaviour.transform);
                VanillaOptionBackground.name = "VanillaOptionBackground";
                VanillaOptionBackground.transform.SetLocalZ(1f);
                VanillaOptionBackground.GetComponent<SpriteRenderer>().size = new(5.5f, 3.3f);
                VanillaOptionBackground.transform.localPosition += Vector3.back * 8;
                VanillaOptionBackground.gameObject.SetActive(false);
                VanillaOptionBackground.GetComponent<BoxCollider2D>().size = new(5.5f, 3.3f);
                var vanillabackgroundpassivebutton = VanillaOptionBackground.transform.FindChild(closestr).GetComponent<PassiveButton>();
                vanillabackgroundpassivebutton.OnClick = new();
                vanillabackgroundpassivebutton.OnClick.AddListener((Action)(() =>
                {
                    VanillaOptionBackground.gameObject.SetActive(false);
                }));

                var closeButton = Object.Instantiate(mouseMoveToggle, VanillaOptionBackground.transform);
                closeButton.transform.localPosition = new(1.35f, -1.28f, -6f);
                closeButton.name = "CloseVanilla";
                closeButton.Text.text = Translator.GetString("Close");
                closeButton.Background.color = Palette.DisabledGrey;
                var closePassiveButton = closeButton.GetComponent<PassiveButton>();
                closePassiveButton.OnClick = new();
                closePassiveButton.OnClick.AddListener(new Action(() =>
                {
                    VanillaOptionBackground.gameObject.SetActive(false);
                }));

                VanillaOptionsButton = Object.Instantiate(mouseMoveToggle, generalTab);
                VanillaOptionsButton.transform.localPosition = new(-1.2f, -2.4f, leaveButton?.transform?.localPosition.z ?? 1f);
                VanillaOptionsButton.name = "VanillaOptions";
                VanillaOptionsButton.Text.text = Translator.GetString("VanillaOptions");
                VanillaOptionsButton.Background.color = Color.white;

                VanillaText = TMPTemplate.Create(
                    "VanillaText",
                    "VanillaOptions".GetString(),
                    Color.white,
                    6f,
                    parent: VanillaOptionBackground.transform
                    );
                VanillaText.sortingOrder = 40;

                var vanillaOptionsPassiveButton = VanillaOptionsButton.GetComponent<PassiveButton>();
                vanillaOptionsPassiveButton.OnClick = new();
                vanillaOptionsPassiveButton.OnClick.AddListener(new Action(() =>
                {
                    VanillaOptionBackground.gameObject.SetActive(true);

                    // SortingOrderを変更
                    VanillaOptionBackground.GetComponentsInChildren<SpriteRenderer>().Do(sr => sr.sortingOrder = 40);
                    VanillaOptionBackground.GetComponentsInChildren<TextMeshPro>().Do(tmp => tmp.sortingOrder = 40);
                }));
            }
        }
        catch { }

        // SortingOrderを変更
        optionsMenuBehaviour.GetComponentsInChildren<SpriteRenderer>().Do(sr => sr.sortingOrder = 40);
        optionsMenuBehaviour.GetComponentsInChildren<TextMeshPro>().Do(tmp => tmp.sortingOrder = 40);
    }

    /// <summary>
    /// Modオプション画面に何かアクションを起こすボタンを追加します
    /// </summary>
    /// <param name="name">ボタンラベルの翻訳キーとボタンのオブジェクト名</param>
    /// <param name="onClickAction">クリック時に発火するアクション</param>
    /// <param name="optionsMenuBehaviour">OptionsMenuBehaviourのインスタンス</param>
    /// <returns>作成したアイテム</returns>
    public static ClientActionItem Create(
        string name,
        Action onClickAction,
        OptionsMenuBehaviour optionsMenuBehaviour,
        bool debugonly = false,
        bool showTooltip = false)
    {
        return new(name, optionsMenuBehaviour, debugonly, showTooltip)
        {
            OnClickAction = onClickAction
        };
    }

    public void OnClick()
    {
        OnClickAction?.Invoke();
    }

    public static void ChangeLanguege()
    {
        var optmenu = GameObject.Find("OptionsMenu");
        var generaltab = "GeneralTab";
        var vanillaoptbtn = optmenu.transform.Find($"{generaltab}/VanillaOptions");
        var vanillabg = optmenu.transform.Find($"VanillaOptionBackground");
        var vanillaopts = vanillabg.GetComponentsInChildren<ToggleButtonBehaviour>();
        var vanillatxt = vanillabg.transform.FindChild("VanillaText");
        var modoptbtn = optmenu.transform.Find($"{generaltab}/TOH-FOptions");
        var modbg = optmenu.transform.Find($"CustomBackground");
        var modopts = modbg.GetComponentsInChildren<ToggleButtonBehaviour>();
        VanillaOptionsButton = vanillaoptbtn.GetComponent<ToggleButtonBehaviour>();
        VanillaOptionsButton.Text.text = Translator.GetString("VanillaOptions");
        VanillaOptionBackground = vanillabg.GetComponent<SpriteRenderer>();
        VanillaText = vanillatxt.GetComponent<TextMeshPro>();
        VanillaText.text = Translator.GetString("VanillaOptions");
        ModOptionsButton = modoptbtn.GetComponent<ToggleButtonBehaviour>();
        ModOptionsButton.Text.text = string.Format(Translator.GetString("ModOptions"), Main.ForkId);
        CustomBackground = modbg.GetComponent<SpriteRenderer>();
        foreach (var vo in vanillaopts) vo.transform.FindChild("Text_TMP").GetComponent<TextMeshPro>().text = Translator.GetString(vo.gameObject.name);
        foreach (var mo in modopts) mo.transform.FindChild("Text_TMP").GetComponent<TextMeshPro>().text = Translator.GetString(mo.gameObject.name);
    }
}