using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using BepInEx.Unity.IL2CPP.Utils.Collections;
using HarmonyLib;
using TMPro;
using TownOfHost.Modules;
using TownOfHost.Modules.ClientOptions;
using TownOfHost.Modules.Extensions;
using TownOfHost.Templates;
using UnityEngine;
using static TownOfHost.ModColors;
using static TownOfHost.Translator;
using IEnumerator = System.Collections.IEnumerator;
using Object = UnityEngine.Object;

namespace TownOfHost
{
    [HarmonyPatch]
    public static class CredentialsPatch
    {
        public static SpriteRenderer TohfLogo { get; private set; }
        public static SpriteRenderer[] VersionSprites { get; private set; }
        public static GameObject MenuBackground { get; private set; }
        private static TextMeshPro pingTrackerCredential = null;
        private static AspectPosition pingTrackerCredentialAspectPos = null;
        private static float deltaTime = 0.0f;
        public static bool a = false;
        public static List<float> fpss = new();

        [HarmonyPatch(typeof(PingTracker), nameof(PingTracker.Update))]
        class PingTrackerUpdatePatch
        {
            static StringBuilder sb = new();
            static StringBuilder exSb = new();
            static void Postfix(PingTracker __instance)
            {
                if (pingTrackerCredential == null)
                {
                    var uselessPingTracker = Object.Instantiate(__instance, __instance.transform.parent);
                    pingTrackerCredential = uselessPingTracker.GetComponent<TextMeshPro>();
                    Object.Destroy(uselessPingTracker);
                    pingTrackerCredential.alignment = TextAlignmentOptions.TopRight;
                    pingTrackerCredential.rectTransform.pivot = new(1f, 0.7f);  // 中心を右上角に設定
                    pingTrackerCredentialAspectPos = pingTrackerCredential.GetComponent<AspectPosition>();
                    pingTrackerCredentialAspectPos.Alignment = AspectPosition.EdgeAlignments.RightTop;
                    pingTrackerCredential.gameObject.name = "CredentialText";

                    if (GameStates.IsFreePlay && !uselessPingTracker.gameObject.active)
                        uselessPingTracker.gameObject.SetActive(true);
                }
                if (pingTrackerCredentialAspectPos)
                {
                    pingTrackerCredentialAspectPos.DistanceFromEdge = DestroyableSingleton<HudManager>.InstanceExists && DestroyableSingleton<HudManager>.Instance.Chat.chatButton.gameObject.active
                        ? new(2.5f, 0, 0)
                        : new(1.8f, 0, 0);
                }

                if ((FixedUpdatePatch.timer is 1 && GameStates.InGame) || GameStates.IsLobby || GameStates.IsFreePlay)
                {
                    sb.Clear();

                    sb.Append("\r\n").Append($"{Main.ColorModNameCode} v{Main.PluginShowVersionWithDebugNumber}");
                    if (Main.DebugVersion) sb.Append($"<{Main.ModColor}>☆Debug☆</color>");

                    if (!GameStates.IsFreePlay)
                    {
#if DEBUG
                        sb.Append($"\r\n").Append(Utils.ColorString(Color.yellow, "> DEBUG BUILD <"));
#endif
                        if (!string.IsNullOrEmpty(Main.EarlyDistributionTarget)) sb.Append($"\r\n").Append(Utils.ColorString(Color.cyan, $"* EARLY DISTRIBUTION TO {Main.EarlyDistributionTarget.ToUpper()} *"));

                        if ((Options.NoGameEnd.OptionMeGetBool() && GameStates.IsLobby) || (Main.DontGameSet && !GameStates.IsLobby)) sb.Append($"\r\n").Append(Utils.ColorString(Color.red, GetString("NoGameEnd")));

                        switch (Options.CurrentGameMode)
                        {
                            case CustomGameMode.StandardHAS: sb.Append($"\r\n").Append(Utils.ColorString(Color.yellow, GetString("StandardHAS"))); break;
                            case CustomGameMode.HideAndSeek: sb.Append($"\r\n").Append(Utils.ColorString(Color.red, GetString("HideAndSeek"))); break;
                            case CustomGameMode.TaskBattle: sb.Append($"\r\n").Append(Utils.ColorString(Color.cyan, GetString("TaskBattle"))); break;
                            case CustomGameMode.SuddenDeath: sb.Append("\r\n").Append(Utils.ColorString(UtilsRoleText.GetRoleColor(CustomRoles.Comebacker), GetString("SuddenDeathMode"))); break;
                            case CustomGameMode.MurderMystery: sb.Append("\r\n").Append($"<#1a389c>{GetString("MurderMystery")}"); break;
                        }
                        if (Options.EnableGM.OptionMeGetBool()) sb.Append($"\r\n").Append(Utils.ColorString(UtilsRoleText.GetRoleColor(CustomRoles.GM), GetString("GM")));
                        if (!GameStates.IsModHost) sb.Append($"\r\n").Append(Utils.ColorString(Color.red, GetString("Warning.NoModHost")));
                        if (DebugModeManager.IsDebugMode)
                        {
                            sb.Append("\r\n");
                            sb.Append(DebugModeManager.EnableTOHfDebugMode.OptionMeGetBool() ? "<#0066de>DebugMode</color>" : Utils.ColorString(Color.green, "デバッグモード"));
                        }


                        exSb.Clear();

                        // #ffef39
                        if (Options.ExHideChatCommand.GetBool())
                            exSb.Append($"<#ffdfaf>Ⓗ</color> ");
                        if (Options.ExAftermeetingflash.GetBool())
                            exSb.Append($"<#d62c12>Ⓚ</color> ");
                        if (Options.FixSpawnPacketSize.GetBool())
                            exSb.Append($"<#ffef39>Ⓟ</color> ");
                        if (Options.ExRpcWeightR.GetBool())
                            exSb.Append($"<#3d83c5>Ⓡ</color> ");

                        if (exSb.Length > 0)
                        {
                            sb.Append("\r\n<size=50%>").Append(exSb).Append("</size>");
                        }
                    }
                    else if (CustomSpawnEditor.ActiveEditMode)
                    {
                        sb.Append($"\r\n").Append(Utils.ColorString(Color.cyan, GetString("ED.CSE")));
                    }

                    if (GameStates.IsLobby)
                    {
                        if (Options.IsStandardHAS && !CustomRoles.Sheriff.IsEnable() && !CustomRoles.SerialKiller.IsEnable() && CustomRoles.Egoist.IsEnable())
                            sb.Append($"\r\n").Append(Utils.ColorString(Color.red, GetString("Warning.EgoistCannotWin")));
                    }

                    pingTrackerCredential.text = sb.ToString();
                }
#if DEBUG
                if (Main.ViewPingDetails.Value)
                {
                    var serverName = GameStates.IsOnlineGame ? (Main.IsCs() ? ServerManager.Instance.CurrentRegion.Name : GetString(ServerManager.Instance.CurrentRegion.TranslateName)) : "ローカル";

                    // Tohk
                    // ?
                    var deltaTime = 0f;

                    deltaTime += (Time.unscaledDeltaTime - deltaTime) * 0.1f;
                    float fps = 1.0f / deltaTime;
                    __instance.text.text += $"({AmongUsClient.Instance.Ping / 1000f}秒/{serverName}/FPS: {Mathf.Ceil(fps)})";
                    __instance.text.alignment = TextAlignmentOptions.Top;
                    if (a) fpss.Add(fps);
                }
                else __instance.text.alignment = TextAlignmentOptions.TopLeft;
#endif
            }
        }
        public static string Subver;
        [HarmonyPatch(typeof(VersionShower), nameof(VersionShower.Start))]
        public class VersionShowerStartPatch
        {
            public static TextMeshPro SpecialEventText;
            public static List<string> w = new();

