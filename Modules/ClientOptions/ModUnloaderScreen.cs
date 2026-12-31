using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using BepInEx.Unity.IL2CPP.Utils;
using BepInEx.Unity.IL2CPP.Utils.Collections;
using HarmonyLib;
using Hazel;
using InnerNet;
using TMPro;
using TownOfHost.Modules.Extensions;
using TownOfHost.Templates;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace TownOfHost.Modules.ClientOptions;

public static class ModUnloaderScreen
{
    public static SpriteRenderer Popup { get; private set; }
    public static TextMeshPro WarnText { get; private set; }
    public static ToggleButtonBehaviour CancelButton { get; private set; }
    public static ToggleButtonBehaviour UnloadButton { get; private set; }
    public static GameObject Fill { get; private set; }
    public static string UnloadText { get; private set; }
    public static bool IsUnloading { get; private set; }

    private static TextMeshPro _unloadTextComponent;
    private static Coroutine _updateTextCoroutine;
    private static Coroutine _unloadCoroutine;

    private static List<bool> passiveButtonActive;

    public static void Init(OptionsMenuBehaviour optionsMenuBehaviour)
    {
        // Popupの初期化
        Popup = Object.Instantiate(optionsMenuBehaviour.Background, ClientActionItem.CustomBackground.transform);
        Popup.name = "UnloadModPopup";
        Popup.transform.localPosition = new Vector3(0f, 0f, -8f);
        Popup.transform.localScale = new Vector3(0.8f, 0.8f, 1f);
        Popup.gameObject.SetActive(false);

        // 警告テキストの初期化
        WarnText = Object.Instantiate(optionsMenuBehaviour.DisableMouseMovement.Text, Popup.transform);
        WarnText.name = "Warning";
        WarnText.transform.localPosition = new Vector3(0f, 1f, -1f);
        WarnText.transform.localScale = new Vector3(2.5f, 2.5f, 1f);
        WarnText.gameObject.SetActive(true);

        // キャンセルボタンの初期化
        CancelButton = Object.Instantiate(optionsMenuBehaviour.DisableMouseMovement, Popup.transform);
        CancelButton.name = "Cancel";
        CancelButton.transform.localPosition = new Vector3(-1.2f, -1f, -2f);
        CancelButton.Text.text = Translator.GetString("Cancel");

        var cancelPassiveButton = CancelButton.GetComponent<PassiveButton>();
        cancelPassiveButton.OnClick = new();
        cancelPassiveButton.OnClick.AddListener((Action)Hide);
        CancelButton.gameObject.SetActive(true);

        // アンロードボタンの初期化
        UnloadButton = Object.Instantiate(optionsMenuBehaviour.DisableMouseMovement, Popup.transform);
        UnloadButton.name = "Unload";
        UnloadButton.transform.localPosition = new Vector3(1.2f, -1f, -2f);
        UnloadButton.Background.color = UnloadButton.Text.color = Color.red;
        UnloadButton.Text.text = Translator.GetString("Unload");

        var unloadPassiveButton = UnloadButton.GetComponent<PassiveButton>();
        unloadPassiveButton.OnClick = new();
        unloadPassiveButton.OnClick.AddListener((Action)(() => OnUnloadClicked(optionsMenuBehaviour)));
    }

    private static void OnUnloadClicked(OptionsMenuBehaviour optionsMenuBehaviour)
    {
        if (IsUnloading) return;
        IsUnloading = true;

        Popup.gameObject.SetActive(false);
        ClientActionItem.CustomBackground.gameObject.SetActive(false);

        CreateOverlay(optionsMenuBehaviour);
        UnloadText = "Unload...";

        _updateTextCoroutine = EOSManager.Instance.StartCoroutine(UpdateText().SafeWrap().WrapToIl2Cpp());
        _unloadCoroutine = EOSManager.Instance.StartCoroutine(UnloadCoroutine().SafeWrap().WrapToIl2Cpp());
    }

    private static void CreateOverlay(OptionsMenuBehaviour optionsMenuBehaviour)
    {
        Fill = new GameObject("UnloadInputBlocker");
        Fill.transform.SetParent(optionsMenuBehaviour.transform, false);
        Fill.transform.localPosition = new Vector3(0f, 0f, -30f);
        Fill.SetActive(true);

        // 背景生成
        var sr = Fill.AddComponent<SpriteRenderer>();
        sr.color = new Color(0f, 0f, 0f, 0.7f);

        var tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, Color.white);
        tex.Apply();

