using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AmongUs.Data;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP.Utils;
using BepInEx.Unity.IL2CPP.Utils.Collections;
using HarmonyLib;
using Hazel;
using InnerNet;
using TMPro;
using TownOfHost;
using TownOfHost.Modules;
using TownOfHost.Modules.Extensions;
using UnityEngine;
using UnityEngine.ResourceManagement.AsyncOperations;
using static TownOfHost.Translator;


namespace TownOfHost
{
    [HarmonyPatch(typeof(GameStartManager), nameof(GameStartManager.MakePublic))]
    class MakePublicPatch
    {
        public static bool Prefix(GameStartManager __instance)
        {
            // 定数設定による公開ルームブロック
            if (!AmongUsClient.Instance.AmHost) return false;
            if (!Main.AllowPublicRoom)
            {
                var message = GetString("DisabledByProgram");
                Logger.Info(message, "MakePublicPatch");
                Logger.seeingame(message);
                return false;
            }
            if (!Main.IsPublicRoomAllowed())
            {
                var message = "";
                if (!Main.IsPublicAvailableOnThisVersion) message = GetString("PublicNotAvailableOnThisVersion");
                if (!VersionChecker.IsSupported) message = GetString("UnsupportedVersion");
                if (ModUpdater.isBroken) message = GetString("ModBrokenMessage");
                if (ModUpdater.hasUpdate) message = GetString("CanNotJoinPublicRoomNoLatest");
                Logger.Info(message, "MakePublicPatch");
                Logger.seeingame(message);
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(MMOnlineManager), nameof(MMOnlineManager.Start))]
    class MMOnlineManagerStartPatch
    {
        public static void Postfix(MMOnlineManager __instance)
        {
            //ローカルのHaS作成ボタン削除
            var delhas = GameObject.Find("CreateHnSGameButton");
            if (delhas) delhas?.SetActive(false);
        }
    }

    [HarmonyPatch(typeof(CreateGameOptions), nameof(CreateGameOptions.Show)), HarmonyPriority(Priority.VeryLow)]
    class CreateGameOptionsShowPatch
    {
        public static void Prefix(CreateGameOptions __instance)
        {
            //HaSボタンを非表示にする
            __instance.modeButtons[1]?.gameObject?.SetActive(false);

            //マップIdが無効な時画面の操作ができなくなってしまうのを修正
            var mapId = GameOptionsManager.Instance.CurrentGameOptions.MapId;

            if (__instance.mapTooltips.Length <= mapId)
            {
                GameOptionsManager.Instance.CurrentGameOptions.SetByte(AmongUs.GameOptions.ByteOptionNames.MapId, 0);
                GameOptionsManager.Instance.currentHostOptions.SetByte(AmongUs.GameOptions.ByteOptionNames.MapId, 0);
            }
        }
        public static void Postfix(CreateGameOptions __instance)
        {
            //ノーマルモードを選択させる
            __instance.SelectMode(0, false);
            __instance.SetCurrentServer();
            //__instance.UpdateServerText(ServerManager.Instance.CurrentRegion.Name);
        }
    }

    [HarmonyPatch(typeof(CreateGameOptions), nameof(CreateGameOptions.SelectMode))]
    class CreateGameOptionsSelectModePatch
    {
        //通常モードを選択させる
        public static void Prefix(ref int i)
        {
            i = 0;
        }
    }

    [HarmonyPatch(typeof(CreateGameOptions), nameof(CreateGameOptions.OpenServerDropdown))]
    class CreateGameOptionsOpenServerDropdown
    {
        public static void Prefix(CreateGameOptions __instance)
        {
            __instance.serverDropdown.transform.localPosition = new Vector3(2.08f, -1.63f, -15f);
        }
    }
    /*
    [HarmonyPatch(typeof(ServerDropdown), nameof(ServerDropdown.FillServerOptions))]
    class ServerDropdownFillServerOptionsPatch
    {
        public static void Prefix(ServerDropdown __instance)
        {
            var serverbuttons = __instance.gameObject.GetComponentsInChildren<Transform>(true)
                .Where(transform => transform.name == "ServerOption(Clone)")
                .Select(t => t.gameObject);
            int loop = 0;
            foreach (var serverbtn in serverbuttons)
            {
                loop++;
                serverbtn.gameObject.name += $"({loop})";
                var tmp = serverbtn.gameObject.transform.FindChild("ClassicText").GetComponent<TextMeshPro>();
                var text = tmp.text;
                if (!(text == "アジア" || text == "北米" || text == "欧州"))
                {
                    tmp.color = Color.red;
                    serverbtn.GetComponent<ButtonRolloverHandler>().OverColor = new(Color.red.r * 0.7f, Color.red.g * 0.7f, Color.red.b * 0.7f, Color.red.a * 0.7f);
                    serverbtn.GetComponent<ButtonRolloverHandler>().OutColor = Color.red;
                    tmp.ForceMeshUpdate();
                }
            }
        }
    }
    */

