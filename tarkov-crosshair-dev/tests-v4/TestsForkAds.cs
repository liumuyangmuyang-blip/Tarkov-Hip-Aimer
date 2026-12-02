// 用途：让新版上游 CI 直接运行 fork 开镜同步的行为和配置回归。
using System;

namespace TarkovCrosshair.Tests
{
    public static partial class Program
    {
        /// <summary>每组失败独立报告，保留上游后续测试的执行机会。</summary>
        static void ForkAdsTests()
        {
            RunForkAds("检查弹匣和盲射", AdsActionTests.Run);
            RunForkAds("切枪持刀和投雷", WeaponAdsTests.Run);
            RunForkAds("屏息按键顺序", SprintOrderTests.Run);
            RunForkAds("自定义取消键配置", SettingsCancellationTests.Run);
            RunForkAds("检查弹匣配置", MagazineCheckSettingsTests.Run);
            RunForkAds("新版开关和改键兼容", UpstreamAdsCompatibilityTests.Run);
        }

        /// <summary>将一组具体行为检查的结果计入上游统一报告。</summary>
        static void RunForkAds(string name, Func<int> run)
        {
            try
            {
                int count = run();
                Check("FORK-ADS " + name, count > 0, count + " 项检查通过");
            }
            catch (Exception error) { Check("FORK-ADS " + name, false, error.Message); }
        }
    }
}
