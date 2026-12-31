using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using AmongUs.GameOptions;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using Il2CppInterop.Runtime.Injection;
using Il2CppSystem.Linq;
using TownOfHost.Attributes;
using TownOfHost.Modules;
using TownOfHost.Modules.ClientOptions;
using TownOfHost.Patches;
using TownOfHost.Roles.Core;
using UnityEngine;
using static TownOfHost.Modules.Extensions.CoroutineExtensions;

[assembly: AssemblyFileVersionAttribute(TownOfHost.Main.PluginVersion)]
[assembly: AssemblyInformationalVersionAttribute(TownOfHost.Main.PluginVersion)]
namespace TownOfHost
{
    [BepInPlugin(PluginGuid, "Town Of Host-Fun", PluginVersion)]
    [BepInIncompatibility("jp.ykundesu.supernewrolesnext")]
    [BepInIncompatibility("jp.ykundesu.supernewroles")]
    [BepInIncompatibility("me.yukieiji.extremeroles")]
    [BepInIncompatibility("jp.dreamingpig.amongus.nebula")]
    [BepInIncompatibility("jp.dreamingpig.amongus.dollyProb")]
#if RELEASE
    //[BepInIncompatibility("com.sinai.unityexplorer")]
#endif
    [BepInProcess("Among Us.exe")]
    public class Main : BasePlugin
    {
        // == プログラム設定 / Program Config ==
        // modの名前 / Mod Name (Default: Town Of Host)
        public static readonly string ModName = Event.April ? AprilManager.GetAprilModName() : "Town Of Host-Fun";
        // modの色 / Mod Color (Default: #00bfff)
        public static readonly string ModColor = Event.April ? AprilManager.GetAprilColorCode() : "#00005f";
        // 公開ルームを許可する / Allow Public Room (Default: true)
        public static readonly bool AllowPublicRoom = true;
        // フォークID / ForkId (Default: OriginalTOH)
        public static readonly string ForkId = Event.April ? AprilManager.GetAprilForkId() : "TOH-F";
        // Discordボタンを表示するか / Show Discord Button (Default: true)
        public static readonly bool ShowDiscordButton = true;
        // Discordサーバーの招待リンク / Discord Server Invite URL (Default: https://discord.gg/W5ug6hXB9V)
        public static readonly string DiscordInviteUrl = "https://discord.gg/RQVyc6jCFP";
        // Githubリンク / Github Repository URL
        public static readonly string GithubUrl = "https://github.com/ToritenKabosu/TownOfHost-Fun";
        public static readonly string GithubReposUrl = "https://api.github.com/repos/ToritenKabosu/TownOfHost-Fun";
        public static readonly string GithubRawUrl = "https://raw.githubusercontent.com/ToritenKabosu/TownOfHost-Fun-Json/refs/heads/main/";
        public const string OriginalForkId = "OriginalTOH"; // Don't Change The Value. / この値を変更しないでください。

        /// プライベートフォークかどうか / Private fork or not
        public const bool IsPrivateFork = true;
        /// 部屋コードの色などに使用されます / Room Code Color (Default: #00ff12)
        public static readonly string SubModColor = Event.April ? AprilManager.GetAprilSubColorCode() : "#00ff12";
        /// <summary>色付きModName</summary>
        public static readonly string ColorModName = Event.April ? $"<color={ModColor}>Kabosu</color><color={SubModColor}>Host</color><color={ModColor}>Roles</color>" : $"<color={ModColor}>TownOfHost</color>-<color={SubModColor}>Fun</color>";
        public static readonly string ColorModNameC = Event.April ? ColorModName : $"<color={ModColor}>TownOfHost</color> <color={SubModColor}>Fun</color>";
        public static readonly string ColorModNameCode = Event.April ? ColorModName : $"<{ModColor}>TownOfHost</color><#000000>-</color><{SubModColor}>Fun</color>";
        public static readonly string ColorModNameCodeC = Event.April ? ColorModName : $"<{ModColor}>TownOfHost</color> <{SubModColor}>Fun</color>";

        /// TOH-Fのソースコードを保存しているフォルダのパスを指定して環境変数を追加してください。
        /// 追加するには、
        /// [Environment]::SetEnvironmentVariable("TOHF_SourceCode_Folder", "フォルダのパス。最後に\をつける必要あり", "user")
        /// をPowerShellで実行してください。
        
        /// <summary>
        /// TOH-Fのソースコードを保存しているフォルダのパス。環境変数で管理されているため、追加するには、上記の方法を使用すればよい。
        /// </summary>
        public static readonly string SourceCodeFolder = Environment.GetEnvironmentVariable("TOHF_SourceCode_Folder");
        //ソースコードのフォルダのパス。それぞれの作業PCで違うため別の人が作業する場合は書き換える。フォルダの変更はgitに加えない。

