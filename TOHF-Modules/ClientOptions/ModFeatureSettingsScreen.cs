using System;
using System.Collections.Generic;
using System.IO;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static TownOfHost.Modules.ClientOptions.ModFeatureSettingsScreen;
using static TownOfHost.SaveStatistics;
using Object = UnityEngine.Object;

namespace TownOfHost.Modules.ClientOptions;

public enum ModFeatures
{
    // メインメニュー
    MainMenuCrewmates,
    MainMenuCrewmatesDragAndThrow,
    MainMenuBackground,
    // ローカル画面
    CustomizeMatchmakingMenu,
    // ロビー
    CustomizeLobbyInfoPanel,
    CustomizeLobbyRulesPopOutWindow,
    // イントロ
    CustomizeIntro,
    // アウトロ
    CustomizeOutro,
    OutroDisplayLastResult,
}
public static class ModFeatureSettingsScreen
{
    static TransitionOpen TranstionOpen;
    static Button.ButtonClickedEvent CloseEvent;

    public static GameObject SettingsScreen { get; private set; }
    public static SpriteRenderer Popup { get; private set; }
    public static SpriteRenderer Tint { get; private set; }
    public static Dictionary<ModFeatures, ToggleButtonBehaviour> Buttons { get; private set; }
    public static Dictionary<ModFeatures, bool> FeatureEnabled { get; set; }
    public static void Init(OptionsMenuBehaviour optionsMenuBehaviour)
    {
        TranstionOpen = optionsMenuBehaviour.GetComponent<TransitionOpen>();
        CloseEvent = TranstionOpen.OnClose;

        SettingsScreen = new("ModFeatureSettingsScreen");
        _ = new LateTask(() => SettingsScreen.transform.localPosition = new(0f, 0f, -8f), 0.01f);
        SettingsScreen.transform.parent = ClientActionItem.CustomBackground.transform;
        SettingsScreen.gameObject.SetActive(false);

        Transform parent = SettingsScreen.transform;
        Popup = Object.Instantiate(optionsMenuBehaviour.Background, parent);
        Popup.name = "ModFeatureSettingsPopup";
        Popup.transform.localPosition = new(0f, 0f, 0f);
        Popup.size = new(6f, 3.5f);
        Popup.gameObject.SetActive(true);
        var boxcollider = Popup.GetComponent<BoxCollider2D>();
        boxcollider.size = new(6f, 8f);

        if (!GameStates.IsLobby && !GameStates.IsInGame)
        {
            Tint = Object.Instantiate(optionsMenuBehaviour.transform.FindChild("Tint").GetComponent<SpriteRenderer>(), parent);
            Tint.name = "Tint";
            Tint.transform.localPosition = new(0f, 0f, 1f);
            Tint.gameObject.SetActive(true);
        }

        {
            var closeButton = Object.Instantiate(optionsMenuBehaviour.DisableMouseMovement, parent);
            closeButton.Background.color = Color.white;
            closeButton.transform.localPosition = new(2.9329f, 1.6681f, -1f);
            closeButton.transform.FindChild("ButtonHighlight").gameObject.SetActive(false);

            var bgTr = closeButton.transform.FindChild("Background");
            var bg = bgTr ? bgTr.GetComponent<SpriteRenderer>() : null;
            if (bg) bg.size = new(0.5f, 0.5f);

            var col = closeButton.GetComponent<BoxCollider2D>();
            if (col) col.size = new(0.5f, 0.5f);

            var textTr = closeButton.transform.FindChild("Text_TMP");
            var text = textTr ? textTr.GetComponent<TextMeshPro>() : null;
            if (text)
            {
                text.text = "<size=500%>x</size><size=20%> </size><size=0%>あ</size>\n<size=70%>\n</size>";
            }

            var passiveButton = closeButton.GetComponent<PassiveButton>();
            passiveButton.OnClick = new();
            passiveButton.OnClick.AddListener((Action)Hide);
            passiveButton.OnMouseOver.AddListener((Action)(() =>
            {
                closeButton.Background.color = text.color = Palette.AcceptedGreen;
            }));
            passiveButton.OnMouseOut.AddListener((Action)(() =>
            {
                closeButton.Background.color = text.color = Color.white;
            }));
        }

        Buttons = new();
        var numItems = 0;
        foreach (ModFeatures feature in EnumHelper.GetAllValues<ModFeatures>())
        {
            var name = feature.ToString();
            // ボタン作成
            var ToggleButton = Object.Instantiate(optionsMenuBehaviour.DisableMouseMovement, parent);
            ToggleButton.transform.localScale = new(0.6f, 0.6f, ToggleButton.transform.localScale.z);
            ToggleButton.transform.localPosition = new Vector3(
                   // 左 → 右
                   numItems % 4 == 0 ? -2.03f : numItems % 4 == 1 ? -0.67f : numItems % 4 == 2 ? 0.69f : 2.05f,
                   1.3f - (0.3f * (numItems / 4)),
                    -6f);
            ToggleButton.name = name;
            ToggleButton.Text.text = Translator.GetString("ModFeatures." + name);
            ToggleButton.Background.color = FeatureEnabled[feature] ? Palette.AcceptedGreen : Color.red;

            var passiveButton = ToggleButton.GetComponent<PassiveButton>();
            passiveButton.OnClick = new();
            passiveButton.OnClick.AddListener((Action)(() =>
            {
                FeatureEnabled[feature] = !FeatureEnabled[feature];
                if (!FeatureEnabled[feature]) ToggleButton.Background.color = Color.red;
                else ToggleButton.Background.color = Palette.AcceptedGreen;

                SaveAndLoadModFeatureSettings.Save();
            }));
            passiveButton.OnMouseOver.AddListener((Action)(() => ToolTip.Show2(passiveButton, Translator.GetString($"{"ModFeatures." + name}Info"), null, 0.1f)));
            passiveButton.OnMouseOut.AddListener((Action)ToolTip.Hide2);

            numItems++;
        }
    }

