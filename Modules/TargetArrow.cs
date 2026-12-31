using System;
using System.Collections.Generic;
using UnityEngine;

namespace TownOfHost
{
    static class TargetArrow
    {
        class ArrowInfo
        {
            public byte From;
            public byte To;
            public ArrowInfo(byte from, byte to)
            {
                From = from;
                To = to;
            }
            public bool Equals(ArrowInfo obj)
            {
                return From == obj.From && To == obj.To;
            }
            public override string ToString()
            {
                return $"(From:{From} To:{To})";
            }
        }

        static Dictionary<ArrowInfo, string> TargetArrows = new();
        static readonly List<ArrowInfo> SeerArrowBuffer = new();
        static readonly List<ArrowInfo> RemoveArrowBuffer = new();
        static readonly string[] Arrows = {
            "↑",
            "↗",
            "→",
            "↘",
            "↓",
            "↙",
            "←",
            "↖",
            "・"
        };

        [Attributes.GameModuleInitializer]
        public static void Init()
        {
            TargetArrows.Clear();
        }
        /// <summary>
        /// 新たにターゲット矢印対象を登録
        /// </summary>
        public static void Add(byte seer, byte target)
        {
            var arrowInfo = new ArrowInfo(seer, target);
            bool exists = false;
            foreach (var kv in TargetArrows)
            {
                if (kv.Key.Equals(arrowInfo)) { exists = true; break; }
            }
            if (!exists)
                TargetArrows[arrowInfo] = "・";
        }
        /// <summary>
        /// ターゲットの削除
        /// </summary>
        public static void Remove(byte seer, byte target)
        {
            var arrowInfo = new ArrowInfo(seer, target);
            RemoveArrowBuffer.Clear();
            foreach (var key in TargetArrows.Keys)
            {
                if (key.Equals(arrowInfo)) RemoveArrowBuffer.Add(key);
            }
            foreach (var arrow in RemoveArrowBuffer)
            {
                TargetArrows.Remove(arrow);
            }
        }
        /// <summary>
        /// タイプの同じターゲットの全削除
        /// </summary>
        public static void RemoveAllTarget(byte seer)
        {
            RemoveArrowBuffer.Clear();
            foreach (var key in TargetArrows.Keys)
            {
                if (key.From == seer) RemoveArrowBuffer.Add(key);
            }
            foreach (var arrowInfo in RemoveArrowBuffer)
            {
                TargetArrows.Remove(arrowInfo);
            }
        }
        /// <summary>
        /// 見ることのできるすべてのターゲット矢印を取得
        /// </summary>
        public static string GetArrows(PlayerControl seer, params byte[] targets)
        {
            var arrows = "";
            foreach (var arrowInfo in TargetArrows.Keys)
            {
                if (arrowInfo.From != seer.PlayerId) continue;
                bool isTarget = false;
                foreach (var target in targets)
                {
                    if (arrowInfo.To == target) { isTarget = true; break; }
                }
                if (!isTarget) continue;
                arrows += TargetArrows[arrowInfo];
            }
            return arrows;
        }
        /// <summary>
        /// FixedUpdate毎にターゲット矢印を確認
        /// 更新があったらNotifyRolesを発行
        /// </summary>
        public static void OnFixedUpdate(PlayerControl seer)
        {
            if (GameStates.IsLobby || !GameStates.IsInTask) return;
            if (TargetArrows.Count == 0) return;

            var seerId = seer.PlayerId;
            // このseerの矢印が無ければ何もしない
            SeerArrowBuffer.Clear();
            foreach (var arrowInfo in TargetArrows.Keys)
            {
                if (arrowInfo.From == seerId) SeerArrowBuffer.Add(arrowInfo);
            }
            if (SeerArrowBuffer.Count == 0) return;

            var seerIsDead = !seer.IsAlive();

            var update = false;
            foreach (var arrowInfo in SeerArrowBuffer)
            {
                var targetId = arrowInfo.To;
                var target = PlayerCatch.GetPlayerById(targetId);
                if (seerIsDead || !target.IsAlive())
                {
                    TargetArrows.Remove(arrowInfo);
                    update = true;
                    continue;
                }
                //対象の方角ベクトルを取る
                var dir = target.transform.position - seer.transform.position;
                int index;
                if (dir.magnitude < 2)
                {
                    //近い時はドット表示
                    index = 8;
                }
                else
                {
                    //-22.5～22.5度を0とするindexに変換
                    // 下が0度、左側が+180まで右側が-180まで
                    // 180度足すことで上が0度の時計回り
                    // 45度単位のindexにするため45/2を加算
                    var angle = Vector3.SignedAngle(Vector3.down, dir, Vector3.back) + 180 + 22.5;
                    index = ((int)(angle / 45)) % 8;
                }
                var arrow = Arrows[index];
                if (TargetArrows[arrowInfo] != arrow)
                {
                    TargetArrows[arrowInfo] = arrow;
                    update = true;
                }
            }
            if (update)
            {
                UtilsNotifyRoles.NotifyRoles(OnlyMeName: true, SpecifySeer: seer);
            }
        }
    }
    static class GetArrow
    {
        class ArrowInfo
        {
            public byte From;
            public Vector3 To;
            public ArrowInfo(byte from, Vector3 to)
            {
                From = from;
                To = to;
            }
            public bool Equals(ArrowInfo obj)
            {
                return From == obj.From && To == obj.To;
            }
            public override string ToString()
            {
                return $"(From:{From} To:{To})";
            }
        }