        public static HashAuth DebugKeyAuth { get; private set; }
        public static HashAuth ExplosionKeyAuth { get; private set; }
        // デバッグキーのハッシュ値
        public const string DebugKeyHash = "07a2b26a5a35404edf76dc7dd11a289e7cb3c95422ce3114053fd5c12dd880a3";
        // 部屋爆破キーのハッシュ値
        public const string ExplosionKeyHash = "93a6b27ce2cbbb79f31078d475130ed72123556fe9312cd1ee951012f1fa5b24";
        // デバッグキーのソルト
        public const string DebugKeySalt = "924987a";
        // デバッグキーのコンフィグ入力
        public static ConfigEntry<string> DebugKeyInput { get; private set; }
        public static ConfigEntry<string> ExplosionKeyInput { get; private set; }

        //Sorry for many Japanese comments
        public const string PluginGuid = "com.toritenkabosu.townofhost-fun";
        public const string PluginVersion = "3.1.5.2";//ほんとはx.y.z表記にしたかったけどx.y.z.km.ks表記だと警告だされる
        public const string PluginShowVersion = "3.1.5<sub>.2.β</sub>";
        public const string ModVersion = ".5.2";//リリースver用バージョン変更

        /// 配布するデバッグ版なのであればtrue。リリース時にはfalseにすること。
#if RELEASE
        public static bool DebugVersion = false;
#else
        public static bool DebugVersion = true;
#endif
        /// デバッグ番号。0の場合表示されない
        public static int DebugNumber = 0;
        /// テストプレイ用かどうか
        public static bool IsTestPlay = false;
        /// <summary>
        /// 先行配布先
        /// 必ずアルファベットで書くこと
        /// </summary>
        public static string EarlyDistributionTarget = "";
        /// <summary>
        /// デバッグ番号付きのPluhinVersion
        /// </summary>
        public static string PluginVersionWithDebugNumber = $"{PluginVersion}{(DebugVersion && DebugNumber != 0 ? $"-{DebugNumber}" : "")}";
        // キャッシュ用フィールドを用意
        private static string _cachedPluginShowVersionWithDebugNumber;

        public static string PluginShowVersionWithDebugNumber
        {
            get
            {
                if (_cachedPluginShowVersionWithDebugNumber == null)
                    // イテレータメソッドのためMoveNextで列挙して実行する(単純呼び出しでは実行されない)
                    UpdateShowVersionCache().MoveNext();
                return _cachedPluginShowVersionWithDebugNumber;
            }
        }

        // バージョン表記が変わる時に呼ぶ
        public static System.Collections.IEnumerator UpdateShowVersionCache()
        {
            var ver = PluginShowVersion;
            var isalpha = ver.Contains(".α");
            var isbeta = ver.Contains(".β");
            var build = $"{ver}{(DebugVersion && DebugNumber != 0 ? $"<sub>-{DebugNumber}</sub>" : "")}";
            if (isalpha)
            {
                build = build.Replace(".α", "");
                build += "<sub>.α</sub>";
            }
            if (isbeta)
            {
                build = build.Replace(".β", "");
                build += "<sub>.β</sub>";
            }
            if (IsTestPlay) build += $"\n<color={SubModColor}>★TestPlay★</color>";

            _cachedPluginShowVersionWithDebugNumber = build;

            yield break;
        }

        /// クライアントを許可するか
        public const bool AllowModClient = false;

