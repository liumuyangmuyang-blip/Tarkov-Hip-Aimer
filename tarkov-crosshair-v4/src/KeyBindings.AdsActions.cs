// 用途：保存取消开镜、检查弹匣和武器切换保护设置，兼容 fork 的旧配置。
using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace TarkovCrosshair
{
    public sealed partial class KeyBindings
    {
        // 取消键沿用新版的取消开镜总开关，列表支持额外按键或清空。
        [DataMember(Name = "CancelAdsKeys")] public int[] CancelAdsKeys;
        [DataMember(Name = "MagazineCheckKey")] public int MagazineCheckKey;
        [DataMember(Name = "MagazineCheckModifiers")] public int MagazineCheckModifiers;
        [DataMember(Name = "MagazineCheckBlockSeconds")] public double MagazineCheckBlockSeconds;
        // 独立开关便于使用不同游戏键位的玩家关闭默认武器和盲射处理。
        [DataMember(Name = "WeaponAdsOn")] public bool WeaponAdsOn;
        [DataMember(Name = "BlindFireAdsOn")] public bool BlindFireAdsOn;

        /// <summary>新安装、恢复默认和旧文件缺少字段时均采用已经确认的默认操作。</summary>
        private void ResetAdsActions()
        {
            CancelAdsKeys = new int[] { 9, 27 };
            MagazineCheckKey = 82;
            MagazineCheckModifiers = KeyChord.Control;
            MagazineCheckBlockSeconds = 3;
            WeaponAdsOn = BlindFireAdsOn = true;
        }

        /// <summary>校验只在配置加载或编辑时执行，实时输入不做数组分配。</summary>
        private void ValidateAdsActions()
        {
            CancelAdsKeys = CopyCancelKeys(CancelAdsKeys);
            if (MagazineCheckKey < 1 || MagazineCheckKey > 254 || KeyChord.IsModifier(MagazineCheckKey))
                MagazineCheckKey = 82;
            if (MagazineCheckModifiers < 0 || MagazineCheckModifiers > 7) MagazineCheckModifiers = KeyChord.Control;
            MagazineCheckBlockSeconds = Clamp.D(MagazineCheckBlockSeconds, 0, 30, 3);
        }

        /// <summary>每次复制单独保存数组；显式空数组表示关闭所有取消键。</summary>
        private static int[] CopyCancelKeys(int[] keys)
        {
            if (keys == null) return new int[] { 9, 27 };
            List<int> result = new List<int>();
            foreach (int key in keys)
                if (key >= 1 && key <= 254 && !result.Contains(key)) result.Add(key);
            return result.ToArray();
        }
    }

    /// <summary>保留 fork 原有的修饰键编码，避免旧配置中的 Alt 和 Shift 互换。</summary>
    public static class KeyChord
    {
        public const int Control = 1, Alt = 2, Shift = 4;

        /// <summary>修饰键不能单独充当检查弹匣主键。</summary>
        public static bool IsModifier(int key) { return KeyBindings.IsModifierVk(key); }

        /// <summary>检查弹匣完整匹配修饰键，普通 R 或其他游戏组合不会触发。</summary>
        public static bool IsDown(int key, int modifiers, Func<int, bool> read)
        {
            if (!read(key)) return false;
            int actual = (read(17) ? Control : 0) | (read(18) ? Alt : 0) | (read(16) ? Shift : 0);
            return actual == modifiers;
        }
    }
}
