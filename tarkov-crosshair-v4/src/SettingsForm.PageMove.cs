using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

// 移动 page + optional curve editor (PAGE-B). Part of the settings window: partial class SettingsForm (shell, shared helpers, 高级设置 switch: SettingsForm.cs).
// Page rule: use the shell helpers (Grid / Line / Stack / Row / AdvRow / AdvOnly / Lbl / Note / Unit / Num / Choice / Check /
// Btn / Group / Fold / FixUp / F / S / P / Tip / EnableWhen) and read `Advanced`; never change another page's file.

#if !UI_PURE_CHECK
namespace TarkovCrosshair
{
    internal sealed partial class SettingsForm
    {
        /// <summary>移动: W/S/A/D offsets; the curve editor sits under 「可选：移动曲线（高级）」 with 推荐 marked.</summary>
        private Control BuildMovement()
        {
            // v4.1 百分比偏移: [arrow] + positive % per axis (storage stays px; OffsetUnits / ViewScale do the conversion)
            TableLayoutPanel g = HeldGrid(3);
            Cells(g, Blank(), Lbl("左右"), Lbl("上下"));
            string[] names = { "W 前", "S 后", "A 左", "D 右" };
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                OffsetField fx = Offset(OffsetAxis.X, OffsetKind.Toggle, 500 + Profile.StandLimitPx, delegate { return Cur.Dirs[idx].OffX; }, delegate(double v) { Cur.Dirs[idx].OffX = v; Profile.RecomputeDiagonals(Cur); });
                fx.Origin = delegate { return OffsetUnits.StandOriginX(Cur, false); }; // v5.1.1 (X5): FOV side of the final X
                Row(g, names[i],
                    fx.Line,
                    Offset(OffsetAxis.Y, OffsetKind.Toggle, 500 + Profile.StandLimitPx, delegate { return Cur.Dirs[idx].OffY; }, delegate(double v) { Cur.Dirs[idx].OffY = v; Profile.RecomputeDiagonals(Cur); }).Line);
            }
            TableLayoutPanel dirBox = HeldGrid(1);
            Wide(dirBox, g);
            Wide(dirBox, Note("按住这个方向走路时，准星往箭头方向移多少。A / D 调左右，W / S 调上下，另一格一般不用动。", 480));
            Wide(dirBox, Note("单位是百分比：屏幕中心到上边缘 = 100%，换分辨率不用重调。点箭头换方向。", 480));
            Wide(dirBox, Note("斜向（WA / WD / SA / SD）自动算好；侧身时再加上侧身的偏移。", 480));
            // X21 (Leo 30 Nov 2026): the one speed switch of the normal view: 移动曲线 启用 of both axes (on = the curves,
            // off = the built-in v5.2 curve). Separate A/D / W/S switches and everything else: 高级设置 only.
            CheckBox accel = Check(MoveAccelLabel, delegate { return Cur.CurveAD.MoveOn && Cur.CurveWS.MoveOn; }, delegate(bool v)
            {
                Cur.CurveAD.MoveOn = v; Cur.CurveWS.MoveOn = v;
                BeginInvoke((Action)RefreshValues);
            });
            Tip(accel, "勾上 = 用移动曲线（默认，Leo 的方案）；不勾 = 内置的 v5.2 移动快慢。曲线的数值在「高级设置」里调。");
            Wide(dirBox, accel);
            // X25 (Leo 30 Nov 2026) 「短按和换向」: one switch for A/D and W/S, in the normal view. Off = plain movement; the 短按 / 换向
            // numbers and the 「短按和来回快按」「长按后换向」 groups below then do nothing (greyed).
            CheckBox tapRev = Check(TapRevLabel, delegate { return Cur.TapRevOn; }, delegate(bool v)
            {
                if (v == Cur.TapRevOn) return;
                Cur.TapRevOn = v;
                BeginInvoke((Action)RefreshValues);
            });
            Tip(tapRev, TapRevTip);
            Wide(dirBox, tapRev);
            Section gDir = Group("移动时准星偏移", dirBox);
            Section gStand = Group("站立静止偏移（可选）", BuildStandBox());

            // 高级设置 off: say where the curve is instead of showing it.
            Label hint = Note("移动快慢（可选）在顶部「高级设置」里；默认就是推荐方案。", 480);
            refreshers.Add(delegate { hint.Visible = !Advanced; });