        // サポートされている最低のAmongUsバージョン(Readmeも変える)
        public static readonly string LowestSupportedVersion = "2026.9.29";
        // このバージョンのみで公開ルームを無効にする場合
        public static readonly bool IsPublicAvailableOnThisVersion = false;
        public Harmony Harmony { get; } = new Harmony(PluginGuid);
        public static Version version = Version.Parse(PluginVersion);
        public static BepInEx.Logging.ManualLogSource Logger;
        public static bool IsLoaded = false;
        public static bool hasArgumentException = false;
        public static string ExceptionMessage;
        public static bool ExceptionMessageIsShown = false;
        public static string credentialsText;
        public static NormalGameOptionsV12 NormalOptions => GameOptionsManager.Instance.currentNormalGameOptions;
        public static HideNSeekGameOptionsV12 HideNSeekSOptions => GameOptionsManager.Instance.currentHideNSeekGameOptions;
        //Client Options
        public static ConfigEntry<string> HideName { get; private set; }
        public static ConfigEntry<string> HideColor { get; private set; }
        public static ConfigEntry<bool> ForceJapanese { get; private set; }
        public static ConfigEntry<bool> JapaneseRoleName { get; private set; }
        public static ConfigEntry<float> MessageWait { get; private set; }
        public static ConfigEntry<bool> ShowResults { get; private set; }
        public static ConfigEntry<bool> Hiderecommendedsettings { get; private set; }
        public static ConfigEntry<bool> UseWebHook { get; private set; }
        public static ConfigEntry<bool> UseYomiage { get; private set; }
        public static ConfigEntry<bool> CustomName { get; private set; }
        public static ConfigEntry<bool> ShowGameSettingsTMP { get; private set; }
        public static ConfigEntry<bool> CustomSprite { get; private set; }
        public static ConfigEntry<bool> HideSomeFriendCodes { get; private set; }
        public static ConfigEntry<bool> AutoSaveScreenShot { get; private set; }
        public static ConfigEntry<bool> PreloadMapAssets { get; private set; }
        public static ConfigEntry<float> MapTheme { get; private set; }
        public static ConfigEntry<bool> ViewPingDetails { get; private set; }
        public static ConfigEntry<bool> DebugChatopen { get; private set; }
        public static ConfigEntry<bool> DebugSendAmout { get; private set; }
        public static ConfigEntry<bool> DebugTours { get; private set; }
        public static ConfigEntry<bool> ShowDistance { get; private set; }
        public static ConfigEntry<bool> FpsLimitRemoval { get; private set; }
        public static Dictionary<byte, PlayerVersion> playerVersion = new();
        //Preset Name Options
        public static ConfigEntry<string> Preset1 { get; private set; }
        public static ConfigEntry<string> Preset2 { get; private set; }
        public static ConfigEntry<string> Preset3 { get; private set; }
        public static ConfigEntry<string> Preset4 { get; private set; }
        public static ConfigEntry<string> Preset5 { get; private set; }
        public static ConfigEntry<string> Preset6 { get; private set; }
        public static ConfigEntry<string> Preset7 { get; private set; }
        public static ConfigEntry<string> JoinWord { get; private set; }
        public static ConfigEntry<string> RemoveWord { get; private set; }
        //Other Configs
        public static ConfigEntry<string> BetaBuildURL { get; private set; }
        public static ConfigEntry<float> LastKillCooldown { get; private set; }
        public static ConfigEntry<float> LastShapeshifterCooldown { get; private set; }
        public static ConfigEntry<bool> LastKickModClient { get; private set; }
        public static ConfigEntry<string> DiscordIdInput { get; private set; }
        public static ConfigEntry<bool> AcceptedTermsOfUse { get; private set; }
        public static bool UsingJapanese => (ForceJapanese?.Value ?? false)
            || (TranslationController.InstanceExists && TranslationController.Instance.currentLanguage?.languageID is SupportedLangs.Japanese);
        public static OptionBackupData RealOptionsData;
        public static Dictionary<byte, string> AllPlayerNames = new();
        public static Dictionary<(byte, byte), string> LastNotifyNames;
        public static Dictionary<byte, Color32> PlayerColors = new();
        public static Dictionary<byte, CustomDeathReason> AfterMeetingDeathPlayers = new();
        public static List<byte> meetingdeadlist = new();
        public static Dictionary<CustomRoles, string> roleColors;
        public static Dictionary<byte, List<uint>> AllPlayerTask = new();
        public static List<byte> winnerList;
        public static List<int> clientIdList;
        public static List<byte> DisableTaskPlayerList;
        public static List<(string, byte, string)> MessagesToSend;
        public static int MegCount;
        public static Dictionary<byte, float> AllPlayerKillCooldown = new();
        public static bool HnSFlag = false;
        public static bool showkillbutton = false;
        public static bool AssignSameRoles = false;
        public static string Alltask;
        public static byte LastSab;
        public static SystemTypes SabotageType;
        public static bool IsActiveSabotage;
        public static float SabotageActivetimer;
        public static (float DiscussionTime, float VotingTime) MeetingTime;
        public static int GameCount = 0;
        public static bool SetRoleOverride = true;
        /// <summary>ラグを考慮した奴。アジア、カスタム、ローカルは200ms(0.2s),他は400ms(0.4s)</summary>
        public static float LagTime = 0.2f;
        public static int ForcedGameEndColl;
        public static bool ShowRoleIntro;
        public static bool DontGameSet;
        public static bool CanUseAbility;
        public static CustomRoles HostRole = CustomRoles.NotAssigned;

#if DEBUG
        public static float killtimer;
        public static byte tk_targetId;
#endif

        /// <summary>
        /// 基本的に速度の代入は禁止.スピードは増減で対応してください.
        /// </summary>
        public static Dictionary<byte, float> AllPlayerSpeed = new();
        public const float MinSpeed = 0.0001f;
        public static Dictionary<byte, bool> CheckShapeshift = new();
        public static Dictionary<byte, byte> ShapeshiftTarget = new();
        public static Dictionary<byte, CustomDeathReason> HostKill = new();
        public static bool VisibleTasksCount;
        public static string nickName = "";
        public static string lobbyname = "";
        public static float DefaultCrewmateVision;
        public static float DefaultImpostorVision;
        public static bool DebugAntiblackout = true;

        public const float RoleTextSize = 2f;
        public static Main Instance;
        public static string BaseDirectory
            => Path.GetFullPath(Path.Combine(
                string.IsNullOrEmpty(BepInEx.Paths.BepInExRootPath) ? Application.persistentDataPath : BepInEx.Paths.BepInExRootPath,
                "../TOHF_DATA"));

