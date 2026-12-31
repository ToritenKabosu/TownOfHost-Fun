using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using TownOfHost.Roles.AddOns.Common;
using TownOfHost.Roles.AddOns.Impostor;
using TownOfHost.Roles.AddOns.Neutral;
using TownOfHost.Roles.Core;

namespace TownOfHost
{
    public static class PlayerCatch
    {
        private static Dictionary<byte, PlayerControl> cachedPlayers = new(15);
        private static PlayerControl[] cachedAllPlayerControls;
        private static int cachedAllPlayerControlsSourceCount = -1;
        /// <summary>
        /// PlayerControlキャッシュを破棄する。
        /// 毎ゲーム開始時に呼び出す。
        /// </summary>
        public static void ClearCache()
        {
            cachedPlayers.Clear();
            cachedAllPlayerControls = null;
            cachedAllPlayerControlsSourceCount = -1;
            CachedAnyModClient = false;
        }
        private static void CheckAndCacheAllPlayerControls()
        {
            var src = PlayerControl.AllPlayerControls;
            bool valid = cachedAllPlayerControls != null && cachedAllPlayerControlsSourceCount == src.Count;
            if (valid)
            {
                // 人数が同じまま入れ替わった場合も再生成
                foreach (var pc in cachedAllPlayerControls)
                {
                    if (pc == null)
                    {
                        valid = false;
                        break;
                    }
                }
            }
            if (!valid)
            {
                var list = new List<PlayerControl>(src.Count);
                for (int i = 0; i < src.Count; i++)
                {
                    var pc = src[i];
                    if (pc != null && pc.PlayerId <= 15) list.Add(pc);
                }
                cachedAllPlayerControls = list.ToArray();
                cachedAllPlayerControlsSourceCount = src.Count;
            }
        }
        public static PlayerControl GetPlayerControl(this byte playerId) => GetPlayerById(playerId);
        public static PlayerControl GetPlayerById(int playerId) => GetPlayerById((byte)playerId);
        public static PlayerControl GetPlayerById(byte playerId)
        {
            if (cachedPlayers.TryGetValue(playerId, out var cachedPlayer) && cachedPlayer != null) return cachedPlayer;
            PlayerControl player = null;
            foreach (var pc in PlayerControl.AllPlayerControls)
            {
                if (pc != null && pc.PlayerId == playerId)
                {
                    player = pc;
                    break;
                }
            }
            cachedPlayers[playerId] = player;
            return player;
        }
        public static TaskState GetPlayerTaskState(this PlayerControl player)
        {
            return PlayerState.GetByPlayerId(player.PlayerId).GetTaskState();
        }
        public static PlayerState GetPlayerState(this PlayerControl player)
        {
            return PlayerState.GetByPlayerId(player.PlayerId);
        }
        public static PlayerState GetPlayerState(this byte player)
        {
            return PlayerState.GetByPlayerId(player);
        }

        public static NetworkedPlayerInfo GetPlayerInfoById(int PlayerId)
        {
            var allPlayers = GameData.Instance?.AllPlayers;
            if (allPlayers == null) return null;
            for (int i = 0; i < allPlayers.Count; i++)
            {
                var info = allPlayers[i];
                if (info != null && info.PlayerId == PlayerId) return info;
            }
            return null;
        }

        public static string GetLogPlayerName(this NetworkedPlayerInfo info)
        {
            if (info.Trygetname().Contains("<"))
            {
                return info.name.RemoveDeltext("Data");
            }
            return info.Trygetname();
        }
        static string Trygetname(this NetworkedPlayerInfo info)
        {
            if (info == null) return "";
            if (GameStates.IsLobby)
            {
                var pc = info?.Object?.GetClient()?.PlayerName;
                return pc == null ? info?.PlayerName : pc;
            }
            if (Camouflage.PlayerSkins.TryGetValue(info.PlayerId, out var cos)) return cos.PlayerName;

            return info?.PlayerName;
        }