            // 移动速率曲线 (optional)
            Label state = TagLabel("", Theme.ColAccent);
            state.Font = Font; // v5.0.2 (UI-C L5): Chinese words in the UI font, not the mono number font
            Action stateOn = delegate
            {
                bool rec = SameMoveCurve(Cur.CurveAD, BuiltInCurve(0)) && SameMoveCurve(Cur.CurveWS, BuiltInCurve(1)); // X21: = 最新推荐
                state.Text = rec ? "● 当前为推荐" : "○ 已自定义";
                state.ForeColor = rec ? Theme.ColAccent : Theme.ColMuted;
            };
            refreshers.Add(stateOn);
            // v5.0.2 (UI-C H1, Leo): 推荐 = the curve of the built-in 「Leo默认」 (Profile.RecommendedCurveMs / RecommendedSpeeds)
            // X21 (Leo 30 Nov 2026): 推荐 = the move curves of 最新推荐 (Profile.CreateLeoDefault), 启用 included
            Button recommend = AccentBtn("恢复推荐", delegate
            {
                for (int a = 0; a < 2; a++)
                {
                    MoveCurve c = a == 0 ? Cur.CurveAD : Cur.CurveWS, b = BuiltInCurve(a);
                    c.MoveOn = b.MoveOn; c.DurationMs = b.DurationMs; c.Speeds = (double[])b.Speeds.Clone();
                    if (!c.ReturnOwn) c.ResetReturnCurve();
                }
                RefreshValues();
                app.Changed();
            });
            Tip(recommend, "Leo 的方案（和「最新推荐」一样）：左右 A/D " + BuiltInCurve(0).DurationMs + " ms，前后 W/S " + BuiltInCurve(1).DurationMs + " ms");
            TableLayoutPanel curves = HeldGrid(2);
            Control blockAD = CurveBlock("左右 A/D", delegate { return Cur.CurveAD; }, stateOn);
            Control blockWS = CurveBlock("前后 W/S", delegate { return Cur.CurveWS; }, stateOn);
            curves.Controls.Add(blockAD, 0, 0);
            curves.Controls.Add(blockWS, 1, 0);
            // Two curves side by side when the page is wide enough, else one under the other (no sideways scrolling).
            Action placeCurves = delegate
            {
                if (pageHost == null) return;
                int need = blockAD.PreferredSize.Width + blockAD.Margin.Horizontal + blockWS.PreferredSize.Width + blockWS.Margin.Horizontal
                    + S(22 + 10 + 40 + 14 + 30) + SystemInformation.VerticalScrollBarWidth; // page + section + fold indent + slack
                bool side = pageHost.ClientSize.Width >= need;
                TableLayoutPanelCellPosition want = side ? new TableLayoutPanelCellPosition(1, 0) : new TableLayoutPanelCellPosition(0, 1);
                TableLayoutPanelCellPosition now = curves.GetPositionFromControl(blockWS);
                if (now.Column != want.Column || now.Row != want.Row)
                {
                    curves.SetCellPosition(blockWS, want);
                    PostRefit(); // the card got wider / narrower: every card of the page follows (one right edge)
                }
            };
            if (pageHost != null) pageHost.Resize += delegate { placeCurves(); };
            placeCurves();
            Button copy = Btn("把左右的总时长复制到前后", delegate
            {
                if (!Ask("把前后 W/S 的总时长改成和左右 A/D 一样？")) return;
                Cur.CurveWS = Cur.CurveAD.Clone();
                RefreshValues();
                app.Changed();
            });
            TableLayoutPanel curveBox = HeldGrid(1);
            Wide(curveBox, Line(recommend, state));
            Wide(curveBox, curves);
            Wide(curveBox, copy);
            Wide(curveBox, Note("推荐＝Leo 的方案，一般不用改。准星先慢后快地移过去，总时长到了刚好到位。按下、松开、换方向都用这条曲线；短按只移一点就回来，A 换 D 时从当前位置先减速再反向加速。", 560));
            Wide(curveBox, Note(EnableNote, 560));
            Wide(curveBox, Note("可以拖曲线上的 5 个点，或直接改下面 5 个格子（0 / 25 / 50 / 75 / 100 % 时的速度）。实线 = 速度，虚线 = 位置（已经移了多少）。", 560));
            Section gCurve = Group("移动曲线", curveBox);
            Section gReturn = Group("回正曲线", BuildReturnBox()); // v5.3 (X19)
            Section gTap = Group("短按和换向", BuildTapBox());
            Section gAlt = Group("短按和来回快按", BuildAltBox()); // v5.3 (X19)
            Section gRev = Group("长按后换向", BuildRevHoldBox()); // v5.3 (X19)
            EnableWhen(delegate { return Cur.TapRevOn; }, gTap, gAlt, gRev); // X25: greyed while 「短按和换向」 is off
            Section gSlots = Group("默认方案", BuildSlotRow()); // v5.3 (X19): 「v5.2 推荐」「最新推荐」「我的默认」
            // X21 (Leo 30 Nov 2026): normal view = the W/S/A/D offsets + 「移动加速曲线」; 默认方案 / 站立点 / 快慢: 高级设置 only
            TableLayoutPanel root = HeldStack(AdvOnly(gSlots), AdvOnly(gStand), gDir, hint, AdvOnly(Fold("可选：移动快慢（推荐＝Leo 的方案）", HeldStack(gCurve, gReturn, gTap, gAlt, gRev))));
            ReleaseHeldOnShow(root); // v5.1.1 (P3): held through the first fill, one layout pass on the first show
            return root;
        }

        // ---------------- v5.1 R4 (Leo round 2): 短按 / 换向 tunables ----------------