        private static List<Type> necessaryPatches;
        public override void Load()
        {
            // 軽い処理は実行してしまう
            GameCount = 0;
            Instance = this;
            winnerList = new();
            VisibleTasksCount = false;
            MessagesToSend = new List<(string, byte, string)>();
            // Logger
            Logger = BepInEx.Logging.Logger.CreateLogSource("TownOfHost-Fun");
            TownOfHost.Logger.Enable();
            TownOfHost.Logger.Disable("NotifyRoles");
            TownOfHost.Logger.Disable("SendRPC");
            TownOfHost.Logger.Disable("ReceiveRPC");
            TownOfHost.Logger.Disable("SwitchSystem");
            TownOfHost.Logger.Disable("CustomRpcSender");
            TownOfHost.Logger.Disable("CoroutinPatcher");
            //TownOfHost.Logger.isDetail = true;
            Logger.LogInfo("StreamHelper.Init");
            // Console
            try
            {
                System.Console.OutputEncoding = Encoding.UTF8;
            }
            catch
            {
                TownOfHost.Logger.Error("System.Console.OutputEncodingの変更に失敗", "Main");
            }

            // Logger
            TownOfHost.Logger.Info($"{Application.version}", "AmongUs Version");
            TownOfHost.Logger.Info($"{ModName} v.{PluginVersion}", "ModPluginVersion");
            var handler = TownOfHost.Logger.Handler("GitVersion");
            handler.Info($"{nameof(ThisAssembly.Git.Branch)}: {ThisAssembly.Git.Branch}");
            handler.Info($"{nameof(ThisAssembly.Git.BaseTag)}: {ThisAssembly.Git.BaseTag}");
            handler.Info($"{nameof(ThisAssembly.Git.Commit)}: {ThisAssembly.Git.Commit}");
            handler.Info($"{nameof(ThisAssembly.Git.Commits)}: {ThisAssembly.Git.Commits}");
            handler.Info($"{nameof(ThisAssembly.Git.IsDirty)}: {ThisAssembly.Git.IsDirty}");
            handler.Info($"{nameof(ThisAssembly.Git.Sha)}: {ThisAssembly.Git.Sha}");
            handler.Info($"{nameof(ThisAssembly.Git.Tag)}: {ThisAssembly.Git.Tag}");
            // 必要なHarmonyだけ当てて、残りは後から
            necessaryPatches = new List<Type>
            {
                typeof(MainMenuManagerPatch),
                typeof(CredentialsPatch),
                typeof(ModUpdater),
                typeof(PreloadMapPatch),
                typeof(GameLoadPatch),
                typeof(DiscordStatus)
            };
            foreach (var patch in necessaryPatches)
            {
                Harmony.PatchAll(patch);
            }
            // Attribute
            PluginModuleInitializerAttribute.InitializeAll(true);
            // ClassInjector
            ClassInjector.RegisterTypeInIl2Cpp<CoroutineRunner>();
            // quittingの設定
            Application.quitting += new Action(() =>
            {
                try { UtilsOutputLog.SaveNowLog(); }
                catch (Exception ex) { Logger?.LogError($"SaveNowLog failed: {ex}"); }
            });
            Application.quitting += new Action(SaveStatistics.Save);
            Application.quitting += new Action(() =>
            {
                try
                {
                    // これが送れたらいいけどなぁ...
                    if (RequestSender.Hosting)
                    {
                        RequestSender.SendDeleteRequest(new RequestSender.RequestData
                        {
                            roomCode = RequestSender.roomCode,
                            hostName = "",
                            status = RequestSender.RequestStatus.None,
                            playerCount = 0,
                            maxPlayers = 0,
                            role_impcount = 0,
                            role_madcount = 0,
                            role_crewcount = 0,
                            role_neucount = 0,
                            role_addoncount = 0,
                        });

                    }
                }
                catch (Exception ex) { Logger?.LogError($"RequestSender quitting handler failed: {ex}"); }
            });
            Application.quitting += new Action(AchievementSaver.Save);
        }