            static void Postfix(VersionShower __instance)
            {
                if (!__instance) return;
                TMPTemplate.SetBase(__instance.text);
                __instance.text.text = $"AU: {__instance.text.text.Replace("build num: ", "")}　Mod: v{Main.PluginVersionWithDebugNumber} ({ThisAssembly.Git.Commits})";

                CreateText();

                ErrorText.Create(__instance.text);
                if (Main.hasArgumentException && ErrorText.Instance != null)
                {
                    ErrorText.Instance.AddError(ErrorCode.Main_DictionaryError);
                }

                VersionChecker.Check();
#if DEBUG
                if (OptionItem.IdDuplicated)
                {
                    ErrorText.Instance?.AddError(ErrorCode.OptionIDDuplicate);
                }
#endif

                if (SpecialEventText == null && TohfLogo != null)
                {
                    SpecialEventText = TMPTemplate.Create(
                        "SpecialEventText",
                        "",
                        Color.white,
                        alignment: TextAlignmentOptions.Center,
                        parent: TohfLogo.transform);
                    SpecialEventText.name = "SpecialEventText";
                    SpecialEventText.fontSizeMin = 3f;
                    SpecialEventText.transform.localPosition = new Vector3(0f, -1.0f, 0f);
                    SpecialEventText?.gameObject?.SetActive(false);
                }
                if (!SpecialEventText) return;
                SpecialEventText.enabled = TitleLogoPatch.amongUsLogo != null;
                SpecialEventText.color = StringHelper.CodeColor(Main.SubModColor);
                if (Event.IsTOHKBirthday)
                {
                    SpecialEventText.text = Utils.ColorString(StringHelper.CodeColor(UtilsF.TOHK_Color), $"Happy Birthday to <color={UtilsF.TOHK_Color}>{UtilsF.TOHK}</color>!");
                }
                if (Event.IsTOHFBirthday)
                {
                    SpecialEventText.text = Utils.ColorString(StringHelper.CodeColor(UtilsF.TOHK_Color), $"Happy Birthday to <color={Main.ModColor}>{Main.ForkId}</color>!");
                }
                if (Event.IsAmongUsBirthday)
                {
                    SpecialEventText.text = $"Happy Birthday to Among Us!\nIt's been {DateTime.Now.Year - 2018} years this year!";
                }
                else if (Event.IsChristmas && CultureInfo.CurrentCulture.Name == "ja-JP")
                {
                    //このソースコ―ドを見た人へ。口外しないでもらえると嬉しいです...
                    //To anyone who has seen this source code. I would appreciate it if you would keep your mouth shut...
                    SpecialEventText.text = Utils.ColorString(UtilsRoleText.GetRoleColor(CustomRoles.Lovers), $"何とは言いませんが、特別な日ですね。\n<size=15%>\n\n末永く爆発しろ</size>");
                }
                else
                {
                    //ソースコードを見てしまったか...(誰にも言わないでね)
                    //Did you see the source code...? (Don't tell anyone)

                    // アイデア元: TownOfHost_Y様
                    if (w.Count == 0) InitList();

                    SpecialEventText.text = Convert();
                    if (SpecialEventText.text == "SpecialText15".GetString()) SpecialEventText.transform.localPosition = new(3.1f, 1.43f);
                }
                var modWarning = ModCompatibilityChecker.GetWarningText();
                if (!string.IsNullOrEmpty(modWarning))
                {
                    SpecialEventText.text = "<size=50%><b>" + modWarning + "</b></size>";
                    SpecialEventText.outlineWidth = 0.15f;
                    SpecialEventText.outlineColor = StringHelper.CodeColor(Main.ModColor);
                }

                CreateStreameMenu.CreateText();
            }

