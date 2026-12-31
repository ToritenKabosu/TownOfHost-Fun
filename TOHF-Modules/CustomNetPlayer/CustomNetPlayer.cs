using System.Collections.Generic;
using Hazel;
using InnerNet;
using UnityEngine;
using Object = UnityEngine.Object;
using Outfit = NetworkedPlayerInfo.PlayerOutfit;

namespace TownOfHost
{
    // 参考: https://github.com/Lotus-AU/LotusContinued/blob/main/src/RPC/CustomObjects/CustomNetObject.cs
    // 参考: https://github.com/Rabek009/MoreGamemodes/blob/master/Modules/CustomObjects/CustomNetObject.cs
    // 参考: https://github.com/Gurge44/EndlessHostRoles/blob/main/Modules/CustomNetObject.cs

    /// <summary>CustomNetPlayerはCNPと略す</summary>
    public class CustomNetPlayer
    {
        public enum CNPTypes
        {
            /// <summary>名前だけ変更して使うやつ</summary>
            Object,
            /// <summary>スキンも変更して使うやつ</summary>
            Player
        }

        /// <summary>CustomNetPlayer一覧</summary>
        public static List<CustomNetPlayer> CustomNetPlayers;
        /// <summary>最大Id</summary>
        public static int MaxCNPId;
        /// <summary>CustomNetPlayerのId<br/>この値を変更するのはCustomNetPlayerのみ<br/>この値を変更するとき、 <seealso cref="maxCNPId"/> を更新する</summary>
        public int CNPId;
        /// <summary>CustomNetPlayerのPlayer</summary>
        public PC NetPlayer;
        /// <summary><seealso cref="NetPlayer"/> の見た目</summary>
        public Outfit Outfit;
        /// <summary><seealso cref="NetPlayer"/> の位置</summary>
        public Vector2 Pos;

        /* ===================================================================================================================================================== */

        /// <summary>
        /// <seealso cref="NetPlayer"/> を <seealso cref="pos"/> にTPさせます。
        /// </summary>
        public void SnapToNetPlayer(Vector2 pos, SendOption sendOption = SendOption.None)
        {
            if (AmongUsClient.Instance.AmClient)
            {
                NetPlayer.NetTransform.SnapTo(pos, (ushort)(NetPlayer.NetTransform.lastSequenceId + 128));
            }

            ushort newSid = (ushort)(NetPlayer.NetTransform.lastSequenceId + 2U);
            var writer = AmongUsClient.Instance.StartRpcImmediately(NetPlayer.NetTransform.NetId, (byte)RpcCalls.SnapTo, sendOption);
            NetHelpers.WriteVector2(pos, writer);
            writer.Write(newSid);
            AmongUsClient.Instance.FinishRpcImmediately(writer);

            Pos = pos;
        }

        /// <summary>
        /// NetPlayerを破棄します。
        /// </summary>
        public void Despawn()
        {
            if (!AmongUsClient.Instance.AmHost) return;

            if (NetPlayer != null)
            {
                MessageWriter writer = MessageWriter.Get(SendOption.Reliable);

                writer.StartMessage(5);
                {
                    writer.Write(AmongUsClient.Instance.GameId);
                    writer.StartMessage(5);
                    {
                        writer.WritePacked(NetPlayer.NetId);
                    }
                    writer.EndMessage();
                }
                writer.EndMessage();

                writer.SendMessage();
                Object.Destroy(NetPlayer);
                //NetPlayer = null;
            }
            if (CustomNetPlayers.Contains(this))
                CustomNetPlayers.Remove(this);
        }
        public void DespawnObject()
        {
            if (!AmongUsClient.Instance.AmHost) return;

            if (NetPlayer != null)
            {
                MessageWriter writer = MessageWriter.Get(SendOption.Reliable);

                writer.StartMessage(5);
                {
                    writer.Write(AmongUsClient.Instance.GameId);
                    writer.StartMessage(5);
                    {
                        writer.WritePacked(NetPlayer.NetId);
                    }
                    writer.EndMessage();
                }
                writer.EndMessage();

                writer.SendMessage();
                AmongUsClient.Instance.RemoveNetObject(NetPlayer);
                //Object.Destroy(NetPlayer.gameObject);
                //NetPlayer = null;
            }
            if (CustomNetPlayers.Contains(this))
                CustomNetPlayers.Remove(this);
        }

