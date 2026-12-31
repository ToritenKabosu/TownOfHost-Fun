#if DEBUG
using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Core.Interfaces;
using UnityEngine;

namespace TownOfHost.Roles.Impostor;

public sealed class Tester : RoleBase, IUsePhantomButton, IPet
{
    // 色々テストする用。
    public static readonly SimpleRoleInfo RoleInfo =
        SimpleRoleInfo.Create(
            typeof(Tester),
            player => new Tester(player),
            CustomRoles.Tester,
            () => RoleTypes.Phantom,
            CustomRoleTypes.Impostor,
            10001400,
            SetupOptionItem,
            "tst",
            isTohfRole: true
        );
    public Tester(PlayerControl player)
    : base(
        RoleInfo,
        player
    )
    {
        netPc = null;
        ventid = 0;
    }

    CustomNetPlayer netPc;
    int ventid;

    enum Opts
    {

    }

    private static void SetupOptionItem()
    {

    }

    internal sealed class TesterPlayer : CustomNetPlayer
    {
        internal TesterPlayer(Vector2 pos, NetworkedPlayerInfo.PlayerOutfit outfit)
        {
            CreateNetPlayerAndTeleport(pos, outfit, CNPTypes.Player);
        }
    }

    public override bool OnEnterVent(PlayerPhysics physics, int ventId)
    {
        ventid = ventId;
        return true;
    }

    public override string GetLowerText(PlayerControl seer, PlayerControl seen = null, bool isForMeeting = false, bool isForHud = false)
    {
        return $"[{ventid}]";
    }

    public void OnPetButton(PlayerControl pc)
    {
        _ = new LateTask(() =>
        {
            var id = ventid;
            pc.RpcSnapToForced(ShipStatus.Instance.AllVents.FirstOrDefault(v => v.Id == id).GetPos());
            pc.SetPetPosition(ShipStatus.Instance.AllVents.FirstOrDefault(v => v.Id == id).GetPos());
            ventid++;
        }, 0.8f);
        return;
        // DemonicVenterから
        Dictionary<Vent, float> Distance = new();
        Vector2 position = pc.transform.position;
        var pos = pc.transform.position;
        //一番近いベントを調べる
        foreach (var vent in ShipStatus.Instance.AllVents)
            Distance.Add(vent, Vector2.Distance(position, vent.transform.position));
        var ve = Distance.OrderByDescending(x => x.Value).Last().Key;
        ventid = ve.Id;
        return;
        try
        {
            var outfit = pc.GetDefaultOutfit();
            outfit.PlayerName = "";
            var netplayer = new TesterPlayer(pc.GetPos(), outfit);
            var obj = netplayer.NetPlayer.gameObject;
            _ = new LateTask(() =>
            {
                // Despawnしないととても重い()
                netplayer.Despawn();
            }, netplayer.CreateNetPlayerWaitTime + 2f);
            _ = new LateTask(() =>
            {
                Object.Destroy(obj);
            }, 4f);
        }
        catch (System.Exception ex)
        {
            LogError($"{ex.Message} | {ex.StackTrace} | {ex.Data}");
        }
    }


    public void OnClick(ref bool resetkillcooldown, ref bool? fall)
    {
        if (!AmongUsClient.Instance.AmHost) return;

        //duration = PhantomDuration.GetFloat();
        var playerPos = Player.GetPos();
        ByteByteDict hallucinationVents = new();
        //Player.MyPhysics.RpcEnterVent(0);
        foreach (var pc in PlayerCatch.AllPlayerControls.Where(p => !Is(p)).OrderBy(p => Vector3.Distance(playerPos, p.GetPos())))
        {
            if (Is(pc)) continue;
            Vent vent = ShipStatus.Instance.AllVents
                .OrderByDescending(v => Vector3.Distance(v.GetPos(), pc.GetPos()))
                .First();
            byte ventId = (byte)vent.Id;
            if (ShipStatus.Instance.AllVents[ventId] == null) continue;
            hallucinationVents[pc.PlayerId] = ventId;
            LogInfo(ShipStatus.Instance.AllVents[ventId].GetPos().ToString());
            Player.RpcSnapToDesync(pc, ShipStatus.Instance.AllVents[ventId].GetPos());
            _ = new LateTask(() => Player.RpcEnterVentDesync(pc, ventId), 0.2f, NoLog: true);
        }
        Player.RpcShowVanishSmoke();
        _ = new LateTask(() =>
        {
            foreach (var pc in PlayerCatch.AllPlayerControls.Where(p => !Is(p)))
            {
                Player.RpcExitVentDesync(pc, hallucinationVents[pc.PlayerId]);
            }
            Player.RpcVisualAppearDesync();
            Player.RpcSnapToForced(Player.GetPos() + new Vector2(0.1f, 0.1f));

        }, 10f, NoLog: true);
        
        /*resetkillcooldown = false;
        fall = false;
        this.OnPetButton(Player);
        return;
        // 16
        try
        {
            var outfit = Player.GetDefaultOutfit();
            outfit.PlayerName = "";
            var netplayer = new TesterPlayer(Player.GetPos(), outfit);
            _ = new LateTask(() =>
            {
                //netplayer.Despawn();
            }, 0.4f);
        }
        catch (System.Exception ex)
        {
            LogError($"{ex.Message} | {ex.StackTrace} | {ex.Data}");
        }
        return;
        fall = true;
        var t = UtilsF.RandomPlayer(Player);
        t.RpcSetColor((byte)IRandom.Instance.Next(0, 20));
        t.RpcSnapToForced(Player.GetPos());
        Player.RpcMurderPlayerDesyncAsNetTarget_ClientKiller(t);*/
        //Player.RpcMurderPlayerDesyncAsNetTarget_ClientKiller(Player);
        /*
        var y = Player.GetY() + 5f;
        var dy = Player.GetY();
        var x = Player.GetX();
        for (var i = 0; i == 3; i++)
        {
            while (Player.GetY() >= y)
            {
                _ = new LateTask(() =>
                {
                    Player.RpcSnapToForced(new(x, y));
                }, 0.3f);
            }
            _ = new LateTask(() =>
            {
                while (Player.GetY() <= dy)
                {
                    _ = new LateTask(() =>
                    {
                        Player.RpcSnapToForced(new(x, dy));
                    }, 0.3f);
                }
            }, 0.2f);
        }
        */
        /*
        var obj = new CustomNetPlayerObject();
        var outfit = new NetworkedPlayerInfo.PlayerOutfit();
        var d = Player.Data.DefaultOutfit;
        outfit.Set(Player.GetRealName(), d.ColorId, d.HatId, d.SkinId, d.VisorId, d.PetId);
        obj.CreateObject(Player.GetRealName(), Player.GetPos(), CustomNetPlayerObject.NetObjectTypes.NetPlayerObj, outfit);
        _ = new LateTask(() =>
        {
            obj.SetOutfit(outfit);
        }, 5f);
        */
    }

}
#endif