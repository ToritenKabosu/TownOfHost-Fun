using TownOfHost.Roles.Core;

namespace TownOfHost
{
    /// <summary>
    /// シュレディンガーの猫/バケネコをキルしても、陣営変更を無視する役職に付けるインターフェース。
    /// </summary>
    public interface ICancelSchrodingerCat
    {
        /// <summary>
        /// 陣営変更を無視するかどうか。<br/>
        /// シュレディンガーの猫/バケネコの<seealso cref="RoleBase.OnCheckMurderAsTarget(Roles.Core.MurderInfo)"/>で呼び出される。<br/>
        /// cancelKillがtrueの場合、キルも行わない。
        /// </summary>
        /// <param name="cancelKill">キルもキャンセルするか</param>
        /// <returns>無視する場合true</returns>
        public bool CancelTeamChange(ref bool cancelKill)
        {
            cancelKill = false;
            return false;
        }
    }
}
