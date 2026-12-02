// 用途：在新版按键页编辑取消键、检查弹匣保护，以及默认武器和盲射同步开关。
using System;
using System.Collections.Generic;
using System.Windows.Forms;

#if !UI_PURE_CHECK
namespace TarkovCrosshair
{
    internal sealed partial class SettingsForm
    {
        /// <summary>沿用新版表格和保存流程，不启动新的输入监听或修改游戏键位。</summary>
        private void AddAdsActionRows(TableLayoutPanel grid)
        {
            Label cancelSummary = Lbl("");
            refreshers.Add(delegate
            {
                List<string> names = new List<string>();
                if (G.Keys.CancelAdsKeys != null)
                    foreach (int key in G.Keys.CancelAdsKeys) names.Add(KeyBindings.KeyName(key));
                cancelSummary.Text = names.Count == 0 ? "未设置" : string.Join("、", names.ToArray());
            });
            Row(grid, "取消开镜键", Btn("配置取消键…", delegate
            {
                using (CancelAdsKeysForm dialog = new CancelAdsKeysForm(G.Keys))
                {
                    if (dialog.ShowDialog(this) != DialogResult.OK) return;
                    G.Keys.CancelAdsKeys = dialog.SelectedKeys;
                    app.Changed(); RefreshValues();
                }
            }), cancelSummary);
            Label magazineSummary = Lbl("");
            refreshers.Add(delegate { magazineSummary.Text = MagazineCheckForm.Describe(G.Keys); });
            Row(grid, "检查弹匣", Btn("配置检查保护…", delegate
            {
                using (MagazineCheckForm dialog = new MagazineCheckForm(G.Keys))
                {
                    if (dialog.ShowDialog(this) != DialogResult.OK) return;
                    G.Keys.MagazineCheckKey = dialog.SelectedKey;
                    G.Keys.MagazineCheckModifiers = dialog.SelectedModifiers;
                    G.Keys.MagazineCheckBlockSeconds = dialog.SelectedSeconds;
                    app.Changed(); RefreshValues();
                }
            }), magazineSummary);
            Row(grid, Blank(), Blank(), Check("切枪、拔刀和投雷同步开镜", delegate { return G.Keys.WeaponAdsOn; },
                delegate(bool value) { G.Keys.WeaponAdsOn = value; }));
            Row(grid, Blank(), Blank(), Check("左 Alt+W/S 盲射取消开镜", delegate { return G.Keys.BlindFireAdsOn; },
                delegate(bool value) { G.Keys.BlindFireAdsOn = value; }));
        }
    }
}
#endif
