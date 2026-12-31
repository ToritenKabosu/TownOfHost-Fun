namespace TownOfHost.Roles.Core.Interfaces;

public interface IUseJudge
{
    /// <summary>
    /// ジャッジの役職能力が使用されたときに呼ばれる処理。<br/>
    /// キャンセルする場合、 falseを返せばよい。
    /// </summary>
    /// <param name="voter">ジャッジ本人</param>
    /// <param name="votefor">能力発動先</param>
    /// <param name="ExilePlayerid">最終的に追放する対象</param>
    public bool CallJudgeVote(PlayerControl voter, PlayerControl votefor, ref byte ExilePlayerid) => false;
}
