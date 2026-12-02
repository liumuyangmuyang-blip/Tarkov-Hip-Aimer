// 用途：维护默认切枪、持刀和投雷操作，切回枪械时统一等待 1.5 秒。
namespace TarkovCrosshair
{
    internal sealed partial class AdsActionTracker
    {
        // 只根据玩家按键推测物品，显式切回枪械时重新对齐。
        private enum HeldWeapon { Gun, Knife, Grenade }
        private HeldWeapon held;
        private bool throwing;
        private double weaponRemaining;

        /// <summary>新的切换优先覆盖旧物品，投掷由拿雷后的新鼠标按压开始。</summary>
        private void UpdateWeapon(AdsActionInput input)
        {
            if (input.DrawGrenade && !previous.DrawGrenade) Select(HeldWeapon.Grenade);
            else if (input.DrawKnife && !previous.DrawKnife) Select(HeldWeapon.Knife);
            else if ((input.WeaponSlots & ~previous.WeaponSlots) != 0) Select(HeldWeapon.Gun);
            if (held != HeldWeapon.Grenade) return;
            if ((input.ThrowButtons & ~previous.ThrowButtons) != 0) throwing = true;
            if (throwing && input.ThrowButtons == 0) Select(HeldWeapon.Gun);
        }

        /// <summary>长按不重复计时，新的切枪或投掷完成从此刻重新等待。</summary>
        private void Select(HeldWeapon weapon)
        {
            held = weapon;
            throwing = false;
            weaponRemaining = weapon == HeldWeapon.Gun ? 1.5 : 0;
        }
    }
}
