// 参考: TownOfHost_ForE様
using TownOfHost.Roles.Core;

namespace TownOfHost
{
    public interface IPet
    {
        /// <summary>
        /// ペットボタンを押したときに呼び出されるメソッド。<br/>
        /// ペット行為をキャンセルしたい場合は<seealso cref="CancelPet(PlayerControl)"/>を使用する。
        /// </summary>
        /// <param name="player">ペットをなでたプレイヤー</param>
        public void OnPetButton(PlayerControl player) { }

        /// <summary>
        /// ペット行為をキャンセルするか。<br/>
        /// <seealso cref="OnPetButton(PlayerControl)"/>の方が速く呼ばれる。
        /// </summary>
        /// <param name="player">ペットを撫でたプレイヤー</param>
        /// <returns>キャンセルするならtrue</returns>
        public bool CancelPet(PlayerControl player) => false;
        /// <summary>
        /// ペットボタンのテキストを変更する。
        /// </summary>
        /// <returns>変更後のテキスト</returns>
        public bool GetPetButtonText(out string text)
        {
            text = default;
            return false;
        }

        /// <summary>
        /// ペットボタンのスプライトを変更する。
        /// </summary>
        /// <param name="text">ファイル名</param>
        /// <returns>変更するならtrue</returns>
        public bool OverridePetButton(out string text)
        {
            text = default;
            return false;
        }

        /// <summary>
        /// ペットを使用する役職かどうか判定します。
        /// </summary>
        /// <param name="role">判定する役職</param>
        /// <returns>ペットを使う役職ならtrue</returns>
        public static bool IsUsePetRole(PlayerControl player) => player.GetRoleClass() is IPet;
    }
}
