using System;
using System.IO;
using System.Linq;
using System.Text;
using BepInEx.Unity.IL2CPP.Utils.Collections;
using TMPro;
using TownOfHost.Modules.Extensions;
using TownOfHost.Templates;
using UnityEngine;

namespace TownOfHost;

public static class RegisterWindow
{
    public static TextMeshPro GuideText;
    public static TextMeshPro StepGuideText;
    public static SimpleButton PasteButton;
    public static TextMeshPro PasteText;
    public static SimpleButton CreateApiKeyButton;
    public static TextMeshPro ResultText;
    private static string PastedToken;
    // Save
    public static readonly string PATH = $"{Application.persistentDataPath}/TownOfHost-Fun/APIKey.txt";
    public const int HEADER = 0x544F4846;
    public const int FORMAT = 1;


    public static void CreateMenu(MainMenuManager mainmenumanager)
    {
        if (GuideText == null)
        {
            GuideText = TMPTemplate.Create(
                "GuideText",
                "RegisterGuide".GetString(),
                Color.white,
                2f,
                alignment: TextAlignmentOptions.Top,
                parent: mainmenumanager.screenTint.transform
                );
            GuideText.transform.localPosition = new(0.2563f, 1.7576f, 0f);
        }
        GuideText.gameObject.SetActive(false);
        if (StepGuideText == null)
        {
            StepGuideText = TMPTemplate.Create(
                "StepGuideText",
                "RegisterStepGuide".GetString(),
                Color.white,
                1.5f,
                alignment: TextAlignmentOptions.TopLeft,
                parent: mainmenumanager.screenTint.transform
                );
            StepGuideText.transform.localPosition = new(-0.9655f, -1.1843f, 0f);
        }
        StepGuideText.gameObject.SetActive(false);
        if (SimpleButton.IsNullOrDestroyed(PasteButton))
        {
            PasteButton = MainMenuManagerPatch.CreateSimpleButton(
                 "PasteButton",
                    new Vector3(0.2563f, 0.3136f, -5f),
                    new Color32(0, 202, 255, byte.MaxValue),
                    new Color32(60, 255, 255, byte.MaxValue),
                    () =>
                    {
                        PastedToken = GUIUtility.systemCopyBuffer;
                        PasteText.text = "Register_Pasted".GetString() + (PastedToken.Length >= 10 ? PastedToken[..10] + new string('*', PastedToken.Length - 10) : PastedToken);
                    },
                    "Register_Paste".GetString(),
                    transform: mainmenumanager.screenTint.transform
                );
        }
        PasteButton.Button.gameObject.SetActive(false);
        if (PasteText == null)
        {
            PasteText = TMPTemplate.Create(
                "PasteText",
                "",
                Color.white,
                1.5f,
                alignment: TextAlignmentOptions.Bottom,
                parent: mainmenumanager.screenTint.transform
                );
            PasteText.transform.localPosition = new(0.2563f, 0.6748f, 0f);
        }
        PasteText.gameObject.SetActive(false);
        if (SimpleButton.IsNullOrDestroyed(CreateApiKeyButton))
        {
            CreateApiKeyButton = MainMenuManagerPatch.CreateSimpleButton(
                 "CreateAPIKeyButton",
                    new Vector3(0.2563f, -0.7746f, -5f),
                    new Color32(0, 202, 255, byte.MaxValue),
                    new Color32(60, 255, 255, byte.MaxValue),
                    () => SendRequest(),
                    "Register_CreateAPIKey".GetString(),
                    transform: mainmenumanager.screenTint.transform
                );
            CreateApiKeyButton.Button.transform.localScale *= 1.2f;
        }
        CreateApiKeyButton.Button.gameObject.SetActive(false);
        if (ResultText == null)
        {
            ResultText = TMPTemplate.Create(
                "CreateApiKeyResultText",
                "",
                Color.white,
                1.5f,
                alignment: TextAlignmentOptions.Top,
                parent: mainmenumanager.screenTint.transform
                );
            ResultText.transform.localPosition = new(0.2563f, 0f, 0f);
        }
        ResultText.gameObject.SetActive(false);
    }
    public static void Show()
    {
        GuideText.gameObject.SetActive(true);
        StepGuideText.gameObject.SetActive(true);
        PasteButton.Button.gameObject.SetActive(true);
        PasteText.gameObject.SetActive(true);
        CreateApiKeyButton.Button.gameObject.SetActive(true);
        ResultText.gameObject.SetActive(true);
    }
    public static void Hide()
    {
        if (GuideText != null && !GuideText.IsDestroyedOrNull()) GuideText.gameObject.SetActive(false);
        if (StepGuideText != null && !StepGuideText.IsDestroyedOrNull()) StepGuideText.gameObject.SetActive(false);
        if (PasteButton != null && !SimpleButton.IsNullOrDestroyed(PasteButton)) PasteButton.Button.gameObject.SetActive(false);
        if (PasteText != null && !PasteText.IsDestroyedOrNull()) PasteText.gameObject.SetActive(false);
        if (CreateApiKeyButton != null && !SimpleButton.IsNullOrDestroyed(CreateApiKeyButton)) CreateApiKeyButton.Button.gameObject.SetActive(false);
        if (ResultText != null && !ResultText.IsDestroyedOrNull()) ResultText.gameObject.SetActive(false);
    }

    private static void SendRequest()
    {
        try
        {
            DisplayResult("RequestSending".GetString());
            if (PastedToken == "" || PastedToken == null)
            {
                DisplayResult("RequestFailed".GetString() + "RequiredToken".GetString());
                return;
            }
            if (PastedToken.Length < 40 || PastedToken.Length > 40 || !PastedToken.All(char.IsLetterOrDigit))
            {
                DisplayResult("RequestFailed".GetString() + "InvalidToken".GetString());
                return;
            }
            EOSManager.Instance.StartCoroutine(
            RequestSender.SendRegisterRequest(new RequestSender.RegisterData()
            {
                friendCode = EOSManager.Instance.FriendCode,
                token = PastedToken
            }, (bool ok, string result) =>
            {
                if (!ok)
                {
                    DisplayResult("RequestFailed".GetString() + ("RequestFailed_" + result).GetString());
                    return;
                }
                // ファイルを削除/保存
                {
                    // 削除
                    var dir = Path.GetDirectoryName(PATH);
                    Directory.CreateDirectory(dir);
                    if (File.Exists(PATH))
                    {
                        File.SetAttributes(PATH, FileAttributes.Normal);
                        File.Delete(PATH);
                    }
                    // 保存
                    using (var fs = new FileStream(PATH, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                    using (var bw = new BinaryWriter(fs))
                    {
                        bw.Write(HEADER);
                        bw.Write(FORMAT);

                        var keyBytes = Encoding.Unicode.GetBytes(result);
                        bw.Write(keyBytes.Length);
                        bw.Write(keyBytes);
                    }
                    File.SetAttributes(PATH, FileAttributes.Hidden);
                }
                DisplayResult("RequestSuccess".GetString() + "ApiKeyCreated".GetString());
            }).SafeWrap().WrapToIl2Cpp()
            );
        }
        catch (Exception ex)
        {
            DisplayResult("RequestFailed".GetString() + string.Format("RequestFailedModError".GetString(), ex));
        }
    }

    private static void DisplayResult(string text)
    {
        Logger.Info(text, "RegisterWindow");
        ResultText.text = text;
    }
}
