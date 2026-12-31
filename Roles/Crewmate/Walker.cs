using System.Collections.Generic; // Added for List
using System.Linq; // Added for LINQ methods
using AmongUs.GameOptions;
using Hazel;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using UnityEngine; // Added for Vector2

namespace TownOfHost.Roles.Crewmate;

public sealed class Walker : RoleBase, IRoomTasker
{
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Walker),
            player => new Walker(player),
            CustomRoles.Walker,
            () => RoleTypes.Crewmate,
            CustomRoleTypes.Crewmate,
            12100,
            SetupOptionItem,
            "wa",
            "#057a2c",
            (8, 2)
        );
    public Walker(PlayerControl player)
    : base(
        RoleInfo,
        player
    )
    {
        completeroom = 0;
    }

    private PlainShipRoom TaskPSR; // Defined TaskPSR
    private Vector2 RoomArrow = Vector2.zero; // Defined RoomArrow
    private SystemTypes TaskRoom; // Defined TaskRoom

    enum OptionName
    {
        WalkerWalkTaskCount
    }
    int completeroom;
    public static OptionItem WalkTaskCount;
    static void SetupOptionItem()
    {
        WalkTaskCount = IntegerOptionItem.Create(RoleInfo, 10, OptionName.WalkerWalkTaskCount, (1, 99, 1), 5, false);
        OverrideTasksData.Create(RoleInfo, 15, tasks: (true, 1, 0, 0));
    }
    int? IRoomTasker.GetMaxTaskCount() => WalkTaskCount.GetInt();
    bool IRoomTasker.IsAssignRoomTask() => completeroom != WalkTaskCount.GetInt();
    void CheckFin()
    {
        if (MyTaskState.CompletedTasksCount < MyTaskState.AllTasksCount) return;
        UtilsGameLog.AddGameLog("Task", string.Format(Translator.GetString("Taskfin"), UtilsName.GetPlayerColor(Player, true)));
    }
    void IRoomTasker.OnComplete(int completeroom)
    {
        this.completeroom = completeroom;
        SendRPC_CompleteRoom(completeroom);

        List<PlainShipRoom> rooms = new();
        ShipStatus.Instance.AllRooms.Where(room => room?.RoomId is not null and not SystemTypes.Hallway && room?.RoomId != TaskRoom).ToList().ForEach(r => rooms.Add(r));

        var rand = IRandom.Instance;
        TaskPSR = rooms[rand.Next(0, rooms.Count)];
        if (RoomArrow != Vector2.zero) GetArrow.Remove(Player.PlayerId, RoomArrow);

        MyTaskState.Update(Player);
        RoomArrow = TaskPSR.transform.position;
        GetArrow.Add(Player.PlayerId, RoomArrow);
        TaskRoom = TaskPSR.RoomId;

        SendRPC_ChengeRoom(TaskPSR);

        LogInfo($"NextTask : {TaskRoom}");
        _ = new LateTask(() => UtilsNotifyRoles.NotifyRoles(OnlyMeName: true, SpecifySeer: Player), 0.3f, "WalkerChengeRoom", null);
    }
    void ReceiveRoom(MessageReader reader)
    {
        var roomId = (SystemTypes)reader.ReadByte();
        TaskPSR = ShipStatus.Instance.AllRooms.FirstOrDefault(x => x.RoomId == roomId);

        if (TaskPSR == null)
        {
            LogError($"{roomId}の部屋を見つけることができませんでした ShipStatus:{ShipStatus.Instance.name}");
            return;
        }

        if (RoomArrow != Vector2.zero) GetArrow.Remove(Player.PlayerId, RoomArrow);

        MyTaskState.Update(Player);
        Achievements.RpcCompleteAchievement(Player.PlayerId, 1, achievements[0]);
        Achievements.RpcCompleteAchievement(Player.PlayerId, 1, achievements[1]);
    }
    void IRoomTasker.ChangeRoom(PlainShipRoom TaskRoom)
    {
        SendRPC_ChengeRoom(TaskRoom);
    }
    public override string GetLowerText(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false, bool isForHud = false)
    {
        seen ??= seer;
        if (isForMeeting || seer != seen) return "";
        return (seer.GetRoleClass() as IRoomTasker)?.GetLowerText(seer, RoleInfo.RoleColorCode) ?? "";
    }
    public void SendRPC_CompleteRoom(int completeroom)
    {
        using var sender = CreateSender();
        sender.Writer.WritePacked((int)RPC_Types.CompleteRoom);
        sender.Writer.Write(completeroom);
    }
    public void SendRPC_ChengeRoom(PlainShipRoom TaskPSR)
    {
        using var sender = CreateSender();
        sender.Writer.WritePacked((int)RPC_Types.ChengeRoom);
        sender.Writer.Write((byte)TaskPSR.RoomId);
    }
    public override void ReceiveRPC(MessageReader reader)
    {
        var iroomtasker = Player.GetRoleClass() is IRoomTasker roomTasker ? roomTasker : null;
        switch ((RPC_Types)reader.ReadPackedInt32())
        {
            case RPC_Types.ChengeRoom:
                iroomtasker?.ReceiveRoom(Player.PlayerId, reader);
                break;
            case RPC_Types.CompleteRoom:
                var a = MessageReader.Get(reader);
                iroomtasker?.ReceiveCompleteRoom(Player.PlayerId, reader);
                completeroom = a.ReadInt32();
                MyTaskState.Update(Player);
                break;
        }
    }

    enum RPC_Types
    {
        ChengeRoom,
        CompleteRoom
    }
    public static System.Collections.Generic.Dictionary<int, Achievement> achievements = new();
    [Attributes.DelayPluginModuleInitializer]
    public static void Load()
    {
        var n1 = new Achievement(RoleInfo, 0, 10, 0, 0);
        var l1 = new Achievement(RoleInfo, 1, 100, 0, 1);
        achievements.Add(0, n1);
        achievements.Add(1, l1);
    }
}