        public void Hide(PlayerControl player)
        {
            if (!AmongUsClient.Instance.AmHost) return;

            if (player.AmOwner)
            {
                new LateTask(() => NetPlayer.transform.FindChild("Names").FindChild("NameText_TMP").gameObject.SetActive(false), 0.1f);
                NetPlayer.Visible = false;
                return;
            }

            _ = new LateTask(() =>
            {
                var sender = CustomRpcSender.Create("FixModdedClientCNOText", SendOption.Reliable);

                sender.AutoStartRpc(PC.LocalPlayer.NetId, (byte)CustomRPC.Notify, player.OwnerId)
                    .WriteNetObject(NetPlayer)
                    .Write(false)
                    .EndRpc();

                sender.SendMessage();
            }, 0.4f);

            MessageWriter writer = MessageWriter.Get(SendOption.Reliable);
            writer.StartMessage(6);
            writer.Write(AmongUsClient.Instance.GameId);
            writer.WritePacked(player.OwnerId);
            writer.StartMessage(5);
            writer.WritePacked(NetPlayer.NetId);
            writer.EndMessage();
            writer.EndMessage();
            AmongUsClient.Instance.SendOrDisconnect(writer);
            writer.Recycle();
        }

        public virtual void OnStartMeeting() { }

        public virtual void OnFixedUpdate() { }

        /// <summary><seealso cref="CreateNetPlayer(Vector2, Outfit)"/>を呼び出した後、<br/><seealso cref="NetPlayer"/>に対して操作を行うまで待つべき時間</summary>
        public readonly float CreateNetPlayerWaitTime = 0.7f + Main.LagTime;