        sr.sprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 100f);
        sr.drawMode = SpriteDrawMode.Sliced;
        sr.size = new Vector2(20f, 20f);
        sr.sortingOrder = 700;

        // アンロードテキスト生成
        _unloadTextComponent = TMPTemplate.Create("UnloadText", UnloadText, setActive: true, parent: Fill.transform);
        _unloadTextComponent.transform.localPosition = new Vector3(0f, 0f, -1f);
        _unloadTextComponent.transform.localScale = new Vector3(2f, 2f, 1f);
        _unloadTextComponent.alignment = TextAlignmentOptions.Center;

        var textRenderer = _unloadTextComponent.GetComponent<Renderer>();
        textRenderer.sortingLayerID = sr.sortingLayerID;
        textRenderer.sortingOrder = 800;

        // 入力防止コライダーとボタン
        var collider = Fill.AddComponent<BoxCollider2D>();
        collider.isTrigger = true;
        collider.size = new Vector2(50f, 50f);

        var blocker = Fill.AddComponent<PassiveButton>();
        blocker.OnClick = new();
        blocker.OnMouseOver = new();
        blocker.OnMouseOut = new();

        passiveButtonActive = new();
        // 他のボタンを無効化
        foreach (var btn in Object.FindObjectsOfType<PassiveButton>().OrderBy(btn => btn.name))
        {
            if (btn != blocker)
            {
                passiveButtonActive.Add(btn.enabled);
                btn.SetButtonEnableState(false);
            }
        }
    }

    private static IEnumerator UpdateText()
    {
        while (IsUnloading)
        {
            if (Fill == null) yield break;

            if (_unloadTextComponent != null)
            {
                _unloadTextComponent.text = $"Unloading Mod...\n<size=60%><color=#808080>" + UnloadText + "</color></size>";
            }

            yield return null;
        }
    }

    private static IEnumerator UnloadCoroutine()
    {
        yield return null;
        Logger.Info("ModをUnloadします", nameof(ModUnloaderScreen));

        SendUnloadRpc();
        yield return null;

        var allPatches = Harmony.GetAllPatchedMethods();
        int totalPatchCount = 0;
        foreach (var original in allPatches)
        {
            var info = Harmony.GetPatchInfo(original);
            if (info == null) continue;

            totalPatchCount += info.Prefixes.Count;
            totalPatchCount += info.Postfixes.Count;
            totalPatchCount += info.Transpilers.Count;
            totalPatchCount += info.Finalizers.Count;
        }
        var count = 0;
        foreach (var original in allPatches)
        {
            var info = Harmony.GetPatchInfo(original);
            if (info == null) continue;

            var patchGroups = new (ReadOnlyCollection<Patch> Patches, string Name)[]
            {
                (info.Prefixes, "Prefix"),
                (info.Postfixes, "Postfix"),
                (info.Transpilers, "Transpiler"),
                (info.Finalizers, "Finalizer")
            };

            foreach (var (patches, name) in patchGroups)
            {
                foreach (var patch in patches)
                {
                    Main.Instance.Harmony.Unpatch(original, patch.PatchMethod);
                    count++;
                    UnloadText = $"Unpatch Harmony {name} ({count}/{totalPatchCount})";
                    yield return null;
                }
            }
        }

        UnloadText = "Unload Mod...";
        yield return null;
        Main.Instance.Unload();
        yield return new WaitForSeconds(0.3f);

        UnloadText = "Cleaning up...";
        yield return null;
        CleanUp();

        if (GameStates.IsNotJoined)
        {
            SceneManager.LoadScene("MainMenu");
        }
        else
        {
            var _count = 0;
            foreach (var btn in Object.FindObjectsOfType<PassiveButton>().OrderBy(btn => btn.name))
            {
                if (btn.name != "UnloadInputBlocker") btn.SetButtonEnableState(passiveButtonActive[_count++]);
            }
        }
    }

    public static void Unload()
    {
        if (IsUnloading) return;
        IsUnloading = true;

        Logger.Info("ModをUnloadします", nameof(ModUnloaderScreen));

        SendUnloadRpc();

        Main.Instance.Harmony.UnpatchSelf();
        Main.Instance.Unload();

        IsUnloading = false;
    }

    public static void Show()
    {
        if (Popup == null) return;

        Popup.gameObject.SetActive(true);

        if (AmongUsClient.Instance.GameState == InnerNetClient.GameStates.Started)
        {
            WarnText.text = Translator.GetString("CannotUnloadDuringGame");
            UnloadButton.gameObject.SetActive(false);
        }
        else
        {
            WarnText.text = Translator.GetString("UnloadWarning");
            UnloadButton.gameObject.SetActive(true);
        }
    }

    public static void Hide()
    {
        if (Popup != null) Popup.gameObject.SetActive(false);
    }


    private static void SendUnloadRpc()
    {
        if (GameStates.IsModHost && !GameStates.IsNotJoined)
        {
            var writer = AmongUsClient.Instance.StartRpcImmediately(
                PlayerControl.LocalPlayer.NetId,
                (byte)CustomRPC.ModUnload,
                SendOption.Reliable);

            AmongUsClient.Instance.FinishRpcImmediately(writer);
        }
    }

    private static void CleanUp()
    {
        IsUnloading = false;

        if (_updateTextCoroutine != null)
        {
            EOSManager.Instance.StopCoroutine(_updateTextCoroutine);
            _updateTextCoroutine = null;
        }

        if (Fill != null)
        {
            Object.Destroy(Fill);
            Fill = null;
            _unloadTextComponent = null;
        }
    }
}