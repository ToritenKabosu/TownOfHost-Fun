// 使ってないのでさよなら
/*
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Hazel;
using UnityEngine;

namespace TownOfHost
{
    public class ShapeshiftingEvidence
    {
        /// <summary>
        /// シェイプシフト跡を作成する。(シェイプが起こります)
        /// </summary>
        /// <param name="pos">位置</param>
        /// <param name="player">表示対象</param>
        public ShapeshiftingEvidence(Vector2 pos, PlayerControl player)
        {
            var defalutposition = Vector2.zero;
            if (pos != player.GetPos())
            {
                defalutposition = player.GetPos();
                player.RpcSnapToForced(pos);
            }

            player.ShapeShiftDesync(player, true);
            _ = new LateTask(() =>
            {
                player.RpcSpecificRejectShapeshift(player, true);

                if (defalutposition != Vector2.zero)
                    player.RpcSnapToForced(defalutposition);
            }, 1.8f, "Create ShapeshiftingEvidence");
        }
    }
}
*/