        public System.Collections.IEnumerator ChainloaderFinished()
        {
            yield return null; yield return null;
            Exception caughtException = null;

            // 他Modが検出されたときだけ、初期化中の失敗があってもメインメニュー到達を優先するようにする
            var otherModFallback = ModCompatibilityChecker.HasOtherMods();
            if (otherModFallback)
            {
                TownOfHost.Logger.Warn($"他Modの同時ロードを検出したため、メインメニュー到達を優先します: {string.Join(", ", ModCompatibilityChecker.GetOtherModNames())}", "ChainloaderFinished");
            }

            var routine = ChainloaderFinishedBody(otherModFallback);
            while (true)
            {
                bool moved;
                try
                {
                    moved = routine.MoveNext();
                }
                catch (Exception ex)
                {
                    caughtException = ex;
                    break;
                }
                if (!moved) break;
                yield return routine.Current;
            }

            if (caughtException != null)
            {
                var msg = $"[{caughtException.GetType().Name}] {caughtException.Message}\n{caughtException.StackTrace}";
                var inner = caughtException.InnerException;
                while (inner != null)
                {
                    msg += $"\n--- caused by [{inner.GetType().Name}] {inner.Message}\n{inner.StackTrace}";
                    inner = inner.InnerException;
                }
                TownOfHost.Logger.Error(msg, "ChainloaderFinished");
                GameLoadPatch.CurrentLoadingText = "初期化中にエラーが発生しました";
            }
        }
        public System.Collections.IEnumerator ChainloaderFinishedBody(bool otherModFallback = false)
        {
            int errorCode = 0;
            try
            {
#if DEBUG
                GameLoadPatch.CurrentLoadingText = "VerifyingTranslateKeys".GetGLString();
                yield return null;
                yield return FullTextKeyChecker.CheckAllTextsOnStartup();
#endif

                errorCode = 1;
                // Config
                GameLoadPatch.CurrentLoadingText = "InitializingConfiguration".GetGLString();
                yield return null;
                InitConfigs();

                errorCode = 2;
                // 役職情報
                GameLoadPatch.CurrentLoadingText = "InitializingRoles".GetGLString();
                yield return null;
                hasArgumentException = false;
                ExceptionMessage = "";
                try
                {
                    AddondataInfo.SetRoleColor();
                    var type = typeof(RoleBase);
                    var roleClassArray = CustomRoleManager.AllRolesClassType = ModAssemblyInfo.AllTypes
                    .Where(x => x.IsSubclassOf(type)).ToArray();
                    foreach (var roleClassType in roleClassArray)
                    {
                        RuntimeHelpers.RunClassConstructor(roleClassType.TypeHandle);
                    }
                }
                catch (ArgumentException ex)
                {
                    TownOfHost.Logger.Error("エラー:Dictionaryの値の重複を検出しました", "LoadDictionary");
                    TownOfHost.Logger.Exception(ex, "LoadDictionary");
                    hasArgumentException = true;
                    ExceptionMessage = ex.Message;
                    ExceptionMessageIsShown = false;
                }

#if DEBUG
                GameLoadPatch.CurrentLoadingText = "役職情報をダンプ中...";
                yield return null;

                StringBuilder rolesData = new();
                CustomRoleManager.CreateInstance();
                foreach (var role in EnumHelper.GetAllValues<CustomRoles>())
                {
                    string roleName = role.GetStringV2();
                    var roleInfo = role.GetRoleInfo();
                    if (role.IsMainRole() && roleInfo != null)
                    {
                        string desc = $"{role}InfoLong".GetString();
                        if (string.IsNullOrWhiteSpace(desc) || desc.StartsWith("<INVALID:"))
                            desc = $"{role}Desc".GetString();
                        if (string.IsNullOrWhiteSpace(desc) || desc.StartsWith("<INVALID:")) continue;

                        desc = RegexHelper.GetRegex(@"<.*?>").Replace(desc, string.Empty);
                        desc = desc.Replace("\r", "").Replace("\n", " ").Trim();

                        rolesData.AppendLine($"{roleInfo.Tab}:*:{roleName}:{desc}");
                    }
                }
                var dat = rolesData.ToString();

                File.WriteAllText(SourceCodeFolder + "RolesData.txt", dat);
                AIApiClient.roleListInfoAllText = dat;
                AIApiClient.GeminiApiClient = new AIApiClient();
#endif

                errorCode = 3;
                // Attribute
                GameLoadPatch.CurrentLoadingText = "ApplyingAttributes".GetGLString();
                yield return null;
                yield return DelayPluginModuleInitializerAttribute.InitializeAllForLoad(true);
                CommandManager.Init();
                // GameModuleInitializerの探索だけ起動中に済ませ、初回ゲーム開始時のリフレクション走査(一時フリーズ)を回避する
                GameModuleInitializerAttribute.Prepare();

                errorCode = 4;
                // Cache
                var initializers_cache = new Func<System.Collections.IEnumerator>[]
                {
                    () => IRandom.SetInstance(new NetRandomWrapper()).SafeWrap(),
                    () => UtilsCache.Cache().SafeWrap(),
                    () => UpdateShowVersionCache().SafeWrap()
                };
                GameLoadPatch.CurrentLoadingText = "BuildingCache".GetGLString() + $" (0/{initializers_cache.Length})";
                yield return null;
                for (int i = 0; i < initializers_cache.Length; i++)
                {
                    GameLoadPatch.CurrentLoadingText = "BuildingCache".GetGLString() + $" ({i + 1}/{initializers_cache.Length})";
                    yield return null;

                    yield return initializers_cache[i]();
                }
                
                errorCode = 5;
                // Harmony
                // 型走査が2回走らないよう実体化しておく
                var necessaryPatchSet = new HashSet<Type>(necessaryPatches);
                var remainingPatches = ModAssemblyInfo.AllTypes.Where(type =>
                    !necessaryPatchSet.Contains(type) &&
                    type.GetCustomAttributes(typeof(HarmonyPatch), true).Length > 0
                ).ToArray();
                errorCode = 6;
                var patchesAllCount = remainingPatches.Length;
                GameLoadPatch.CurrentLoadingText = "ApplyingHarmonyPatches".GetGLString() + $" (0/{patchesAllCount})";
                var appliedPatchCount = 0;
                var failedPatches = new List<string>();
                foreach (var patch in remainingPatches)
                {
                    appliedPatchCount++;
                    GameLoadPatch.CurrentLoadingText = "ApplyingHarmonyPatches".GetGLString() + $" ({appliedPatchCount}/{patchesAllCount})";
                    yield return null;

                    try
                    {
                        Harmony.PatchAll(patch);
                    }
                    catch (Exception ex)
                    {
                        TownOfHost.Logger.Error($"Harmonyパッチの適用に失敗: {patch.FullName}", "HarmonyPatchAll");
                        TownOfHost.Logger.Exception(ex, "HarmonyPatchAll");
                        failedPatches.Add(patch.FullName);
                    }
                }
                errorCode = 7;
                if (failedPatches.Count > 0)
                {
                    TownOfHost.Logger.Warn($"{failedPatches.Count}個のパッチが適用に失敗しました: {string.Join(", ", failedPatches)}", "HarmonyPatchAll");
                }

                errorCode = 8;
                /// ClassInjector
                GameLoadPatch.CurrentLoadingText = "RegisteringClassInjector".GetGLString();
                yield return null;
                if (otherModFallback)
                {
                    if (!RegisterTypeInIl2CppWithFallback(typeof(ErrorText))) ErrorText.InjectionFailed = true;
                    if (!RegisterTypeInIl2CppWithFallback(typeof(DraggablePlayerParticle))) PlayerParticlePatch.DraggableParticleInjectionFailed = true;
                }
                else
                {
                    ClassInjector.RegisterTypeInIl2Cpp<ErrorText>();
                    ClassInjector.RegisterTypeInIl2Cpp<DraggablePlayerParticle>();
                }

                errorCode = 9;
                // 認証
                /// 認証関連-初期化
                GameLoadPatch.CurrentLoadingText = "InitializingAuthentication".GetGLString();
                yield return null;
                DebugKeyAuth = new HashAuth(DebugKeyHash, DebugKeySalt);
                ExplosionKeyAuth = new HashAuth(ExplosionKeyHash, DebugKeySalt);
                errorCode = 10;
                /// 認証関連-認証
                DebugModeManager.Auth(DebugKeyAuth, DebugKeyInput.Value);

                errorCode = 11;
                var initializers_file = new Action[]
                {
                    //() => FilesCopy.Init(),
                    () => Statistics.NowStatistics = SaveStatistics.Load(),
                    () => AchievementSaver.Load(),
                    () => ModFeatureSettingsScreen.FeatureEnabled = SaveAndLoadModFeatureSettings.Load()
                };
                errorCode = 12;
                GameLoadPatch.CurrentLoadingText = "InitializingFiles".GetGLString() + $" (0/{initializers_file.Length})";
                for (int i = 0; i < initializers_file.Length; i++)
                {
                    GameLoadPatch.CurrentLoadingText = "InitializingFiles".GetGLString() + $" ({i}/{initializers_file.Length})";
                    yield return null;

                    initializers_file[i]();
                }

                errorCode = 100;
            }
            finally
            {
                if (errorCode != 100)
                {
                    TownOfHost.Logger.Error($"初期化中にエラーが発生しました。エラーコード: {errorCode}", "ChainloaderFinishedBody");
                    GameLoadPatch.hasError = errorCode;
                }
                else
                {
                    IsLoaded = true;
                    TownOfHost.Logger.Info($"{Main.ModName} Loaded!", "Main");
                }
            }
        }