    [HarmonyPatch(typeof(CreateGameOptions), nameof(CreateGameOptions.OpenTab))]
    class CreateGameOptionsOpenTabPatch
    {
        public static void Prefix(CreateGameOptions __instance)
        {
            CreateGameOptionsUpdateServerText.Prefix();

            __instance.chatTypeButtons.Last().gameObject.SetActive(false);
            __instance.chatTypeButtons.First().OnClick.Invoke();
            CreateGameOptionsUpdateServerText.Prefix();
        }
        public static void Postfix(CreateGameOptions __instance)
        {
            var parentcontent = __instance.transform.FindChild("ParentContent");
            // ロビー作成画面の「ゲームタイプ」設定を削除
            var generaltab = parentcontent.FindChild("Content/GeneralTab/");
            var modeopts = generaltab.FindChild("ModeOptions");
            modeopts.gameObject.SetActive(false);
            var mappicker = generaltab.FindChild("MapPickerVariantCreateGame");
            var numopt = generaltab.FindChild("GameOption_Number");
            var labelopt = generaltab.FindChild("LevelOptions");
            var serveropt = generaltab.FindChild("ServerOption");
            var aprilfoolsopt = generaltab.FindChild("AprilFoolsOption");
            mappicker.SetY(-0.0343f);
            numopt.SetY(0.174f);
            labelopt.SetY(-0.2368f);
            serveropt.SetY(-0.6559f);
            aprilfoolsopt?.SetY(-1.044f);
            // ゲーム作成時の確認画面の「クラシック」文字を削除
            var modetext = parentcontent.FindChild("ConfirmPopUp/ContainerConfirm/Tooltip/ModeText");
            modetext.gameObject.SetActive(false);
        }
    }
    [HarmonyPatch(typeof(CreateGameOptions), nameof(CreateGameOptions.UpdateServerText))]
    class CreateGameOptionsUpdateServerText
    {
        public static void Prefix()
        {
            var obj = GameObject.Find("MainMenuManager/MainUI/AspectScaler/CreateGameScreen/ParentContent/Content/CreateGame");
            if (obj == null) return;
            if (ServerManager.Instance?.CurrentRegion?.Name == null) return;

            var nowserver = ServerManager.Instance.CurrentRegion.Name;
            if ((Main.IsAndroid() && !Main.IsCs()) || !(nowserver is "North America" or "Europe" or "Asia"))
            {
                obj.transform.localPosition = SharedVector.offMap3;
            }
            else
            {
                obj.transform.localPosition = new Vector3(2.2664f, -4.71f, -12f);
            }
        }
    }