        public void CreateNetPlayer(Vector2 pos, Outfit outfit, CNPTypes type)
        {
            if (!AmongUsClient.Instance.AmHost) return;

            if (type is CNPTypes.Object)
            {
                outfit.ColorId = 0;
                outfit.HatId = CosmeticsLayer.EMPTY_HAT_ID;
                outfit.SkinId = CosmeticsLayer.EMPTY_SKIN_ID;
                outfit.VisorId = CosmeticsLayer.EMPTY_VISOR_ID;
                outfit.PetId = CosmeticsLayer.EMPTY_PET_ID;
            }

            // NetPlayer初期化
            NetPlayer = Object.Instantiate(AmongUsClient.Instance.PlayerPrefab, Vector2.zero, Quaternion.identity);
            NetPlayer.PlayerId = 254;//(byte)(PlayerCatch.AllPlayersCount + MaxCNPId + 1);
            NetPlayer.isNew = false;
            NetPlayer.notRealPlayer = true;

            AmongUsClient.Instance.NetIdCnt++;

            // スポーン処理
            MessageWriter writer = MessageWriter.Get(SendOption.Reliable);
            writer.StartMessage(5);
            {
                writer.Write(AmongUsClient.Instance.GameId);

                InnerNetObject[] inners = NetPlayer.GetComponentsInChildren<InnerNetObject>(true);
                writer.StartMessage(4);
                {
                    writer.WritePacked(NetPlayer.SpawnId);
                    writer.WritePacked(-2);
                    writer.Write((byte)SpawnFlags.None);
                    writer.WritePacked(inners.Length);

                    foreach (var inner in inners)
                    {
                        inner.OwnerId = -2;
                        inner.SpawnFlags = SpawnFlags.None;

                        if (inner.NetId == 0U)
                        {
                            inner.NetId = AmongUsClient.Instance.NetIdCnt++;
                            var all = AmongUsClient.Instance.allObjects;
                            all.allObjects.Add(inner);
                            all.allObjectsFast[inner.NetId] = inner;
                        }

                        writer.WritePacked(inner.NetId);
                        writer.StartMessage(1);
                        {
                            inner.Serialize(writer, true);
                        }
                        writer.EndMessage();
                    }
                }
                writer.EndMessage();

                // バニラならもう3回
                if (!Main.IsCs())
                {
                    for (uint u = 1; u <= 3; u++)
                    {
                        writer.StartMessage(4);
                        {
                            writer.WritePacked(2U);
                            writer.WritePacked(-2);
                            writer.Write((byte)SpawnFlags.None);
                            writer.WritePacked(1);
                            writer.WritePacked(AmongUsClient.Instance.NetIdCnt - u);
                            writer.StartMessage(1);
                            { }
                            writer.EndMessage();
                        }
                        writer.EndMessage();
                    }
                }
            }
            writer.EndMessage();
            writer.TrySendMessage();

            // ダミーだよ!!
            if (PC.AllPlayerControls.Contains(NetPlayer))
                PC.AllPlayerControls.Remove(NetPlayer);

            // スキンセット
            _ = new LateTask(() =>
            {
                var target = PC.LocalPlayer;
                if (target == null) return;

                CustomRpcSender sender = CustomRpcSender.Create("CNPSetOutfit", SendOption.Reliable);
                var stream = sender.stream;

                sender.StartMessage();
                {
                    // LocalPlayer の Outfit を保存して一時的に上書き
                    Outfit original = target.GetDefaultOutfit();
                    outfit.PlayerName = type is CNPTypes.Object ?
                            outfit.PlayerName + "\n<size=0%>CNP</size>" :
                            $"<line-height=180%>{outfit.PlayerName}\n<size=0%>CNP</size></line-height>";

                    NetPlayer.RawSetName(outfit.PlayerName);
                    NetPlayer.RawSetColor(outfit.ColorId);
                    NetPlayer.RawSetHat(outfit.HatId, outfit.ColorId);
                    NetPlayer.RawSetPet(outfit.PetId, outfit.ColorId);
                    NetPlayer.RawSetSkin(outfit.SkinId, outfit.ColorId);
                    NetPlayer.RawSetVisor(outfit.VisorId, outfit.ColorId);

                    /* 
                     * LocalPlayerのスキンを変えて、NetPlayerをシェイプさせる。
                     * その後スキンは元に戻す。
                    */

                    // LocalPlayerの見た目変更
                    stream.StartMessage(5);
                    {
                        stream.Write(AmongUsClient.Instance.GameId);

                        target.Data.Outfits[PlayerOutfitType.Default] = outfit;
                        stream.StartMessage(1);
                        {
                            stream.WritePacked(target.Data.NetId);
                            target.Data.Serialize(stream, false);
                        }
                        stream.EndMessage();

                        // NetPlayerをシェイプ
                        stream.StartMessage(2);
                        {
                            stream.WritePacked(NetPlayer.NetId);
                            stream.Write((byte)RpcCalls.Shapeshift);

                            stream.WriteNetObject(PC.LocalPlayer);
                            stream.Write(false);
                        }
                        stream.EndMessage();

                        // 元に戻す
                        target.Data.Outfits[PlayerOutfitType.Default] = original;
                        stream.StartMessage(1);
                        {
                            stream.WritePacked(target.Data.NetId);
                            target.Data.Serialize(stream, false);
                        }
                        stream.EndMessage();
                        /*
                        NetPlayer.RpcSetName(outfit.PlayerName);
                        NetPlayer.RpcSetColor((byte)outfit.ColorId);
                        NetPlayer.RpcSetHat(outfit.HatId);
                        NetPlayer.RpcSetPet(outfit.PetId);
                        NetPlayer.RpcSetSkin(outfit.SkinId);
                        NetPlayer.RpcSetVisor(outfit.VisorId);
                        */
                    }
                    stream.EndMessage();
                }
                sender.EndMessage();
                sender.SendMessage();

            }, 0.25f, "CNP_CreateNetPlayer");

            // Id
            Pos = pos;
            CNPId = ++MaxCNPId;
            if (MaxCNPId == int.MaxValue) MaxCNPId = int.MinValue;

            CustomNetPlayers.Add(this);

            // タイムアウト防止
            foreach (PC pc in PlayerCatch.AllPlayerControls)
            {
                if (pc.AmOwner) continue;

                _ = new LateTask(() =>
                {
                    var sender = CustomRpcSender.Create("CustomNetObject.CreateNetObject (2)", SendOption.Reliable);
                    MessageWriter writer = sender.stream;
                    sender.StartMessage(pc.OwnerId);
                    {
                        writer.StartMessage(1);
                        {
                            writer.WritePacked(NetPlayer.NetId);
                            writer.Write(pc.PlayerId);
                        }
                        writer.EndMessage();

                        sender.StartRpc(NetPlayer.NetId, (byte)RpcCalls.MurderPlayer)
                            .WriteNetObject(NetPlayer)
                            .Write((int)MurderResultFlags.FailedError)
                            .EndRpc();

                        writer.StartMessage(1);
                        {
                            writer.WritePacked(NetPlayer.NetId);
                            writer.Write((byte)254);
                        }
                        writer.EndMessage();
                    }
                    sender.EndMessage();
                    sender.SendMessage();
                }, 0.1f);
            }

            _ = new LateTask(() =>
            {
                NetPlayer?.transform?.FindChild("Names")?.FindChild("NameText_TMP")?.gameObject?.SetActive(true);
            }, 0.6f, "CNP fix host");

            _ = new LateTask(() =>
            {
                var sender2 = CustomRpcSender.Create("CNP Fix non-client", SendOption.Reliable);
                var stream2 = sender2.stream;
                var netId = NetPlayer.NetId;
                sender2.StartMessage();
                {
                    sender2.AutoStartRpc(netId, (byte)RpcCalls.SetName)
                        .Write(outfit.PlayerName)
                        .EndRpc();
                    sender2.AutoStartRpc(netId, (byte)RpcCalls.SetColor)
                        .Write(outfit.ColorId)
                        .EndRpc();
                    sender2.AutoStartRpc(netId, (byte)RpcCalls.SetHatStr)
                        .Write(outfit.HatId)
                        .Write(outfit.ColorId)
                        .EndRpc();
                    sender2.AutoStartRpc(netId, (byte)RpcCalls.SetPetStr)
                        .Write(outfit.PetId)
                        .Write(outfit.ColorId)
                        .EndRpc();
                    sender2.AutoStartRpc(netId, (byte)RpcCalls.SetSkinStr)
                        .Write(outfit.SkinId)
                        .Write(outfit.ColorId)
                        .EndRpc();
                    sender2.AutoStartRpc(netId, (byte)RpcCalls.SetVisorStr)
                        .Write(outfit.VisorId)
                        .Write(outfit.ColorId)
                        .EndRpc();
                }
                sender2.EndMessage();
                sender2.SendMessage();
            }, 0.8f, "CNP fix non-client");
        }

        /// <summary>
        /// <seealso cref="CreateNetPlayer(Vector2, Outfit)"/>してから、LateTask(0.4f)で<seealso cref="SnapToNetPlayer(Vector2, SendOption)"/>します。
        /// </summary>
        public void CreateNetPlayerAndTeleport(Vector2 pos, Outfit outfit, CNPTypes type, SendOption opt = SendOption.None)
        {
            CreateNetPlayer(pos, outfit, type);
            _ = new LateTask(() =>
            {
                SnapToNetPlayer(pos, opt);

            }, 0.4f, "CNP_CreateNetPlayerAndTeleport TP");
        }
    }
}