        /// <summary>X25: the 「短按和换向」 switch of the 移动 page normal view and its one-line tooltip.</summary>
        public const string TapRevLabel = "短按和换向";
        public const string TapRevTip = "勾上（默认）= 短按：轻点一下准星只动一点就回来；换向：A 换 D、W 换 S 时先回中间再出去。不勾 = 普通移动：轻点也走满，换向直接走到另一边。";

        private Control BuildTapBox()
        {
            // X13 (Leo 21 Nov 2026): two columns, 左右（A/D）and 前后（W/S）; W/S defaults are a bit faster.
            TableLayoutPanel t = HeldGrid(4);
            Row(t, Lbl(""), Unit("左右（A/D）"), Unit("前后（W/S）"), Unit(""));
            Row(t, Line(Lbl("短按阈值"), HelpMark.For("tap", Font, delegate { return G; })),
                Line(Num(GlobalSettings.TapThresholdMsMin, GlobalSettings.TapThresholdMsMax, 10, 0, delegate { return G.TapThresholdMs; }, delegate(double v) { G.TapThresholdMs = v; }), Unit("ms")),
                Line(Num(GlobalSettings.TapThresholdMsMin, GlobalSettings.TapThresholdMsMax, 10, 0, delegate { return G.WsTapThresholdMs; }, delegate(double v) { G.WsTapThresholdMs = v; }), Unit("ms")),
                Hint("按住比这短算短按（默认 A/D 200、W/S 160）", 260));
            Row(t, Line(Lbl("换向最短时间"), HelpMark.For("taps", Font, delegate { return G; })),
                Line(Num(GlobalSettings.ReverseMinMsMin, GlobalSettings.ReverseMinMsMax, 10, 0, delegate { return G.ReverseMinMs; }, delegate(double v) { G.ReverseMinMs = v; }), Unit("ms")),
                Line(Num(GlobalSettings.ReverseMinMsMin, GlobalSettings.ReverseMinMsMax, 10, 0, delegate { return G.WsReverseMinMs; }, delegate(double v) { G.WsReverseMinMs = v; }), Unit("ms")),
                Hint("A 换 D、W 换 S：先回去再出去，最少这么久（默认 A/D 250、W/S 180）", 260));
            Row(t, Lbl("回程时间"),
                Line(Num(GlobalSettings.ReturnTimePctMin, GlobalSettings.ReturnTimePctMax, 5, 0, delegate { return G.ReturnTimePct; }, delegate(double v) { G.ReturnTimePct = v; }), Unit("%")),
                Line(Num(GlobalSettings.ReturnTimePctMin, GlobalSettings.ReturnTimePctMax, 5, 0, delegate { return G.WsReturnTimePct; }, delegate(double v) { G.WsReturnTimePct = v; }), Unit("%")),
                Hint("回去用出去时间的多少（默认 A/D 100、W/S 80）", 260));
            Row(t, Lbl("换向停顿"),
                Line(Num(GlobalSettings.ReversePauseMsMin, GlobalSettings.ReversePauseMsMax, 10, 0, delegate { return G.ReversePauseMs; }, delegate(double v) { G.ReversePauseMs = v; }), Unit("ms")),
                Line(Num(GlobalSettings.ReversePauseMsMin, GlobalSettings.ReversePauseMsMax, 10, 0, delegate { return G.WsReversePauseMs; }, delegate(double v) { G.WsReversePauseMs = v; }), Unit("ms")),
                Hint("换向时在中间停多久（默认 0）", 260));
            Button def = Btn("恢复默认", delegate
            {
                GlobalSettings d = new GlobalSettings();
                G.TapThresholdMs = d.TapThresholdMs; G.ReverseMinMs = d.ReverseMinMs; G.ReturnTimePct = d.ReturnTimePct; G.ReversePauseMs = d.ReversePauseMs;
                G.WsTapThresholdMs = d.WsTapThresholdMs; G.WsReverseMinMs = d.WsReverseMinMs; G.WsReturnTimePct = d.WsReturnTimePct; G.WsReversePauseMs = d.WsReversePauseMs;
                RefreshValues();
                app.Changed();
            });
            TableLayoutPanel box = HeldGrid(1);
            Wide(box, t);
            Wide(box, def);
            Wide(box, Note("改完马上生效，可以直接试：开着首页的面板（或进游戏），轻点一下 A 或 W，准星只动一点就回来；按住 A 再换 D（或 W 换 S），看换向快不快。W/S 默认比 A/D 快一点。", 480));
            return box;
        }

        // ---------------- v5.1 站立静止偏移 (decision 5) ----------------

        /// <summary>The standing point as the new zero. Changing it from 0 asks first (StandConfirmText), then converts every
        /// direction (Profile.SetStandPoint) so they stay where they are on the screen.</summary>
        public const string StandConfirmText = "这会把零点从屏幕中心改到站立点：站着不动时准星停在这里，开关准星连按两下也回到这里。其他方向的数值会自动换算，在屏幕上的位置不变。继续吗？";