    // なんだこれ!!!
    /*[HarmonyPatch(typeof(SplashManager), nameof(SplashManager.Update))]
    class SplashLogoAnimatorPatch
    {
        public static void Prefix(SplashManager __instance)
        {
            if (DebugModeManager.AmDebugger)
            {
                __instance.sceneChanger.AllowFinishLoadingScene();
                __instance.startedSceneLoad = true;
            }
        }
    }*/
    [HarmonyPatch(typeof(EOSManager), nameof(EOSManager.IsAllowedOnline))]
    class RunLoginPatch
    {
        public static void Prefix(ref bool canOnline)
        {
#if DEBUG
            if (CultureInfo.CurrentCulture.Name != "ja-JP") canOnline = false;
#endif
        }
    }
    [HarmonyPatch(typeof(BanMenu), nameof(BanMenu.SetVisible))]
    class BanMenuSetVisiblePatch
    {
        public static bool Prefix(BanMenu __instance, bool show)
        {
            if (!AmongUsClient.Instance.AmHost) return true;
            show &= PlayerControl.LocalPlayer && PlayerControl.LocalPlayer.Data != null;
            __instance.BanButton.gameObject.SetActive(AmongUsClient.Instance.CanBan());
            __instance.KickButton.gameObject.SetActive(AmongUsClient.Instance.CanKick());
            __instance.MenuButton.gameObject.SetActive(show);
            return false;
        }
    }
    [HarmonyPatch(typeof(InnerNet.InnerNetClient), nameof(InnerNet.InnerNetClient.CanBan))]
    class InnerNetClientCanBanPatch
    {
        public static bool Prefix(InnerNet.InnerNetClient __instance, ref bool __result)
        {
            __result = __instance.AmHost;
            return false;
        }
    }
    [HarmonyPatch(typeof(InnerNet.InnerNetClient), nameof(InnerNet.InnerNetClient.KickPlayer))]
    class KickPlayerPatch
    {
        public static void Prefix(InnerNet.InnerNetClient __instance, int clientId, bool ban)
        {
            if (!AmongUsClient.Instance.AmHost) return;
            if (ban) BanManager.AddBanPlayer(AmongUsClient.Instance.GetRecentClient(clientId));
        }
    }
    [HarmonyPatch(typeof(InnerNetClient), nameof(InnerNetClient.SendAllStreamedObjects))]
    class InnerNetObjectSerializePatch
    {
        public static void Prefix(InnerNetClient __instance)
        {
            if (AmongUsClient.Instance.AmHost)
                GameOptionsSender.SendAllGameOptions();
        }
    }
    [HarmonyPatch]
    class InnerNetClientPatch
    {
        [HarmonyPatch(typeof(InnerNetClient), nameof(InnerNetClient.HandleMessage)), HarmonyPrefix]
        public static bool HandleMessagePatch(InnerNetClient __instance, MessageReader reader, SendOption sendOption)
        {
            /*
            if (DebugModeManager.IsDebugMode)
            {
                Logger.Info($"HandleMessagePatch:Packet({reader.Length}) ,SendOption:{sendOption}", "InnerNetClient");
            }
            else if (reader.Length > 1000)
            {
                Logger.Info($"HandleMessagePatch:Large Packet({reader.Length})", "InnerNetClient");
            }*/
            return true;
        }
        public static bool DontTouch = false;
        private static void FixedUpdatePatch(InnerNetClient __instance)
        {
            var nowMs = Environment.TickCount64;
            if (lastBucketTickMs == 0)
            {
                lastBucketTickMs = nowMs;
            }

            var elapsedSec = (int)((nowMs - lastBucketTickMs) / 1000);
            if (elapsedSec > 0)
            {
                if (elapsedSec >= BucketSeconds)
                {
                    for (int i = 0; i < BucketSeconds; i++)
                    {
                        secondBuckets[i] = default;
                    }
                    activePacketKinds.Clear();
                }
                else
                {
                    for (int s = 1; s <= elapsedSec; s++)
                    {
                        var clearIndex = (bucketIndex + s) % BucketSeconds;
                        secondBuckets[clearIndex] = default;
                    }
                }
                bucketIndex = (bucketIndex + elapsedSec) % BucketSeconds;
                lastBucketTickMs += elapsedSec * 1000L;
            }
        }

        private const int BucketSeconds = 10;
        private const int WarningThreshold = 100;
        private const long WarnCooldownMs = 5000;
        private const int WarnStepDelta = 10;
        private const long WarnStepMinIntervalMs = 1000;

        private struct PacketBucket
        {
            public int Count;
            public int MaxSize;
        }

        private static readonly PacketBucket[] secondBuckets = new PacketBucket[BucketSeconds];
        private static readonly Dictionary<int, int> activePacketKinds = new(32);
        private static int bucketIndex;
        private static long lastBucketTickMs;
        private static long lastWarnTickMs;
        private static int lastWarnedTotal;

        private static int ReadPackedInt32(byte[] buffer, int limit, ref int pos)
        {
            if (pos >= limit) return -1;
            byte b = buffer[pos++];
            if ((b & 0x80) == 0) return b;
            int value = b & 0x7F;
            int shift = 7;
            while (pos < limit && shift < 32)
            {
                b = buffer[pos++];
                value |= (b & 0x7F) << shift;
                if ((b & 0x80) == 0) return value;
                shift += 7;
            }
            return value;
        }

        private static string FormatPacketKind(int key)
        {
            int rootTag = (key >> 16) & 0xFF;
            int subTag = (key >> 8) & 0xFF;
            int callId = key & 0xFF;
            string rootName = rootTag switch
            {
                5 => "GameData",
                6 => "GameDataTo",
                _ => $"Tag{rootTag}"
            };
            if (subTag == 0) return rootName;
            if (subTag == 1) return $"{rootName}/Data";
            if (subTag == 2)
            {
                string rpcName = Enum.GetName(typeof(RpcCalls), (byte)callId)
                    ?? Enum.GetName(typeof(CustomRPC), (byte)callId)
                    ?? callId.ToString();
                return $"{rootName}/RPC({rpcName})";
            }
            return $"{rootName}/Sub{subTag}";
        }

