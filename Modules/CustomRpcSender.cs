using System;
using AmongUs.GameOptions;
using Hazel;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using InnerNet;

namespace TownOfHost
{
    public class CustomRpcSender
    {
        public MessageWriter stream;
        public readonly string name;
        public readonly SendOption sendOption;
        public int tag;
        public bool isUnsafe;
        public delegate void onSendDelegateType();
        public onSendDelegateType onSendDelegate;

        public State CurrentState
        {
            get { return currentState; }
            set
            {
                if (isUnsafe) currentState = value;
                else Logger.Warn("CurrentStateはisUnsafeがtrueの時のみ上書きできます", "CustomRpcSender");
            }
        }
        private State currentState = State.BeforeInit;

        //0~: targetClientId (GameDataTo)
        //-1: 全プレイヤー (GameData)
        //-2: 未設定
        private int currentRpcTarget;

        private CustomRpcSender() { }
        public CustomRpcSender(string name, SendOption sendOption, bool isUnsafe)
        {
            stream = MessageWriter.Get(sendOption);

            this.name = name;
            this.sendOption = sendOption;
            this.isUnsafe = isUnsafe;
            this.currentRpcTarget = -2;
            this.tag = -1;
            // 既定で無効なタグなので、文字列を組み立てる前に有効かを確認
            onSendDelegate = () => { if (Logger.IsEnabled("CustomRpcSender")) Logger.Info($"{this.name}'s onSendDelegate =>", "CustomRpcSender"); };

            currentState = State.Ready;
            if (Logger.IsEnabled("CustomRpcSender")) Logger.Info($"\"{name}\" is ready", "CustomRpcSender");
        }
        public static CustomRpcSender Create(string name = "No Name Sender", SendOption sendOption = SendOption.Reliable, bool isUnsafe = false)
        {
            return new CustomRpcSender(name, sendOption, isUnsafe);
        }

        #region Start/End Message
        public CustomRpcSender StartMessage(int targetClientId = -1)
        {
            if (currentState != State.Ready)
            {
                string errorMsg = $"Messageを開始しようとしましたが、StateがReadyではありません (in: \"{name}\")";
                if (isUnsafe)
                {
                    Logger.Warn(errorMsg, "CustomRpcSender.Warn");
                }
                else
                {
                    throw new InvalidOperationException(errorMsg);
                }
            }

            if (targetClientId < 0)
            {
                if (tag is 5 or -1)
                {
                    // 全員に対するRPC
                    stream.StartMessage(5);
                    stream.Write(AmongUsClient.Instance.GameId);
                    tag = 5;
                }
                else
                {
                    Logger.Error($"{name} {tag}/5tagが前回のと異なります。", "CustomRpcSender.Error");
                    return this;
                }
            }
            else
            {
                // 特定のクライアントに対するRPC (Desync)
                if (tag is 6 or -1)
                {
                    stream.StartMessage(6);
                    stream.Write(AmongUsClient.Instance.GameId);
                    stream.WritePacked(targetClientId);
                    tag = 6;
                }
                else
                {
                    Logger.Error($"{name} {tag}/6tagが前回のと異なります。", "CustomRpcSender.Error");
                    return this;
                }
            }

            currentRpcTarget = targetClientId;
            currentState = State.InRootMessage;
            return this;
        }
        public CustomRpcSender EndMessage(int targetClientId = -1)
        {
            if (currentState != State.InRootMessage)
            {
                string errorMsg = $"Messageを終了しようとしましたが、StateがInRootMessageではありません (in: \"{name}\")";
                if (isUnsafe)
                {
                    Logger.Warn(errorMsg, "CustomRpcSender.Warn");
                }
                else
                {
                    throw new InvalidOperationException(errorMsg);
                }
            }
            stream.EndMessage();

            currentRpcTarget = -2;
            currentState = State.Ready;
            return this;
        }
        #endregion
        #region Start/End Rpc
        public CustomRpcSender StartRpc(uint targetNetId, RpcCalls rpcCall)
            => StartRpc(targetNetId, (byte)rpcCall);
        public CustomRpcSender StartRpc(
            uint targetNetId,
            byte callId)
        {
            if (currentState != State.InRootMessage)
            {
                string errorMsg = $"RPCを開始しようとしましたが、StateがInRootMessageではありません (in: \"{name}\")";
                if (isUnsafe)
                {
                    Logger.Warn(errorMsg, "CustomRpcSender.Warn");
                }
                else
                {
                    throw new InvalidOperationException(errorMsg);
                }
            }

            stream.StartMessage(2);
            stream.WritePacked(targetNetId);
            stream.Write(callId);

            currentState = State.InRpc;
            return this;
        }
        public CustomRpcSender EndRpc()
        {
            if (currentState != State.InRpc)
            {
                string errorMsg = $"RPCを終了しようとしましたが、StateがInRpcではありません (in: \"{name}\")";
                if (isUnsafe)
                {
                    Logger.Warn(errorMsg, "CustomRpcSender.Warn");
                }
                else
                {
                    throw new InvalidOperationException(errorMsg);
                }
            }

            stream.EndMessage();
            currentState = State.InRootMessage;
            return this;
        }
        #endregion
        public CustomRpcSender AutoStartRpc(
            uint targetNetId,
            RpcCalls callid,
            int targetClientId = -1
        ) => AutoStartRpc(targetNetId, (byte)callid, targetClientId);
        public CustomRpcSender AutoStartRpc(
            uint targetNetId,
            byte callId,
            int targetClientId = -1)
        {
            if (targetClientId == -2) targetClientId = -1;
            if (currentState is not State.Ready and not State.InRootMessage)
            {
                string errorMsg = $"RPCを自動で開始しようとしましたが、StateがReadyまたはInRootMessageではありません (in: \"{name}\")";
                if (isUnsafe)
                {
                    Logger.Warn(errorMsg, "CustomRpcSender.Warn");
                }
                else
                {
                    throw new InvalidOperationException(errorMsg);
                }
            }
            if (currentRpcTarget != targetClientId)
            {
                //Logger.Warn($"{currentRpcTarget} - {targetClientId}前回とClientIdが異なります。", "AuteStartRpc");
                //StartMessage処理
                if (currentState == State.InRootMessage) this.EndMessage();
                this.StartMessage(targetClientId);
            }
            this.StartRpc(targetNetId, callId);

            return this;
        }
        public void SendMessage()
        {
            if (currentState == State.InRootMessage) this.EndMessage();
            if (currentState != State.Ready)
            {
                string errorMsg = $"RPCを送信しようとしましたが、StateがReadyではありません (in: \"{name}\")";
                if (isUnsafe)
                {
                    Logger.Warn(errorMsg, "CustomRpcSender.Warn");
                }
                else
                {
                    throw new InvalidOperationException(errorMsg);
                }
            }

            AmongUsClient.Instance.SendOrDisconnect(stream);
            onSendDelegate();
            currentState = State.Finished;
            if (Logger.IsEnabled("CustomRpcSender")) Logger.Info($"\"{name}\" is finished", "CustomRpcSender");
            stream.Recycle();
        }

