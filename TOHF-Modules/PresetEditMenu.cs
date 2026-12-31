using System.Linq;
using TMPro;
using UnityEngine;
using static TownOfHost.Translator;

namespace TownOfHost.Modules;
public static class PresetEditMenu
{
    public static bool IsShowMenu = false;
    public static SpriteRenderer CustomBackground { get; private set; }//背景
    public static GameObject Fill { get; private set; } // 周りを暗くするやつ
    public static FreeChatInputField ChatField { get; private set; }

    public static void CreatePresetEditMenu(Transform tabtransform)
    {
        OptionsMenuBehaviour menuBehaviour = HudManager.Instance.GameMenu;
        if (CustomBackground is null)
        {
            var mouseMoveToggle = menuBehaviour.DisableMouseMovement;

            CustomBackground = Object.Instantiate(GameObject.Find("Main Camera/PlayerOptionsMenu(Clone)/PanelSprite").GetComponent<SpriteRenderer>(), tabtransform.parent);
            CustomBackground.name = "PresetEditMenu";
            CustomBackground.transform.localScale = new(0.572f * 0.5f, 0.528f * 0.5f, 1f);
            CustomBackground.transform.localPosition = new Vector3(0, 0, -500);
            CustomBackground.gameObject.SetActive(false);

            CustomBackground.transform.FindChild("LeftSideTint").gameObject.SetActive(false);
            CustomBackground.transform.FindChild("ToolTip").gameObject.SetActive(false);

            var neutralgo = new GameObject("NeutralRoot");
            var neutral = neutralgo.transform;
            neutral.SetParent(CustomBackground.transform, false);

            var baseLossy = CustomBackground.transform.lossyScale;

            float ix = 1.5f / baseLossy.x * 0.88f;
            float iy = 0.88f / baseLossy.y * 0.88f;
            float iz = 1f / baseLossy.z;
            neutral.SetLocalY(neutral.localPosition.y - 0.15f);
            neutral.localScale = new(ix, iy, iz);

            Transform contentRoot = neutral;

            Fill = Object.Instantiate(
                        GameObject.Find("Main Camera/PlayerOptionsMenu(Clone)/MainArea/PRESETS TABS/ConfirmPopUp/Fill"),
                        contentRoot
                        );
            Fill.transform.SetLocalZ(20f);
            Fill.GetComponent<SpriteRenderer>().sortingOrder = 0;

            // CloseButton
            var closeButton = Object.Instantiate(mouseMoveToggle, contentRoot);
            closeButton.transform.localPosition = new(-1.46f, 1.19f, -6f); // 補正不要
            closeButton.transform.localScale = new(0.5f * 0.7f, 0.9f * 0.7f, 1f); // 補正不要
            closeButton.name = "Close";
            closeButton.Text.text = GetString("Close");
            closeButton.Background.color = Palette.DisabledGrey;
            var closePassiveButton = closeButton.GetComponent<PassiveButton>();
            closePassiveButton.OnClick = new();
            closePassiveButton.OnClick.AddListener(new System.Action(() =>
            {
                CallEsc();
            }));

            // ChatField
            ChatField = Object.Instantiate(HudManager.Instance.Chat.freeChatField, contentRoot);
            ChatField.gameObject.name = "ChatField";
            ChatField.transform.localPosition = new(0f, 0.58f, -5f);
            ChatField.transform.localScale = new(0.5f, 1f, 1f);
            ChatField.submitButton.enabled = true;
            ChatField.submitButton.OnPressed = (System.Action)(() =>
            {
                if (ChatField.textArea.text != "")
                {
                    var pr = OptionItem.AllOptions.Where(op => op.Id == 0).FirstOrDefault();
                    switch (pr.CurrentValue)
                    {
                        case 0: Main.Preset1.Value = ChatField.textArea.text; break;
                        case 1: Main.Preset2.Value = ChatField.textArea.text; break;
                        case 2: Main.Preset3.Value = ChatField.textArea.text; break;
                        case 3: Main.Preset4.Value = ChatField.textArea.text; break;
                        case 4: Main.Preset5.Value = ChatField.textArea.text; break;
                        case 5: Main.Preset6.Value = ChatField.textArea.text; break;
                        case 6: Main.Preset7.Value = ChatField.textArea.text; break;
                    }

                    CallEsc();
                }
            });
            ChatField.submitButton.transform.localPosition = new(-0.89f, -1.21f, -0.1f);
            ChatField.submitButton.transform.localScale = new(2f, 2f, 1f);
            ChatField.submitButton.transform.FindChild("Text").GetComponent<TextMeshPro>().text = "Apply".GetString();
            var charcounter = ChatField.transform.FindChild("CharCounter (TMP)").GetComponent<TextMeshPro>();
            charcounter.color = Color.white;
            charcounter.text = "0/20";
            ChatField.textArea.characterLimit = 20;
            ChatField.textArea.Clear();
        }

        IsShowMenu = true;
        CustomBackground?.gameObject.SetActive(true);
    }

    public static void Update()
    {
        if (IsShowMenu)
        {
            ChatField?.transform.localPosition = new(0f, 0.58f, -5f);
            ChatField?.transform.localScale = new(0.5f, 1f, 1f);
            ChatField?.submitButton.transform.localPosition = new(-0.89f, -1.21f, -0.1f);
            ChatField?.submitButton.transform.FindChild("Text").GetComponent<TextMeshPro>().text = "Apply".GetString();
        }
    }

    public static bool CallEsc(bool IsPrefix = false)
    {
        if (CustomBackground?.gameObject is not null) Object.Destroy(CustomBackground.gameObject);

        CustomBackground = null;
        var old = IsShowMenu;
        if (IsPrefix is false) IsShowMenu = false;
        return old;
    }
}