        // 送信元特定用に先頭メッセージのタグとRPC番号だけを軽量に読み取る
        private static int InspectPacketKind(MessageWriter msg)
        {
            try
            {
                var buf = msg.Buffer;
                int len = msg.Length;
                if (buf == null || len < 3) return 0;

                int pos = 0;
                ushort partLen = (ushort)(buf[pos] | (buf[pos + 1] << 8));
                byte rootTag = buf[pos + 2];
                pos += 3;
                if (partLen == 0 || rootTag is not (5 or 6)) return rootTag << 16;

                int partEnd = Math.Min(len, pos + partLen);
                if (pos + 4 > partEnd) return rootTag << 16;
                pos += 4; // GameId (int32)
                if (rootTag == 6)
                {
                    if (ReadPackedInt32(buf, partEnd, ref pos) < 0) return rootTag << 16;
                }

                if (pos + 3 > partEnd) return rootTag << 16;
                ushort subLen = (ushort)(buf[pos] | (buf[pos + 1] << 8));
                byte subTag = buf[pos + 2];
                pos += 3;
                if (subLen == 0) return (rootTag << 16) | (subTag << 8);

                if (subTag == 2 && pos < partEnd)
                {
                    // RPC: Packed NetId の直後に 1byte CallId
                    if (ReadPackedInt32(buf, Math.Min(partEnd, pos + subLen), ref pos) >= 0 && pos < partEnd)
                    {
                        byte callId = buf[pos];
                        return (rootTag << 16) | (subTag << 8) | callId;
                    }
                }
                return (rootTag << 16) | (subTag << 8);
            }
            catch
            {
                return 0;
            }
        }

        [HarmonyPatch(typeof(InnerNetClient), nameof(InnerNetClient.SendOrDisconnect)), HarmonyPrefix]
        public static bool SendOrDisconnectPatch(InnerNetClient __instance, MessageWriter msg)
        {
            //分割するサイズ。大きすぎるとリトライ時不利、小さすぎると受信パケット取りこぼしが発生しうる。
            var limitSize = 1000;
            var packetKind = InspectPacketKind(msg);

            if (msg.Length > limitSize)
            {
                Logger.Info($"SendOrDisconnectPatch:Large Packet({msg.Length}) ,SendOption:{msg.SendOption} ,Source:{FormatPacketKind(packetKind)}", "InnerNetClient");
            }
            //メッセージピークのログ出力
            if (msg.SendOption == SendOption.Reliable)
            {
                FixedUpdatePatch(__instance);
                ref var curBucket = ref secondBuckets[bucketIndex];
                curBucket.Count++;
                if (msg.Length > curBucket.MaxSize) curBucket.MaxSize = msg.Length;

                if (activePacketKinds.TryGetValue(packetKind, out var kindCount))
                    activePacketKinds[packetKind] = kindCount + 1;
                else
                    activePacketKinds[packetKind] = 1;

                int totalMessages = 0;
                int recent1s = curBucket.Count;
                int maxPacketSize = 0;
                for (int i = 0; i < BucketSeconds; i++)
                {
                    totalMessages += secondBuckets[i].Count;
                    if (secondBuckets[i].MaxSize > maxPacketSize)
                        maxPacketSize = secondBuckets[i].MaxSize;
                }

                if (totalMessages > WarningThreshold)
                {
                    var nowMs = Environment.TickCount64;
                    var elapsedSinceWarn = nowMs - lastWarnTickMs;
                    bool shouldWarn = lastWarnTickMs == 0
                        || elapsedSinceWarn >= WarnCooldownMs
                        || (elapsedSinceWarn >= WarnStepMinIntervalMs && totalMessages >= lastWarnedTotal + WarnStepDelta);

                    if (shouldWarn)
                    {
                        int top1Key = 0, top1Count = 0;
                        int top2Key = 0, top2Count = 0;
                        foreach (var kv in activePacketKinds)
                        {
                            if (kv.Value > top1Count)
                            {
                                top2Key = top1Key; top2Count = top1Count;
                                top1Key = kv.Key; top1Count = kv.Value;
                            }
                            else if (kv.Value > top2Count)
                            {
                                top2Key = kv.Key; top2Count = kv.Value;
                            }
                        }
                        var sourceSummary = top2Count > 0
                            ? $"{FormatPacketKind(top1Key)}:{top1Count}, {FormatPacketKind(top2Key)}:{top2Count}"
                            : $"{FormatPacketKind(top1Key)}:{top1Count}";

                        Logger.Warn(
                            $"SendOrDisconnectPatch:Packet Spam Detected (1s:{recent1s}, 10s:{totalMessages}, maxSize:{maxPacketSize}B, top:[{sourceSummary}], ping:{__instance.Ping}ms, resends:{__instance.Resends})",
                            "InnerNetClient");

                        lastWarnTickMs = nowMs;
                        lastWarnedTotal = totalMessages;
                    }
                }
                else
                {
                    lastWarnTickMs = 0;
                    lastWarnedTotal = 0;
                }
            }
            if (!Options.FixSpawnPacketSize.GetBool() && !Utils.IsRestriction()) return true;
            if (DontTouch || AntiBlackout.IsCached) return true;

            //ラージパケットを分割(9人以上部屋で落ちる現象の対策コード)

            //メッセージが大きすぎる場合は分割して送信を試みる
            if (msg.Length > limitSize)
            {
                var writer = MessageWriter.Get(msg.SendOption);
                var reader = MessageReader.Get(msg.ToByteArray(false));

                //Tagレベルの処理
                while (reader.Position < reader.Length)
                {
                    //Logger.Info($"SendOrDisconnectPatch:reader {reader.Position} / {reader.Length}", "InnerNetClient");

                    var partMsg = reader.ReadMessage();
                    var tag = partMsg.Tag;

                    //Logger.Info($"SendOrDisconnectPatch:partMsg Tag={tag} Length={partMsg.Length}", "InnerNetClient");

                    //TagがGameData,GameDataToの場合のみ分割処理
                    //それ以外では多分分割しなくても問題ない
                    if (tag is 5 or 6 && partMsg.Length > limitSize)
                    {
                        //分割を試みる
                        DivideLargeMessage(__instance, writer, partMsg);
                    }
                    else
                    {
                        //そのまま追加
                        WriteMessage(writer, partMsg);
                    }

                    //送信サイズが制限を超えた場合は送信
                    if (writer.Length > limitSize)
                    {
                        Send(__instance, writer);
                        writer.Clear(writer.SendOption);
                    }
                }

                //残りの送信
                if (writer.HasBytes(7))
                {
                    Send(__instance, writer);
                }

                writer.Recycle();
                reader.Recycle();
                return false;
            }
            return true;
        }
        private static void DivideLargeMessage(InnerNetClient __instance, MessageWriter writer, MessageReader partMsg)
        {
            var tag = partMsg.Tag;
            var GameId = partMsg.ReadInt32();
            var ClientId = -1;

            //元と同じTagを開く
            writer.StartMessage(tag);
            writer.Write(GameId);
            if (tag == 6)
            {
                ClientId = partMsg.ReadPackedInt32();
                writer.WritePacked(ClientId);
            }

            //Flag単位の処理
            while (partMsg.Position < partMsg.Length)
            {
                var subMsg = partMsg.ReadMessage();
                var subLength = subMsg.Length;

                //加算すると制限を超える場合は先に送信
                if (writer.Length + subLength > 800)
                {
                    writer.EndMessage();
                    Send(__instance, writer);
                    //再度Tagを開く
                    writer.Clear(writer.SendOption);
                    writer.StartMessage(tag);
                    writer.Write(GameId);
                    if (tag == 6)
                    {
                        writer.WritePacked(ClientId);
                    }
                }
                //メッセージの出力
                WriteMessage(writer, subMsg);
            }
            writer.EndMessage();
        }

