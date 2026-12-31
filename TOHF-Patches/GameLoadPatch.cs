using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP.Utils;
using BepInEx.Unity.IL2CPP.Utils.Collections;
using HarmonyLib;
using Il2CppInterop.Runtime;
using TMPro;
using TownOfHost.Modules;
using TownOfHost.Modules.Extensions;
using UnityEngine;

namespace TownOfHost.Patches
{
    [HarmonyPriority(Priority.HigherThanNormal)]
    [HarmonyPatch(typeof(SplashManager))]
    internal static class GameLoadPatch
    {
        public static bool started = false;
        private static bool loadedToh = false;
        private static bool finishedLoadToh = false;
        private static bool cachedDoneLoadingRefData = false;

        private static readonly ManualLogSource Logger = BepInEx.Logging.Logger.CreateLogSource("TOHFLoaderLoad");
        private static string currentLoadingText = "";
        public static string CurrentLoadingText
        {
            get => currentLoadingText;
            set
            {
                currentLoadingText = value;
                UpdateLoadProgress(value);
            }
        }

        /// <summary>
        /// ロード進捗の指定。
        /// 実際の重みをLoadingProgressTrackerで取得して、それを手動でこっちのWeightに張り付ける。
        /// </summary>
        private static readonly (string Key, string Literal, int Weight, bool DebugOnly)[] LoadPhases =
        {
            ("VerifyingTranslateKeys", null, 7764, true),
            ("InitializingConfiguration", null, 5, false),
            ("InitializingRoles", null, 14, false),
            (null, "役職情報をダンプ中", 21, true),
            ("ApplyingAttributes", null, 366, false),
            ("BuildingCache", null, 1486, false),
            ("ApplyingHarmonyPatches", null, 773, false),
            ("RegisteringClassInjector", null, 16, false),
            ("InitializingAuthentication", null, 1, false),
            ("InitializingFiles", null, 9, false),
        };

        public static int ProgressPercent { get; private set; } = -1; // 全体のロード進捗(0~100, -1)
        private static readonly (string Key, string Literal, bool DebugOnly)[] LoadPhaseReportInfos = LoadPhases.Select(p => (p.Key, p.Literal, p.DebugOnly)).ToArray();
        private static (string Match, string Name, int Start, int End)[] loadPhaseRanges;
        private static int currentLoadPhaseIndex = -1;

        private static void EnsureLoadPhaseRanges()
        {
            if (loadPhaseRanges != null) return;

            var applicable = LoadPhases.Where(p =>
#if DEBUG
                true
#else
                !p.DebugOnly
#endif
            ).ToArray();

            int totalWeight = applicable.Sum(p => p.Weight);
            var list = new List<(string, string, int, int)>();
            int cum = 0;
            foreach (var p in applicable)
            {
                int start = totalWeight <= 0 ? 0 : cum * 100 / totalWeight;
                cum += p.Weight;
                int end = totalWeight <= 0 ? 0 : cum * 100 / totalWeight;
                string match = p.Key != null ? Translator.GetString("GL_" + p.Key) : p.Literal;
                list.Add((match, p.Key ?? p.Literal, start, end));
            }
            loadPhaseRanges = list.ToArray();
        }

        // CurrentLoadingTextからフェーズの進み具合を取得してProgressPercentを更新する。
        private static void UpdateLoadProgress(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            EnsureLoadPhaseRanges();

            for (int i = 0; i < loadPhaseRanges.Length; i++)
            {
                if (!text.StartsWith(loadPhaseRanges[i].Match, StringComparison.Ordinal)) continue;

                if (i != currentLoadPhaseIndex)
                {
                    if (i < currentLoadPhaseIndex) return; // 既に過ぎたフェーズのテキストは無視
                    currentLoadPhaseIndex = i;
                    LoadProgressTracker.OnPhaseStarted(loadPhaseRanges[i].Name);
                }

                float frac = 0f;
                var m = RegexHelper.GetRegex(@"\((\d+)/(\d+)\)").Match(text);
                if (m.Success
                    && int.TryParse(m.Groups[1].Value, out var cur)
                    && int.TryParse(m.Groups[2].Value, out var total) && total > 0)
                {
                    frac = (float)cur / total;
                }

                int pct = loadPhaseRanges[i].Start + (int)((loadPhaseRanges[i].End - loadPhaseRanges[i].Start) * frac);
                if (pct > ProgressPercent) ProgressPercent = pct;
                return;
            }
        }
        public const int NoError = 100;
        public static int hasError = NoError;