        private Control BuildStandBox()
        {
            TableLayoutPanel t = HeldGrid(3);
            Cells(t, Blank(), Lbl("左右"), Lbl("上下"));
            Row(t, Line(Lbl("站立点"), HelpMark.For("stand", Font, delegate { return G; })),
                Offset(OffsetAxis.X, OffsetKind.Toggle, Profile.StandLimitPx, delegate { return Cur.StandOffsetX; }, delegate(double v) { SetStand(v, Cur.StandOffsetY); }).Line,
                Offset(OffsetAxis.Y, OffsetKind.Toggle, Profile.StandLimitPx, delegate { return Cur.StandOffsetY; }, delegate(double v) { SetStand(Cur.StandOffsetX, v); }).Line);
            Button zero = Btn("改回屏幕中心", delegate
            {
                if (!Cur.StandAsZero) return;
                Cur.SetStandPoint(0, 0);
                RefreshValues();
                app.Changed();
            });
            TableLayoutPanel box = HeldGrid(1);
            Wide(box, t);
            Wide(box, zero);
            Wide(box, Note("0 = 站着不动时准星在屏幕中心（" + OffsetUnits.StandBuiltInText() + "）。填了以后，站立点就是新的零点，上面各方向的数值从站立点算起，会自动换算，屏幕上的位置不变。侧身照旧从屏幕中心算起；后坐力从准星当前的位置往上抬（站着就是从站立点往上）。", 480));
            return box;
        }

        private void SetStand(double x, double y)
        {
            if (!Cur.StandAsZero && (x != 0 || y != 0) && !Ask(StandConfirmText))
            {
                BeginInvoke((Action)RefreshValues); // 取消: the box goes back to 0
                return;
            }
            Cur.SetStandPoint(x, y);
            app.Changed();
            BeginInvoke((Action)RefreshValues); // W/S/A/D were converted
        }

        /// <summary>One 移动速率曲线 block: the axis, its 总时长 and (v5.3, X19, Leo 30 Nov 2026) the 5 speeds, editable by dragging
        /// the points or in 5 number boxes, with the position line as a live preview.</summary>
        private Control CurveBlock(string title, Func<MoveCurve> get, Action changed)
        {
            TableLayoutPanel b = HeldGrid(1);
            b.Margin = P(0, 0, 16, 0);
            CheckBox on = Check("启用", delegate { return get().MoveOn; }, delegate(bool v)
            {
                MoveCurve c = get();
                if (v == c.MoveOn) return;
                c.MoveOn = v;
                changed();
                BeginInvoke((Action)RefreshValues);
            });
            Tip(on, "不勾 = 用内置的移动曲线（v5.2：" + Profile.RecommendedCurveMs + " ms，0 / 15 / 45 / 75 / 100），下面的数值先不用");
            NumericUpDown ms = Num(MoveCurve.UiMinMs, MotionCurve.MaxDurationMs, 10, 0, delegate { return get().DurationMs; }, delegate(double v) { get().DurationMs = v; changed(); });
            Wide(b, Line(Lbl(title), on, Lbl("总时长"), ms, Unit("ms")));
            CurveEditor ed = new CurveEditor();
            ed.Curve = get;
            ed.ShowPosition = true;
            ed.Size = new Size(F(300), F(120));
            ed.Margin = P(3, 4, 3, 4);
            Wide(b, ed);
            refreshers.Add(ed.Invalidate);
            Func<bool> enabled = delegate { return get().MoveOn; };
            Action syncBoxes = SpeedBoxes(b, delegate { return get().Speeds; }, ed, delegate
            {
                MoveCurve c = get();
                if (!c.ReturnOwn) c.ResetReturnCurve(); // a following 回正曲线 keeps showing the move curve
                changed();
            }, enabled);
            ed.PointChanged += delegate(int i) { syncBoxes(); changed(); app.Changed(); };
            EnableWhen(enabled, ed, ms); // X21: greyed while 启用 is off
            return b;
        }

        /// <summary>v5.3 (X19): a line of 5 number boxes (speed at 0 / 25 / 50 / 75 / 100 %) under a curve editor. Returns the action
        /// that re-reads them from the model (after a drag).</summary>
        private Action SpeedBoxes(TableLayoutPanel b, Func<double[]> speeds, CurveEditor ed, Action changed, Func<bool> enabled)
        {
            List<Control> line = new List<Control>();
            List<NumericUpDown> boxes = new List<NumericUpDown>();
            line.Add(Unit("速度"));
            for (int i = 0; i < MotionCurve.Points; i++)
            {
                int k = i;
                NumericUpDown n = Num(0, 100, 5, 0, delegate { double[] s = speeds(); return s != null && k < s.Length ? s[k] : 0; },
                    delegate(double v) { double[] s = speeds(); if (s != null && k < s.Length && s[k] != v) { s[k] = v; ed.Invalidate(); changed(); } });
                boxes.Add(n);
                line.Add(n);
            }
            Control row = Line(line.ToArray());
            Wide(b, row);
            if (enabled != null) EnableWhen(enabled, row); // X21: greyed while the group's 启用 is off
            return delegate
            {
                double[] s = speeds();
                if (s == null) return;
                for (int i = 0; i < boxes.Count && i < s.Length; i++)
                {
                    decimal d = ToDec(s[i], boxes[i]);
                    if (boxes[i].Value != d) boxes[i].Value = d;
                }
            };
        }