        private static void WriteMessage(MessageWriter writer, MessageReader reader)
        {
            writer.Write((ushort)reader.Length);
            writer.Write(reader.Tag);
            writer.Write(reader.ReadBytes(reader.Length));
        }

        private static void Send(InnerNetClient __instance, MessageWriter writer)
        {
            //Logger.Info($"SendOrDisconnectPatch: SendMessage Length={writer.Length}", "InnerNetClient");
            var err = __instance.connection.Send(writer);
            if (err != SendErrors.None)
            {
                Logger.Info($"SendOrDisconnectPatch: SendMessage Error={err}", "InnerNetClient");
            }
        }
    }

    [HarmonyPatch(typeof(AmongUsClient))]
    public class PreloadMapPatch
    {
        public static bool lastToggle = false;
        public static List<AsyncOperationHandle> handles = new();
        public static Dictionary<byte, ShipStatus> ships = new();

        [HarmonyPostfix]
        [HarmonyPatch(nameof(AmongUsClient.Awake))]
        [HarmonyPatch(nameof(AmongUsClient.OnGameJoined))]
        public static void Preload()
        {
            if (Main.PreloadMapAssets?.Value == null) return;
            if (lastToggle == Main.PreloadMapAssets.Value) return;
            lastToggle = Main.PreloadMapAssets.Value;

            if (lastToggle)
            {
                AmongUsClient.Instance.StartCoroutine(CoLoadAssets().SafeWrap().WrapToIl2Cpp());
            }
            else
            {
                foreach (var handle in handles)
                {
                    Logger.Warn($"Start Unload {(handle.Result.TryCast<GameObject>(out var obj) ? obj.name : "???")}", nameof(PreloadMapPatch));
                    if (handle.IsValid())
                        handle.Release();
                }
                ships.Clear();
                handles.Clear();
            }
        }