        /// <summary>
        /// 他Mod検出時のみ使う型登録。失敗した場合も例外を伝播させず、ログに残してfalseを返す。
        /// </summary>
        /// <returns>登録に成功したかどうか</returns>
        private static bool RegisterTypeInIl2CppWithFallback(Type type)
        {
            try
            {
                ClassInjector.RegisterTypeInIl2Cpp(type);
                return true;
            }
            catch (Exception ex)
            {
                TownOfHost.Logger.Error($"IL2CPPへの型登録に失敗しました(他Modとの型名の重複の可能性があります)。{type.FullName} を使う機能を無効化して読み込みを続行します: {ex.Message}", "ClassInjector");
                TownOfHost.Logger.Exception(ex, "ClassInjector");
                return false;
            }
        }

        private void InitConfigs()
        {
            /// Client Options
            HideName = Config.Bind("Client Options", "Hide Game Code Name", "Town-Of-Host-Fun");
            HideColor = Config.Bind("Client Options", "Hide Game Code Color", $"{ModColor}");
            ForceJapanese = Config.Bind("Client Options", "Force Japanese", false);
            JapaneseRoleName = Config.Bind("Client Options", "Japanese Role Name", true);
            ShowResults = Config.Bind("Result", "Show Results", true);
            Hiderecommendedsettings = Config.Bind("Client Options", "Hide recommended settings", false);
            UseWebHook = Config.Bind("Client Options", "UseWebHook", false);
            UseYomiage = Config.Bind("Client Options", "UseYomiage", false);
            CustomName = Config.Bind("Client Options", "CustomName", true);
            ShowGameSettingsTMP = Config.Bind("Client Options", "Show GameSettings", true);
            CustomSprite = Config.Bind("Client Options", "CustomSprite", true);
            HideSomeFriendCodes = Config.Bind("Client Options", "Hide Some Friend Codes", false);
            AutoSaveScreenShot = Config.Bind("Client Options", "Auto Save Autro ScreenShot", false);
            PreloadMapAssets = Config.Bind("Client Options", "Preload Map Assets", false);
            MapTheme = Config.Bind("Client Options", "MapTheme", AmongUs.Data.Settings.AudioSettingsData.DEFAULT_MUSIC_VOLUME);
            ViewPingDetails = Config.Bind("Client Options", "View Ping Details", false);
            DebugChatopen = Config.Bind("Client Options", "Debug Chat open", false);
            DebugSendAmout = Config.Bind("Client Options", "Debug Send Amout", false);
            DebugTours = Config.Bind("Client Options", "DebugTours", false);
            ShowDistance = Config.Bind("Client Options", "Show Distance", false);
            FpsLimitRemoval = Config.Bind("Client Options", "Fps Limit Removal", false);
            /// Other
            DebugKeyInput = Config.Bind("Authentication", "Debug Key", "");
            ExplosionKeyInput = Config.Bind("Authentication", "Explosion Key", "");

            JoinWord = Config.Bind("StreamMenu", "JoinWord", "");
            RemoveWord = Config.Bind("StreamMenu", "RemoveWord", "");

            AutoContinuePatch.AutoContinueEnabled = Config.Bind("AutoContinue", "AutoContinueEnabled", false);
            AutoContinuePatch.AutoContinueDelay = Config.Bind("AutoContinue", "AutoContinueDelay", 5f);

            Preset1 = Config.Bind("Preset Name Options", "Preset1", "Preset_1");
            Preset2 = Config.Bind("Preset Name Options", "Preset2", "Preset_2");
            Preset3 = Config.Bind("Preset Name Options", "Preset3", "Preset_3");
            Preset4 = Config.Bind("Preset Name Options", "Preset4", "Preset_4");
            Preset5 = Config.Bind("Preset Name Options", "Preset5", "Preset_5");
            Preset6 = Config.Bind("Preset Name Options", "Preset6", "Preset_6");
            Preset7 = Config.Bind("Preset Name Options", "Preset7", "Preset_7");

            BetaBuildURL = Config.Bind("Other", "BetaBuildURL", "");
            MessageWait = Config.Bind("Other", "MessageWait", 1f);
            LastKillCooldown = Config.Bind("Other", "LastKillCooldown", (float)30);
            LastShapeshifterCooldown = Config.Bind("Other", "LastShapeshifterCooldown", (float)30);
            LastKickModClient = Config.Bind("Other", "LastKickModClientValue", false);
            AcceptedTermsOfUse = Config.Bind("Other", "AcceptedTermsOfUse", false);

            DiscordIdInput = Config.Bind("BugReport", "DiscordID", "",
                "不具合報告に紐付けるDiscordのユーザーIDを入力してください。\n" +
                "IDの確認方法: Discordの設定 → 詳細設定 → 開発者モードをON → 自分のアイコンをクリック → IDをコピー");
        }