        /// <summary>v5.3 (X19): two per-axis blocks side by side when the page is wide enough, else one under the other.</summary>
        private TableLayoutPanel SideBySide(Control left, Control right)
        {
            TableLayoutPanel t = HeldGrid(2);
            t.Controls.Add(left, 0, 0);
            t.Controls.Add(right, 1, 0);
            Action place = delegate
            {
                if (pageHost == null) return;
                int need = left.PreferredSize.Width + left.Margin.Horizontal + right.PreferredSize.Width + right.Margin.Horizontal
                    + S(22 + 10 + 40 + 14 + 30) + SystemInformation.VerticalScrollBarWidth;
                bool side = pageHost.ClientSize.Width >= need;
                TableLayoutPanelCellPosition want = side ? new TableLayoutPanelCellPosition(1, 0) : new TableLayoutPanelCellPosition(0, 1);
                TableLayoutPanelCellPosition now = t.GetPositionFromControl(right);
                if (now.Column != want.Column || now.Row != want.Row)
                {
                    t.SetCellPosition(right, want);
                    PostRefit();
                }
            };
            if (pageHost != null) pageHost.Resize += delegate { place(); };
            place();
            return t;
        }

        // ---------------- v5.3 (X19, Leo 30 Nov 2026): 回正曲线 / 来回快按 / 换向 tunables, per axis, per profile ----------------

        /// <summary>「回正曲线」: how the crosshair goes back to rest after a real hold (let go, or the first leg of 长按后换向).</summary>
        private Control BuildReturnBox()
        {
            TableLayoutPanel box = HeldGrid(1);
            Wide(box, SideBySide(ReturnBlock("左右 A/D", delegate { return Cur.CurveAD; }), ReturnBlock("前后 W/S", delegate { return Cur.CurveWS; })));
            Button def = Btn("恢复默认", delegate
            {
                Cur.CurveAD.ResetReturnCurve();
                Cur.CurveWS.ResetReturnCurve();
                RefreshValues();
                app.Changed();
            });
            Wide(box, Line(def, HelpMark.For("returncurve", Font, delegate { return G; })));
            Wide(box, Note("不勾「启用」= 和移动曲线一样（v5.2 的回正）。勾上「启用」后，回正就用这里的曲线和回正时间（从满偏移回到中间要多久，再乘上「回程时间」%）。前面速度大 = 一松手就回得快。只管按住到位后松开（和长按后换向的回去那段）；短按的回去在「短按和来回快按」里调。", 560));
            return box;
        }

        private Control ReturnBlock(string title, Func<MoveCurve> get)
        {
            TableLayoutPanel b = HeldGrid(1);
            b.Margin = P(0, 0, 16, 0);
            CheckBox own = Check("启用", delegate { return get().ReturnOwn; }, delegate(bool on)
            {
                MoveCurve c = get();
                if (on == c.ReturnOwn) return;
                c.ResetReturnCurve(); // start from exactly the move curve: ticking it changes nothing until a value is changed
                c.ReturnOwn = on;
                BeginInvoke((Action)RefreshValues);
            });
            NumericUpDown ms = Num(MoveCurve.UiMinMs, MotionCurve.MaxDurationMs, 10, 0, delegate { MoveCurve c = get(); return c.ReturnOwn ? c.ReturnMs : c.EffMs; }, delegate(double v) { if (get().ReturnOwn) get().ReturnMs = v; });
            Wide(b, Line(Lbl(title), own, Lbl("回正时间"), ms, Unit("ms")));
            CurveEditor ed = new CurveEditor();
            ed.Curve = get;
            ed.SpeedsOf = delegate { MoveCurve c = get(); return c.ReturnOwn ? c.ReturnSpeeds : c.EffSpeeds; };
            ed.ShowPosition = true;
            ed.Size = new Size(F(300), F(120));
            ed.Margin = P(3, 4, 3, 4);
            Wide(b, ed);
            refreshers.Add(ed.Invalidate);
            Action syncBoxes = SpeedBoxes(b, delegate { MoveCurve c = get(); return c.ReturnOwn ? c.ReturnSpeeds : c.EffSpeeds; }, ed, delegate { }, delegate { return get().ReturnOwn; });
            ed.PointChanged += delegate(int i) { syncBoxes(); app.Changed(); };
            EnableWhen(delegate { return get().ReturnOwn; }, ed, ms);
            return b;
        }