    public static void Show()
    {
        SettingsScreen.gameObject.SetActive(true);
    }

    public static void Hide()
    {
        SettingsScreen.gameObject.SetActive(false);
    }

    public static bool IsEnabled(this ModFeatures feature)
    {
        if (FeatureEnabled?.TryGetValue(feature, out bool result) ?? false) return result;
        return true;
    }
}

public static class SaveAndLoadModFeatureSettings
{
    private static readonly string PATH = Main.BaseDirectory + "/System/ModFeatureSettings.txt";

    public static void Save()
    {
        try
        {
            using var fs = new FileStream(
                PATH,
                FileMode.Create,
                FileAccess.Write,
                FileShare.Read);

            using var bw = new BinaryWriter(fs);

            bw.Write(1);

            foreach (var data in FeatureEnabled)
            {
                bw.Write((ushort)data.Key);
                bw.Write(data.Value);
            }
        }
        catch (Exception ex)
        {
            Logger.Error($"ModFeatureSettings.txtのセーブに失敗: {ex}", "SaveAndLoadModFeatureSettings");
        }
    }

    public static Dictionary<ModFeatures, bool> Load()
    {
        try
        {
            FeatureEnabled = new();
            SetLogFolder();
            if (!File.Exists(PATH))
            {
                EnumHelper.GetAllValues<ModFeatures>().Do(feature => FeatureEnabled[feature] = true);
                Save();
            }

            using var fs = File.OpenRead(PATH);
            using var br = new BinaryReader(fs);

            if (fs.Length < sizeof(int)) return new();

            Dictionary<ModFeatures, bool> dict = new();
            var format = br.ReadInt32();
            while (fs.Position + sizeof(ushort) + sizeof(bool) <= fs.Length)
            {
                var feature = (ModFeatures)br.ReadUInt16();
                var enabled = br.ReadBoolean();
                dict[feature] = enabled;
            }

            foreach (var feature in EnumHelper.GetAllValues<ModFeatures>())
            {
                dict.TryAdd(feature, true);
            }

            return dict;
        }
        catch (Exception ex)
        {
            Logger.Error($"ModFeatureSettings.txtの読み込みに失敗: {ex.Message}", "SaveAndLoadModFeatureSettings");
        }
        return null;
    }
}