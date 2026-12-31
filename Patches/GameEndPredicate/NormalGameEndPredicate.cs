using System.Linq;

using TownOfHost.Roles;
using TownOfHost.Roles.Core;
using TownOfHost.Roles.Crewmate;
using TownOfHost.Roles.Impostor;
using TownOfHost.Roles.Neutral;
// ===== ゲーム終了条件 =====
// 通常ゲーム用
namespace TownOfHost
{
    class NormalGameEndPredicate : GameEndPredicate
    {
        public override bool CheckForEndGame(out GameOverReason reason)
        {
            reason = GameOverReason.ImpostorsByKill;
            if (CustomWinnerHolder.WinnerTeam != CustomWinner.Default) return false;
            if (CheckGameEndByLivingPlayers(out reason)) return true;
            if (CheckGameEndByTask(out reason)) return true;
            if (CheckGameEndBySabotage(out reason)) return true;

            return false;
        }

        public bool CheckGameEndByLivingPlayers(out GameOverReason reason)
        {
            reason = GameOverReason.ImpostorsByKill;
            if (Assassin.assassin?.NowState is Assassin.AssassinMeeting.Collected) return false;

            int Imp = 0;
            int Jackal = 0;
            int Crew = 0;
            int Remotekiller = 0;
            int GrimReaper = 0;
            int MilkyWay = 0;
            int FoxAndCrew = 0;
            int MadBetrayer = 0;

            int jellyfish = 0;
            int canKillYandere = 0; // キル可能なヤンデレの数
            int snowWhites = 0;
            int medusas = 0;
            int countSheriff = 0;
            int fallenAngels = 0;
            bool ExitsDesPair = false; // デスペアーが存在するか

            foreach (var pc in PlayerCatch.AllAlivePlayerControls)
            {
                if (pc.Is(CustomRoles.NonCounting)) continue;
                switch (pc.GetCustomRole())
                {
                    case CustomRoles.FallenAngel when !FallenAngel.IsCounting(): break;

                    case CustomRoles.MadBetrayer:
                        if (Roles.Madmate.MadBetrayer.IsMadmate() is false) MadBetrayer++;
                        else Crew++;
                        break;

                    case CustomRoles.DesPair:
                        ExitsDesPair = true;
                        break;

                    case CustomRoles.Jackaldoll when JackalDoll.DollJackalCount.GetBool():
                        Jackal++;
                        break;

                    case CustomRoles.StepShifter or CustomRoles.RuthlessWolf:
                        Imp++;
                        break;

                    case CustomRoles.HijackImpostor:
                        FoxAndCrew++;
                        break;

                    case CustomRoles.CountSheriff:
                        if (CountSheriff.CrewmateCountUntilTurn.GetBool() &&
                            CountSheriff.CrewmateCountUntilNumberOfTurn.GetInt() < UtilsGameLog.day)
                        {
                            FoxAndCrew++;
                            break;
                        }
                        IncrementCountType(CountSheriff.GetCountSheriffCountType());
                        break;

                    default:
                        IncrementCountType(pc.GetCountTypes());
                        break;
                }

                void IncrementCountType(CountTypes type)
                {
                    switch (type)
                    {
                        case CountTypes.Crew: Crew++; FoxAndCrew++; break;
                        case CountTypes.Impostor: Imp++; break;
                        case CountTypes.Jackal: Jackal++; break;
                        case CountTypes.Remotekiller: Remotekiller++; break;
                        case CountTypes.GrimReaper: GrimReaper++; break;
                        case CountTypes.MilkyWay: MilkyWay++; break;
                        case CountTypes.Fox:
                            if (pc.GetRoleClass() is Fox fox)
                            {
                                //Fox++;
                                FoxAndCrew++;
                            }
                            break;

                        case CountTypes.Jellyfish: jellyfish++; break;
                        case CountTypes.Yandere: if (Yandere.CanKill.TryGetValue(pc.PlayerId, out bool cankill) && cankill) canKillYandere++; break;
                        //case CountTypes.SnowWhites: snowWhites++; break;
                        //case CountTypes.Medusa: medusas++; break;

                        case CountTypes.CountSheriff: countSheriff++; break;
                        case CountTypes.FallenAngel: fallenAngels++; break;
                    }
                }
            }
            if (Jackal == 0 && (CustomRoles.Jackal.IsPresent() || CustomRoles.JackalMafia.IsPresent() || CustomRoles.JackalAlien.IsPresent() || CustomRoles.JackalWolf.IsPresent()))
                foreach (var player in PlayerCatch.AllAlivePlayerControls)
                {
                    if (player.Is(CustomRoles.Jackaldoll) && JackalDoll.BossAndSidekicks.ContainsKey(player.PlayerId))
                    {
                        Jackal++;
                        Crew--;
                        FoxAndCrew--;
                        break;
                    }
                }

            if (Imp == 0 && FoxAndCrew == 0 && Jackal == 0 && Remotekiller == 0 && MilkyWay == 0 && MadBetrayer == 0
                && jellyfish == 0 && canKillYandere == 0 && snowWhites == 0 && medusas == 0 && countSheriff == 0 && !ExitsDesPair) //全滅
            {
                reason = GameOverReason.ImpostorsByKill;
                CustomWinnerHolder.ResetAndSetWinner(CustomWinner.None);
            }

            // クルー勝利(CountSheriff)
            else if (PlayerCatch.AllAlivePlayersCount == 1 && PlayerCatch.AllAlivePlayerControls.First()?.Is(CustomRoles.CountSheriff) == true)
            {
                reason = GameOverReason.CrewmatesByVote;
                CustomWinnerHolder.ResetAndSetAndChWinner(CustomWinner.Crewmate, byte.MaxValue);
            }
            else if (Lovers.CheckPlayercountWin())
            {
                reason = GameOverReason.ImpostorsByKill;
            }
            else if (Imp == 1 && Crew == 0 && GrimReaper == 1 && MadBetrayer == 0)//死神勝利(1)
            {
                reason = GameOverReason.ImpostorsByKill;
                CustomWinnerHolder.ResetAndSetAndChWinner(CustomWinner.GrimReaper, byte.MaxValue);
                CustomWinnerHolder.WinnerRoles.Add(CustomRoles.GrimReaper);
                CustomWinnerHolder.NeutralWinnerIds.Add(PlayerCatch.AllPlayerControls
                    .FirstOrDefault(pc => pc.GetCustomRole() is CustomRoles.GrimReaper)?.PlayerId ?? byte.MaxValue);
            }
            else if (Jackal == 0 && Remotekiller == 0 && MilkyWay == 0 && FoxAndCrew <= Imp && MadBetrayer == 0
                && jellyfish == 0 && canKillYandere == 0 && snowWhites == 0 && medusas == 0 && countSheriff == 0 && fallenAngels == 0 && !ExitsDesPair) //インポスター勝利
            {
                reason = GameOverReason.ImpostorsByKill;
                CustomWinnerHolder.ResetAndSetAndChWinner(CustomWinner.Impostor, byte.MaxValue);
            }
            else if (Imp == 0 && Remotekiller == 0 && MilkyWay == 0 && FoxAndCrew <= Jackal && MadBetrayer == 0
                && jellyfish == 0 && canKillYandere == 0 && snowWhites == 0 && medusas == 0 && countSheriff == 0 && fallenAngels == 0 && !ExitsDesPair) //ジャッカル勝利
            {
                reason = GameOverReason.ImpostorsByKill;
                CustomWinnerHolder.ResetAndSetAndChWinner(CustomWinner.Jackal, byte.MaxValue);
                CustomWinnerHolder.WinnerRoles.Add(CustomRoles.Jackal);
                CustomWinnerHolder.WinnerRoles.Add(CustomRoles.JackalMafia);
                CustomWinnerHolder.WinnerRoles.Add(CustomRoles.JackalAlien);
                CustomWinnerHolder.WinnerRoles.Add(CustomRoles.Jackaldoll);
                CustomWinnerHolder.WinnerRoles.Add(CustomRoles.JackalWolf);
            }
            else if (Imp == 0 && Jackal == 0 && MilkyWay == 0 && FoxAndCrew <= Remotekiller && MadBetrayer == 0
                && jellyfish == 0 && canKillYandere == 0 && snowWhites == 0 && medusas == 0 && countSheriff == 0 && fallenAngels == 0 && !ExitsDesPair)
            {
                reason = GameOverReason.ImpostorsByKill;
                CustomWinnerHolder.ResetAndSetAndChWinner(CustomWinner.Remotekiller, byte.MaxValue);
                CustomWinnerHolder.WinnerRoles.Add(CustomRoles.Remotekiller);
                CustomWinnerHolder.NeutralWinnerIds.Add(PlayerCatch.AllPlayerControls
                    .FirstOrDefault(pc => pc.GetCustomRole() is CustomRoles.Remotekiller)?.PlayerId ?? byte.MaxValue);
            }
            else if (Jackal == 0 && Imp == 0 && GrimReaper == 1 && Remotekiller == 0 && MilkyWay == 0 && MadBetrayer == 0
                && jellyfish == 0 && canKillYandere == 0 && snowWhites == 0 && medusas == 0 && countSheriff == 0 && fallenAngels == 0 && !ExitsDesPair)//死神勝利(2)
            {
                reason = GameOverReason.ImpostorsByKill;
                CustomWinnerHolder.ResetAndSetAndChWinner(CustomWinner.GrimReaper, byte.MaxValue);
                CustomWinnerHolder.WinnerRoles.Add(CustomRoles.GrimReaper);
                CustomWinnerHolder.NeutralWinnerIds.Add(PlayerCatch.AllPlayerControls
                    .FirstOrDefault(pc => pc.GetCustomRole() is CustomRoles.GrimReaper)?.PlayerId ?? byte.MaxValue);
            }
            else if (Imp == 0 && Jackal == 0 && Remotekiller == 0 && FoxAndCrew <= MilkyWay && MadBetrayer == 0
                && jellyfish == 0 && canKillYandere == 0 && snowWhites == 0 && medusas == 0 && countSheriff == 0 && fallenAngels == 0 && !ExitsDesPair)
            {
                reason = GameOverReason.ImpostorsByKill;
                CustomWinnerHolder.ResetAndSetAndChWinner(CustomWinner.MilkyWay, byte.MaxValue);
                CustomWinnerHolder.WinnerRoles.Add(CustomRoles.Vega);
                CustomWinnerHolder.WinnerRoles.Add(CustomRoles.Altair);
            }
            else if (Jackal == 0 && Remotekiller == 0 && MilkyWay == 0 && Imp == 0 && MadBetrayer == 0
                && jellyfish == 0 && canKillYandere == 0 && snowWhites == 0 && medusas == 0 && fallenAngels == 0 && !ExitsDesPair) //クルー勝利
            {
                reason = GameOverReason.CrewmatesByVote;
                CustomWinnerHolder.ResetAndSetAndChWinner(CustomWinner.Crewmate, byte.MaxValue);
            }
            else if (Jackal == 0 && Remotekiller == 0 && MilkyWay == 0 && Imp == 0 && FoxAndCrew <= jellyfish && MadBetrayer == 0
                && canKillYandere == 0 && snowWhites == 0 && medusas == 0 && countSheriff == 0 && fallenAngels == 0 && !ExitsDesPair) // クラゲ
            {
                reason = GameOverReason.ImpostorsByKill;
                CustomWinnerHolder.ResetAndSetAndChWinner(CustomWinner.Jellyfish, byte.MaxValue);
                CustomWinnerHolder.WinnerRoles.Add(CustomRoles.Jellyfish);
                CustomWinnerHolder.NeutralWinnerIds.Add(PlayerCatch.AllPlayerControls
                    .Where(pc => pc.GetCustomRole() is CustomRoles.Jellyfish).FirstOrDefault()?.PlayerId ?? byte.MaxValue);
            }
            else if (Jackal == 0 && Remotekiller == 0 && MilkyWay == 0 && Imp == 0 && FoxAndCrew >= medusas && MadBetrayer == 0
                && jellyfish == 0 && canKillYandere == 0 && snowWhites == 0 && countSheriff == 0 && fallenAngels == 0 && !ExitsDesPair) // メデューサ
            {
                reason = GameOverReason.ImpostorsByKill;
                CustomWinnerHolder.ResetAndSetAndChWinner(CustomWinner.Medusa, byte.MaxValue);
                CustomWinnerHolder.WinnerRoles.Add(CustomRoles.Medusa);
                CustomWinnerHolder.NeutralWinnerIds.Add(PlayerCatch.AllPlayerControls
                    .Where(pc => pc.GetCustomRole() is CustomRoles.Medusa).FirstOrDefault()?.PlayerId ?? byte.MaxValue);
            }
            else if (Jackal == 0 && Remotekiller == 0 && MilkyWay == 0 && Imp == 0 && FoxAndCrew == 1 && ExitsDesPair && MadBetrayer == 0
                && jellyfish == 0 && canKillYandere == 0 && snowWhites == 0 && fallenAngels == 0 && countSheriff == 0) // デスペアー
            {
                reason = GameOverReason.ImpostorsByKill;
                CustomWinnerHolder.ResetAndSetAndChWinner(CustomWinner.DesPair, byte.MaxValue);
                CustomWinnerHolder.WinnerRoles.Add(CustomRoles.DesPair);
                CustomWinnerHolder.NeutralWinnerIds.Add(PlayerCatch.AllPlayerControls
                    .Where(pc => pc.GetCustomRole() is CustomRoles.DesPair).FirstOrDefault()?.PlayerId ?? byte.MaxValue);
            }
            // 堕天使は入れない?

            else return false; //勝利条件未達成

            return true;
        }
    }
}