        /// <summary>One A/D | W/S row of a per-axis tunable (the two profile curves).</summary>
        private void AxisRow(TableLayoutPanel t, string label, double min, double max, double inc, int dec, string unit,
            Func<MoveCurve, double> get, Action<MoveCurve, double> set, string hint, Func<MoveCurve, bool> on)
        {
            NumericUpDown ad = Num(min, max, inc, dec, delegate { return get(Cur.CurveAD); }, delegate(double v) { set(Cur.CurveAD, v); });
            NumericUpDown ws = Num(min, max, inc, dec, delegate { return get(Cur.CurveWS); }, delegate(double v) { set(Cur.CurveWS, v); });
            Row(t, Lbl(label), Line(ad, Unit(unit)), Line(ws, Unit(unit)), Hint(hint, 260));
            EnableWhen(delegate { return on(Cur.CurveAD); }, ad); // X21: greyed while that axis's 启用 is off
            EnableWhen(delegate { return on(Cur.CurveWS); }, ws);
        }

        /// <summary>X21: the normal-view check box of the 移动 page (both axes' 移动曲线 启用).</summary>
        public const string MoveAccelLabel = "移动加速曲线";

        /// <summary>X21: the 「启用」 row of a per-axis group (one check box per axis).</summary>
        private void EnableRow(TableLayoutPanel t, Func<MoveCurve, bool> get, Action<MoveCurve, bool> set, string hint)
        {
            CheckBox ad = Check("启用", delegate { return get(Cur.CurveAD); }, delegate(bool v) { if (get(Cur.CurveAD) == v) return; set(Cur.CurveAD, v); BeginInvoke((Action)RefreshValues); });
            CheckBox ws = Check("启用", delegate { return get(Cur.CurveWS); }, delegate(bool v) { if (get(Cur.CurveWS) == v) return; set(Cur.CurveWS, v); BeginInvoke((Action)RefreshValues); });
            Row(t, Lbl(""), ad, ws, Hint(hint, 260));
        }

        /// <summary>X21: the 移动曲线 of 最新推荐 (axis 0 = A/D, 1 = W/S).</summary>
        private static MoveCurve BuiltInCurve(int axis)
        {
            Profile d = Profile.CreateLeoDefault("x");
            MoveCurve c = axis == 0 ? d.CurveAD : d.CurveWS;
            return c ?? new MoveCurve(Profile.RecommendedCurveMs, Profile.RecommendedSpeeds);
        }

        private static bool SameMoveCurve(MoveCurve a, MoveCurve b)
        {
            if (a == null || b == null || a.MoveOn != b.MoveOn) return false;
            if (!a.MoveOn) return true; // both use the built-in curve
            if (a.DurationMs != b.DurationMs || a.Speeds == null || b.Speeds == null || a.Speeds.Length != b.Speeds.Length) return false;
            for (int i = 0; i < a.Speeds.Length; i++) if (a.Speeds[i] != b.Speeds[i]) return false;
            return true;
        }

        /// <summary>X21: the note under each speed / timing group about its 「启用」 switch.</summary>
        public const string EnableNote = "每组都有「启用」：不勾 = 这一组用内置的做法（和 v5.2 一样），下面的数值先留着不用；勾上才用你调的数值。左右 A/D 和前后 W/S 分开开关。";