        public static void CountAlivePlayers(bool sendLog = false)
        {
            int AliveImpostorCount = 0;
            int AliveNeutalCount = 0;
            foreach (var pc in AllAlivePlayerControls)
            {
                if (pc.Is(CustomRoleTypes.Impostor)) AliveImpostorCount++;
                if (pc.Is(CustomRoleTypes.Neutral)) AliveNeutalCount++;
            }

            if (PlayerCatch.AliveImpostorCount != AliveImpostorCount)
            {
                Logger.Info("生存しているインポスター:" + AliveImpostorCount + "人", "CountAliveImpostors");
                PlayerCatch.AliveImpostorCount = AliveImpostorCount;
                LastImpostor.SetSubRole();
                Amnesia.CheckImpostorCount();
            }
            if (PlayerCatch.AliveNeutalCount != AliveNeutalCount)
            {
                Logger.Info("生存しているニュートラル:" + AliveNeutalCount + "人", "CountAliveNeutral");
                PlayerCatch.AliveNeutalCount = AliveNeutalCount;
                LastNeutral.SetSubRole();
            }

            if (sendLog)
            {
                if (Options.CantUseVentMode.GetBool() && (AllAlivePlayerControls.Count() <= Options.CantUseVentTrueCount.GetFloat()))
                    Utils.CantUseVent = true;
                else Utils.CantUseVent = false;

                var sb = new StringBuilder(100);
                foreach (var countTypes in EnumHelper.GetAllValues<CountTypes>())
                {
                    var playersCount = PlayersCount(countTypes);
                    if (playersCount == 0) continue;
                    sb.Append($"{countTypes}:{AlivePlayersCount(countTypes)}/{playersCount}, ");
                }
                sb.Append($"All:{AllAlivePlayersCount}/{AllPlayersCount}");
                Logger.Info(sb.ToString(), "CountAlivePlayers");
            }
        }
        /// <summary>カウンタが未初期化であることを示すセンチネル値。毎ゲーム開始時にリセットされる</summary>
        public const int CountUninitialized = -1;
        // 0初期化だと前ゲームの最終値と一致した場合に初回CountAlivePlayersの変化検知がスキップされ、
        // LastImpostor/LastNeutral/Amnesiaの初期適用が欠落するため、未初期化(-1)から始める
        public static int AliveImpostorCount = CountUninitialized;
        public static int AliveNeutalCount = CountUninitialized;
        public static int SKMadmateNowCount;
        public static int AllPlayersCount => PlayerState.AllPlayerStates.Values.Count(state => state.CountType != CountTypes.OutOfGame);
        public static int AllAlivePlayersCount => AllAlivePlayerControls.Count(pc => !pc.Is(CountTypes.OutOfGame));
        public static bool IsAllAlive => PlayerState.AllPlayerStates.Values.All(state => state.CountType == CountTypes.OutOfGame || !state.IsDead);
        public static int PlayersCount(CountTypes countTypes) => PlayerState.AllPlayerStates.Values.Count(state => state.CountType == countTypes);
        public static int AlivePlayersCount(CountTypes countTypes) => AllAlivePlayerControls.Count(pc => pc.Is(countTypes));
        public static Dictionary<byte, CustomRoleTypes> AllPlayerFirstTypes = new();
        public static IEnumerable<PlayerControl> AllPlayerControls { get { CheckAndCacheAllPlayerControls(); return cachedAllPlayerControls; } }
        public static IEnumerable<PlayerControl> AllAlivePlayerControls { get { CheckAndCacheAllPlayerControls(); return cachedAllPlayerControls.Where(p => p.IsAlive()); } }
        //1ターン前に生きてた人達のリスト
        public static List<PlayerControl> OldAlivePlayerControles = new();
        public static Dictionary<byte, uint> AllPlayerNetId = new();

        public static IEnumerable<PlayerControl> AllDeadPlayerControls { get { CheckAndCacheAllPlayerControls(); return cachedAllPlayerControls.Where(p => !p.IsAlive()); } }
        public static int AllDeadPlayersCount => AllDeadPlayerControls.Count();
        public static bool CachedAnyModClient { get; private set; }
        public static bool AnyModClient() => GameStates.IsInGame ? CachedAnyModClient : CachedAnyModClient = AllPlayerControls.Any(pc => pc.PlayerId is not 0 && pc.IsModClient());

        // AllPlayerControlsより軽い版。毎FixedUpdate用
        public static bool AnyPlayerIs(CustomRoles role)
        {
            var list = PlayerControl.AllPlayerControls;
            for (int i = 0; i < list.Count; i++)
            {
                var pc = list[i];
                if (pc != null && pc.PlayerId <= 15 && pc.Is(role)) return true;
            }
            return false;
        }
    }
}