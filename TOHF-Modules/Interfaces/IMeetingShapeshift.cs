// 参考: EndlessHostRoles様

using System.Linq;
using AmongUs.GameOptions;
using TownOfHost.Roles.Core;

namespace TownOfHost
{
    /// <summary>
    /// 会議でシェイプシフト能力を使用する役職に実装する。<br/>
    /// マップを開くことで非クライアント視点シェイプボタンが消えてしまうので、<br/>
    /// 自投票時に<seealso cref="SendDesyncShapeshifterRpc"/>を呼び出すこと。
    /// </summary>
    public interface IMeetingShapeshift
    {
        /// <summary>
        /// 会議でシェイプシフトを行った時に呼び出される。<br/>
        /// 実際にシェイプしふとは行われない。<br/>
        /// </summary>
        /// <param name="target">シェイプ先ターゲット</param>
        public void OnMeetingShapeshift(PlayerControl target) { }
        /// <summary>
        /// シェイプシフトボタンを表示するかどうか
        /// </summary>
        public bool showShapeshiftButton { get; }

        /// <summary>
        /// プレイヤーを非同期でシェイプシフターにするRpcを送信する。
        /// </summary>
        /// <param name="Player">シェイプシフターにする対象</param>
        public static void SendDesyncShapeshifterRpc(PlayerControl Player)
        {
            if (Player.GetRoleClass() is IMeetingShapeshift imeetingShapeshift)
            {
                if (imeetingShapeshift.showShapeshiftButton == true)
                {
                    var sender = CustomRpcSender.Create($"{Player.Data.GetLogPlayerName()} to desync shpeshifter(for mtg shapeshift)(interface)");
                    sender.RpcSetRole(Player, RoleTypes.Shapeshifter, Player.OwnerId);
                    foreach (var op in PlayerCatch.AllAlivePlayerControls.Where(p => !p.Is(Player)).ToList())
                    {
                        sender.RpcSetRole(op, RoleTypes.Scientist, Player.OwnerId);
                    }
                    sender.SendMessage();
                }
            }
        }
    }
}