        /// <summary>「短按和来回快按」: the way back of short presses, the 来回快按 damping and 短按后换向.</summary>
        private Control BuildAltBox()
        {
            TableLayoutPanel t = HeldGrid(4);
            Row(t, Lbl(""), Unit("左右（A/D）"), Unit("前后（W/S）"), Unit(""));
            EnableRow(t, delegate(MoveCurve c) { return c.AltOn; }, delegate(MoveCurve c, bool v) { c.AltOn = v; },
                "不勾 = 内置做法（v5.2：100 % / 2 × / 不减 / 300 ms，换向 100 % / 0 / 100 %）"); // X21
            AxisRow(t, "短按回去时间", MoveCurve.PctMin, MoveCurve.PctMax, 5, 0, "%", delegate(MoveCurve c) { return c.TapBackPct; }, delegate(MoveCurve c, double v) { c.TapBackPct = v; },
                "短按松开后回中间用多久，小 = 回得快（默认 100）", delegate(MoveCurve c) { return c.AltOn; });
            AxisRow(t, "回去最快倍数", MoveCurve.AltMaxSpeedMin, MoveCurve.AltMaxSpeedMax, 0.5, 1, "×", delegate(MoveCurve c) { return c.AltMaxSpeed; }, delegate(MoveCurve c, double v) { c.AltMaxSpeed = v; },
                "来回快按时回去最多比平时快几倍（默认 2）", delegate(MoveCurve c) { return c.AltOn; });
            AxisRow(t, "来回快按幅度", MoveCurve.AltDampPctMin, MoveCurve.AltDampPctMax, 5, 0, "%", delegate(MoveCurve c) { return c.AltDampPct; }, delegate(MoveCurve c, double v) { c.AltDampPct = v; },
                "刚回去就又按：开头这段只用平时的多少速度出去，小 = 移得少（默认 100 = 不减）", delegate(MoveCurve c) { return c.AltOn; });
            AxisRow(t, "来回快按判定时间", MoveCurve.AltWindowMsMin, MoveCurve.AltWindowMsMax, 10, 0, "ms", delegate(MoveCurve c) { return c.AltWindowMs; }, delegate(MoveCurve c, double v) { c.AltWindowMs = v; },
                "回去开始后这么久内再按算来回快按，减速也持续这么久（默认 300）", delegate(MoveCurve c) { return c.AltOn; });
            AxisRow(t, "短按后换向：回去", MoveCurve.PctMin, MoveCurve.PctMax, 5, 0, "%", delegate(MoveCurve c) { return c.RevTapBackPct; }, delegate(MoveCurve c, double v) { c.RevTapBackPct = v; },
                "短按 A 马上按 D：先回中间的时间（默认 100）", delegate(MoveCurve c) { return c.AltOn; });
            AxisRow(t, "短按后换向：中间多停", 0, MoveCurve.ExtraPauseMsMax, 10, 0, "ms", delegate(MoveCurve c) { return c.RevTapPauseMs; }, delegate(MoveCurve c, double v) { c.RevTapPauseMs = v; },
                "在中间多停多久，加在「换向停顿」上（默认 0）", delegate(MoveCurve c) { return c.AltOn; });
            AxisRow(t, "短按后换向：出去", MoveCurve.PctMin, MoveCurve.PctMax, 5, 0, "%", delegate(MoveCurve c) { return c.RevTapOutPct; }, delegate(MoveCurve c, double v) { c.RevTapOutPct = v; },
                "再往另一边出去用总时长的多少，按移动曲线加速（默认 100）", delegate(MoveCurve c) { return c.AltOn; });
            Button def = Btn("恢复默认", delegate
            {
                foreach (MoveCurve c in new MoveCurve[] { Cur.CurveAD, Cur.CurveWS })
                {
                    c.TapBackPct = 100; c.AltMaxSpeed = MoveCurve.DefaultAltMaxSpeed; c.AltDampPct = 100; c.AltWindowMs = MoveCurve.DefaultAltWindowMs;
                    c.RevTapBackPct = 100; c.RevTapPauseMs = 0; c.RevTapOutPct = 100;
                    c.AltOn = false; // X21: back to the built-in behaviour
                }
                RefreshValues();
                app.Changed();
            });
            TableLayoutPanel box = HeldGrid(1);
            Wide(box, t);
            Wide(box, Line(def, HelpMark.For("alttap", Font, delegate { return G; })));
            Wide(box, Note("先勾「启用」，数值才生效（不勾 = 和 v5.2 完全一样）。百分比都是相对 v5.2 的时间：100 = 和 v5.2 一样，50 = 快一倍，200 = 慢一半。A/D 来回快按不准时，可以先试把「来回快按幅度」调到 50～70。", 480));
            return box;
        }

        /// <summary>「长按后换向」: A held until it reached its offset (at least 总时长), then D.</summary>
        private Control BuildRevHoldBox()
        {
            TableLayoutPanel t = HeldGrid(4);
            Row(t, Lbl(""), Unit("左右（A/D）"), Unit("前后（W/S）"), Unit(""));
            EnableRow(t, delegate(MoveCurve c) { return c.RevOn; }, delegate(MoveCurve c, bool v) { c.RevOn = v; },
                "不勾 = 内置做法（v5.2：100 % / 0 / 100 %）"); // X21
            AxisRow(t, "减速回去时间", MoveCurve.PctMin, MoveCurve.PctMax, 5, 0, "%", delegate(MoveCurve c) { return c.RevHoldBackPct; }, delegate(MoveCurve c, double v) { c.RevHoldBackPct = v; },
                "从满偏移减速回到中间的时间，按回正曲线走（默认 100）", delegate(MoveCurve c) { return c.RevOn; });
            AxisRow(t, "中间多停", 0, MoveCurve.ExtraPauseMsMax, 10, 0, "ms", delegate(MoveCurve c) { return c.RevHoldPauseMs; }, delegate(MoveCurve c, double v) { c.RevHoldPauseMs = v; },
                "回到中间后多停多久，加在「换向停顿」上（默认 0）", delegate(MoveCurve c) { return c.RevOn; });
            AxisRow(t, "加速出去时间", MoveCurve.PctMin, MoveCurve.PctMax, 5, 0, "%", delegate(MoveCurve c) { return c.RevHoldOutPct; }, delegate(MoveCurve c, double v) { c.RevHoldOutPct = v; },
                "再往另一边出去用总时长的多少，按移动曲线加速（默认 100）", delegate(MoveCurve c) { return c.RevOn; });
            Button def = Btn("恢复默认", delegate
            {
                foreach (MoveCurve c in new MoveCurve[] { Cur.CurveAD, Cur.CurveWS }) { c.RevHoldBackPct = 100; c.RevHoldPauseMs = 0; c.RevHoldOutPct = 100; c.RevOn = false; }
                RefreshValues();
                app.Changed();
            });
            TableLayoutPanel box = HeldGrid(1);
            Wide(box, t);
            Wide(box, Line(def, HelpMark.For("revhold", Font, delegate { return G; })));
            Wide(box, Note("长按 = 按住到位（至少一个总时长）后再换另一边。整个换向最少还是「换向最短时间」。先勾「启用」，数值才生效；不勾 = 和 v5.2 完全一样。", 480));
            return box;
        }