            public static string Convert()
            {
                var n = w.Where(w => w != SpecialEventText.text).ToList();
                return "<size=50%>" + n[IRandom.Instance.Next(0, n.Count)] + "</size>";
            }

            public static void InitList()
            {
                w = new();
                var specialtextcount = 32;
                for (int i = 1; i < specialtextcount + 1; i++)
                    w.Add(("SpecialText" + i).GetString());

                w.Add("SpecialTextNu".GetString());
                var l = System.DateTime.Now;
                var o = (CustomRoles)IRandom.Instance.Next((int)CustomRoles.BountyHunter, (int)CustomRoles.Dwarf);
                w.Add(string.Format("SpecialTextRecRole".GetString(), UtilsRoleText.GetRoleName(o)));
                var s = GetString("PlayerColor." + (PlayerColor)IRandom.Instance.Next((int)PlayerColor.Red, (int)PlayerColor.Coral));
                w.Add(string.Format("SpecialTextRecColor".GetString(), s));
                List<string> t = new() { "(^-^)", "(^q^)", "(-_-)", ":)", ";)", "((((((:", "{{{(>_<)}}}", "^_____^" };
                var a = t[IRandom.Instance.Next(0, t.Count)];
                w.Add(string.Format("SpecialTextRecKaomoji".GetString(), a));
                w.Add(string.Format("SpecialTextIntroQuiz".GetString(), (o + "Info").GetString()));
                w.Add(string.Format("SpecialTextRoles".GetString(), EnumHelper.GetAllNames<CustomRoles>().Length));
                var h = l.Hour;
                if (h is 5 or 6 or 7 or 8) w.Add("SpecialTextGoodMorning".GetString());
                else if (h is 12) w.Add("SpecialTextLunch".GetString());
                else if (h is 22 or 23 or 24 or 0 or 1 or 2) w.Add("SpecialTextSleep".GetString());
                else w.Add("SpecialTextOther".GetString());
                w.Add(string.Format("SpecialTextPercent".GetString(), (1f / (w.Count + 2f)) * 100f));
                w.Add(string.Format("SpecialTextCount".GetString(), w.Count));
            }
        }