        static Dictionary<ArrowInfo, string> TargetArrows = new();
        static readonly List<ArrowInfo> SeerArrowBuffer = new();
        static readonly List<ArrowInfo> RemoveArrowBuffer = new();
        static readonly string[] Arrows = {
            "↑",
            "↗",
            "→",
            "↘",
            "↓",
            "↙",
            "←",
            "↖",
            "・"
        };

        [Attributes.GameModuleInitializer]
        public static void Init()
        {
            TargetArrows.Clear();
        }
        /// <summary>
        /// 新たにターゲット矢印対象を登録
        /// </summary>
        public static void Add(byte seer, Vector3 position)
        {
            var arrowInfo = new ArrowInfo(seer, position);
            bool exists = false;
            foreach (var kv in TargetArrows)
            {
                if (kv.Key.Equals(arrowInfo)) { exists = true; break; }
            }
            if (!exists)
                TargetArrows[arrowInfo] = "・";
        }
        /// <summary>
        /// ターゲットの削除
        /// </summary>
        public static void Remove(byte seer, Vector3 position)
        {
            var arrowInfo = new ArrowInfo(seer, position);
            RemoveArrowBuffer.Clear();
            foreach (var key in TargetArrows.Keys)
            {
                if (key.Equals(arrowInfo)) RemoveArrowBuffer.Add(key);
            }
            foreach (var arrow in RemoveArrowBuffer)
            {
                TargetArrows.Remove(arrow);
            }
        }
        /// <summary>
        /// タイプの同じターゲットの全削除
        /// </summary>
        public static void RemoveAllTarget(byte seer)
        {
            RemoveArrowBuffer.Clear();
            foreach (var key in TargetArrows.Keys)
            {
                if (key.From == seer) RemoveArrowBuffer.Add(key);
            }
            foreach (var arrowInfo in RemoveArrowBuffer)
            {
                TargetArrows.Remove(arrowInfo);
            }
        }
        /// <summary>
        /// 見ることのできるすべてのターゲット矢印を取得
        /// </summary>
        public static string GetArrows(PlayerControl seer, params Vector3[] position)
        {
            var arrows = "";
            foreach (var arrowInfo in TargetArrows.Keys)
            {
                if (arrowInfo.From != seer.PlayerId) continue;
                bool isTarget = false;
                foreach (var pos in position)
                {
                    if (arrowInfo.To == pos) { isTarget = true; break; }
                }
                if (!isTarget) continue;
                arrows += TargetArrows[arrowInfo];
            }
            return arrows;
        }
        /// <summary>
        /// FixedUpdate毎にターゲット矢印を確認
        /// 更新があったらNotifyRolesを発行
        /// </summary>
        public static void OnFixedUpdate(PlayerControl seer)
        {
            if (!GameStates.IsInTask) return;
            if (TargetArrows.Count == 0) return;

            var seerId = seer.PlayerId;
            // このseerの矢印が無ければ何もしない
            SeerArrowBuffer.Clear();
            foreach (var arrowInfo in TargetArrows.Keys)
            {
                if (arrowInfo.From == seerId) SeerArrowBuffer.Add(arrowInfo);
            }
            if (SeerArrowBuffer.Count == 0) return;

            var seerIsDead = !seer.IsAlive();

            var update = false;
            foreach (var arrowInfo in SeerArrowBuffer)
            {
                var position = arrowInfo.To;
                position.z = 0;
                var seerpos = seer.transform.position;
                seerpos.z = 0;

                //対象の方角ベクトルを取る
                var dir = position - seerpos;
                int index;
                if (dir.magnitude < 2)
                {
                    //近い時はドット表示
                    index = 8;
                }
                else
                {
                    //-22.5～22.5度を0とするindexに変換
                    // 下が0度、左側が+180まで右側が-180まで
                    // 180度足すことで上が0度の時計回り
                    // 45度単位のindexにするため45/2を加算
                    var angle = Vector3.SignedAngle(Vector3.down, dir, Vector3.back) + 180 + 22.5;
                    index = ((int)(angle / 45)) % 8;
                }
                var arrow = Arrows[index];
                if (TargetArrows[arrowInfo] != arrow)
                {
                    TargetArrows[arrowInfo] = arrow;
                    update = true;
                }
            }
            if (update)
            {
                UtilsNotifyRoles.NotifyRoles(OnlyMeName: true, SpecifySeer: seer);
            }
        }
    }
}
