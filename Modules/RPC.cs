using System;
using System.Collections;
using System.Linq;
using AmongUs.GameOptions;
using BepInEx.Unity.IL2CPP.Utils.Collections;
using HarmonyLib;
using Hazel;
using TownOfHost.Modules;
using TownOfHost.Modules.Extensions;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Crewmate;
using TownOfHost.Roles.Impostor;
using static TownOfHost.Translator;

namespace TownOfHost
{
    public enum CustomRPC
    {
        VersionCheck = 80,
        RequestRetryVersionCheck = 81,
        SyncCustomSettings = 100,
        SyncAssignOption,
        SetDeathReason,
        EndGame,
        PlaySound,
        SetCustomRole,
        ReplaceSubRole,
        SetNameColorData,
        SetRealKiller,
        SetLoversPlayers,
        SetMadonnaLovers,
        ModUnload = 111,
        SyncYomiage,
        MeetingInfo,
        CustomRoleSync,
        SetAntiTeleporterPosition,
        // Tohf
        Notify,
        SetAkujoHonmei,
        SetAkujoKeep,
        SurviveKillerSync,
        CustomSubRoleSync,
        ShowMeetingKill,
        ClientSendHideMessage,
        SyncModSystem,
        SyncAssassinState,
        DestroyLobby,
        GetAchievement,
        PublicRoleSync
    }
    public enum Sounds
    {
        KillSound,
        TaskComplete
    }
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.HandleRpc))]
    internal class RPCHandlerPatch
    {
        public static bool Prefix(PlayerControl __instance, [HarmonyArgument(0)] byte callId, [HarmonyArgument(1)] MessageReader reader)
        {
            RpcCalls rpcType = (RpcCalls)callId;
            Logger.Info($"{__instance?.Data?.PlayerId}({__instance?.Data?.GetLogPlayerName()}):{callId}({RPC.GetRpcName(callId)})", "ReceiveRPC");
            MessageReader subReader = MessageReader.Get(reader);
            switch (rpcType)
            {
                case RpcCalls.SetName: //SetNameRPC
                    subReader.ReadUInt32();
                    string name = subReader.ReadString();
                    if (subReader.BytesRemaining > 0 && (subReader?.ReadBoolean() ?? true)) return false;
                    Logger.Info("名前変更:" + __instance.GetNameWithRole().RemoveHtmlTags() + " => " + name, "SetName");
                    break;
                case RpcCalls.SetRole: //SetNameRPC
                    RoleTypes role = (RoleTypes)subReader.ReadUInt16();
                    Logger.Info("役職:" + __instance.GetRealName().RemoveHtmlTags() + " => " + role, "SetRole");
                    if (AmongUsClient.Instance.AmHost is false && __instance.PlayerId == PlayerControl.LocalPlayer.PlayerId)
                        _ = new LateTask(() => CustomButtonHud.BottonHud(), 1f, "setbutton", true);
                    break;
                case RpcCalls.SendChat:
                    var text = subReader.ReadString();
                    var playerName = __instance?.Data?.PlayerName ?? __instance.name;
                    bool systemmeg = playerName.IsSystemMessage() || text.IsSystemMessage();
                    Logger.Info($"{(systemmeg ? "○" : "")}{__instance.GetNameWithRole().RemoveHtmlTags()}:{text.RemoveHtmlTags()}", "ReceiveChat");
                    ChatCommands.OnReceiveChat(__instance, text, out var canceled);
                    if (canceled) return false;
                    break;
                case RpcCalls.StartMeeting:
                    PlayerControl p = PlayerCatch.GetPlayerById(subReader.ReadByte());
                    Logger.Info($"{__instance.GetNameWithRole().RemoveHtmlTags()} => {p?.GetNameWithRole().RemoveHtmlTags() ?? "null"}", "StartMeeting");
                    if (AmongUsClient.Instance.AmHost is false && p is null)
                    {
                        __instance.GetPlayerState().NumberOfRemainingButtons--;
                    }
                    break;
                case RpcCalls.CheckVanish:
                case RpcCalls.StartVanish:
                    if (PlayerControlPhantomPatch.CheckVanish(__instance) is false) return false;
                    break;
            }
            if (__instance.PlayerId != 0
                && RPC.IsCustomRpc(callId)
                && !(callId is (byte)CustomRPC.VersionCheck or (byte)CustomRPC.RequestRetryVersionCheck or (byte)CustomRPC.ModUnload or (byte)CustomRPC.ClientSendHideMessage)) //ホストではなく、CustomRPCで、VersionCheckではない
            {
                Logger.Warn($"{__instance?.Data?.GetLogPlayerName()}:{callId}({RPC.GetRpcName(callId)}) ホスト以外から送信されたためキャンセルしました。", "CustomRPC");
                if (AmongUsClient.Instance.AmHost)
                {
                    AmongUsClient.Instance.KickPlayer(__instance.GetClientId(), false);
                    Logger.Warn($"不正なRPCを受信したため{__instance?.Data?.GetLogPlayerName()}をキックしました。", "Kick");
                    Logger.seeingame(string.Format(GetString("Warning.InvalidRpc"), __instance?.Data?.GetLogPlayerName()));
                }
                return false;
            }
            return true;
        }
        public static void Postfix(PlayerControl __instance, [HarmonyArgument(0)] byte callId, [HarmonyArgument(1)] MessageReader reader)
        {
            if (DebugModeManager.EnableTOHfDebugMode.GetBool() && callId != (byte)RpcCalls.SetPetStr) Logger.Info(callId + $"{(callId < (byte)CustomRPC.VersionCheck ? (RpcCalls)callId : (CustomRPC)callId)}" + "RPCを受け取りました！", "RPC");
            //CustomRPC以外は処理しない
            if (callId < (byte)CustomRPC.VersionCheck) return;

            try
            {
                if (!((CustomRPC)callId is CustomRPC.VersionCheck or CustomRPC.RequestRetryVersionCheck or CustomRPC.ClientSendHideMessage)
                && reader.ReadString() != Main.ForkId)
                {
                    Logger.Warn($"別MODのRPCをキャンセルしました {__instance.PlayerId}", "cancel");
                    return;
                }
            }
            catch
            {
                reader.Position = 0;
                Logger.Error($"エラーが発生したため、RPCをキャンセルしました {__instance.PlayerId}", "cancel");
                return;
            }

            CustomRPC rpcType = (CustomRPC)callId;
            try
            {
                switch (rpcType)
                {
                    case CustomRPC.VersionCheck:
                        try
                        {
                            Version version = Version.Parse(reader.ReadString());
                            string tag = reader.ReadString();
                            string forkId = 3 <= version.Major ? reader.ReadString() : Main.OriginalForkId;

                            Main.playerVersion[__instance.PlayerId] = new PlayerVersion(version, tag, forkId);
                            //バージョンが一致した場合送信
                            if (GameStartManagerPatch.GameStartManagerUpdatePatch.MatchVersions(__instance.PlayerId))
                            {
                                if (!AmongUsClient.Instance.AmHost) break;
                                if (!GameStates.IsLobby) break;
                                OptionItem.SyncAllOptions();
                                RPC.RpcSyncRoomTimer();
                                RPC.SyncYomiage();
                            }
                        }
                        catch
                        {
                            Logger.Warn($"{__instance?.Data?.GetLogPlayerName()}({__instance.PlayerId}): バージョン情報が無効です", "RpcVersionCheck");
                            _ = new LateTask(() =>
                            {
                                if (!GameStates.IsOnlineGame || AmongUsClient.Instance == null || PlayerControl.LocalPlayer == null || __instance == null) return;
                                int clientId = __instance.GetClientId();
                                if (clientId < 0) return;
                                MessageWriter writer = AmongUsClient.Instance.StartRpcImmediately(PlayerControl.LocalPlayer.NetId, (byte)CustomRPC.RequestRetryVersionCheck, SendOption.Reliable, clientId);
                                AmongUsClient.Instance.FinishRpcImmediately(writer);
                            }, 1f, "Retry Version Check Task");
                        }
                        break;
                    case CustomRPC.RequestRetryVersionCheck:
                        RPC.RpcVersionCheck();
                        break;
                    case CustomRPC.SyncCustomSettings:
                        int optionId = reader.ReadPackedInt32();
                        if (optionId >= 0)
                        {
                            if (OptionItem.FastOptions.TryGetValue(optionId, out var optionSync))
                            {
                                optionSync.SetValue(reader.ReadPackedInt32());
                                break;
                            }
                            Logger.Warn($"SyncCustomSettings: 不明なオプションID {optionId} を受信しました。処理をスキップします。", "CustomRPC");
                            break;
                        }
                        int indexId = reader.ReadPackedInt32();
                        int maxId = reader.ReadPackedInt32();
                        if (indexId < 0 || maxId < indexId || OptionItem.AllOptions.Count < maxId)
                        {
                            Logger.Warn($"SyncCustomSettings: 不正なインデックス範囲を受け取りました (index:{indexId} max:{maxId} count:{OptionItem.AllOptions.Count})。処理をスキップします。", "CustomRPC");
                            break;
                        }
                        //foreach (OptionItem co in OptionItem.AllOptions)
                        //すべてのカスタムオプションについてインデックス値で受信
                        for (var i = indexId; i < maxId; i++)
                            OptionItem.AllOptions[i].SetValue(reader.ReadPackedInt32());
                        break;
                    case CustomRPC.SyncAssignOption:
                        AssignOptionItem.ReadRpc(reader);
                        break;
                    case CustomRPC.SetDeathReason:
                        RPC.GetDeathReason(reader);
                        break;
                    case CustomRPC.EndGame:
                        RPC.EndGame(reader);
                        break;
                    case CustomRPC.PlaySound:
                        byte playerID = reader.ReadByte();
                        Sounds sound = (Sounds)reader.ReadByte();
                        RPC.PlaySound(playerID, sound);
                        break;
                    case CustomRPC.SetCustomRole:
                        byte CustomRoleTargetId = reader.ReadByte();
                        CustomRoles role = (CustomRoles)reader.ReadPackedInt32();
                        int log = reader.ReadInt32();
                        RPC.SetCustomRole(CustomRoleTargetId, role, log);
                        break;
                    case CustomRPC.ReplaceSubRole:
                        byte SubRoleTargetId = reader.ReadByte();
                        CustomRoles subRole = (CustomRoles)reader.ReadPackedInt32();
                        bool removeSubRole = reader.ReadBoolean();
                        var subRoleState = PlayerState.GetByPlayerId(SubRoleTargetId);
                        if (subRoleState is null)
                        {
                            Logger.Warn($"ReplaceSubRole: PlayerId {SubRoleTargetId} のPlayerStateが存在しません。", "CustomRPC");
                            break;
                        }
                        if (removeSubRole) subRoleState.RemoveSubRole(subRole);
                        else subRoleState.SetSubRole(subRole, true);
                        break;
                    case CustomRPC.SetNameColorData:
                        NameColorManager.ReceiveRPC(reader);
                        break;
                    case CustomRPC.SetLoversPlayers:
                        Lovers.RPCSetLovers(reader);
                        break;
                    case CustomRPC.SetMadonnaLovers:
                        Lovers.MaMadonnaLoversPlayers.Clear();
                        int Macount = reader.ReadInt32();
                        for (int i = 0; i < Macount; i++)
                        {
                            var targetid = reader.ReadByte();
                            var madonnaTarget = PlayerCatch.GetPlayerById(targetid);
                            if (madonnaTarget is null)
                            {
                                Logger.Warn($"SetMadonnaLovers: PlayerId {targetid} のプレイヤーが見つかりません。リストへの追加をスキップしました。", "CustomRPC");
                                continue;
                            }
                            Lovers.MaMadonnaLoversPlayers.Add(madonnaTarget);
                            Lovers.HaveLoverDontTaskPlayers.Add(targetid);
                        }
                        break;
                    case CustomRPC.SetRealKiller:
                        byte targetId = reader.ReadByte();
                        byte killerId = reader.ReadByte();
                        string killroom = reader.ReadString();
                        RPC.SetRealKiller(targetId, killerId, killroom);
                        if (killerId == PlayerControl.LocalPlayer.PlayerId && !AmongUsClient.Instance.AmHost)
                        {
                            var State = PlayerState.GetByPlayerId(targetId);
                            if (State is null)
                            {
                                Logger.Warn($"SetRealKiller: PlayerId {targetId} のPlayerStateが存在しません。", "CustomRPC");
                                break;
                            }
                            Main.HostKill.TryAdd(targetId, State.DeathReason);
                        }
                        break;
                    case CustomRPC.SyncYomiage:
                        Yomiage.YomiageS.Clear();
                        int yomi = reader.ReadInt32();
                        //foreach (PlayerControl pc in PlayerCatch.AllPlayerControls)
                        for (int i = 0; i < yomi; i++)
                            Yomiage.YomiageS[reader.ReadInt32()] = reader.ReadString();
                        break;
                    case CustomRPC.ModUnload:
                        RPC.RpcModUnload(__instance.PlayerId);
                        break;
                    case CustomRPC.MeetingInfo:
                        if (reader.ReadBoolean())
                            ReportDeadBodyPatch.CancelMeeting(reader);
                        else
                            ReportDeadBodyPatch.SetMeetingInfo(reader);
                        break;
                    case CustomRPC.CustomRoleSync:
                        CustomRoleManager.DispatchRpc(reader);
                        break;

                    // Tohf
                    case CustomRPC.SetAkujoHonmei:
                        AkujoHonmei.AkujoLoversHonmeis.Clear();
                        int Akujocount = reader.ReadInt32();
                        for (int i = 0; i < Akujocount; i++)
                        {
                            var honmeiTarget = PlayerCatch.GetPlayerById(reader.ReadByte());
                            if (honmeiTarget is null)
                            {
                                Logger.Warn("SetAkujoHonmei: 切断済み等のプレイヤーが含まれていました。リストへの追加をスキップしました。", "CustomRPC");
                                continue;
                            }
                            AkujoHonmei.AkujoLoversHonmeis.Add(honmeiTarget);
                        }
                        AkujoHonmei.AkujoPlayer = reader.ReadByte().GetPlayerControl();
                        break;

                    case CustomRPC.SetAkujoKeep:
                        AkujoKeep.AkujoLoversKeeps.Clear();
                        int AkujocountK = reader.ReadInt32();
                        for (int i = 0; i < AkujocountK; i++)
                        {
                            var keepTarget = PlayerCatch.GetPlayerById(reader.ReadByte());
                            if (keepTarget is null)
                            {
                                Logger.Warn("SetAkujoKeep: 切断済み等のプレイヤーが含まれていました。リストへの追加をスキップしました。", "CustomRPC");
                                continue;
                            }
                            AkujoKeep.AkujoLoversKeeps.Add(keepTarget);
                        }
                        break;

                    case CustomRPC.SurviveKillerSync:
                        var type = reader.ReadByte();
                        switch (type)
                        {
                            case 0:
                                Roles.Impostor.SurviveKillerNormal.ReceiveSurviveKillerSyncRpc(reader);
                                break;
                        }
                        break;
                    case CustomRPC.CustomSubRoleSync:
                        SubRoleRPCSender.DispatchRpc(reader);
                        break;
                    case CustomRPC.ShowMeetingKill:
                        MeetingVoteManager.ResetVoteManager(reader.ReadByte());
                        break;
                    case CustomRPC.ClientSendHideMessage:
                        ChatCommands.OnReceiveChat(__instance, reader.ReadString(), out var cancld, true);
                        break;
                    case CustomRPC.SyncModSystem:
                        RPC.RpcModSetting(reader);
                        break;
                    case CustomRPC.SyncAssassinState:
                        byte assassinId = reader.ReadByte();
                        if (CustomRoleManager.GetByPlayerId(assassinId) is not Roles.Impostor.Assassin assassinRole) break;
                        assassinRole.ReceiveStateRPC(reader);
                        break;
                    case CustomRPC.DestroyLobby:
                        if (!AmongUsClient.Instance.AmHost)
                        {
                            new CustomDisconnect(
                                    CustomDisconnect.CustomDisconnectReasons.DestroyLobby
                                );
                        }
                        break;
                    case CustomRPC.GetAchievement:
                        byte id = reader.ReadByte();
                        int flug = reader.ReadInt32();
                        int achiid = reader.ReadInt32();
                        Achievements.RpcCompleteAchievement(id, flug, achiid);
                        break;
                    case CustomRPC.PublicRoleSync:
                        {
                            byte playerid = reader.ReadByte();
                            if (playerid == PlayerControl.LocalPlayer.PlayerId)
                            {
                                var recrole = (CustomRoles)reader.ReadPackedInt32();
                                switch (recrole)
                                {
                                    case CustomRoles.Cakeshop:
                                        Cakeshop.ReceivePublickRPC(reader);
                                        break;
                                    case CustomRoles.EvilBlender:
                                        EvilBlender.ReceivePublickRpc(reader);
                                        break;
                                }
                            }
                        }
                        break;
                }
            }
            catch (Exception ex)
            {
                Logger.Error($"CustomRPC({rpcType})の処理中に例外が発生したため、処理を中断しました。\n{ex}", "CustomRPC");
            }
        }
    }

    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.HandleRoleRpc))]
    internal class HandleRoleRpcPatch
    {
        public static bool Prefix([HarmonyArgument(0)] byte callId)
            => !RPC.IsCustomRpc(callId);
    }

    internal static class RPC
    {
        private static readonly bool[] CustomRpcValueTable = CreateCustomRpcValueTable();
        private static bool[] CreateCustomRpcValueTable()
        {
            var table = new bool[256];
            foreach (CustomRPC value in EnumHelper.GetAllValues<CustomRPC>())
                table[(byte)value] = true;
            return table;
        }
        public static bool IsCustomRpc(byte callId) => CustomRpcValueTable[callId];
        //SyncCustomSettingsRPC Sender
        public static void SyncCustomSettingsRPC()
        {
            if (!AmongUsClient.Instance.AmHost) return;

            // Rpcの送信又考えないとだな。
            // Modclientがおり、部屋主じゃない時のみ
            if (!PlayerCatch.AnyModClient()) return;

            int count = 0;
            MessageWriter writer = null;

            foreach (OptionItem co in OptionItem.AllOptions)
            {
                if (co is AssignOptionItem assignOptionItem)
                {
                    assignOptionItem.SendRpc(true);
                }
                if (count == 0 || count % 500 == 0)
                {
                    if (writer != null) AmongUsClient.Instance.FinishRpcImmediately(writer);
                    writer = AmongUsClient.Instance.StartRpcImmediately(PlayerControl.LocalPlayer.NetId, (byte)CustomRPC.SyncCustomSettings, SendOption.Reliable, -1);
                    writer.WritePacked(-1);
                    writer.WritePacked(count);
                    writer.WritePacked(Math.Min(OptionItem.AllOptions.Count, count + 500));
                }
                //すべてのカスタムオプションについてインデックス値で送信
                writer.WritePacked(co.GetValue());
                count++;
            }
            AmongUsClient.Instance.FinishRpcImmediately(writer);
        }
        public static void SyncCustomSettingsRPC(OptionItem item)
        {
            if (!AmongUsClient.Instance.AmHost || !PlayerCatch.AnyModClient()) return;

            if (item is AssignOptionItem assignOptionItem)
            {
                return;
            }

            MessageWriter writer = AmongUsClient.Instance.StartRpcImmediately(PlayerControl.LocalPlayer.NetId, (byte)CustomRPC.SyncCustomSettings, SendOption.Reliable, -1);
            writer.WritePacked(item.Id);
            writer.WritePacked(item.GetValue());
            AmongUsClient.Instance.FinishRpcImmediately(writer);
        }
        public static void PlaySoundRPC(byte PlayerID, Sounds sound)
        {
            if (AmongUsClient.Instance.AmHost)
                PlaySound(PlayerID, sound);
            MessageWriter writer = AmongUsClient.Instance.StartRpcImmediately(PlayerControl.LocalPlayer.NetId, (byte)CustomRPC.PlaySound, SendOption.None, -1);
            writer.Write(PlayerID);
            writer.Write((byte)sound);
            AmongUsClient.Instance.FinishRpcImmediately(writer);
        }
        public static IEnumerator CoRpcVersionCheck()
        {
            // 参加直後の切断などでLocalPlayerが立たないまま無限待機しないよう上限を設ける
            int waitFrames = 0;
            const int maxWaitFrames = 600;
            while (PlayerControl.LocalPlayer == null)
            {
                if (++waitFrames > maxWaitFrames || !GameStates.IsOnlineGame || AmongUsClient.Instance == null)
                    yield break;
                yield return null;
            }
            if (AmongUsClient.Instance == null || PlayerControl.LocalPlayer == null) yield break;

            MessageWriter writer = AmongUsClient.Instance.StartRpcImmediately(PlayerControl.LocalPlayer.NetId, (byte)CustomRPC.VersionCheck, SendOption.Reliable);
            writer.Write(Main.PluginVersion);
            writer.Write($"{ThisAssembly.Git.Commit}({ThisAssembly.Git.Branch})");
            writer.Write(Main.ForkId);
            AmongUsClient.Instance.FinishRpcImmediately(writer);
            Main.playerVersion[PlayerControl.LocalPlayer.PlayerId] = new PlayerVersion(Main.PluginVersion, $"{ThisAssembly.Git.Commit}({ThisAssembly.Git.Branch})", Main.ForkId);
        }
        public static void RpcVersionCheck()
        {
            AmongUsClient.Instance.StartCoroutine(CoRpcVersionCheck().SafeWrap().WrapToIl2Cpp());
        }
        public static void RpcModUnload(byte playerId)
        {
            Main.playerVersion.Remove(playerId);
            Logger.Info($"Id{playerId}がMODをアンロードしました", "ModUnload");
        }
        public static void RpcSyncRoomTimer()
        {
            MessageWriter writer = AmongUsClient.Instance.StartRpcImmediately(PlayerControl.LocalPlayer.NetId, (byte)CustomRPC.SyncModSystem, SendOption.None, -1);
            writer.Write((int)ModSystem.SyncRoomTimer);
            writer.Write(GameStartManagerPatch.GetTimer());
            AmongUsClient.Instance.FinishRpcImmediately(writer);
        }
        public static void RpcShowMeetingKill(byte targetId)
        {
            MessageWriter writer = AmongUsClient.Instance.StartRpcImmediately(PlayerControl.LocalPlayer.NetId, (byte)CustomRPC.ShowMeetingKill, SendOption.None, -1);
            writer.Write(targetId);
            AmongUsClient.Instance.FinishRpcImmediately(writer);
        }
        public static void SendDeathReason(byte playerId, CustomDeathReason deathReason)
        {
            MessageWriter writer = AmongUsClient.Instance.StartRpcImmediately(PlayerControl.LocalPlayer.NetId, (byte)CustomRPC.SetDeathReason, SendOption.None, -1);
            writer.Write(playerId);
            writer.Write((int)deathReason);
            AmongUsClient.Instance.FinishRpcImmediately(writer);
        }
        public static void GetDeathReason(MessageReader reader)
        {
            byte playerId = reader.ReadByte();
            CustomDeathReason deathReason = (CustomDeathReason)reader.ReadInt32();
            PlayerState state = PlayerState.GetByPlayerId(playerId);
            if (state is null)
            {
                Logger.Warn($"GetDeathReason: PlayerId {playerId} のPlayerStateが存在しません。", "CustomRPC");
                return;
            }
            state.DeathReason = deathReason;
            state.IsDead = true;
        }

        public static void SyncYomiage()
        {
            MessageWriter writer = AmongUsClient.Instance.StartRpcImmediately(PlayerControl.LocalPlayer.NetId, (byte)CustomRPC.SyncYomiage, SendOption.None, -1);
            writer.Write(Yomiage.YomiageS.Count);
            foreach (var data in Yomiage.YomiageS)
            {
                writer.Write(data.Key);
                writer.Write(data.Value);
            }
            AmongUsClient.Instance.FinishRpcImmediately(writer);
        }

        public static void EndGame(MessageReader reader)
        {
            try
            {
                CustomWinnerHolder.ReadFrom(reader);
            }
            catch (Exception ex)
            {
                Logger.Error($"正常にEndGameを行えませんでした。\n{ex}", "EndGame", false);
            }
        }
        public static void PlaySound(byte playerID, Sounds sound)
        {
            if (PlayerControl.LocalPlayer.PlayerId == playerID)
                switch (sound)
                {
                    case Sounds.KillSound:
                        _ = SoundManager.Instance.PlaySound(PlayerControl.LocalPlayer.KillSfx, false, 0.8f);
                        break;
                    case Sounds.TaskComplete:
                        _ = SoundManager.Instance.PlaySound(DestroyableSingleton<HudManager>.Instance.TaskCompleteSound, false, 0.8f);
                        break;
                    default:
                        break;
                }
        }
        public static void SetCustomRole(byte targetId, CustomRoles role, int log)
        {
            RoleBase roleClass = CustomRoleManager.GetByPlayerId(targetId);
            if (PlayerState.GetByPlayerId(targetId) is null)
            {
                Logger.Warn($"SetCustomRole: PlayerId {targetId} のPlayerStateが存在しません。役職変更をスキップしました。", "CustomRPC");
                return;
            }
            if (role < CustomRoles.NotAssigned)
            {
                PlayerState.GetByPlayerId(targetId).SetMainRole(role);
                if (roleClass != null) roleClass.Dispose();
                CustomRoleManager.CreateInstance(role, PlayerCatch.GetPlayerById(targetId));

                if (log == 0) UtilsGameLog.LastLogRole[targetId] = "<b> " + Utils.ColorString(UtilsRoleText.GetRoleColor(role), GetString($"{role}")) + "</b>";
                else if (log == 1) UtilsGameLog.LastLogRole[targetId] = $"<size=40%>{UtilsGameLog.LastLogRole[targetId].RemoveSizeTags()}</size><b>=> " + Utils.ColorString(UtilsRoleText.GetRoleColor(role), GetString($"{role}")) + "</b>";

            }
            else if (role >= CustomRoles.NotAssigned)   //500:NoSubRole 501~:SubRole
            {
                if (role.IsGhostRole()) PlayerState.GetByPlayerId(targetId).SetGhostRole(role);
                else PlayerState.GetByPlayerId(targetId).SetSubRole(role);
            }

            HudManager.Instance.SetHudActive(true);
            if (PlayerControl.LocalPlayer.PlayerId == targetId)
            {
                if (GameStates.AfterIntro && role < CustomRoles.NotAssigned)
                {
                    Main.showkillbutton = false;
                    CustomButtonHud.BottonHud(true);
                    _ = new LateTask(() => Main.showkillbutton = true, 0.5f, "", true);
                }

                RemoveDisableDevicesPatch.UpdateDisableDevices();
            }
        }
        public static void SyncLoversPlayers(CustomRoles lover)
        {
            if (!AmongUsClient.Instance.AmHost) return;
            if (!PlayerCatch.AnyModClient()) return;
            if (!ColorLovers.Alldatas.TryGetValue(lover, out var data) || data is null)
            {
                Logger.Warn($"SyncLoversPlayers: {lover} のLoversデータが見つかりません。同期をスキップしました。", "SyncLoversPlayers");
                return;
            }
            MessageWriter writer = AmongUsClient.Instance.StartRpcImmediately(PlayerControl.LocalPlayer.NetId, (byte)CustomRPC.SetLoversPlayers, SendOption.Reliable, -1);
            writer.Write((int)lover);
            {
                writer.Write(data.LoverPlayer.Count);
                foreach (var pc in data.LoverPlayer)
                    writer.Write(pc.PlayerId);
            }
            AmongUsClient.Instance.FinishRpcImmediately(writer);
        }
        public static void SyncMadonnaLoversPlayers()
        {
            if (!AmongUsClient.Instance.AmHost) return;
            MessageWriter writer = AmongUsClient.Instance.StartRpcImmediately(PlayerControl.LocalPlayer.NetId, (byte)CustomRPC.SetMadonnaLovers, SendOption.Reliable, -1);
            writer.Write(Lovers.MaMadonnaLoversPlayers.Count);
            foreach (PlayerControl lp in Lovers.MaMadonnaLoversPlayers)
                writer.Write(lp.PlayerId);
            AmongUsClient.Instance.FinishRpcImmediately(writer);
        }
        public static void SendRpcLogger(uint targetNetId, byte callId, int targetClientId = -1)
        {
            if (!DebugModeManager.AmDebugger) return;
            string rpcName = GetRpcName(callId);
            string from = targetNetId.ToString();
            string target = targetClientId.ToString();
            try
            {
                target = targetClientId < 0 ? "All" : AmongUsClient.Instance.GetClient(targetClientId)?.PlayerName;
                from = PlayerCatch.AllPlayerControls.FirstOrDefault(c => c.NetId == targetNetId)?.Data?.PlayerName;
            }
            catch { }
            Logger.Info($"FromNetID:{targetNetId}({from}) TargetClientID:{targetClientId}({target}) CallID:{callId}({rpcName})", "SendRPC");
        }
        public static string GetRpcName(byte callId)
        {
            string rpcName;
            if ((rpcName = Enum.GetName(typeof(RpcCalls), callId)) != null) { }
            else if ((rpcName = Enum.GetName(typeof(CustomRPC), callId)) != null) { }
            else rpcName = callId.ToString();
            return rpcName;
        }
        public static void SetRealKiller(byte targetId, byte killerId, string KillRoom)
        {
            PlayerState state = PlayerState.GetByPlayerId(targetId);
            if (state is null)
            {
                Logger.Warn($"SetRealKiller: PlayerId {targetId} のPlayerStateが存在しません。", "SetRealKiller");
                return;
            }
            state.RealKiller.Item1 = DateTime.Now;
            state.RealKiller.Item2 = killerId;

            if (!AmongUsClient.Instance.AmHost) return;
            MessageWriter writer = AmongUsClient.Instance.StartRpcImmediately(PlayerControl.LocalPlayer.NetId, (byte)CustomRPC.SetRealKiller, SendOption.None, -1);
            writer.Write(targetId);
            writer.Write(killerId);
            writer.Write(KillRoom);
            AmongUsClient.Instance.FinishRpcImmediately(writer);
        }
        public static MessageWriter RpcPublicRoleSync(byte playerid, CustomRoles role)
        {
            MessageWriter writer = AmongUsClient.Instance.StartRpcImmediately(PlayerControl.LocalPlayer.NetId, (byte)CustomRPC.PublicRoleSync, SendOption.None, -1);
            writer.Write(playerid);
            writer.WritePacked((int)role);
            return writer;
        }
        //参考元→SuperNewRoles様
        public static void RpcSyncAllNetworkedPlayer(int TargetClientId = -1, SendOption sendOption = SendOption.None)
        {
            if (AntiBlackout.IsCached || AntiBlackout.IsSet) return;
            MessageWriter writer = MessageWriter.Get(sendOption);
            if (TargetClientId < 0)
            {
                writer.StartMessage(5);
                writer.Write(AmongUsClient.Instance.GameId);
            }
            else
            {
                if (TargetClientId == PlayerControl.LocalPlayer.GetClientId())
                {
                    writer.Recycle();
                    return;
                }
                writer.StartMessage(6);
                writer.Write(AmongUsClient.Instance.GameId);
                writer.WritePacked(TargetClientId);
            }
            //GameDataSerializePatch.Sending = true;
            foreach (var player in GameData.Instance.AllPlayers)
            {
                // データを分割して送信
                if (writer.Length > 400)
                {
                    writer.EndMessage();
                    AmongUsClient.Instance.SendOrDisconnect(writer);
                    writer.Recycle();

                    writer = MessageWriter.Get(sendOption);
                    if (TargetClientId < 0)
                    {
                        writer.StartMessage(5);
                        writer.Write(AmongUsClient.Instance.GameId);
                    }
                    else
                    {
                        writer.StartMessage(6);
                        writer.Write(AmongUsClient.Instance.GameId);
                        writer.WritePacked(TargetClientId);
                    }
                }

                writer.StartMessage(1); //0x01 Data
                {
                    writer.WritePacked(player.NetId);
                    player.Serialize(writer, false);
                }
                writer.EndMessage();
            }
            //GameDataSerializePatch.Sending = false;
            writer.EndMessage();

            AmongUsClient.Instance.SendOrDisconnect(writer);
            writer.Recycle();
        }
        public enum ModSystem
        {
            SyncDeviceTimer,
            SyncRoomTimer,
            SyncSkinShuffle,
            SyncMuderMystery,
            SyncNextSpawn,
            SyncOneLove,
            SyncVoteResult,
            ShowIntro,
            ShowKillFlash
        }
        public static void RpcModSetting(MessageReader reader)
        {
            if (AmongUsClient.Instance.AmHost) return;

            var type = (ModSystem)reader.ReadInt32();
            Logger.Info($"Rpc-SyncModSystem-{type}", "RPC");
            switch (type)
            {
                case ModSystem.SyncDeviceTimer:
                    DisableDevice.ReadMessage(reader);
                    break;
                case ModSystem.SyncRoomTimer:
                    {
                        float lag = AmongUsClient.Instance.Ping / 1000f;
                        float timer = reader.ReadSingle() - lag;
                        GameStartManagerPatch.SetTimer(timer);
                        Logger.Info($"Set: {timer}", "RPC SetTimer");
                        break;
                    }
                case ModSystem.SyncSkinShuffle:
                    {
                        var count = PlayerControl.AllPlayerControls.Count;
                        for (; count > 0; --count)
                        {
                            byte targetId = reader.ReadByte();
                            var data = PlayerCatch.GetPlayerInfoById(reader.ReadByte());
                            Main.AllPlayerNames[targetId] = reader.ReadString(); //data.PlayerNameから取得しようとしたら名前がシステムメセになったのでどうしようか悩む
                            Main.PlayerColors[targetId] = Palette.PlayerColors[data.DefaultOutfit.ColorId];
                        }
                        break;
                    }
                case ModSystem.SyncMuderMystery:
                    {
                        var readdata = reader.ReadInt32();
                        MurderMystery.DeadArcherCount = readdata is -5 ? null : readdata;
                        break;
                    }
                case ModSystem.SyncNextSpawn:
                    {
                        var playerid = reader.ReadByte();
                        var NextSpornName = reader.ReadString();
                        if (!RandomSpawn.SpawnMap.NextSpornName.TryAdd(playerid, NextSpornName))
                        {
                            RandomSpawn.SpawnMap.NextSpornName[playerid] = NextSpornName;
                        }
                        break;
                    }
                case ModSystem.SyncOneLove:
                    {
                        var oneloveid = reader.ReadByte();
                        var targetid = reader.ReadByte();
                        var isdoublelove = reader.ReadBoolean();
                        Lovers.OneLovePlayer = (oneloveid, targetid, isdoublelove);
                        break;
                    }
                case ModSystem.SyncVoteResult:
                    {
                        var exileId = reader.ReadByte();
                        var Istie = reader.ReadBoolean();
                        var overrideex = reader.ReadByte();
                        var overridno = reader.ReadUInt16();
                        MeetingVoteManager.Voteresult = reader.ReadString();
                        var result = new MeetingVoteManager.VoteResult(exileId, Istie, overrideex, overridno);
                        AntiBlackout.voteresult = result;
                    }
                    break;
                case ModSystem.ShowIntro:
                    if (PlayerControl.LocalPlayer != null && PlayerControl.LocalPlayer.PlayerId != 0)
                    {
                        if (GameStates.IsInGame) return;

                        Logger.Warn("イントロの強制表示", "OnStartGame");
                        PlayerControl.AllPlayerControls.ForEach((Action<PlayerControl>)(pc =>
                        {
                            if (pc == null) return;
                            PlayerNameColor.Set(pc);
                            if (pc.Data != null) pc.Data.Disconnected = false;
                        }));
                        PlayerControl.LocalPlayer.StopAllCoroutines();
                        HudManagerCoShowIntroPatch.Cancel = false;
                        if (DestroyableSingleton<HudManager>.Instance != null)
                        {
                            DestroyableSingleton<HudManager>.Instance.StartCoroutine(DestroyableSingleton<HudManager>.Instance.CoShowIntro());
                            DestroyableSingleton<HudManager>.Instance.HideGameLoader();
                        }
                    }
                    break;
                case ModSystem.ShowKillFlash:
                    {
                        var playerid = reader.ReadByte();
                        if (playerid == PlayerControl.LocalPlayer.PlayerId)
                        {
                            Utils.FlashColor(new(1f, 0f, 0f, 0.5f));
                            if (Constants.ShouldPlaySfx()) PlaySound(playerid, Sounds.KillSound);
                        }
                    }
                    break;
            }
        }
    }
    [HarmonyPatch(typeof(InnerNet.InnerNetClient), nameof(InnerNet.InnerNetClient.StartRpcImmediately))]
    internal class StartRpcImmediatelyPatch
    {
        public static void Prefix(InnerNet.InnerNetClient __instance, [HarmonyArgument(0)] uint targetNetId, [HarmonyArgument(1)] byte callId, [HarmonyArgument(3)] int targetClientId = -1)
        {
            RPC.SendRpcLogger(targetNetId, callId, targetClientId);
        }
        public static void Postfix([HarmonyArgument(1)] byte callId, MessageWriter __result)
        {
            if (!RPC.IsCustomRpc(callId)) return;
            if ((CustomRPC)callId is CustomRPC.VersionCheck or CustomRPC.RequestRetryVersionCheck or CustomRPC.ClientSendHideMessage) return;
            __result.Write(Main.ForkId);
        }
    }
}