        public static TextMeshPro CreateText()
        {
            var Debugver = "";
            if (Main.DebugVersion) Debugver = $"<{Main.SubModColor}>☆Debug☆</color>";
            Subver = "";
            Main.credentialsText = $"<{Main.ModColor}>{Main.ColorModNameC}</color> v{Main.PluginShowVersionWithDebugNumber}" + Debugver;
#if DEBUG
            if (!GameStates.InGame) Main.credentialsText += $"\n<{Main.ModColor}>{ThisAssembly.Git.Branch}({ThisAssembly.Git.Commit})</color>";
#endif
            var credentials = TMPTemplate.Create(
                "TOHCredentialsText",
                Main.credentialsText,
                fontSize: 2f,
                alignment: TextAlignmentOptions.Right,
                setActive: true);
            credentials.transform.position = new Vector3(2.0819f - 1.0f,
#if DEBUG
                2.79f
#else
                2.69f
#endif
                , -5f);
#if DEBUG
            if (!GameStates.InGame) credentials.transform.position -= new Vector3(0f, 0.1218f, 0f);
#endif
            // アウトライン適用
            credentials.fontMaterial.EnableKeyword("OUTLINE_ON");
            credentials.fontMaterial.SetColor("_OutlineColor", Color.white);
            credentials.fontMaterial.SetFloat("_OutlineWidth", 0.05f);

            if (FindAGameManager._instance)
            {
                credentials.transform.position = new Vector3(2.5f, -2.858f, 5f);
#if DEBUG
                credentials.transform.position += new Vector3(0, 0.185f);
#endif
            }
            return credentials;
        }

        [HarmonyPatch(typeof(MainMenuManager), nameof(MainMenuManager.Start))]
        class TitleLogoPatch
        {
            public static GameObject amongUsLogo;