        public static bool IsCs()
        {
            var server = ServerManager.Instance?.CurrentRegion?.TranslateName;
            return server switch
            {
                null or StringNames.ServerNA or StringNames.ServerEU or StringNames.ServerAS or StringNames.ServerSA => false,
                _ => true
            };
        }
        public static bool IsAndroid()//参考元、SNR
        {
            //Android対応は参加者限定で一旦様子見たいなぁって思ってます。
            try
            {
                return Constants.GetPlatformType() == Platforms.Android;
            }
            catch (Exception e)
            {
                TownOfHost.Logger.Error(e.Message, "IsAndroidError");
                return false;
            }
        }
        public static bool IsPublicRoomAllowed(bool AllowCS = true)
        {
            if (!VersionChecker.IsSupported)
                return false;
            if (ModUpdater.BlockPublicRoom != null && ModUpdater.BlockPublicRoom.Value == true)
                return false;
            if (IsCs())
                return AllowCS;

            return !ModUpdater.hasUpdate && !ModUpdater.isBroken && AllowPublicRoom && IsPublicAvailableOnThisVersion;
        }
        public static bool IsroleAssigned
            => !SetRoleOverride/* && Options.CurrentGameMode == CustomGameMode.Standard*/ || SelectRolesPatch.roleAssigned;
    }
    public enum CustomDeathReason
    {
        Kill,
        Vote,
        Suicide,
        Spell,
        FollowingSuicide,
        Bite,
        Bombed,
        Misfire,
        Torched,
        Sniped,
        Revenge,
        Counter,
        Execution,
        Infected,
        Grim,
        Disconnected,
        Fall,
        Magic,
        Guess,
        TeleportKill,
        Trap,
        NotGather,