        [HarmonyPrefix]
        [HarmonyPatch(nameof(SplashManager.Update))]
        public static bool PrefixUpdate(SplashManager __instance)
        {
            cachedDoneLoadingRefData |= __instance.doneLoadingRefdata;
            __instance.doneLoadingRefdata = false;

            // 一定時間が経過し、まだMODのロードルーチンを開始していなければ開始する
            if (cachedDoneLoadingRefData && !__instance.startedSceneLoad && Time.time - __instance.startTime > __instance.minimumSecondsBeforeSceneChange && !loadedToh)
            {
                loadedToh = true;
                __instance.StartCoroutine(CoShowTohMessage(__instance).SafeWrap().WrapToIl2Cpp());
            }

            return finishedLoadToh;
        }

        [HarmonyPostfix]
        [HarmonyPatch(nameof(SplashManager.Update))]
        public static void PostfixUpdate(SplashManager __instance)
        {
            __instance.doneLoadingRefdata = cachedDoneLoadingRefData;
        }

        private static IEnumerator CoShowTohMessage(SplashManager __instance)
        {
            TaskbarProgress.SetIndeterminate();

            if (MainMenuManagerPatch.baseCrewmate == null)
            {
                var loadingBarManager = UnityEngine.Object.FindObjectsByType<LoadingBarManager>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault();
                MainMenuManagerPatch.baseCrewmate = loadingBarManager != null
                    ? loadingBarManager.transform.FindChild("Loading Bar/Canvas/Bar/Crewmate")
                    : null;
            }
            Transform crewmate = null;
            if (MainMenuManagerPatch.baseCrewmate != null)
            {
                crewmate = UnityEngine.Object.Instantiate(MainMenuManagerPatch.baseCrewmate);
                crewmate.transform.localPosition = new(-9.2618f, -2.8f, -11f);
                crewmate.transform.localScale = new(1f, 1f, 1f);
                crewmate.gameObject.SetActive(true);
            }
            else
            {
                Logger.LogWarning("LoadingBarManager or Crewmate template was not found. Skipping crewmate animation.");
            }

            // FindObjectsOfTypeAllは重いので15フレームに1回だけ
            AudioClip[] footstepClips = null;
            var footstepWaitFrame = 0;
            while (footstepWaitFrame <= FootstepScanTimeoutFrames)
            {
                if (footstepWaitFrame++ % FootstepScanIntervalFrames == 0)
                {
                    footstepClips = FindFootstepClips();
                    if (footstepClips[0] != null) break;
                }
                yield return null;
            }
            if (footstepClips == null || footstepClips[0] == null)
                Logger.LogWarning("Footstep clips were not found within the time limit. Skipping footsteps.");

            var footstep = __instance.StartCoroutine(PlayFootsteps().SafeWrap().WrapToIl2Cpp());
            var runCrewmate = crewmate != null ? __instance.StartCoroutine(RunCrewmate().SafeWrap().WrapToIl2Cpp()) : null;

            // --- ロゴ画像 ---
            Sprite logoSprite = null;
            Texture2D logoTexture = null;
            try
            {
                var assembly = ModAssemblyInfo.ModAssembly;
                using (var stream = assembly.GetManifestResourceStream(Event.April ? AprilManager.GetAprilSpritePath() : "TownOfHost.Resources.TownOfHost-Fun.png"))
                {
                    if (stream != null)
                    {
                        byte[] buffer = new byte[stream.Length];
                        stream.Read(buffer, 0, buffer.Length);
                        logoTexture = new Texture2D(1, 1);
                        logoTexture.LoadImage(buffer);
                        logoSprite = Sprite.Create(logoTexture, new Rect(0, 0, logoTexture.width, logoTexture.height), new Vector2(0.5f, 0.5f));
                    }
                    else
                    {
                        Logger.LogWarning("TOH-F logo resource stream was null.");
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.LogError($"Failed to load TOH-F logo: {ex}");
            }

            GameObject logoObj = null;
            if (logoSprite != null)
            {
                logoObj = new GameObject("TOHFLogo");
                var sr = logoObj.AddComponent<SpriteRenderer>();
                sr.sprite = logoSprite;
                sr.sortingOrder = 100;
                logoObj.transform.position = new Vector3(0f, 0.6f, -11f);
                sr.color = new Color(1f, 1f, 1f, 0);

                // --- 画像を 1/3 に縮小 ---
                logoObj.transform.localScale = Vector3.one / 3f;
            }

            string loading = string.Format("Loading".GetGLString(), Main.ForkId);
            var loadText = GameObject.Instantiate(__instance.errorPopup.InfoText, null);
            loadText.transform.localPosition = new Vector3(0f, -0.6f, -10f); // ロゴの下に配置
            loadText.fontStyle = FontStyles.Bold;
            loadText.text = loading + "\n<size=0%>(=^-^=)</size>";
            loadText.color = new Color(1f, 1f, 1f, 0);
            loadText.fontSize = 4f;
            loadText.alignment = TextAlignmentOptions.Top;

            float fade = 0f;
            while (fade < 1f)
            {
                fade += Time.deltaTime * 2.4f;
                loadText.color = new Color(1f, 1f, 1f, fade);
                if (logoObj != null)
                    logoObj.GetComponent<SpriteRenderer>().color = new Color(1f, 1f, 1f, fade);
                yield return null;
            }

            __instance.StartCoroutine(Main.Instance.ChainloaderFinished().SafeWrap().WrapToIl2Cpp());

            // --- MODロード完了まで待機 ---
            var loadWaitSeconds = 0f;
            var lastSentTaskbarPercent = -1;
            while (!Main.IsLoaded)
            {
                // タスクバー進捗（％が変わったときだけ送る）
                if (ProgressPercent >= 0 && ProgressPercent != lastSentTaskbarPercent)
                {
                    lastSentTaskbarPercent = ProgressPercent;
                    TaskbarProgress.SetProgress(lastSentTaskbarPercent);
                }

                if (hasError != NoError)
                {
                    TaskbarProgress.SetError();
                    // いろいろ隠す
                    if (crewmate != null) crewmate.gameObject.SetActive(false);
                    if (logoObj != null) logoObj.gameObject.SetActive(false);
                    loadText.gameObject.SetActive(false);

                    // errorpopup
                    var errorpopup = __instance.transform.FindChild("ErrorPopup");
                    errorpopup.gameObject.SetActive(true);
                    errorpopup.transform.SetLocalY(-1.33f);

                    var error_tmp = errorpopup.FindChild("Error_TMP").GetComponent<TextMeshPro>();
                    var titletext_tmp = errorpopup.FindChild("TitleText_TMP").GetComponent<TextMeshPro>();
                    var infotext_tmp = errorpopup.FindChild("InfoText_TMP").GetComponent<TextMeshPro>();
                    var icon = errorpopup.FindChild("Icons").gameObject;
                    var button = errorpopup.FindChild("Button").gameObject;
                    var button_tmp = button.transform.FindChild("Text_TMP").GetComponent<TextMeshPro>();
                    var button_collider = button.GetComponent<BoxCollider2D>();
                    var button_sr = button.GetComponent<SpriteRenderer>();
                    // テキスト関連
                    error_tmp.text = "FatalError".GetGLString();
                    titletext_tmp.text = string.Format("<size=50%>" + "FatalErrorTitle".GetGLString(), hasError);
                    infotext_tmp.text = "<size=30%>" + "ExitGameButtonInfo".GetGLString() + "</size>";
                    button_tmp.text = "ExitGame".GetGLString();
                    titletext_tmp.rectTransform.sizeDelta = new Vector2(11f, 1000f);
                    titletext_tmp.overflowMode = TextOverflowModes.Overflow;
                    // 位置変更
                    icon.transform.localScale = new(2f, 2f, 1f);
                    icon.transform.SetLocalY(3.41f);
                    infotext_tmp.transform.SetLocalY(-1.52f);
                    button.transform.SetLocalY(-1.07f);
                    __instance.StartCoroutine(ButtonAction().SafeWrap().WrapToIl2Cpp());

                    yield break;

                    IEnumerator ButtonAction()
                    {
                        while (true)
                        {
                            Vector2 mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
                            if (Physics2D.OverlapPoint(mousePos) == button_collider)
                            {
                                button_sr.color = Palette.AcceptedGreen;
                                if (Input.GetMouseButtonDown(0))
                                {
                                    button_sr.color = Color.cyan;
                                    titletext_tmp.text = string.Format("<size=50%>" + "FatalErrorTitle".GetGLString(), hasError) + "DumpingLog".GetGLString() + "</size>";
                                    yield return null;
                                    UtilsOutputLog.DumpLog();
                                    for (int i = 0; i < 5; i++)
                                    {
                                        yield return new WaitForSeconds(1f);
                                        titletext_tmp.text = string.Format("<size=50%>" + "FatalErrorTitle".GetGLString(), hasError) + "ExitGameSoon".GetGLString() + $"({5 - i}s)" + "</size>";
                                    }
                                    titletext_tmp.text = string.Format("<size=50%>" + "FatalErrorTitle".GetGLString(), hasError) + "ExitGameSoon".GetGLString() + $"(0s)" + "</size>";
                                    yield return null;

                                    Application.Quit();
                                }
                            }
                            else button_sr.color = Color.white;

                            yield return null;
                        }
                    }
                }

                loadText.text = loading + "\n<size=60%><color=#808080>" + CurrentLoadingText + "</color></size>";
                loadWaitSeconds += Time.deltaTime;
                if (loadWaitSeconds > 300f)
                {
                    Logger.LogError($"Mod load did not complete within the time limit (IsLoaded={Main.IsLoaded}, hasError={hasError}).");
                    hasError = 999; // タイムアウトをエラー扱いにしてエラー画面へ導く
                    continue;
                }
                yield return null;
            }

            LoadProgressTracker.OnLoadCompleted(LoadPhaseReportInfos);
            TaskbarProgress.SetProgress(100);

            List<string> completetext = new()
            {
                GetGLString("LoadingComplete"),
                GetGLString("Complete"),
                GetGLString("AllSet"),
                GetGLString("WeAreAllSet"),

                GetGLString("ReadyForSomeFun"),
                GetGLString("ReadyToGo"),
                GetGLString("GoodToGo"),
                GetGLString("HereWeGo"),
                GetGLString("LetUsGetStarted"),

                string.Format(GetGLString("HaveFunWithMod"), Main.ForkId),
                GetGLString("JustFadingOutNow"),
                GetGLString("LetUsGo"),
                GetGLString("LetTheFunBegin"),
                GetGLString("AreYouReady"),
                GetGLString("HaveAFunTime"),
            };
            if (Event.April)
            {
                completetext.Add(GetGLString("WelcomeToTheKabosuWorld"));
                completetext.Add(GetGLString("SomethingSeemsDifferent"));
            }
            GameLoadPatch.CurrentLoadingText = completetext[IRandom.Instance.Next(completetext.Count)];
            loadText.text = loading + "\n<size=60%><color=#808080>" + CurrentLoadingText + "</color></size>";

            for (int i = 0; i < 3; i++)
            {
                yield return new WaitForSeconds(0.1f);
                loadText.alpha = 0f;

                yield return new WaitForSeconds(0.1f);
                loadText.alpha = 1f;
            }
            yield return new WaitForSeconds(0.3f);

            // --- フェードアウト ---
            fade = 1f;
            while (fade > 0f)
            {
                fade -= Time.deltaTime * 1.2f;
                loadText.color = new Color(1f, 1f, 1f, fade);
                if (crewmate != null) crewmate.GetComponent<SpriteRenderer>().color = new Color(1f, 1f, 1f, fade);
                if (logoObj != null)
                    logoObj.GetComponent<SpriteRenderer>().color = new Color(1f, 1f, 1f, fade);
                yield return null;
            }

            if (runCrewmate != null) __instance.StopCoroutine(runCrewmate);
            if (footstep != null) __instance.StopCoroutine(footstep);

            GameObject.Destroy(loadText.gameObject);
            if (logoObj != null)
                GameObject.Destroy(logoObj);
            if (logoTexture != null)
                GameObject.Destroy(logoTexture);
            if (crewmate != null)
                UnityEngine.Object.Destroy(crewmate.gameObject);

            TaskbarProgress.Clear();

            __instance.sceneChanger.AllowFinishLoadingScene();
            __instance.startedSceneLoad = true;

            finishedLoadToh = true;

            IEnumerator RunCrewmate()
            {
                while (true)
                {
                    if (crewmate.transform.localPosition.x > 9.2618f) crewmate.transform.SetLocalX(-9.2618f);
                    else crewmate.transform.SetLocalX(crewmate.transform.localPosition.x + 0.08f);
                    yield return null;
                }
            }

            IEnumerator PlayFootsteps()
            {
                // 待機ループで取得済みを使う
                var metals = footstepClips ?? FindFootstepClips();

                var count = 0;
                while (true)
                {
                    if (hasError != NoError) break;
                    var clip = metals[count % FootstepClipCount];
                    if (clip != null) SoundManager.Instance.PlaySound(clip, false, 1f);
                    yield return new WaitForSeconds(0.25f);

                    count++;
                }
            }
        }

        private const int FootstepClipCount = 8;            // FootstepMetal01〜08
        private const string FootstepClipPrefix = "FootstepMetal0";
        private const int FootstepScanIntervalFrames = 15;  // FindObjectsOfTypeAllの実行間隔
        private const int FootstepScanTimeoutFrames = 3600;

        // 足音クリップを1回の走査でまとめて取得。無かった要素はnull
        private static AudioClip[] FindFootstepClips()
        {
            var result = new AudioClip[FootstepClipCount];
            try
            {
                var allaudios = Resources.FindObjectsOfTypeAll(Il2CppType.Of<AudioClip>());
                var expectedLength = FootstepClipPrefix.Length + 1;
                var remaining = FootstepClipCount;
                for (int i = 0; i < allaudios.Length && remaining > 0; i++)
                {
                    var obj = allaudios[i];
                    if (obj == null) continue;
                    var clipName = obj.name;
                    if (clipName == null || clipName.Length != expectedLength) continue;
                    if (!clipName.StartsWith(FootstepClipPrefix, StringComparison.Ordinal)) continue;
                    var index = clipName[FootstepClipPrefix.Length] - '1';
                    if (index < 0 || index >= FootstepClipCount) continue;
                    if (result[index] != null) continue;
                    result[index] = obj.Cast<AudioClip>();
                    remaining--;
                }
            }
            catch (Exception ex)
            {
                Logger.LogError($"[GameLoadPatch_FindFootstepClips] {ex}");
            }
            return result;
        }

        public static string GetGLString(this string text) => Translator.GetString("GL_" + text);
    }
}