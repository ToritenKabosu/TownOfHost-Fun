/*
using System;
using Hazel;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using InnerNet;

namespace TownOfHost
{
    public enum FCRpcCalls : int
    {
        CheckFC,
        CheckFCByFC,
        SyncCustomRole,
        StartGame,
        OverrideButton,
    }

    public class FCRpcSender
    {
        MessageWriter writer;

        public static FCRpcSender Start(FCRpcCalls call, byte targetId, SendOption opt = SendOption.Reliable)
        {
            var sender = new FCRpcSender();
            sender.writer = MessageWriter.Get(opt);
            sender.writer.StartMessage((byte)CustomRPC.FC_RPC);
            sender.writer.WritePacked((int)call);
            return sender;
        }

        public FCRpcSender End()
        {
            writer.EndMessage();
            return this;
        }

        public void Send()
        {
            writer.SendMessage();
        }

        public void EndAndSend()
        {
            End().Send();
        }

        public FCRpcSender Write(float val) => Write(w => w.Write(val));
        public FCRpcSender Write(string val) => Write(w => w.Write(val));
        public FCRpcSender Write(ulong val) => Write(w => w.Write(val));
        public FCRpcSender Write(int val) => Write(w => w.Write(val));
        public FCRpcSender Write(uint val) => Write(w => w.Write(val));
        public FCRpcSender Write(ushort val) => Write(w => w.Write(val));
        public FCRpcSender Write(byte val) => Write(w => w.Write(val));
        public FCRpcSender Write(sbyte val) => Write(w => w.Write(val));
        public FCRpcSender Write(bool val) => Write(w => w.Write(val));
        public FCRpcSender Write(Il2CppStructArray<byte> bytes) => Write(w => w.Write(bytes));
        public FCRpcSender Write(Il2CppStructArray<byte> bytes, int offset, int length) => Write(w => w.Write(bytes, offset, length));
        public FCRpcSender WriteBytesAndSize(Il2CppStructArray<byte> bytes) => Write(w => w.WriteBytesAndSize(bytes));
        public FCRpcSender WritePacked(int val) => Write(w => w.WritePacked(val));
        public FCRpcSender WritePacked(uint val) => Write(w => w.WritePacked(val));
        public FCRpcSender WriteNetObject(InnerNetObject obj) => Write(w => w.WriteNetObject(obj));
        public FCRpcSender Write(Action<MessageWriter> action)
        {
            action(writer);
            return this;
        }
    }
}
*/