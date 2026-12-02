// 用途：验证移植到 v5.3 后的取消总开关、拿雷改键和新增保护开关。
using System;

public static class UpstreamAdsCompatibilityTests
{
    private static int checks;

    /// <summary>检查新版已有的开关继续生效，不被 fork 的新增规则绕过。</summary>
    public static int Run()
    {
        checks = 0;
        AdsActionHarness h = new AdsActionHarness();
        h.Config.Keys.CancelAdsKeys = new int[] { 84 };
        h.Press(2); h.Press(9);
        Visible(h, false, "自定义取消键后，旧 Tab 不再取消开镜");
        h.Press(84);
        Visible(h, true, "自定义 T 取消开镜");
        h.Config.AdsCancelTabEsc = false;
        h.Press(2); h.Press(84);
        Visible(h, false, "原有取消总开关关闭时，自定义取消键也停用");

        h = new AdsActionHarness();
        h.Config.Keys.WeaponAdsOn = false;
        h.Press(2); h.Press(50); h.Press(85); h.Press(71);
        Visible(h, false, "关闭武器同步后数字键、拔刀和拿雷不改变开镜记录");
        h = new AdsActionHarness();
        h.Config.Keys.BlindFireAdsOn = false;
        h.Press(2); h.Step(0, 164, 87);
        Visible(h, false, "关闭盲射同步时保留原开镜记录");

        h = new AdsActionHarness();
        h.Config.GrenadeKey = 84;
        h.Press(2); h.Press(71);
        Visible(h, false, "拿雷改键后旧 G 不触发持雷处理");
        h.Press(84);
        Visible(h, true, "拿雷同步跟随新版自定义拿雷键");
        h.Step(0, 2); h.Step(0); h.Step(1.5, 2);
        Visible(h, false, "自定义拿雷键下的投掷结束后恢复开镜");

        h = new AdsActionHarness();
        h.Config.GrenadeHideOn = true;
        h.Step(0, 71);
        Visible(h, false, "作者已有的丢雷隐藏开关仍优先控制显隐");
        return checks;
    }

    /// <summary>只验收玩家看到的瞄准点，不直接访问内部倒数或物品记录。</summary>
    private static void Visible(AdsActionHarness h, bool expected, string message)
    {
        checks++;
        if (h.Engine.Alpha != (expected ? 1 : 0)) throw new Exception(message);
    }
}