            [HarmonyPriority(Priority.VeryHigh)]
            static void Postfix(MainMenuManager __instance)
            {
                __instance.StartCoroutine(CreateLogos().SafeWrap().WrapToIl2Cpp());
                IEnumerator CreateLogos()
                {
                    amongUsLogo = GameObject.Find("LOGO-AU");

                    var rightpanel = __instance.gameModeButtons.transform.parent;
                    var logoObject = new GameObject("titleLogo_TOHf");
                    logoObject.SetActive(false);
                    var logoTransform = logoObject.transform;
                    TohfLogo = logoObject.AddComponent<SpriteRenderer>();
                    logoTransform.parent = rightpanel;
                    logoTransform.localPosition = new(0f, 0.15f, 1f);
                    logoTransform.localScale *= 1.0f;
                    yield return null;

                    var backgroundTexture = GameObject.Find("BackgroundTexture");
                    var bgtexturesr = backgroundTexture.GetComponent<SpriteRenderer>();
                    bgtexturesr.color = new(bgtexturesr.color.r, bgtexturesr.color.g, bgtexturesr.color.b, 0.98f);
                    TohfLogo.sprite = UtilsSprite.LoadSprite(Event.April || Event.Special ? AprilManager.GetAprilSpritePath() : "TownOfHost.Resources.TownOfHost-Fun.png", 300f);
                    if (ModCompatibilityChecker.HasOtherMods())
                    {
                        TohfLogo.transform.localScale *= 1.15f;
                    }
                    // 参考: https://github.com/Lotus-AU/LotusContinued/blob/acb1aa0b8a64d0fb62a45dc160ffdfdb27220dcd/src/GUI/Patches/SplashPatch.cs#L389
                    // 背景の宇宙が少し青色になっているのに気が付いた人はいるかな?
                    if (ModFeatures.MainMenuBackground.IsEnabled())
                    {
                        MenuBackground = new("MenuBackground");
                        MenuBackground.transform.localPosition = new Vector3(0f, 0f, 600f);
                        var spriteRenderer = MenuBackground.AddComponent<SpriteRenderer>();
                        spriteRenderer.sprite = UtilsSprite.LoadSprite(Event.April ? AprilManager.GetAprilMenubackgroundPath() : "TownOfHost.Resources.MenuBackground.png", 190f);
                    }
                    // BackgroundTextureのカラーを更新
                    if (Event.April) bgtexturesr.color = new(1f, 1f, 0f, bgtexturesr.color.a);
                    while (!MainMenuManagerPatch.Initialized) yield return null;
                    // バージョンオブジェクト
                    float ConstX = Event.April ? -0.77f : -0.65f;
                    float y = Event.April ? 0.12f : 0.08f;
                    var version = new GameObject("VersionSprite");
                    version.transform.localPosition = new(ConstX, y, 1f);
                    version.transform.parent = logoTransform;
                    var renderer = version.AddComponent<SpriteRenderer>();
                    renderer.sprite = UtilsSprite.LoadSprite("TownOfHost.Resources.Numbers.version.png", 2000f);
                    List<SpriteRenderer> numbers = new();
                    char[] ver = Main.PluginVersion.ToCharArray();
                    var x = 0.30f;
                    for (int i = 1; i < (Main.PluginVersion.Length + 1); i++)
                    {
                        var numberObj = new GameObject($"NumberObject_{i}");
                        numberObj.transform.localPosition = new(ConstX + x, y, 1f);
                        // 次が'.' or 今が'.'
                        x += ver[i - 1] == '.' || (ver.Length > i && ver[i] == '.') ? 0.15f : 0.20f;
                        numberObj.transform.parent = version.transform;
                        var numberRenderer = numberObj.AddComponent<SpriteRenderer>();
                        numberRenderer.sprite = UtilsSprite.LoadSprite($"TownOfHost.Resources.Numbers.{ver[i - 1]}.png", 2000f);

                        numbers.Add(numberRenderer);
                        yield return new WaitForSeconds(0.05f);
                    }
                    if (Main.PluginShowVersion.Contains("β"))
                    {
                        var numberObj = new GameObject($"NumberObject_.");
                        numberObj.transform.localPosition = new(ConstX + x, y, 1f);
                        x += 0.15f;
                        numberObj.transform.parent = version.transform;
                        var numberRenderer = numberObj.AddComponent<SpriteRenderer>();
                        numberRenderer.sprite = UtilsSprite.LoadSprite($"TownOfHost.Resources.Numbers...png", 2000f);

                        numbers.Add(numberRenderer);
                        yield return new WaitForSeconds(0.05f);

                        var betaObj = new GameObject($"BetaObj");
                        betaObj.transform.localPosition = new(ConstX + x, y, 1f);
                        betaObj.transform.parent = version.transform;
                        var betaRenderer = betaObj.AddComponent<SpriteRenderer>();
                        betaRenderer.sprite = UtilsSprite.LoadSprite($"TownOfHost.Resources.Numbers.Beta.png", 2000f);

                        numbers.Add(betaRenderer);
                        yield return new WaitForSeconds(0.05f);
                    }
                    VersionSprites = [renderer];
                    VersionSprites.AddRangeToArray(numbers.ToArray());

                    //__instance.transform.FindChild("MainUI/Tint").transform.localScale = new(2f, 2f, 1f);
                    /*var bg = __instance.transform.FindChild("MainUI/AspectScaler/CreateGameScreen/ParentContent/Background").GetComponent<SpriteRenderer>();
                    bg.sprite = UtilsSprite.LoadSprite(Event.April ? AprilManager.GetAprilMenubackground() : "TownOfHost.Resources.MenuBackground.png");
                    bg.color = new(0, 1, 0, 1);*/
                    yield break;
                }
            }
        }
        [HarmonyPatch(typeof(ModManager), nameof(ModManager.LateUpdate))]
        class ModManagerLateUpdatePatch
        {
            static int oldcount;
            static float olddeltimer;
            static float timer = 0;
            public static void Prefix(ModManager __instance)
            {
                __instance.ShowModStamp();

                LateTask.Update(Time.deltaTime);
                CheckMurderPatch.Update();

                if (Main.MegCount > 49)
                {
                    timer += Time.deltaTime;

                    if (timer > 1)
                    {
                        timer = 0;
                        olddeltimer = 0;
                        Main.MegCount = 0;
                    }
                }
                else if (Main.MegCount == oldcount)
                {
                    olddeltimer += Time.deltaTime;

                    if (olddeltimer > 1.3f)
                    {
                        timer = 0;
                        olddeltimer = 0;
                        Main.MegCount = 0;
                    }
                }

                oldcount = Main.MegCount;
            }
            /*
            public static void Postfix(ModManager __instance)
            {
                var offset_y = HudManager.InstanceExists ? 1.6f : 0.9f;
                __instance.ModStamp.transform.position = AspectPosition.ComputeWorldPosition(
                    __instance.localCamera, AspectPosition.EdgeAlignments.RightTop,
                    new Vector3(0.4f, offset_y, __instance.localCamera.nearClipPlane + 0.1f));
            }
            */
        }
    }
}