        #region Write
        #region PublicWriteMethods
        // ラムダを通らず直接streamへ書き込む
        /// GCへの負荷を抑えるため
        /// ほぼ同じような処理してるから共通化したいけど、GCへの負荷無しで書く方法がソースジェネレーターくらいしか思いつかない()
        public CustomRpcSender Write(float val) { CheckWritable(); stream.Write(val); return this; }
        public CustomRpcSender Write(string val) { CheckWritable(); stream.Write(val); return this; }
        public CustomRpcSender Write(ulong val) { CheckWritable(); stream.Write(val); return this; }
        public CustomRpcSender Write(int val) { CheckWritable(); stream.Write(val); return this; }
        public CustomRpcSender Write(uint val) { CheckWritable(); stream.Write(val); return this; }
        public CustomRpcSender Write(ushort val) { CheckWritable(); stream.Write(val); return this; }
        public CustomRpcSender Write(byte val) { CheckWritable(); stream.Write(val); return this; }
        public CustomRpcSender Write(sbyte val) { CheckWritable(); stream.Write(val); return this; }
        public CustomRpcSender Write(bool val) { CheckWritable(); stream.Write(val); return this; }
        public CustomRpcSender Write(Il2CppStructArray<byte> bytes) { CheckWritable(); stream.Write(bytes); return this; }
        public CustomRpcSender Write(Il2CppStructArray<byte> bytes, int offset, int length) { CheckWritable(); stream.Write(bytes, offset, length); return this; }
        public CustomRpcSender WriteBytesAndSize(Il2CppStructArray<byte> bytes) { CheckWritable(); stream.WriteBytesAndSize(bytes); return this; }
        public CustomRpcSender WritePacked(int val) { CheckWritable(); stream.WritePacked(val); return this; }
        public CustomRpcSender WritePacked(uint val) { CheckWritable(); stream.WritePacked(val); return this; }
        public CustomRpcSender WriteNetObject(InnerNetObject obj) { CheckWritable(); stream.WriteNetObject(obj); return this; }
        #endregion

        /// <summary>
        /// 書き込み可能な状態かを確認する。<br/>
        /// 書き込めなければisUnsafeの時は警告、それ以外は例外
        /// </summary>
        private void CheckWritable(bool check = false)
        {
            if (currentState != State.InRpc && (!check || currentState != State.InRootMessage))
            {
                string errorMsg = $"RPCを書き込もうとしましたが、StateがWrite(書き込み中)ではありません (in: \"{name}\")";
                if (isUnsafe)
                {
                    Logger.Warn(errorMsg, "CustomRpcSender");
                }
                else
                {
                    throw new InvalidOperationException(errorMsg);
                }
            }
        }

        public CustomRpcSender Write(Action<MessageWriter> action, bool check = false)
        {
            CheckWritable(check);
            action(stream);

            return this;
        }
        #endregion

        public enum State
        {
            BeforeInit = 0, //初期化前 何もできない
            Ready, //送信準備完了 StartMessageとSendMessageを実行可能
            InRootMessage, //StartMessage～EndMessageの間の状態 StartRpcとEndMessageを実行可能
            InRpc, //StartRpc～EndRpcの間の状態 WriteとEndRpcを実行可能
            Finished, //送信後 何もできない
        }
    }

    public static class CustomRpcSenderExtensions
    {
        public static void RpcSetRole(this CustomRpcSender sender, PlayerControl player, RoleTypes role, int targetClientId = -1)
        {
            sender.AutoStartRpc(player.NetId, (byte)RpcCalls.SetRole, targetClientId)
                .Write((ushort)role)
                .Write(Main.SetRoleOverride && GameModeManager.IsStandardClass())
                .EndRpc();
        }
        public static void RpcMurderPlayer(this CustomRpcSender sender, PlayerControl player, PlayerControl target, int targetClientId = -1)
        {
            sender.AutoStartRpc(player.NetId, (byte)RpcCalls.MurderPlayer, targetClientId)
                .WriteNetObject(target)
                .Write((int)ExtendedPlayerControl.SuccessFlags)
                .EndRpc();
        }
    }
}