        public static IEnumerator CoLoadAssets()
        {
            var maps = EnumHelper.GetAllValues<CustomMapNames>();
            var shipPrefabs = AmongUsClient.Instance.ShipPrefabs;
            for (var i = 0; i < maps.Length; ++i)
            {
                var mapId = maps[i];
                var ship = shipPrefabs[i];
                if (lastToggle == false) break; //途中でOFFになった場合は中断
                yield return CoLoad(ship, mapId);
            }
        }

        public static IEnumerator CoLoad(UnityEngine.AddressableAssets.AssetReference ship, CustomMapNames mapId)
        {
            AsyncOperationHandle handle;

            if (ship.OperationHandle.IsValid() && ship.OperationHandle.Status == AsyncOperationStatus.Succeeded)
            {
                Logger.Warn($"Skip Load {mapId}", nameof(PreloadMapPatch));
                handle = ship.OperationHandle;
            }
            else
            {
                Logger.Warn($"Start Load {mapId}", nameof(PreloadMapPatch));
                handle = ship.LoadAssetAsync<GameObject>();
                handles.Add(handle);

                yield return handle;
            }

            Logger.Warn($"End Load {mapId}", nameof(PreloadMapPatch));

            if (handle.IsValid() && handle.Status == AsyncOperationStatus.Succeeded)
            {
                var obj = handle.Result.Cast<GameObject>();
                ships[(byte)mapId] = obj.GetComponent<ShipStatus>();
            }
            else
            {
                Logger.Error($"Failed to load {mapId}", nameof(PreloadMapPatch));
            }
        }
        
    }
}
[HarmonyPatch(typeof(CreateGameOptions), nameof(CreateGameOptions.Confirm))]
class CreateGameOptionsConfirmPatch
{
    private static readonly ManualLogSource Logger = BepInEx.Logging.Logger.CreateLogSource("TOHFLoaderLoad");

    public static bool Prefix(CreateGameOptions __instance)
    {
        __instance.StartCoroutine(CoShowTohMessage(__instance).SafeWrap().WrapToIl2Cpp());
        Logger.LogInfo("[LoadScreen] Confirm() called – starting ToH-Fun loading screen.");
        return true;
    }