        /// <summary>v5.3 (X19): the three default slots of this profile in one row (asks once, then replaces the profile's values;
        /// name, keys, 外观 and global settings stay).</summary>
        private Control BuildSlotRow()
        {
            Button v52 = Btn("v5.2 推荐", delegate { RestoreSlotUi(GlobalSettings.SlotV52); });
            Tip(v52, "v5.2 自带的 Leo 默认数值（固定不变）");
            Button latest = AccentBtn("最新推荐", delegate { RestoreSlotUi(GlobalSettings.SlotLatest); });
            Tip(latest, "这个版本自带的 Leo 默认数值（新装就是这个）");
            Button mine = Btn("我的默认", delegate { RestoreSlotUi(GlobalSettings.SlotMine); });
            Tip(mine, "你点顶部「存为我的默认」存下的数值");
            EnableWhen(delegate { return Cur.SavedDefault != null; }, mine);
            TableLayoutPanel box = HeldGrid(1);
            Wide(box, Line(Lbl("恢复整套数值："), v52, latest, mine));
            Wide(box, Note("会先问一次，再把这套配置的数值换掉；名字、按键、外观和全局设置不变。现在「最新推荐」和「v5.2 推荐」一样。", 480));
            return box;
        }

        // ---------------- v5.1.1 (P3): page grids built with their layout held ----------------
        // Leo's PC (21 Nov): 按键 2415 ms, 换手 2095 ms, 常规 1674 ms, 反馈 1229 ms to build. Every Controls.Add into an
        // auto-size grid re-ran that grid's layout (and measured every label in it) while the page was still detached, with
        // the default font. The grids of the P3 pages (按键 / 常规 / 移动 / 侧身 / 换手 / 反馈) are now held (SuspendLayout)
        // while they are filled, stay held through the first fill (theme, heights, values, 高级设置 rows, TextFit) and are let
        // go on the page's first show, deepest first, one layout pass each (ReleaseHeldOnShow). Same final layout (Mono
        // bounds dump of every visible control, 1280x720 @100 % and 2560x1440 @180 %, identical).

        private List<Control> heldLayouts;

        /// <summary>Grid(cols) with its layout held until the page first shows (ReleaseHeldOnShow).</summary>
        private TableLayoutPanel HeldGrid(int cols)
        {
            TableLayoutPanel t = Grid(cols);
            Hold(t);
            return t;
        }

        private void Hold(Control c)
        {
            c.SuspendLayout();
            if (heldLayouts == null) heldLayouts = new List<Control>();
            heldLayouts.Add(c);
        }

        /// <summary>Stack(items) built with its layout held (same anchors and order as Stack).</summary>
        private TableLayoutPanel HeldStack(params Control[] items)
        {
            TableLayoutPanel t = Stack();
            Hold(t);
            foreach (Control c in items)
            {
                c.Anchor = AnchorStyles.Top | AnchorStyles.Left;
                t.Controls.Add(c);
            }
            return t;
        }

        /// <summary>v5.1.1 (P3, round 2): the held grids of this page stay held through the whole first fill (attach + theme,
        /// FitControlHeights, values, 高级设置 rows, TextFit: on Linux / Mono those were 60-80 % of a page's first open,
        /// each size change re-running the layout of every grid above it) and are let go on the page's first show, deepest
        /// first, each with one layout pass. Nothing reads a position on a page before it shows (the fit runs on show).</summary>
        private void ReleaseHeldOnShow(Control root)
        {
            List<Control> l = heldLayouts;
            heldLayouts = null;
            if (l == null || root == null) return;
            EventHandler h = null;
            h = delegate
            {
                if (!root.Visible) return; // Visible = really shown (every parent visible)
                root.VisibleChanged -= h;
                ReleaseNow(l);
            };
            root.VisibleChanged += h;
            root.Disposed += delegate { root.VisibleChanged -= h; };
        }

        /// <summary>Deepest grid first: its size is final before the grid around it lays out (one pass per grid).</summary>
        private static void ReleaseNow(List<Control> l)
        {
            List<KeyValuePair<int, Control>> byDepth = new List<KeyValuePair<int, Control>>(l.Count);
            foreach (Control c in l)
            {
                int d = 0;
                for (Control p = c.Parent; p != null; p = p.Parent) d++;
                byDepth.Add(new KeyValuePair<int, Control>(d, c));
            }
            byDepth.Sort(delegate(KeyValuePair<int, Control> a, KeyValuePair<int, Control> b) { return b.Key.CompareTo(a.Key); });
            foreach (KeyValuePair<int, Control> kv in byDepth)
            {
                try { if (!kv.Value.IsDisposed) kv.Value.ResumeLayout(true); } catch (Exception) { }
            }
        }

        /// <summary>A text width measured once per (text, font) (TextWidthCache), for the key-box minimum widths.</summary>
        private static int TextW(string text, Font font) { return TextWidthCache.Width(text, font); }
    }
}
#endif
