// 用途：跟踪检查弹匣、盲射和自定义取消键，仅修正开镜记录，不改变运动或游戏输入。
using System;

namespace TarkovCrosshair
{
    /// <summary>四个整数保存全部取消键状态，不为每帧创建集合。</summary>
    public struct CancelAdsInput
    {
        private ulong low, middle, high, last;

        /// <summary>按 Windows 虚拟键码记录一个按住的取消键。</summary>
        public void SetDown(int key)
        {
            if (key < 1 || key > 254) return;
            ulong bit = 1UL << (key & 63);
            switch (key >> 6)
            {
                case 0: low |= bit; break;
                case 1: middle |= bit; break;
                case 2: high |= bit; break;
                case 3: last |= bit; break;
            }
        }

        /// <summary>任一个新取消键都能触发，其他键仍按住也不影响。</summary>
        public bool HasNewPress(CancelAdsInput previous)
        {
            return ((low & ~previous.low) | (middle & ~previous.middle) |
                (high & ~previous.high) | (last & ~previous.last)) != 0;
        }
    }

    /// <summary>额外真实输入独立保存，预览替换运动输入不会制造新的物品操作。</summary>
    public struct AdsActionInput
    {
        public CancelAdsInput CancelKeys;
        public bool MagazineCheck, BlindFire, DrawKnife, DrawGrenade;
        public byte WeaponSlots, ThrowButtons;
    }

    internal sealed partial class AdsActionTracker
    {
        private AdsActionInput previous;
        private double magazineRemaining;
        public bool CancelPressed { get; private set; }
        public bool BlockAds { get; private set; }

        /// <summary>读取额外输入，投掷始终使用真实鼠标左右键，拿雷键跟随新版配置。</summary>
        public static AdsActionInput Read(KeyBindings keys, Func<int, bool> read)
        {
            AdsActionInput input = new AdsActionInput();
            if (keys.CancelAdsKeys != null)
                foreach (int key in keys.CancelAdsKeys) if (read(key)) input.CancelKeys.SetDown(key);
            input.MagazineCheck = keys.MagazineCheckBlockSeconds > 0 &&
                KeyChord.IsDown(keys.MagazineCheckKey, keys.MagazineCheckModifiers, read);
            input.BlindFire = keys.BlindFireAdsOn && read(164) && (read(87) || read(83));
            if (keys.WeaponAdsOn)
            {
                if (read(49)) input.WeaponSlots |= 1;
                if (read(50)) input.WeaponSlots |= 2;
                if (read(51)) input.WeaponSlots |= 4;
                input.DrawKnife = read(85);
                input.DrawGrenade = read(71);
                if (read(1)) input.ThrowButtons |= 1;
                if (read(2)) input.ThrowButtons |= 2;
            }
            return input;
        }

        /// <summary>重置时清除物品和倒数，不携带上一局或上次模式的开镜限制。</summary>
        public void Reset()
        {
            previous = new AdsActionInput();
            magazineRemaining = weaponRemaining = 0;
            held = HeldWeapon.Gun;
            throwing = false;
            CancelPressed = BlockAds = false;
        }

        /// <summary>先按真实经过时间倒数，再处理新操作；失焦和预览边界只同步按键历史。</summary>
        public void Update(AdsActionInput input, GlobalSettings settings, bool skipPresses, bool preview, double elapsed)
        {
            magazineRemaining = Tick(magazineRemaining, elapsed);
            weaponRemaining = Tick(weaponRemaining, elapsed);
            CancelPressed = false;
            if (settings.AdsMode != "toggle") { Reset(); previous = input; return; }
            KeyBindings keys = settings.Keys;
            if (keys.MagazineCheckBlockSeconds <= 0) magazineRemaining = 0;
            if (!keys.WeaponAdsOn) { held = HeldWeapon.Gun; weaponRemaining = 0; throwing = false; }
            if (!skipPresses)
            {
                CancelPressed = input.CancelKeys.HasNewPress(previous.CancelKeys);
                if (input.MagazineCheck && !previous.MagazineCheck && keys.MagazineCheckBlockSeconds > 0)
                    magazineRemaining = keys.MagazineCheckBlockSeconds;
                if (keys.WeaponAdsOn) UpdateWeapon(input);
            }
            BlockAds = !preview && (magazineRemaining > 0 || held != HeldWeapon.Gun || weaponRemaining > 0 ||
                (keys.BlindFireAdsOn && input.BlindFire));
            previous = input;
        }

        /// <summary>倒数不使用运动计算的帧时间上限，也不受预览速度影响。</summary>
        private static double Tick(double remaining, double elapsed)
        {
            if (!double.IsNaN(elapsed) && elapsed > 0) remaining = Math.Max(0, remaining - elapsed);
            return remaining < 1e-9 ? 0 : remaining;
        }
    }
}