        // tohf
        BigBang,
        RunOver,
        Explosion,
        Evaporation,
        FakeDeath,
        Scapegoat,
        //KillHost, // 暗転対策のキル用
        Taking,
        DeathDueToFractures,
        Predation,
        Rebound,
        Poison,
        Firecrac,
        LonelyDeath,
        Petrify,
        Dumped,
        Sympathize,
        Burned,
        Finale,
        Baku,
        DelayKill,
        Ascension,
        Hit,
        Suffocation,
        Annihilated,
        etc = -1
    }
    //WinData
    public enum CustomWinner
    {
        Draw = -1,
        Default = -2,
        None = -3,
        Impostor = CustomRoles.Impostor,
        Crewmate = CustomRoles.Crewmate,
        Jester = CustomRoles.Jester,
        PlagueDoctor = CustomRoles.PlagueDoctor,
        Terrorist = CustomRoles.Terrorist,
        Lovers = CustomRoles.Lovers,
        RedLovers = CustomRoles.RedLovers,
        YellowLovers = CustomRoles.YellowLovers,
        BlueLovers = CustomRoles.BlueLovers,
        GreenLovers = CustomRoles.GreenLovers,
        WhiteLovers = CustomRoles.WhiteLovers,
        PurpleLovers = CustomRoles.PurpleLovers,
        MadonnaLovers = CustomRoles.MadonnaLovers,
        OneLove = CustomRoles.OneLove,
        Executioner = CustomRoles.Executioner,
        Arsonist = CustomRoles.Arsonist,
        Egoist = CustomRoles.Egoist,
        Jackal = CustomRoles.Jackal,
        Remotekiller = CustomRoles.Remotekiller,
        Chef = CustomRoles.Chef,
        Monochromer = CustomRoles.Monochromer,
        GrimReaper = CustomRoles.GrimReaper,
        CountKiller = CustomRoles.CountKiller,
        Workaholic = CustomRoles.Workaholic,
        MassMedia = CustomRoles.MassMedia,
        SantaClaus = CustomRoles.SantaClaus,
        DoppelGanger = CustomRoles.DoppelGanger,
        Vulture = CustomRoles.Vulture,
        CurseMaker = CustomRoles.CurseMaker,
        Fox = CustomRoles.Fox,
        PhantomThief = CustomRoles.PhantomThief,
        MilkyWay = CustomRoles.Vega,
        MadBetrayer = CustomRoles.MadBetrayer,
        Strawdoll = CustomRoles.Strawdoll,
        Missioneer = CustomRoles.Missioneer,

        // Tohf Winners
        Yandere = CustomRoles.Yandere,
        Jellyfish = CustomRoles.Jellyfish,
        Paparazzi = CustomRoles.Paparazzi,
        SnowWhite = CustomRoles.SnowWhite,
        VentFan = CustomRoles.VentFan,
        RuthlessWolf = CustomRoles.RuthlessWolf,
        AkujoHonmei = CustomRoles.Akujo,
        Medusa = CustomRoles.Medusa,
        MischievousGhost = CustomRoles.MischievousGhost,
        Seeker = CustomRoles.Seeker,
        DesPair = CustomRoles.DesPair,
        FallenAngel = CustomRoles.FallenAngel,

        HASTroll = CustomRoles.HASTroll,
        TaskPlayerB = CustomRoles.TaskPlayerB,
        SuddenDeathRed = 1000, SuddenDeathBlue = 1001, SuddenDeathYellow = 1002, SuddenDeathGreen = 1003, SuddenDeathPurple = 1004
    }
    /*public enum CustomRoles : byte
    {
        Default = 0,
        HASTroll = 1,
        HASHox = 2
    }*/
    public enum SuffixModes
    {
        None = 0,
        TOH,
        Streaming,
        Recording,
        RoomHost,
        OriginalName,
        Timer
    }
    public enum VoteMode
    {
        Default,
        Suicide,
        SelfVote,
        Skip
    }

    public enum TieMode
    {
        Default,
        All,
        Random
    }

    public enum CombinationRoles
    {
        None,
        AssassinandMerlin,
        DriverandBraid,
        FoolandNue,
        VegaandAltair,

        // Tohf
        SnowWhiteandDwarf,
    }
}