    private static IEnumerator CoShowTohMessage(CreateGameOptions __instance)
    {
        yield return new WaitForSeconds(0.2f);

        // --- Canvas 作成 ---
        var canvasObj = new GameObject("ToHLoadCanvas");
        var canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;
        var canvasScaler = canvasObj.AddComponent<UnityEngine.UI.CanvasScaler>();
        canvasScaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
        canvasObj.AddComponent<UnityEngine.UI.GraphicRaycaster>();

        // --- ロゴ画像 ---
        Sprite logoSprite = null;
        try
        {
            var assembly = ModAssemblyInfo.ModAssembly;
            using (var stream = assembly.GetManifestResourceStream(TownOfHost.Event.April ? AprilManager.GetAprilSpritePath() : "TownOfHost.Resources.TownOfHost-Fun.png"))
            {
                if (stream != null)
                {
                    byte[] buffer = new byte[stream.Length];
                    stream.Read(buffer, 0, buffer.Length);
                    var tex = new Texture2D(1, 1);
                    tex.LoadImage(buffer);
                    tex.Apply();
                    logoSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
                }
            }
        }
        catch (System.Exception) { }

        UnityEngine.UI.Image logoImage = null;
        if (logoSprite != null)
        {
            var logoObj = new GameObject("TOHFLogo");
            logoObj.transform.SetParent(canvasObj.transform, false);
            logoImage = logoObj.AddComponent<UnityEngine.UI.Image>();
            logoImage.sprite = logoSprite;
            logoImage.color = new Color(1f, 1f, 1f, 0f);
            // --- 1/3 に縮小 ---
            logoImage.rectTransform.sizeDelta = new Vector2(logoSprite.rect.width / 3f, logoSprite.rect.height / 3f);
            logoImage.rectTransform.anchoredPosition = new Vector2(0, 100);
        }

        var MSG = "RoomCreateMsg";
        // --- メッセージと確率 ---
        var messages = new (int num, float probability)[]
        {//内容, 確率
                (1, 0.39f),
                (2, 0.29f),
                (3, 0.1f),
                (4, 0.1f),
                (5, 0.1f),
                (6, 0.01f),
                (7, 0.01f)
        };

        // 確率でランダム選択
        float r = UnityEngine.Random.value; // 0〜1
        string chosenMessage = MSG + messages[0].num;
        float cumulative = 0f;
        foreach (var m in messages)
        {
            cumulative += m.probability;
            if (r <= cumulative)
            {
                chosenMessage = MSG + m.num;
                break;
            }
        }

        var textObj = new GameObject("ToHLoadText");
        textObj.transform.SetParent(canvasObj.transform, false);
        var textComp = textObj.AddComponent<TextMeshProUGUI>();
        textComp.text = chosenMessage.GetString();
        textComp.fontSize = 48 / 3f; // 1/3 に縮小
        textComp.alignment = TextAlignmentOptions.Center;
        textComp.fontStyle = FontStyles.Bold;
        textComp.color = new Color(1f, 1f, 1f, 0f);
        textComp.enableWordWrapping = false;
        textComp.rectTransform.sizeDelta = new Vector2(800 / 3f, 200 / 3f); // 1/3 に縮小
        textComp.rectTransform.anchoredPosition = new Vector2(0, -100 / 3f); // 1/3 に調整

        // --- ステータス用テキスト ---
        var statusObj = new GameObject("ToHLoadStatus");
        statusObj.transform.SetParent(canvasObj.transform, false);
        var statusText = statusObj.AddComponent<TMPro.TextMeshProUGUI>();
        statusText.fontSize = textComp.fontSize * 2f / 3f; // メインの2/3サイズ
        statusText.color = new Color(0.7f, 0.7f, 0.7f, 0.5f); // 薄い灰色
        statusText.alignment = TextAlignmentOptions.Center;
        statusText.text = "";
        statusText.rectTransform.sizeDelta = new Vector2(800 / 3f, 100 / 3f); // 横幅はメインに合わせつつ縦は小さめ
        statusText.rectTransform.anchoredPosition = textComp.rectTransform.anchoredPosition + new Vector2(0f, -textComp.rectTransform.sizeDelta.y);

        // 表示するステップ（ランダム切替）
        string[] steps = new string[]
        {
    "Creating Room...",
    "Loading GameOptions...",
    "Loading CustomGameMode...",
    "Initializing OptionsMenu...",
    "Loading Roles..."
        };


        __instance.StartCoroutine(ShowLoadingSteps(statusText, steps).SafeWrap().WrapToIl2Cpp());


        IEnumerator ShowLoadingSteps(TMPro.TextMeshProUGUI text, string[] stepsArray)
        {
            while (text != null)
            {
                int i = UnityEngine.Random.Range(0, stepsArray.Length);
                text.text = stepsArray[i];

                yield return new WaitForSeconds(UnityEngine.Random.Range(1.0f, 1.5f));
            }
        }


        // --- フェードイン ---
        try
        {
            float fade = 0f;
            while (fade < 1f)
            {
                fade += Time.deltaTime * 0.8f;
                if (textComp != null) textComp.color = new Color(1f, 1f, 1f, fade);
                if (logoImage != null)
                    logoImage.color = new Color(1f, 1f, 1f, fade);
                yield return null;
            }

            int optionWaitFrames = 0;
            while (!TownOfHost.Options.IsLoaded && ++optionWaitFrames <= 1800)
                yield return null;

            yield return new WaitForSeconds(4f);

            // --- フェードアウト ---
            fade = 1f;
            while (fade > 0f)
            {
                fade -= Time.deltaTime * 1.2f;
                if (textComp != null) textComp.color = new Color(1f, 1f, 1f, fade);
                if (logoImage != null)
                    logoImage.color = new Color(1f, 1f, 1f, fade);
                yield return null;
            }
        }
        finally
        {
            if (canvasObj != null)
                UnityEngine.Object.Destroy(canvasObj);
        }
    }
}

[HarmonyPatch(typeof(LobbyBehaviour), nameof(LobbyBehaviour.Start))]
class LobbySpacePatch
{
    public static void Postfix(LobbyBehaviour __instance)
    {
        DataManager.Player.Onboarding.ViewedMinPlayerWarning = true;

        __instance.StartCoroutine(Blacklist.FetchBlacklist().SafeWrap().WrapToIl2Cpp());

        RequestSender.AllowPromotion = false;

        var collider = __instance.transform.FindChild("Background").gameObject.AddComponent<PolygonCollider2D>();
        collider.pathCount = 2;

        // 外側
        collider.SetPath(0, new Vector2[]
        {
            new(-50f, 50f),
            new(50f, 50f),
            new(50f, -50f),
            new(-50f, -50f)
        });

        // 内側
        collider.SetPath(1, new Vector2[]
        {
            new(-10f, 10f),
            new(10f, 10f),
            new(10f, -10f),
            new(-10f, -10f)
        });

        // ロビーパネルのボタン追加
        if (TownOfHost.GameStates.IsOnlineGame)
        {
            var lobbyInfoPane = GameObject.Find("Main Camera/Hud/LobbyInfoPane").GetComponent<LobbyInfoPane>();
            var gameCodeSection = lobbyInfoPane.transform.FindChild("AspectSize/GameCodeSection").gameObject;
            var copiedGameCode = gameCodeSection.transform.FindChild("CopiedGameCode");
            var copiedGameCodeText = copiedGameCode.transform.FindChild("Text").GetComponent<TextMeshPro>();
            copiedGameCodeText.DestroyTranslator();
            bool? duplicate = null;
            var copyCodeButton = gameCodeSection.transform.FindChild("CopyGameCodeButton").gameObject;
            copyCodeButton.GetComponent<PassiveButton>().OnClick.AddListener((Action)(() =>
            {
                if (duplicate is false) duplicate = true;
                copiedGameCodeText.text = GetString(StringNames.RoomCodeCopied);
            }));
            if (RequestSender.GetAPIKey() != string.Empty)
            {
                var promotionButton = UnityEngine.Object.Instantiate(copyCodeButton, gameCodeSection.transform);
                promotionButton.name = "PromotionButton";
                promotionButton.transform.SetLocalX(promotionButton.transform.localPosition.x - 0.573f);
                {
                    var icon = promotionButton.transform.FindChild("Icon").GetComponent<SpriteRenderer>();
                    icon.sprite = UtilsSprite.LoadSprite("TownOfHost.Resources.PromotionButton_Disabled.png", 230f);

                    var passiveButton = promotionButton.GetComponent<PassiveButton>();
                    passiveButton.OnClick = new();
                    passiveButton.OnClick.AddListener((Action)(() =>
                    {
                        RequestSender.AllowPromotion = !RequestSender.AllowPromotion;
                        copiedGameCodeText.text = ("Promotion" + (RequestSender.AllowPromotion ? "Ena" : "Disa") + "bled").GetString();
                        icon.sprite = UtilsSprite.LoadSprite($"TownOfHost.Resources.PromotionButton_{(RequestSender.AllowPromotion ? "Ena" : "Disa") + "bled"}.png", 230f);
                        if (RequestSender.AllowPromotion && AmongUsClient.Instance != null)
                        {
                            var roleCount = UtilsF.GetRoleCounts();
                            AmongUsClient.Instance.StartCoroutine(
                            RequestSender.SendUpdateRequest(new RequestSender.RequestData
                            {
                                roomCode = UtilsF.GetRoomCode(),
                                hostName = (PlayerControl.LocalPlayer?.Data?.PlayerName ?? "").RemoveHtmlTags(),
                                status = RequestSender.RequestStatus.InLobby,
                                playerCount = PC.AllPlayerControls.Count,
                                maxPlayers = GameOptionsManager.Instance?.CurrentGameOptions?.MaxPlayers ?? 0,
                                role_impcount = roleCount.imp,
                                role_madcount = roleCount.mad,
                                role_crewcount = roleCount.crew,
                                role_neucount = roleCount.neu,
                                role_addoncount = roleCount.addon
                            }).SafeWrap().WrapToIl2Cpp());
                        }
                        else
                        {
                            AmongUsClient.Instance.StartCoroutine(
                            RequestSender.SendDeleteRequest(new RequestSender.RequestData
                            {
                                roomCode = UtilsF.GetRoomCode(),
                                hostName = "",
                                status = RequestSender.RequestStatus.None,
                                playerCount = 0,
                                maxPlayers = 0,
                                role_impcount = 0,
                                role_madcount = 0,
                                role_crewcount = 0,
                                role_neucount = 0,
                                role_addoncount = 0,
                            }).SafeWrap().WrapToIl2Cpp());
                        }
                        copiedGameCodeText.transform.parent.gameObject.SetActive(true);
                        SoundManager.Instance.StopSound(lobbyInfoPane.CopyCodeSound);
                        SoundManager.Instance.PlaySound(lobbyInfoPane.CopyCodeSound, false);

                        duplicate = false;
                        _ = new LateTask(() =>
                        {
                            if (duplicate is false) copiedGameCodeText.transform.parent.gameObject.SetActive(false);
                            duplicate = null;
                        }, 2.2f, NoLog: true);
                    }));
                }
            }
        }

        if (!TownOfHost.Event.April) return;
        var space = new GameObject("Space(Mod)");
        space.transform.parent = __instance.transform;
        space.transform.localPosition = new(0f, 0f, 50f);
        var sr = space.AddComponent<SpriteRenderer>();
        sr.sprite = UtilsSprite.LoadSprite(AprilManager.GetAprilMenubackgroundPath());
    }
}