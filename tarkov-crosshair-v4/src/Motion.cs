// PURE file: only System / System.Collections.Generic. Compiles under net48 (C# 5) and net8.0.
using System;
using System.Collections.Generic;

namespace TarkovCrosshair
{
    public enum PreviewMode
    {
        Live = 0,
        Static = 1,
        DirW = 2, DirS = 3, DirA = 4, DirD = 5, DirWA = 6, DirWD = 7, DirSA = 8, DirSD = 9,
        RecoilMax = 10,
        LeanQ = 11,
        LeanE = 12,
        TurnAD = 13,     // A→D 换向: A 1.2 s, D 1.2 s, repeat
        TurnWS = 14,     // W→S 换向: W 1.2 s, S 1.2 s, repeat
        HandFlip = 15,   // 换手来回切（站着）: the hand flips every 1.2 s, no movement keys
        JumpStand = 16,  // 跳跃（站着）: one jump every 总时长 + 500 ms, no other keys
        BoostStand = 17  // 强化准星（站着）: the boosted look, no keys (v3.0)
    }

    /// <summary>
    /// v3.0 只在塔科夫前台时显示 (pure). GameFocused = the foreground window's title contains GlobalSettings.GameWindowTitle
    /// (GameWindow.IsForeground). Our own window in front keeps the ring visible so tuning and previews still work,
    /// but live keys are only read while the game is in front (no 换手 / 强化 / 跳跃 toggles from typing elsewhere).
    /// </summary>
    public static class FocusGate
    {
        /// <summary>Live keys may be read: the option is off, or the game is in front.</summary>
        public static bool KeysLive(bool onlyWhenGameFocused, bool gameFocused)
        {
            return !onlyWhenGameFocused || gameFocused;
        }

        /// <summary>Visible = master on && not hidden by 开镜 / 自由视角 && (option off || game in front || our window in front).</summary>
        public static bool Visible(bool master, bool hiddenByAdsOrFreeLook, bool onlyWhenGameFocused, bool gameFocused, bool ownForeground)
        {
            return master && !hiddenByAdsOrFreeLook && (!onlyWhenGameFocused || gameFocused || ownForeground);
        }
    }

    public struct InputState
    {
        public bool Fwd, Back, Left, Right, LeanL, LeanR, Fire, Ads;
        /// <summary>自由视角 (hide while held).</summary>
        public bool FreeLook;
        /// <summary>换手 key (v2.4).</summary>
        public bool HandSwitch;
        /// <summary>跳跃 key (v2.4.3, press edge only).</summary>
        public bool Jump;
        /// <summary>强化准星 key (v3.0, press edge toggles).</summary>
        public bool Boost;
        /// <summary>v3.2: Tab or Esc down (取消开镜 in 点一下切换 mode).</summary>
        public bool Cancel;
        /// <summary>v4.1 (BRUTE40 P2-3): Tab and Esc on their own, so pressing one while the other is held still cancels
        /// 开镜 (ReadInput sets both and Cancel = Tab || Esc; a caller that only sets Cancel keeps working).</summary>
        public bool Tab, Esc;
        /// <summary>v3.2: Alt or Ctrl down (Alt/Ctrl+右键 = 切倍率/切瞄具, not 开镜).</summary>
        public bool Mod;
        /// <summary>v3.3: either Shift down (冲刺 with W).</summary>
        public bool Shift;
        /// <summary>v5.1 (W21): 丢雷键 (GlobalSettings.GrenadeKey, press edge toggles 丢雷隐藏).</summary>
        public bool Grenade;
        /// <summary>v5.1 (W21): 换弹键 (GlobalSettings.AmmoReloadKey).</summary>
        public bool Reload;
        /// <summary>Leo round 2 (R3): weapon-switch handling is removed. Never set by ReadInput and ignored by the engine; kept only
        /// so older callers still compile.</summary>
        public bool WeaponMain, WeaponOther;
        /// <summary>检查弹匣、盲射和武器操作的额外真实输入。</summary>
        public AdsActionInput Actions;
    }

    /// <summary>Immutable snapshot of engine state for the status line.</summary>
    public sealed class MotionDebug
    {
        public readonly int Dir;           // -1 = stopped
        public readonly double Lean;       // -1..1
        public readonly double Recoil;     // px (as shown)
        public readonly double UiOffsetX;  // UI coords (X right +, Y up +), includes StandOffset
        public readonly double UiOffsetY;
        public readonly bool Switched;     // the hand being shown: false 正常手, true 换手
        public readonly bool Jumping;      // a 跳跃 is running
        public readonly bool Boosted;      // 强化准星 shown (v3.0)

        public MotionDebug(int dir, double lean, double recoil, double x, double y)
            : this(dir, lean, recoil, x, y, false, false, false) { }

        public MotionDebug(int dir, double lean, double recoil, double x, double y, bool switched)
            : this(dir, lean, recoil, x, y, switched, false) { }

        public MotionDebug(int dir, double lean, double recoil, double x, double y, bool switched, bool jumping)
            : this(dir, lean, recoil, x, y, switched, jumping, false) { }

        public MotionDebug(int dir, double lean, double recoil, double x, double y, bool switched, bool jumping, bool boosted)
        {
            Dir = dir; Lean = lean; Recoil = recoil; UiOffsetX = x; UiOffsetY = y; Switched = switched; Jumping = jumping; Boosted = boosted;
        }

        public string DirName
        {
            get { return Dir >= 0 && Dir < Profile.DirNames.Length ? Profile.DirNames[Dir] : "静止"; }
        }

        public string HandName { get { return Switched ? "换手" : "正常手"; } }
    }

    public sealed class MotionEngine
    {
        // ---- outputs ----
        public double OffsetX;   // screen px, y-down, includes the profile's StandOffset
        public double OffsetY;
        public double Alpha;     // 0..1 (visibility fade: 开镜 / 自由视角 / toggled off)

        /// <summary>Snapshot of this frame for the status line. v4.0 PERF: built on first read after an Update / Reset (not
        /// every frame), then the same object until the next Update; old snapshots stay unchanged (immutable).</summary>
        public MotionDebug Debug
        {
            get
            {
                if (dbg == null) dbg = new MotionDebug(dbgDir, dbgLean, dbgRecoil, dbgX, dbgY, dbgSwitched, dbgJumping, dbgBoosted);
                return dbg;
            }
        }
        private MotionDebug dbg;
        private int dbgDir;
        private double dbgLean, dbgRecoil, dbgX, dbgY;
        private bool dbgSwitched, dbgJumping, dbgBoosted;

        private void SetDebug(int dir, double lean, double recoil, double x, double y, bool switched, bool jumping, bool boosted)
        {
            dbg = null;
            dbgDir = dir; dbgLean = lean; dbgRecoil = recoil; dbgX = x; dbgY = y;
            dbgSwitched = switched; dbgJumping = jumping; dbgBoosted = boosted;
        }

        // ---- movement (UI coords: X right +, Y up +), one travel per axis: [0] = X (左右, CurveAD), [1] = Y (前后, CurveWS) ----
        private readonly double[] pos = new double[2];
        private readonly double[] from = new double[2];
        private readonly double[] travelMs = new double[2];
        private readonly bool[] moving = new bool[2];
        private int prevDir;     // key state of the last frame (direction, lean target)
        private int prevLean;
        private int curDir;

        private double lean, leanTarget;
        private bool adsToggled;
        private bool adsPressBlocked; // v3.2: this 开镜 press started with Alt/Ctrl held
        // 额外操作只管理开镜记录，独立于新版的运动、弹药和丢雷隐藏功能。
        private readonly AdsActionTracker adsActions = new AdsActionTracker();
        private double recoil;
        // v5.1.1 (X8, Leo 21 Nov option A): 1 = standing still (no move key), 0 = moving; eased with the move 总时长 so the
        // 站立 point fades out smoothly while leaning (lean then counts from the screen centre).
        // X12 (Leo 21 Nov 2026): recoil no longer fades the stand point; it rises straight up from the current point.
        private double standStill = 1;
        // X14 (Leo 21 Nov 2026) 站立侧身: 0 = no move key (standing lean), 1 = a move key held (normal lean). Runs linearly
        // over the longer move 总时长 and is shaped by smoothstep, so it reaches exactly 0 / 1 and nothing jumps.
        private double standLeanU;
        private readonly LeanCurve leanCurve = new LeanCurve(); // X22 侧头加速曲线 (used only while p.LeanCurveOn)
        // X25 (Leo 30 Nov 2026) 「侧头短按和换向」: the movement 短按 / 换向 rule on top of the normal lean step (p.LeanTapRevOn)
        private readonly LeanTapRev leanTapRev = new LeanTapRev();
        private Func<double, double, double, double> leanBase;
        private Profile leanProf;
        // X25 「短按和换向」 off (p.TapRevOn false) = plain movement: a press that is let go (or made smaller) while still on its
        // way out keeps going to its target first (latchOn / latchT), a reversal is one leg straight to the other side.
        private readonly bool[] latchOn = new bool[2];
        private readonly double[] latchT = new double[2];
        private bool plainMove;
        private InputState prev;
        private bool prevPreview;
        private PreviewMode prevPm;
        private double previewMs;
        private double sincePressMs;
        private bool kickPending;

        // ---- 换手 ----
        private bool liveSwitched;   // tracked from the real 换手 key
        private bool prevHandKey;
        private bool prevEnabled;
        private int handTarget;      // hand shown (0 / 1)
        private double blend, blendFrom, blendT; // blend 0 = 正常手 .. 1 = 换手 (smoothstep over HandSwitchMs)
        private int blendTo;
        private readonly HandView view0 = new HandView(), view1 = new HandView();

        // ---- 跳跃 (v2.4.3) ----
        private bool jumpOn;
        private double jumpT;    // ms since the press

        // ---- 强化准星 (v3.0) ----
        private bool liveBoost;      // toggled by press edges of the real Boost key
        private bool prevBoostKey;
        private bool boostShown;

        // ---- v5.1 (W21): 丢雷隐藏, weapon keys, 弹药提示, slow-start legs ----
        private bool grenadeHidden, prevGrenadeKey, prevAmmoOn;
        /// <summary>弹药提示 count model (main weapon only). Updated from LIVE keys every frame (also while hidden).</summary>
        public readonly AmmoModel Ammo = new AmmoModel();
        // per axis: the current leg runs from[a] -> (legToZero ? 0 : live target) over legDur[a] ms, entering the curve at legU0[a]
        private readonly double[] legDur = new double[2];
        private readonly double[] legU0 = new double[2];
        private readonly bool[] legToZero = new bool[2];
        private readonly double[] refMag = new double[2]; // |full offset| of the ramp the position is on
        private readonly double[] pressMs = new double[2]; // ms since the current outward leg started (tap detection)
        private readonly bool[] outward = new bool[2];
        private readonly double[] legC = new double[2];  // curve value used for this frame's position (dashboard HUD)
        /// <summary>Default minimum total time of a reversal (to zero + out the other way), ms (V51-RESEARCH §1: MinDirectionBlendTime).
        /// Leo round 2 (R4): the live value is GlobalSettings.ReverseMinMs.</summary>
        public const double MinReverseMs = 150;
        /// <summary>R4 defaults of the other tunables (settings TapThresholdMs / ReturnTimePct / ReversePauseMs).</summary>
        public const double DefaultTapThresholdMs = 120, DefaultReturnTimePct = 100, DefaultReversePauseMs = 0;
        // this frame's tunables (read from GlobalSettings at the start of Update, clamped)
        // X13 (Leo 21 Nov 2026): per axis. [0] = X (A/D: TapThresholdMs / ReverseMinMs / ReturnTimePct / ReversePauseMs),
        // [1] = Y (W/S: WsTapThresholdMs / WsReverseMinMs / WsReturnTimePct / WsReversePauseMs, a bit faster by default).
        private readonly double[] tapMs = { DefaultTapThresholdMs, DefaultTapThresholdMs }, reverseMinMs = { MinReverseMs, MinReverseMs };
        private readonly double[] returnScale = { 1.0, 1.0 }, reversePauseMs = { DefaultReversePauseMs, DefaultReversePauseMs };
        /// <summary>R4 tunables 回程时间 % and 换向停顿 ms. v5.1.1 (X4): the engine reads GlobalSettings.ReturnTimePct /
        /// ReversePauseMs (the 移动 page sliders); these fields only override them when set to a number (NaN = follow settings).
        /// X13: an override set here applies to both axes (A/D and W/S).</summary>
        public double ReturnTimePct = double.NaN, ReversePauseMs = double.NaN;
        private readonly double[] legPause = new double[2]; // rest at 0 between the two legs of a reversal, ms
        // v5.1.1 (X4, Leo B6): a leg back toward 0 runs DOWN the ramp (the outward slow-start travel played backwards, so the
        // same ms out and back cancel exactly): curve position u goes legUa -> legUb (0..1) linearly over the leg.
        private readonly bool[] legDown = new bool[2];
        private readonly double[] legUa = new double[2], legUb = new double[2];
        // ms since the last outward press of this axis began, and whether the last leg started on this axis went outward
        private readonly double[] holdMs = new double[2];
        private readonly bool[] lastOut = new bool[2];
        /// <summary>v5.1.1 (X4, B6): a press is undone in at most its own held time (× ReturnTimePct), so rapid W A S D
        /// alternation never builds up offset; but a way back is never faster than this many times the normal ramp speed.</summary>
        public const double AltReturnMaxSpeed = 2.0;
        // X12 (Leo 21 Nov 2026): W/S use the A/D reversal logic. sideSign[a] = the key sign (axis 0: D +1 / A -1; axis 1:
        // W +1 / S -1) whose ramp the position is on (0 = at rest or a ramp no key of this axis made); pendSign = the sign of
        // the out leg that follows a running to-zero leg. With the stand point on, W and S can be stored on the SAME side of
        // the stand point (Leo默认: W 10.8, S 39.6), so a reversal is decided by the keys, not only by the sign of the offset.
        private readonly int[] sideSign = new int[2], pendSign = new int[2];
        // ---- v5.3 (X19, Leo 30 Nov 2026): per-axis tunables from the profile's curves (CurveAD / CurveWS). Every default is
        // the v5.2 behaviour bit for bit: a multiplier of exactly 1, an added 0, or a branch that is skipped. ----
        private readonly bool[] retOwn = new bool[2];          // 回正曲线 on
        private readonly double[][] retSpeeds = new double[2][];
        private readonly double[] retMs = new double[2];       // 回正时间 (full offset -> rest), ms
        private readonly double[] tapBackMul = { 1.0, 1.0 };   // 短按回去时间 % / 100
        private readonly double[] altMax = { AltReturnMaxSpeed, AltReturnMaxSpeed }; // 回去最快倍数
        private readonly double[] altDamp = { 1.0, 1.0 };      // 来回快按幅度 % / 100
        private readonly double[] altWin = { 300, 300 };       // 来回快按判定时间 ms
        private readonly double[] revBackMul = new double[4], revPause = new double[4], revOutMul = new double[4]; // [a*2 + (held ? 1 : 0)]
        private readonly double[] legOutMul = { 1.0, 1.0 };    // out leg of the running reversal: × 总时长
        private readonly bool[] legRet = new bool[2];          // the running way back uses the 回正曲线
        private readonly bool[] legAlt = new bool[2];          // the running out leg is a 来回快按 press (damped)
        private readonly bool[] pendAlt = new bool[2];         // the out leg after the running to-zero leg will be one
        private readonly double[] sinceBackMs = { 1e9, 1e9 };  // ms since a way back / reversal last started on this axis
        // X21 (Leo 30 Nov 2026): the move curve the engine uses this frame (MoveCurve.EffMs / EffSpeeds: the built-in v5.2 curve
        // while 移动曲线 启用 is off)
        private readonly double[] moveMs = new double[2];
        private readonly double[][] moveSp = new double[2][];

        /// <summary>X19: this frame's per-axis tunables from the profile's two curves (same clamps as MoveCurve.Validate).</summary>
        private void ReadCurveTuning(Profile p)
        {
            for (int a = 0; a < 2; a++)
            {
                MoveCurve c = p == null ? null : (a == 0 ? p.CurveAD : p.CurveWS);
                if (c == null)
                {
                    moveMs[a] = 0; moveSp[a] = null;
                    retOwn[a] = false; retSpeeds[a] = null; retMs[a] = 0; tapBackMul[a] = 1.0; altMax[a] = AltReturnMaxSpeed; altDamp[a] = 1.0; altWin[a] = 300;
                    for (int h = 0; h < 2; h++) { revBackMul[a * 2 + h] = 1.0; revPause[a * 2 + h] = 0; revOutMul[a * 2 + h] = 1.0; }
                    continue;
                }
                moveMs[a] = c.EffMs; moveSp[a] = c.EffSpeeds; // X21
                retOwn[a] = c.ReturnOwn && c.ReturnSpeeds != null;
                retSpeeds[a] = c.ReturnSpeeds;
                retMs[a] = Tune(c.ReturnMs, 0, MotionCurve.MaxDurationMs, moveMs[a]);
                if (!c.AltOn)
                {
                    // X21: 「短按和来回快按」 off = the built-in values (v5.2), whatever is stored
                    tapBackMul[a] = 1.0; altMax[a] = AltReturnMaxSpeed; altDamp[a] = 1.0; altWin[a] = MoveCurve.DefaultAltWindowMs;
                    revBackMul[a * 2] = 1.0; revPause[a * 2] = 0; revOutMul[a * 2] = 1.0;
                }
                else
                {
                tapBackMul[a] = Tune(c.TapBackPct, MoveCurve.PctMin, MoveCurve.PctMax, 100) / 100.0;
                altMax[a] = Tune(c.AltMaxSpeed, MoveCurve.AltMaxSpeedMin, MoveCurve.AltMaxSpeedMax, AltReturnMaxSpeed);
                altDamp[a] = Tune(c.AltDampPct, MoveCurve.AltDampPctMin, MoveCurve.AltDampPctMax, 100) / 100.0;
                altWin[a] = Tune(c.AltWindowMs, MoveCurve.AltWindowMsMin, MoveCurve.AltWindowMsMax, MoveCurve.DefaultAltWindowMs);
                revBackMul[a * 2] = Tune(c.RevTapBackPct, MoveCurve.PctMin, MoveCurve.PctMax, 100) / 100.0;
                revPause[a * 2] = Tune(c.RevTapPauseMs, 0, MoveCurve.ExtraPauseMsMax, 0);
                revOutMul[a * 2] = Tune(c.RevTapOutPct, MoveCurve.PctMin, MoveCurve.PctMax, 100) / 100.0;
                }
                if (!c.RevOn) { revBackMul[a * 2 + 1] = 1.0; revPause[a * 2 + 1] = 0; revOutMul[a * 2 + 1] = 1.0; } // X21: 「长按后换向」 off
                else
                {
                revBackMul[a * 2 + 1] = Tune(c.RevHoldBackPct, MoveCurve.PctMin, MoveCurve.PctMax, 100) / 100.0;
                revPause[a * 2 + 1] = Tune(c.RevHoldPauseMs, 0, MoveCurve.ExtraPauseMsMax, 0);
                revOutMul[a * 2 + 1] = Tune(c.RevHoldOutPct, MoveCurve.PctMin, MoveCurve.PctMax, 100) / 100.0;
                }
            }
        }

        private static double Tune(double v, double lo, double hi, double def)
        {
            if (double.IsNaN(v) || double.IsInfinity(v)) return def;
            return v < lo ? lo : (v > hi ? hi : v);
        }

        /// <summary>R4: the tap / reversal tunables from the settings (same clamps as GlobalSettings.Validate).</summary>
        private void ReadTuning(GlobalSettings g)
        {
            for (int a = 0; a < 2; a++)
            {
                bool ws = a == 1; // X13: Y axis = W/S tunables
                tapMs[a] = Tune(ws ? g.WsTapThresholdMs : g.TapThresholdMs, GlobalSettings.TapThresholdMsMin, GlobalSettings.TapThresholdMsMax, DefaultTapThresholdMs);
                reverseMinMs[a] = Tune(ws ? g.WsReverseMinMs : g.ReverseMinMs, GlobalSettings.ReverseMinMsMin, GlobalSettings.ReverseMinMsMax, MinReverseMs);
                double rt = double.IsNaN(ReturnTimePct) ? (ws ? g.WsReturnTimePct : g.ReturnTimePct) : ReturnTimePct;
                double rp = double.IsNaN(ReversePauseMs) ? (ws ? g.WsReversePauseMs : g.ReversePauseMs) : ReversePauseMs;
                returnScale[a] = Tune(rt, GlobalSettings.ReturnTimePctMin, GlobalSettings.ReturnTimePctMax, DefaultReturnTimePct) / 100.0;
                reversePauseMs[a] = Tune(rp, GlobalSettings.ReversePauseMsMin, GlobalSettings.ReversePauseMsMax, DefaultReversePauseMs);
            }
        }

        /// <summary>v3.0 只在塔科夫前台时显示: set by the render thread (≤ 10 Hz) before Update. Defaults = game in front.</summary>
        public bool GameFocused = true;
        private bool prevKeysLive = true; // v4.0: last frame's FocusGate.KeysLive (focus regain = not a key press)
        public bool OwnForeground;

        public MotionEngine() { leanBase = LeanBaseStep; Reset(); }

        /// <summary>X25: the normal lean step (the X22 lean curve or the old ease), exactly the lines Update uses with the switch off.</summary>
        private double LeanBaseStep(double sdt, double l, double tgt)
        {
            Profile q = leanProf;
            if (q.LeanCurveOn) return leanCurve.Step(sdt * 1000.0, l, tgt, q.LeanCurveMs, q.LeanCurveSpeeds);
            return l + (tgt - l) * Ease(sdt, q.LeanMs);
        }

        /// <summary>Back to the initial state (the "重播" button).</summary>
        public void Reset()
        {
            for (int a = 0; a < 2; a++) { pos[a] = 0; from[a] = 0; travelMs[a] = 0; moving[a] = false; }
            prevDir = -1; prevLean = 0; curDir = -1;
            lean = leanTarget = 0; leanCancelled = false; adsSprintCancelled = false;
            adsToggled = false; adsPressBlocked = false;
            adsActions.Reset();
            recoil = 0;
            standStill = 1;
            standLeanU = 0;
            prev = new InputState();
            prevPreview = false;
            prevPm = PreviewMode.Live;
            previewMs = 0;
            sincePressMs = 0;
            kickPending = false;
            liveSwitched = false; prevHandKey = false; prevEnabled = true;
            handTarget = 0; blend = 0; blendFrom = 0; blendT = 0; blendTo = 0;
            jumpOn = false; jumpT = 0;
            liveBoost = false; prevBoostKey = false; boostShown = false;
            grenadeHidden = false; prevGrenadeKey = false; prevAmmoOn = false;
            Ammo.Reset();
            for (int a = 0; a < 2; a++) { legDur[a] = 0; legU0[a] = 0; legToZero[a] = false; refMag[a] = 0; pressMs[a] = 0; outward[a] = false; legC[a] = 1; liveTarget[a] = 0; legPause[a] = 0; legDown[a] = false; legUa[a] = 0; legUb[a] = 0; holdMs[a] = 0; lastOut[a] = false; sideSign[a] = 0; pendSign[a] = 0; legOutMul[a] = 1.0; legRet[a] = false; legAlt[a] = false; pendAlt[a] = false; sinceBackMs[a] = 1e9; latchOn[a] = false; latchT[a] = 0; }
            leanTapRev.Reset(); // X25
            LastTap = false; TapCount = 0; MoveLevel = 0; Firing = false;
            prevKeysLive = true;
            Alpha = 0;
            OffsetX = OffsetY = 0;
            SetDebug(-1, 0, 0, 0, 0, false, false, false);
        }

        // Exposed for tests and the status line.
        public int CurrentDir { get { return curDir; } }
        public double Recoil { get { return recoil; } }
        public double Lean { get { return lean; } }
        /// <summary>-1 = Q, +1 = E, 0 = none (held keys in hold mode, latched state in toggle mode).</summary>
        public int LeanTarget { get { return (int)leanTarget; } }
        public bool AdsToggled { get { return adsToggled; } }
        private bool adsActiveOut;
        /// <summary>True while ADS is really active this frame (after Alt/Ctrl ignore and preview); the ring hides.</summary>
        public bool AdsActive { get { return adsActiveOut; } }
        /// <summary>Movement component of the ring (UI coords, before lean / recoil / 站着偏移 / resolution).</summary>
        public double MoveX { get { return pos[0]; } }
        public double MoveY { get { return pos[1]; } }
        /// <summary>True while that axis (0 = 左右, 1 = 前后) is still travelling along its curve.</summary>
        public bool Traveling(int axis) { return moving[axis]; }
        /// <summary>ms since that axis's current travel started.</summary>
        public double TravelMs(int axis) { return travelMs[axis]; }
        /// <summary>The live tracked hand (real 换手 key): false 正常手, true 换手.</summary>
        public bool LiveSwitched { get { return liveSwitched; } }
        /// <summary>The hand being shown (0 / 1) and the blend 0..1 towards 换手.</summary>
        public int Hand { get { return handTarget; } }
        public double HandBlend { get { return blend; } }
        /// <summary>True while a 跳跃 runs; JumpMs = ms since its press; JumpOffset = its vertical UI px (+ = up, before resolution scaling).</summary>
        public bool Jumping { get { return jumpOn; } }
        public double JumpMs { get { return jumpT; } }
        public double JumpOffset;
        /// <summary>The live 强化准星 state (real key) and whether the boosted look is shown this frame (BoostStand preview: always).</summary>
        public bool LiveBoost { get { return liveBoost; } }
        public bool Boosted { get { return boostShown; } }
        /// <summary>v4.0: true on the frame 冲刺取消侧身 cleared a latched lean (toggle lean mode).</summary>
        public bool LeanCancelled { get { return leanCancelled; } }
        /// <summary>v4.0: true on the frame 冲刺取消开镜 cleared the 开镜 latch.</summary>
        public bool AdsCancelledBySprint { get { return adsSprintCancelled; } }
        private bool leanCancelled, adsSprintCancelled;

        // ---- v5.1 (W21) outputs (W22 interface, V51-W21.md) ----
        /// <summary>丢雷隐藏 is on: the crosshair is hidden like 开镜 (Alpha 0 the same frame) until the next 丢雷键 press or F12 reset.</summary>
        public bool GrenadeHidden { get { return grenadeHidden; } }
        /// <summary>弹药提示 on (false = draw no ammo hint). R3: no weapon switch, so this is just GlobalSettings.AmmoOn.</summary>
        public bool AmmoActive;
        /// <summary>Ammo.Band: 4 满, 3 大半, 2 一半, 1 少, 0 快空.</summary>
        public int AmmoBand { get { return Ammo.Band; } }
        public int AmmoReloadSeq { get { return Ammo.ReloadSeq; } }
        /// <summary>1 = normal (R), 2 = quick (R double-tap).</summary>
        public int AmmoReloadKind { get { return Ammo.ReloadKind; } }
        /// <summary>Duration of the reload running now in ms (0 = none).</summary>
        public double AmmoReloadMs { get { return Ammo.ReloadMs; } }
        public int AmmoShotSeq { get { return Ammo.ShotSeq; } }
        /// <summary>0..1: how far the movement offset is from rest towards the full offset (follows the slow-start legs).</summary>
        public double MoveLevel;
        /// <summary>LMB held with live keys, not while 丢雷隐藏 (not 开镜-gated; the overlay decides).</summary>
        public bool Firing;
        /// <summary>The last released outward press on an axis was shorter than GlobalSettings.TapThresholdMs (短按).</summary>
        public bool LastTap;
        /// <summary>短按 seen since Reset (tests / dashboard).</summary>
        public int TapCount;
        /// <summary>True while that axis runs the first leg of a reversal (back to zero, then out the other way).</summary>
        public bool Reversing(int axis) { return moving[axis] && legToZero[axis]; }
        /// <summary>The running leg as the dashboard's 运动方程 shows it: Move = LegStart + (LegEnd − LegStart) × LegCurve, exactly.
        /// LegEnd = 0 during the first leg of a reversal, else the live axis target. At rest: start = end = Move, curve 1.</summary>
        public double LegStart(int axis) { return moving[axis] ? from[axis] : pos[axis]; }
        public double LegEnd(int axis) { return moving[axis] ? (legToZero[axis] ? 0.0 : liveTarget[axis]) : pos[axis]; }
        public double LegCurve(int axis) { return moving[axis] ? legC[axis] : 1.0; }
        /// <summary>Length of the running leg in ms (TravelMs counts from its start) and where it entered the curve (0..1).</summary>
        public double LegMs(int axis) { return legDur[axis]; }
        public double LegEntry(int axis) { return legU0[axis]; }
        private readonly double[] liveTarget = new double[2];

        public const int VkTab = 0x09, VkEscape = 0x1B, VkControl = 0x11, VkMenu = 0x12, VkRButton = 0x02, VkShift = 0x10;

        /// <summary>v4.0 组合键: the binding is down when its key AND every modifier in mods is down (generic Shift/Ctrl/Alt
        /// codes, so left and right both count). mods 0 = a plain key: down whenever the key is down (as before).</summary>
        public static bool IsComboDown(int vk, int mods, Func<int, bool> isDown)
        {
            if (vk <= 0 || !isDown(vk)) return false;
            int m = KeyBindings.NormalizeMods(vk, mods);
            if ((m & KeyBindings.ModCtrl) != 0 && !isDown(VkControl)) return false;
            if ((m & KeyBindings.ModShift) != 0 && !isDown(VkShift)) return false;
            if ((m & KeyBindings.ModAlt) != 0 && !isDown(VkMenu)) return false;
            return true;
        }

        /// <summary>v5.1: like IsComboDown, but a modifier that is NOT part of the binding must be up (Ctrl+T is not Ctrl+Shift+T).
        /// A plain-key binding (mods 0) stays "down whenever the key is down", as before.</summary>
        public static bool IsExactComboDown(int vk, int mods, Func<int, bool> isDown)
        {
            if (!IsComboDown(vk, mods, isDown)) return false;
            int m = KeyBindings.NormalizeMods(vk, mods);
            if (m == 0) return true;
            m |= KeyBindings.ModBitOf(vk); // the key itself may be a modifier key
            if ((m & KeyBindings.ModCtrl) == 0 && isDown(VkControl)) return false;
            if ((m & KeyBindings.ModShift) == 0 && isDown(VkShift)) return false;
            if ((m & KeyBindings.ModAlt) == 0 && isDown(VkMenu)) return false;
            return true;
        }

        /// <summary>One action's binding (key + 组合键 modifiers), e.g. the 开关准星 key for the overlay's F12 toggle.</summary>
        public static bool IsActionDown(KeyBindings k, int action, Func<int, bool> isDown)
        {
            return IsComboDown(k.Get(action), k.GetMods(action), isDown);
        }

        /// <summary>Reads every binding through isDown (GetAsyncKeyState in the app, a fake in tests).
        /// v4.0: 前后左右 are always W/S/A/D; bindings may be 组合键; while a 组合键 binding whose key is W/A/S/D is down,
        /// that movement key reads as NOT pressed (右侧身 = Ctrl+D leans right and the ring does not move right).</summary>
        public static InputState ReadInput(KeyBindings k, Func<int, bool> isDown)
        {
            InputState i = new InputState();
            bool w = isDown(KeyBindings.VkW), s = isDown(KeyBindings.VkS), a = isDown(KeyBindings.VkA), d = isDown(KeyBindings.VkD);
            foreach (int act in KeyBindings.RebindableActions)
            {
                int vk = k.Get(act);
                int mods = KeyBindings.NormalizeMods(vk, k.GetMods(act));
                if (mods == 0) continue;
                if (vk != KeyBindings.VkW && vk != KeyBindings.VkS && vk != KeyBindings.VkA && vk != KeyBindings.VkD) continue;
                if (!IsComboDown(vk, mods, isDown)) continue;
                if (vk == KeyBindings.VkW) w = false;
                else if (vk == KeyBindings.VkS) s = false;
                else if (vk == KeyBindings.VkA) a = false;
                else d = false;
            }
            i.Fwd = w; i.Back = s; i.Left = a; i.Right = d;
            i.LeanL = IsActionDown(k, KeyBindings.ActionLeanLeft, isDown); i.LeanR = IsActionDown(k, KeyBindings.ActionLeanRight, isDown);
            i.Fire = IsActionDown(k, KeyBindings.ActionFire, isDown); i.Ads = IsActionDown(k, KeyBindings.ActionAds, isDown);
            i.FreeLook = IsActionDown(k, KeyBindings.ActionFreeLook, isDown);
            i.HandSwitch = IsActionDown(k, KeyBindings.ActionHandSwitch, isDown);
            i.Jump = IsActionDown(k, KeyBindings.ActionJump, isDown);
            // v5.1 (W25 for W21, QA W32): the game's 切换战术设备模式 is EXACTLY Ctrl+T; Ctrl+Shift+T / Ctrl+Alt+T are other game
            // keys, so boost needs the binding's modifiers and no others
            i.Boost = IsExactComboDown(k.Get(KeyBindings.ActionBoost), k.GetMods(KeyBindings.ActionBoost), isDown);
            i.Tab = isDown(VkTab); i.Esc = isDown(VkEscape);
            i.Cancel = i.Tab || i.Esc;
            i.Mod = isDown(VkMenu) || isDown(VkControl);
            i.Shift = isDown(VkShift);
            i.Actions = AdsActionTracker.Read(k, isDown);
            return i;
        }

        /// <summary>v5.1 (W21): ReadInput plus the keys kept on GlobalSettings: 丢雷键 and 换弹键 (plain VK codes, no 组合键). Callers
        /// that read live keys for the engine (overlay, dashboard, tutorial) should use this one. R3: no weapon keys.</summary>
        public static InputState ReadInput(GlobalSettings g, Func<int, bool> isDown)
        {
            InputState i = ReadInput(g.Keys, isDown);
            i.Grenade = g.GrenadeKey > 0 && isDown(g.GrenadeKey);
            i.Actions.DrawGrenade = g.Keys.WeaponAdsOn && i.Grenade;
            i.Reload = g.AmmoReloadKey > 0 && isDown(g.AmmoReloadKey);
            return i;
        }

        /// <summary>Direction index from the four movement keys. Opposite keys cancel.</summary>
        public static int DirIndex(InputState i)
        {
            int x = (i.Right ? 1 : 0) - (i.Left ? 1 : 0);
            int f = (i.Fwd ? 1 : 0) - (i.Back ? 1 : 0);
            return DirFromSigns(f, x);
        }

        /// <summary>f: +1 W / -1 S; x: +1 D / -1 A. Same table as DirIndex.</summary>
        public static int DirFromSigns(int f, int x)
        {
            if (f == 1 && x == 0) return 0;   // W
            if (f == -1 && x == 0) return 1;  // S
            if (f == 0 && x == -1) return 2;  // A
            if (f == 0 && x == 1) return 3;   // D
            if (f == 1 && x == -1) return 4;  // WA
            if (f == 1 && x == 1) return 5;   // WD
            if (f == -1 && x == -1) return 6; // SA
            if (f == -1 && x == 1) return 7;  // SD
            return -1;
        }

        /// <summary>1 - e^(-dt/τ) with τ = ms/3000 s (≈95 % after 'ms'); 1 (instant) when ms ≤ 0.</summary>
        private static double Ease(double dt, double ms)
        {
            if (ms <= 0) return 1.0;
            double tau = ms / 3000.0;
            return 1.0 - Math.Exp(-dt / tau);
        }

        private static InputState Synthetic(PreviewMode pm, double t, double jumpPeriodMs)
        {
            InputState s = new InputState();
            bool firstHalf = (t % 2400.0) < 1200.0;
            switch (pm)
            {
                case PreviewMode.DirW: s.Fwd = true; break;
                case PreviewMode.DirS: s.Back = true; break;
                case PreviewMode.DirA: s.Left = true; break;
                case PreviewMode.DirD: s.Right = true; break;
                case PreviewMode.DirWA: s.Fwd = true; s.Left = true; break;
                case PreviewMode.DirWD: s.Fwd = true; s.Right = true; break;
                case PreviewMode.DirSA: s.Back = true; s.Left = true; break;
                case PreviewMode.DirSD: s.Back = true; s.Right = true; break;
                case PreviewMode.RecoilMax: s.Fire = true; break;
                case PreviewMode.LeanQ: s.LeanL = true; break;
                case PreviewMode.LeanE: s.LeanR = true; break;
                case PreviewMode.TurnAD: if (firstHalf) s.Left = true; else s.Right = true; break;
                case PreviewMode.TurnWS: if (firstHalf) s.Fwd = true; else s.Back = true; break;
                case PreviewMode.JumpStand:
                    {
                        // stand 500 ms, then a 100 ms Space press; one jump every 总时长 + 500 ms
                        double ph = t % jumpPeriodMs;
                        s.Jump = ph >= 500 && ph < 600;
                        break;
                    }
                default: break; // Static, HandFlip, BoostStand: nothing
            }
            s.Ads = false;
            return s;
        }

        /// <summary>Movement target of one axis for a direction with one hand's values. v3.0: lean + move is always
        /// additive (the 侧身+移动 combos are gone), so the lean target no longer changes the movement target.</summary>
        private static double TargetIn(HandView v, int axis, int dir, int leanT)
        {
            if (dir < 0) return 0.0;
            return axis == 0 ? v.DX[dir] : v.DY[dir];
        }

        private static double Mix(double a, double b, double w) { return a + (b - a) * w; }

        /// <summary>Live axis target (current values, current hand blend).</summary>
        private double AxisTarget(int axis, int dir, int leanT)
        {
            return Mix(TargetIn(view0, axis, dir, leanT), TargetIn(view1, axis, dir, leanT), blend);
        }

        /// <summary>
        /// 换手 tracking from the REAL key (also during previews, 开镜 and 自由视角). 切换: every press flips; 按住: 换手 while held.
        /// Our convention (not game behaviour): switching the ring back on resets to 正常手.
        /// </summary>
        private void UpdateHand(bool key, GlobalSettings g, bool ringOnEdge)
        {
            bool edge = key && !prevHandKey;
            prevHandKey = key;
            if (ringOnEdge) liveSwitched = false;
            if (!g.HandEnabled) { liveSwitched = false; return; }
            if (g.HandMode == "hold") liveSwitched = key;
            else if (edge) liveSwitched = !liveSwitched;
        }

        /// <summary>
        /// 强化准星 (v3.0) from the REAL key, in either hand: every press edge toggles. Switching the ring on (F12 off -> on)
        /// resets it to off, like the hand; a profile switch does not. ☑ 启用 off = never boosted.
        /// v5.1 (W21, decision 3 as corrected by Leo 20 Nov): the key is the game's 切换战术设备模式 key (Keys.Boost + BoostMods,
        /// default Ctrl+T); T alone (device on/off) does nothing because a 组合键 binding needs its Ctrl. BoostToggle false = 按住:
        /// boosted while held. Leo round 2 (R3): weapon keys do nothing to it.
        /// </summary>
        private void UpdateBoost(bool key, GlobalSettings g, bool ringOnEdge)
        {
            bool edge = key && !prevBoostKey;
            prevBoostKey = key;
            if (ringOnEdge) liveBoost = false;
            if (!g.BoostEnabled) { liveBoost = false; return; }
            if (!g.BoostToggle) liveBoost = key;
            else if (edge) liveBoost = !liveBoost;
        }

        /// <summary>v5.1 (W21, decision 2): 丢雷隐藏 toggle from the REAL key. Each press flips hidden / shown; it never comes back
        /// by itself; F12 reset (ring switched on) shows it; GrenadeHideOn off = never hidden.</summary>
        private void UpdateGrenade(bool key, GlobalSettings g, bool ringOnEdge)
        {
            bool edge = key && !prevGrenadeKey;
            prevGrenadeKey = key;
            if (ringOnEdge) grenadeHidden = false;
            if (!g.GrenadeHideOn) { grenadeHidden = false; return; }
            if (edge) grenadeHidden = !grenadeHidden;
        }

        /// <summary>Largest |target| of this axis over the 8 directions (current hand blend): the "full speed" offset.</summary>
        private double FullMag(int axis)
        {
            double m = 0;
            for (int d = 0; d < Profile.DirCount; d++)
            {
                double v = Math.Abs(AxisTarget(axis, d, 0));
                if (v > m) m = v;
            }
            return m;
        }

        /// <summary>
        /// v5.1 (W21, decision 7): a new travel of one axis from where the ring is (x) to newT, along the ONE slow-start curve
        /// (T = 总时长). The offset stands for the character's speed, so (V51-RESEARCH §1, "decelerate then accelerate"):
        /// - out (|newT| ≥ |x|, same side or from 0): continue up the ramp from where x already is (entry u0 with
        ///   Progress(u0) = |x| / |newT|; from rest u0 = 0 = exactly the v5.0.2 travel).
        /// - back (|newT| &lt; |x|, same side or to 0): down the ramp in the time it took to get there
        ///   (T × (Pinv(|x|/F) − Pinv(|newT|/F)), F = the ramp's full offset) × ReturnTimePct / 100: a short tap moves a little
        ///   and returns as fast (100 %).
        /// - other side (A→D): first back to 0 like a release, rest ReversePauseMs at 0, then out from rest with the full curve;
        ///   never a jump; total ≥ ReverseMinMs (the first leg is stretched when needed).
        /// R4 tunables (settings): TapThresholdMs (短按 label only), ReverseMinMs, ReturnTimePct, ReversePauseMs.
        /// X13: on the Y axis (W/S) the Ws* copies of these four are used instead.
        /// v5.1.1 (X4, Leo B6, W A S D spam drifted to the full offset): every way back runs DOWN the ramp (u falls linearly,
        /// the outward travel played backwards; before, it started slowly and the next press climbed again from high up), and a
        /// press is undone in at most its own held time (BackMs), so rapid alternation stays near rest and never builds up.
        /// </summary>
        private void StartLeg(int a, double oldT, double newT, double T, double[] speeds, int sNew)
        {
            if (plainMove) { StartPlainLeg(a, oldT, newT, T, speeds, sNew); return; } // X25 「短按和换向」 off
            double x = pos[a];
            double ax = Math.Abs(x), an = Math.Abs(newT);
            // X12: the opposite key of this axis while the position is still on the other key's ramp = a reversal (to rest,
            // then out), also when both offsets lie on the same side of the rest point
            bool keyRev = sNew != 0 && sideSign[a] == -sNew && x != 0 && an > 0;
            if (an < Math.Abs(oldT) || (oldT != 0 && (oldT > 0) != (newT > 0)) || keyRev)
            {
                // a press that was still on its way out when let go (or reversed) before 短按 threshold = 短按
                LastTap = outward[a] && moving[a] && pressMs[a] < tapMs[a];
                if (LastTap) TapCount++;
            }
            // X4 (B6): the press that is being undone was held this long (only when the last leg on this axis went outward)
            double capMs = lastOut[a] ? holdMs[a] : double.PositiveInfinity;
            // a real hold (reached its target and held at least 总时长) keeps the v5.1 way back (slow start, time it took)
            bool held = lastOut[a] && !moving[a] && x != 0 && T > 0 && holdMs[a] >= T;
            if (held) capMs = double.PositiveInfinity; // X19: never binds after a real hold (v5.2: cap >= full there), so 回正时间 is not cut
            travelMs[a] = 0; moving[a] = true; from[a] = x;
            legPause[a] = 0; legDown[a] = false; legUa[a] = 0; legUb[a] = 0;
            legOutMul[a] = 1.0; legRet[a] = false; legAlt[a] = false; // X19
            if (!(T > 0)) { legDur[a] = 0; legU0[a] = 0; legToZero[a] = false; outward[a] = false; refMag[a] = an; lastOut[a] = an > ax; holdMs[a] = 0; sideSign[a] = an > 0 ? sNew : 0; return; }
            double F = Math.Max(refMag[a], ax);
            bool cross = (x > 0 && newT < 0) || (x < 0 && newT > 0) || keyRev;
            // X19: after a real hold with 回正曲线 on, the way back runs over 回正时间 instead of 总时长
            double Tb = held && retOwn[a] ? retMs[a] : T;
            if (cross)
            {
                legToZero[a] = true; legU0[a] = 0; outward[a] = false; lastOut[a] = false; pendSign[a] = sNew;
                double ux = F > 0 ? MotionCurve.ProgressInverse(speeds, ax / F) : 0;
                double d1 = BackMs(a, returnScale[a] * Tb * ux, capMs);
                // X19 「短按后换向」/「长按后换向」: 减速回去时间 %, 中间多停, 加速出去时间 % (defaults ×1 / +0 / ×1 = v5.2)
                int rk = a * 2 + (held ? 1 : 0);
                if (revBackMul[rk] != 1.0) d1 *= revBackMul[rk];
                legOutMul[a] = revOutMul[rk];
                double Tout = legOutMul[a] != 1.0 ? T * legOutMul[a] : T;
                legDown[a] = !held; legUa[a] = ux; legUb[a] = 0;
                legRet[a] = held && retOwn[a];
                pendAlt[a] = !held;
                legPause[a] = reversePauseMs[a];
                if (revPause[rk] != 0) legPause[a] += revPause[rk];
                if (d1 + legPause[a] + Tout < reverseMinMs[a]) d1 = reverseMinMs[a] - legPause[a] - Tout;
                legDur[a] = d1;
                refMag[a] = F;
                sinceBackMs[a] = 0;
            }
            else if (an >= ax)
            {
                legToZero[a] = false;
                legU0[a] = an > 0 ? MotionCurve.ProgressInverse(speeds, ax / an) : 0;
                legDur[a] = T * (1 - legU0[a]);
                refMag[a] = an; outward[a] = an > 0; pressMs[a] = 0;
                lastOut[a] = an > 0; holdMs[a] = 0;
                sideSign[a] = an > 0 ? sNew : 0;
                legAlt[a] = an > 0 && sinceBackMs[a] < altWin[a]; // X19: a press right after a way back = 来回快按
            }
            else
            {
                legToZero[a] = false; legU0[a] = 0; outward[a] = false; lastOut[a] = false;
                double ux = F > 0 ? MotionCurve.ProgressInverse(speeds, ax / F) : 0, un = F > 0 ? MotionCurve.ProgressInverse(speeds, an / F) : 0;
                legDur[a] = F > 0 ? BackMs(a, returnScale[a] * Tb * (ux - un), capMs) : 0;
                if (!held && tapBackMul[a] != 1.0) legDur[a] *= tapBackMul[a]; // X19 短按回去时间 %
                legDown[a] = !held; legUa[a] = ux; legUb[a] = un;
                legRet[a] = held && retOwn[a];
                refMag[a] = F;
                sinceBackMs[a] = 0;
            }
        }

        /// <summary>X25 (Leo 30 Nov 2026) 「短按和换向」 off = plain movement, no 短按 / 换向 rules (短按阈值, 换向最短时间, 回程时间, 换向停顿 and
        /// the 「短按和来回快按」「长按后换向」 groups do nothing):
        /// - a press let go (or made smaller on the same side) while it is still on its way out keeps going to its target first
        ///   (a short tap travels like a hold), then goes back like after a hold;
        /// - out (same side, bigger): up the ramp from where it is, as always;
        /// - back (smaller / let go after it arrived): the move curve (or the 回正曲线) over 总时长 (回正时间) × the part of the ramp to undo;
        /// - other side (A↔D, W↔S): one leg straight from where it is to the new target over 总时长, no stop at 0.</summary>
        private void StartPlainLeg(int a, double oldT, double newT, double T, double[] speeds, int sNew)
        {
            double x = pos[a];
            double ax = Math.Abs(x), an = Math.Abs(newT);
            bool keyRev = sNew != 0 && sideSign[a] == -sNew && x != 0 && an > 0;
            bool cross = (x > 0 && newT < 0) || (x < 0 && newT > 0) || keyRev;
            if (latchOn[a])
            {
                if (newT == latchT[a]) { latchOn[a] = false; return; } // pressed again: the running leg already goes there
                if (!cross && an < Math.Abs(latchT[a])) return;       // still smaller: keep going out first
                latchOn[a] = false;
            }
            else if (moving[a] && outward[a] && !legToZero[a] && !cross && an < Math.Abs(oldT))
            {
                latchOn[a] = true; latchT[a] = oldT; // let go while on the way out: finish the way out first
                return;
            }
            travelMs[a] = 0; moving[a] = true; from[a] = x;
            legPause[a] = 0; legDown[a] = false; legUa[a] = 0; legUb[a] = 0; legToZero[a] = false;
            legOutMul[a] = 1.0; legRet[a] = false; legAlt[a] = false; pendAlt[a] = false;
            holdMs[a] = 0; lastOut[a] = false; sinceBackMs[a] = 1e9;
            if (!(T > 0)) { legDur[a] = 0; legU0[a] = 0; outward[a] = false; refMag[a] = an; sideSign[a] = an > 0 ? sNew : 0; return; }
            if (cross)
            {
                legU0[a] = 0; legDur[a] = T; // straight to the other side, the full curve
                refMag[a] = an; outward[a] = an > 0; pressMs[a] = 0; sideSign[a] = an > 0 ? sNew : 0;
            }
            else if (an >= ax)
            {
                legU0[a] = an > 0 ? MotionCurve.ProgressInverse(speeds, ax / an) : 0;
                legDur[a] = T * (1 - legU0[a]);
                refMag[a] = an; outward[a] = an > 0; pressMs[a] = 0; sideSign[a] = an > 0 ? sNew : 0;
            }
            else
            {
                // back like after a hold (v5.1 way back, 回正曲线 when on), no 回程时间
                double F = Math.Max(refMag[a], ax);
                double ux = F > 0 ? MotionCurve.ProgressInverse(speeds, ax / F) : 0, un = F > 0 ? MotionCurve.ProgressInverse(speeds, an / F) : 0;
                double Tb = retOwn[a] ? retMs[a] : T;
                legU0[a] = 0; legDur[a] = Tb * (ux - un);
                legRet[a] = retOwn[a];
                refMag[a] = F; outward[a] = false;
                if (an == 0) sideSign[a] = 0;
            }
        }

        /// <summary>X4 (B6): time of a way back. full = the normal time (down the ramp in the time it took to get there ×
        /// ReturnTimePct); a press held only heldMs is undone in heldMs × ReturnTimePct (no build-up from rapid alternation),
        /// but never faster than AltReturnMaxSpeed × the normal speed. A single press from rest: heldMs = its own time = full.</summary>
        private double BackMs(int a, double full, double heldMs)
        {
            double cap = returnScale[a] * heldMs;
            if (!(cap < full)) return full;
            return Math.Max(cap, full / altMax[a]); // X19: 回去最快倍数 (default AltReturnMaxSpeed)
        }

        /// <summary>One frame of the current leg (travelMs already advanced). target = the live axis target.</summary>
        private void AdvanceLeg(int a, double target, double T, double[] speeds)
        {
            if (legToZero[a])
            {
                double d1 = legDur[a];
                if (d1 > 0 && travelMs[a] < d1)
                {
                    if (legDown[a])
                    {
                        // X4 (B6): down the ramp, u = legUa -> 0 (the outward travel played backwards)
                        double pa = MotionCurve.Progress(speeds, legUa[a]);
                        double pu = MotionCurve.Progress(speeds, legUa[a] * (1 - travelMs[a] / d1));
                        legC[a] = pa > 0 ? 1 - pu / pa : 1;
                    }
                    else legC[a] = MotionCurve.Progress(legRet[a] ? retSpeeds[a] : speeds, travelMs[a] / d1); // after a real hold: as v5.1 (X19: or the 回正曲线)
                    pos[a] = from[a] * (1 - legC[a]);
                    return;
                }
                // R4: rest at 0 for ReversePauseMs (LegStart = from, LegEnd = 0, curve 1 -> exactly 0)
                double tz = d1 > 0 ? travelMs[a] - d1 : travelMs[a];
                if (tz < legPause[a]) { legC[a] = 1; pos[a] = 0; return; }
                // back at 0: out the other way from rest with the full curve (the left-over time of this frame counts)
                double over = tz - legPause[a];
                legPause[a] = 0;
                legToZero[a] = false; from[a] = 0; legU0[a] = 0; legDur[a] = T > 0 ? (legOutMul[a] != 1.0 ? T * legOutMul[a] : T) : 0; legDown[a] = false;
                legRet[a] = false; legAlt[a] = target != 0 && pendAlt[a] && altWin[a] > 0; pendAlt[a] = false; // X19
                refMag[a] = Math.Abs(target); outward[a] = target != 0; pressMs[a] = over; travelMs[a] = over;
                lastOut[a] = target != 0; holdMs[a] = over;
                sideSign[a] = target != 0 ? pendSign[a] : 0;
            }
            double dur = legDur[a];
            if (!(dur > 0) || travelMs[a] >= dur)
            {
                moving[a] = false; pos[a] = target; outward[a] = false; legC[a] = 1;
                if (target != 0) refMag[a] = Math.Abs(target);
                else sideSign[a] = 0; // X12: back at rest
                return;
            }
            if (legDown[a])
            {
                // X4 (B6): down the ramp from legUa to legUb (back toward 0 on the same side)
                double pa = MotionCurve.Progress(speeds, legUa[a]), pb = MotionCurve.Progress(speeds, legUb[a]);
                double pu = MotionCurve.Progress(speeds, legUa[a] + (legUb[a] - legUa[a]) * (travelMs[a] / dur));
                legC[a] = pa > pb ? (pa - pu) / (pa - pb) : 1;
            }
            else if (legRet[a]) legC[a] = MotionCurve.Progress(retSpeeds[a], travelMs[a] / dur); // X19: 回正曲线 (legU0 = 0 here)
            else legC[a] = MotionCurve.ProgressFrom(speeds, legU0[a], travelMs[a] / dur);
            pos[a] = from[a] + (target - from[a]) * legC[a];
        }

        public void Update(double dt, InputState input, Profile p, GlobalSettings g, PreviewMode pm, double previewSpeed)
        {
            bool preview = pm != PreviewMode.Live;
            if (pm != prevPm) { previewMs = 0; prevPm = pm; jumpOn = false; jumpT = 0; }
            // v3.0: while 只在塔科夫前台时显示 is on and the game is not in front, no live key counts as pressed.
            ReadTuning(g); // R4: 短按 / 换向 tunables from the settings
            ReadCurveTuning(p); // X19: per-axis 回正曲线 / 来回快按 / 换向 tunables from the profile's curves
            bool keysLive = FocusGate.KeysLive(g.OnlyWhenGameFocused, GameFocused);
            if (!keysLive) input = new InputState();
            // v4.0: keys already held when the game comes back to front are NOT a new press (like PR #2's preview->实时 rule):
            // no 开镜 / 侧身 / 换手 / 强化 toggle, no 冲刺 cancel, no fire kick, no jump on that frame.
            bool focusRegained = keysLive && !prevKeysLive;
            prevKeysLive = keysLive;
            bool realHandKey = input.HandSwitch;
            bool realBoostKey = input.Boost;
            InputState live = input; // v5.1: 丢雷 / weapon / ammo always follow the REAL keys, also during previews
            if (focusRegained)
            {
                prevHandKey = realHandKey; prevBoostKey = realBoostKey;
                prevGrenadeKey = live.Grenade;
                Ammo.SyncKeys(live.Fire, live.Reload);
            }
            bool ringOnEdge = g.Enabled && !prevEnabled;

            // 新版已有的回焦、预览和 F12 边界继续生效，倒数使用未经限幅的真实秒数。
            if (ringOnEdge) adsActions.Reset();
            adsActions.Update(live.Actions, g, preview || focusRegained || prevPreview != preview, preview, dt);

            double realDtMs = double.IsNaN(dt) || dt < 0 ? 0 : Math.Min(dt, 0.1) * 1000.0; // v5.1: ammo runs in real time
            // Preview: synthetic input, slow motion.
            if (preview)
            {
                double sp = previewSpeed;
                if (double.IsNaN(sp) || sp < 0.1) sp = 0.1;
                if (sp > 1.0) sp = 1.0;
                dt *= sp;
                input = Synthetic(pm, previewMs, (p.Jump != null ? p.Jump.TotalMs : 700) + 500);
            }
            if (prevPreview != preview)
            {
                // Avoid a spurious toggle/fire edge when switching between preview and live input.
                prev = input;
                // v5.0.2 (W16, BRUTE P3-6): the LeanQ / LeanE previews hold Q / E from their first frame, so in 侧身方式 切换
                // the first preview frame must be a press edge (else the toggle never latches and the preview shows no lean).
                if (preview) { prev.LeanL = false; prev.LeanR = false; }
                prevPreview = preview;
            }
            else if (focusRegained && !preview) prev = input;
            if (double.IsNaN(dt) || dt < 0) dt = 0;
            if (dt > 0.1) dt = 0.1;

            double dtMs = dt * 1000.0;
            if (preview) previewMs += dtMs;

            // 冲刺 = Shift + W (W after the opposite-key filter and 组合键 suppression); its rising edge cancels.
            bool sprintEdge = input.Shift && input.Fwd && !(prev.Shift && prev.Fwd);
            leanCancelled = false; adsSprintCancelled = false;

            // Lean target
            if (g.LeanMode == "toggle")
            {
                // v4.0: switching the ring on (开关键 pressed twice) also clears a latched 切换 lean, like 正常手 / 强化.
                if (ringOnEdge) leanTarget = 0;
                if (input.LeanL && !prev.LeanL) leanTarget = (leanTarget == -1 ? 0 : -1);
                if (input.LeanR && !prev.LeanR) leanTarget = (leanTarget == 1 ? 0 : 1);
                // v4.0 冲刺取消侧身 (toggle only): wins over a same-frame Q/E press, like 冲刺取消开镜.
                if (g.LeanCancelSprint && sprintEdge)
                {
                    leanCancelled = leanTarget != 0;
                    leanTarget = 0;
                }
            }
            else
            {
                if (input.LeanL && !input.LeanR) leanTarget = -1;
                else if (input.LeanR && !input.LeanL) leanTarget = 1;
                else leanTarget = 0;
            }

            // 换手: tracked hand, hand shown (previews use the hand being edited), smoothstep blend.
            // 跳跃 (v2.4.3): a press edge starts the jump clock; presses during a jump are ignored (no double jump —
            // our assumption, UNVERIFIED). The clock keeps running while hidden; switching the ring on resets it.
            if (ringOnEdge) { jumpOn = false; jumpT = 0; }
            JumpSettings js = p.Jump;
            bool jumpOk = js != null && js.Enabled && js.TotalMs > 0;
            if (!jumpOk) jumpOn = false;
            else
            {
                // v5.1.1 (X16): 松开时触发 = the release edge starts it instead (holding never retriggers). A release caused
                // by the game losing focus (input forced to all-up) is not a key release, so it does not count.
                bool jumpEdge = js.OnRelease ? (!input.Jump && prev.Jump && (preview || keysLive)) : (input.Jump && !prev.Jump);
                if (jumpEdge && !jumpOn) { jumpOn = true; jumpT = 0; }
                if (jumpOn) { jumpT += dtMs; if (jumpT >= js.TotalMs) { jumpOn = false; jumpT = 0; } }
            }
            JumpOffset = jumpOn ? JumpPath.Offset(js, jumpT) : 0.0;

            UpdateHand(realHandKey, g, ringOnEdge);
            UpdateBoost(realBoostKey, g, ringOnEdge);
            UpdateGrenade(live.Grenade, g, ringOnEdge);
            prevEnabled = g.Enabled;
            boostShown = preview ? pm == PreviewMode.BoostStand : liveBoost;
            int edit = g.EditHand == 1 ? 1 : 0;
            int want;
            if (!preview) want = liveSwitched ? 1 : 0;
            else if (pm == PreviewMode.HandFlip) want = ((previewMs % 2400.0) < 1200.0) ? edit : 1 - edit;
            else want = edit;
            handTarget = want;
            if (want != blendTo) { blendFrom = blend; blendTo = want; blendT = 0; }
            // v4.1 (BRUTE40, Leo 17 Nov): 开关键 pressed twice = full reset SNAPS back to 正常手 (no 换手过渡 slide).
            if (ringOnEdge && !preview) { blend = want; blendFrom = want; blendTo = want; blendT = Math.Max(0.0, p.HandSwitchMs); }
            blendT += dtMs;
            if (p.HandSwitchMs <= 0 || blendT >= p.HandSwitchMs) blend = blendTo;
            else
            {
                double u = blendT / p.HandSwitchMs;
                blend = blendFrom + (blendTo - blendFrom) * (u * u * (3 - 2 * u));
            }
            p.FillView(0, view0);
            p.FillView(1, view1);

            // Movement: one travel per axis along its speed curve.
            int rawX = (input.Right ? 1 : 0) - (input.Left ? 1 : 0);
            int rawF = (input.Fwd ? 1 : 0) - (input.Back ? 1 : 0);
            int dir = DirFromSigns(rawF, rawX);
            int lt = (int)leanTarget;
            plainMove = !p.TapRevOn; // X25 「短按和换向」 off
            if (dir != prevDir || lt != prevLean)
            {
                for (int a = 0; a < 2; a++)
                {
                    // Only a key change that changes THIS axis's target restarts it, from where the ring is.
                    double oldT = AxisTarget(a, prevDir, prevLean), newT = AxisTarget(a, dir, lt);
                    if (oldT != newT)
                    {
                        StartLeg(a, oldT, newT, moveMs[a], moveSp[a], a == 0 ? rawX : rawF); // X21: the effective curve
                    }
                }
                prevDir = dir; prevLean = lt;
            }
            curDir = dir;
            double level = 0;
            bool anyFull = false;
            for (int a = 0; a < 2; a++)
            {
                double total = moveMs[a]; // X21: the effective curve (0 without a curve, as before)
                double target = AxisTarget(a, dir, lt);
                if (latchOn[a] && !plainMove) latchOn[a] = false; // X25: switched back on
                if (latchOn[a]) target = latchT[a]; // X25 plain movement: the way out finishes first
                liveTarget[a] = target;
                holdMs[a] += dtMs; // X4 (B6): time since this axis's last outward press began
                sinceBackMs[a] += dtMs; // X19
                if (moving[a])
                {
                    double adv = dtMs;
                    // X19 来回快按幅度: the first altWin ms of a 来回快按 press climb at altDamp of the normal speed (100 % = skipped)
                    if (legAlt[a] && outward[a] && altDamp[a] < 1.0 && pressMs[a] < altWin[a])
                    {
                        double inWin = Math.Min(dtMs, altWin[a] - pressMs[a]);
                        adv = dtMs - inWin + inWin * altDamp[a];
                    }
                    travelMs[a] += adv;
                    if (outward[a]) pressMs[a] += dtMs;
                    AdvanceLeg(a, target, total, moveSp[a]);
                    if (latchOn[a] && !moving[a])
                    {
                        // X25: the way out arrived; now the change that waited (let go / smaller) starts from here
                        latchOn[a] = false;
                        double real = AxisTarget(a, dir, lt);
                        liveTarget[a] = real;
                        if (real != target) StartLeg(a, target, real, total, moveSp[a], a == 0 ? rawX : rawF);
                    }
                }
                else pos[a] = target;
                double full = FullMag(a);
                if (full > 0) { anyFull = true; double lv = Math.Abs(pos[a]) / full; if (lv > level) level = lv; }
            }
            if (!anyFull) level = dir >= 0 ? 1.0 : 0.0;
            MoveLevel = level > 1 ? 1 : level;

            if (p.LeanTapRevOn)
            {
                // X25 「侧头短按和换向」: 短按 / Q<->E as the movement; otherwise exactly the two lines below
                leanProf = p;
                lean = leanTapRev.Step(dt, lean, leanTarget, p.LeanTapThresholdMs, p.LeanReverseMinMs, p.LeanReturnTimePct, p.LeanReversePauseMs,
                    p.LeanCurveOn, p.LeanCurveMs, p.LeanCurveSpeeds, p.LeanMs, leanBase);
            }
            else if (p.LeanCurveOn) lean = leanCurve.Step(dtMs, lean, leanTarget, p.LeanCurveMs, p.LeanCurveSpeeds); // X22 侧头加速曲线
            else lean += (leanTarget - lean) * Ease(dt, p.LeanMs);
            if (ringOnEdge && !preview) lean = leanTarget; // v4.1: the reset also snaps the lean (no 侧身过渡 slide)
            double lx, ly;
            if (lean < 0) { lx = -lean * Mix(view0.QX, view1.QX, blend); ly = -lean * Mix(view0.QY, view1.QY, blend); }
            else { lx = lean * Mix(view0.EX, view1.EX, blend); ly = lean * Mix(view0.EY, view1.EY, blend); }
            // X14 (Leo 21 Nov 2026) 站立侧身: with 「和移动时一样」 off, leaning with NO move key goes to StandLeanQ/E (from the screen
            // centre, like the lean); with a move key the normal lean above applies exactly. Between them: smoothstep of
            // standLeanU, which runs over the longer move 总时长. Flag on: this block never runs (bit-identical to before).
            {
                double slT = curDir >= 0 ? 1.0 : 0.0;
                double slMs = Math.Max(moveMs[0], moveMs[1]); // X21: the effective curves
                if (pm == PreviewMode.LeanQ || pm == PreviewMode.LeanE) standLeanU = 1; // the 侧身 previews keep showing the normal lean
                else if ((ringOnEdge && !preview) || !(slMs > 0)) standLeanU = slT;
                else if (slT > standLeanU) standLeanU = Math.Min(1.0, standLeanU + dtMs / slMs);
                else if (slT < standLeanU) standLeanU = Math.Max(0.0, standLeanU - dtMs / slMs);
            }
            if (view0.StandLeanOn && standLeanU < 1)
            {
                double m = standLeanU * standLeanU * (3 - 2 * standLeanU);
                double sx, sy;
                if (lean < 0) { sx = -lean * Mix(view0.SQX, view1.SQX, blend); sy = -lean * Mix(view0.SQY, view1.SQY, blend); }
                else { sx = lean * Mix(view0.SEX, view1.SEX, blend); sy = lean * Mix(view0.SEY, view1.SEY, blend); }
                if (m <= 0) { lx = sx; ly = sy; }
                else { lx = sx + (lx - sx) * m; ly = sy + (ly - sy) * m; }
            }

            // ADS
            // v3.2: (1) 开镜键是右键 and Alt/Ctrl is held at the press -> 切倍率/切瞄具, not 开镜 (the whole press is
            // ignored, also if Alt/Ctrl is let go first). (2) 点一下切换: Tab/Esc (背包/菜单) clears the 开镜 latch.
            // (3) Switching the ring on (F12) clears it too. Game behaviour behind (1)/(2) is from a bug report, UNVERIFIED.
            if (ringOnEdge) adsToggled = false;
            bool adsEdge = input.Ads && !prev.Ads;
            // v4.0: only a plain 右键 binding (no 组合键) uses the Alt/Ctrl rule; Ctrl+右键 bound on purpose is a real 开镜.
            if (adsEdge) adsPressBlocked = g.AdsIgnoreAltCtrl && g.Keys != null && g.Keys.Ads == VkRButton && g.Keys.AdsMods == 0 && input.Mod;
            // v4.1 (BRUTE40 P2-4): only a release seen while keys are live ends the ignored press. Unfocused frames read
            // all keys up, so without keysLive an Alt/Ctrl+右键 held across a focus change came back as 开镜 (按住).
            if (!input.Ads && keysLive) adsPressBlocked = false;
            bool adsActive;
            if (g.AdsMode == "toggle")
            {
                if (adsEdge && !adsPressBlocked) adsToggled = !adsToggled;
                // v4.1 (BRUTE40 P2-3): every Tab or Esc press cancels, also while the other one is held.
                bool cancelEdge = (input.Cancel && !prev.Cancel) || (input.Tab && !prev.Tab) || (input.Esc && !prev.Esc);
                // 默认 Tab/Esc 和自定义取消键共用原有开关，直接构造的旧输入仍兼容。
                bool defaultCancel = g.Keys.CancelAdsKeys != null && g.Keys.CancelAdsKeys.Length == 2 &&
                    g.Keys.CancelAdsKeys[0] == VkTab && g.Keys.CancelAdsKeys[1] == VkEscape;
                if (g.AdsCancelTabEsc && (adsActions.CancelPressed || (defaultCancel && cancelEdge))) adsToggled = false;
                // 前进时新按 Shift 才取消开镜；先按住 Shift 屏息再前进保留开镜。
                if (g.AdsCancelSprint && input.Fwd && input.Shift && !prev.Shift)
                {
                    adsSprintCancelled = adsToggled;
                    adsToggled = false;
                }
                if (adsActions.BlockAds) adsToggled = false;
                adsActive = adsToggled;
            }
            else
            {
                adsActive = input.Ads && !adsPressBlocked;
                adsToggled = false; // v4.1 (BRUTE40 P2-2): no stale 切换 latch survives a switch to 按住 and back
            }
            if (preview) adsActive = false;
            adsActiveOut = adsActive;

            // Recoil. The click kick and the hold rise start RecoilDelayMs after the press, so at the press frame
            // the ring still shows the residual recoil this bullet really carries.
            bool pressEdge = input.Fire && !prev.Fire;
            if (pressEdge) { kickPending = true; sincePressMs = 0; }
            sincePressMs += dtMs;
            double cap = p.RecoilMaxPx;
            if (cap <= 0 || adsActive)
            {
                recoil = 0;
                kickPending = false;
            }
            else
            {
                // Part of this frame spent held AND past the delay rises; the rest falls.
                double riseMs = input.Fire ? Math.Max(0.0, Math.Min(dtMs, sincePressMs - p.RecoilDelayMs)) : 0.0;
                double fallMs = dtMs - riseMs;
                if (fallMs > 0) recoil -= recoil * Ease(fallMs / 1000.0, p.RecoilFallMs);
                if (kickPending && sincePressMs >= p.RecoilDelayMs - 1e-9)
                {
                    recoil += p.RecoilClickKickPx;
                    kickPending = false;
                }
                if (riseMs > 0) recoil += (cap - recoil) * Ease(riseMs / 1000.0, p.RecoilRiseMs);
                if (recoil < 0) recoil = 0;
                if (recoil > cap) recoil = cap;
                if (pm == PreviewMode.RecoilMax) recoil = cap;
            }
            double rx = cap > 0 ? Mix(view0.Drift, view1.Drift, blend) * recoil / cap : 0.0;
            double ry = recoil;

            // Visibility: 开镜 and (optionally) 自由视角 hide the ring; motion keeps running underneath.
            bool freeLookHide = g.HideOnFreeLook && input.FreeLook;
            bool grenadeHide = !preview && grenadeHidden;
            bool visible = FocusGate.Visible(g.Enabled, !preview && (adsActive || freeLookHide || grenadeHidden), g.OnlyWhenGameFocused, GameFocused, OwnForeground);

            // v5.1 (W21) 弹药提示: counted from the REAL keys (previews do not fire). Not counted while 丢雷隐藏 is on
            // (LMB then throws the grenade, UNVERIFIED). Switching the feature on, or F12 reset, = full mag on the main weapon.
            Ammo.Configure(g.AmmoMagSize, g.AmmoRpm, g.AmmoSemi, g.AmmoQuickTapMs, g.AmmoReloadMs, g.AmmoQuickReloadMs); // R2
            if (ringOnEdge || (g.AmmoOn && !prevAmmoOn)) Ammo.Reset();
            prevAmmoOn = g.AmmoOn;
            Ammo.Update(realDtMs, live.Fire && !grenadeHidden, live.Reload);
            AmmoActive = g.AmmoOn; // R3: no weapon switch, the hint shows whenever the feature is on
            Firing = live.Fire && !grenadeHidden;

            if (grenadeHide) Alpha = 0; // 丢雷: hidden in the same frame, no fade (the overlay's one all-zero frame)
            else if (visible)
            {
                if (g.ShowFadeMs <= 0) Alpha = 1;
                else Alpha = Math.Min(1.0, Alpha + dt / (g.ShowFadeMs / 1000.0));
            }
            else
            {
                if (g.HideFadeMs <= 0) Alpha = 0;
                else Alpha = Math.Max(0.0, Alpha - dt / (g.HideFadeMs / 1000.0));
            }

            // Output (UI coords -> screen y-down, in exactly one place). 分辨率换算 s scales every pixel offset.
            double rs = g.ResolutionScale;
            double rsX = g.ResolutionScaleX; // v4.2: X also carries the 画面比例 stretch (== rs when the ratio is native)
            // 站立静止偏移 (v5.1 decision 5: 0 unless StandAsZero; then the new zero, Dirs stored relative to it)
            double standX = Mix(view0.SX, view1.SX, blend), standY = Mix(view0.SY, view1.SY, blend);
            // v5.1.1 (X8, Leo 21 Nov option A): lean (Q/E, 换手 too) counts from the SCREEN CENTRE, as in v5.0.2.
            // Standing still, the 站立 point fades out by k = |侧身| (already eased by 侧身过渡时间, so nothing jumps); moving,
            // the direction itself is the position (Dirs are relative to the stand point), so the stand stays. standStill
            // follows the move keys over the move 总时长. k = 0 -> factor exactly 1.
            // X12 (Leo 21 Nov 2026): recoil does NOT fade the stand point: it rises straight up from the current point (the
            // stand point standing still, the mirrored one after 换手, wherever the movement put it while moving).
            double stillMs = Math.Max(moveMs[0], moveMs[1]); // X21: the effective curves
            double stillT = curDir < 0 ? 1.0 : 0.0;
            if ((ringOnEdge && !preview) || pm == PreviewMode.RecoilMax) standStill = stillT;
            else standStill += (stillT - standStill) * Ease(dt, stillMs);
            if (p.StandAsZero)
            {
                double k = Math.Abs(lean);
                if (k > 1) k = 1;
                double w = 1 - k * standStill;
                standX *= w; standY *= w;
            }
            double uiX = rsX * (pos[0] + lx + rx + standX);
            uiX = ViewScale.FovX(uiX, ViewScale.FovRatio(g), blend); // v5.1.1 (X5): FOV on the final X only (gun side ×1, other side × gameFov/baseFov)
            double sumY = pos[1] + ly + ry + standY;
            if (jumpOn) sumY += JumpOffset; // 跳跃: additive, vertical only, both hands; absent = exactly the v2.4.2 expression
            double uiY = rs * sumY;
            OffsetX = uiX;
            OffsetY = -uiY;
            SetDebug(curDir, lean, ry * rs, uiX, uiY, handTarget == 1, jumpOn, boostShown);

            prev = input;
        }
    }

    /// <summary>
    /// v4.0 PERF: the overlay's "does the raster need redrawing" test without building a string per frame. Watches exactly
    /// the fields RingStyle.Key() covers (OpacityPct and PngMissing excluded; the picture by Png.Id) plus canvas size S and
    /// the sub-pixel centre cx/cy. Changed() compares against the last committed frame and commits; no allocation.
    /// Lives in Motion.cs (a pure file) so tests-v4 compiles it; TestsV4Perf P6 checks it against Key() and RingStyle's fields.
    /// </summary>
    public sealed class RasterChangeDetector
    {
        private bool has;
        private int s;
        private double cx, cy;
        private string shape, gradient, kind, pngId;
        private double diameter, thickness, feather, outerThickness, centerDotSize, crossLength, crossThickness, crossGap,
            dashGapPct, glowPx, glowOpacityPct, rotationDeg, sGap, sLength, sSpread, hole;
        private bool centerDot, crossTop, pngTint;
        private int r1, g1, b1, r2, g2, b2, dashes, sCount;
        private readonly bool colours;

        /// <summary>Compares every field the raster depends on, the two colours included.</summary>
        public RasterChangeDetector() : this(true) { }

        /// <summary>v5.0.2 (W16, AUDIT F6): withColours=false ignores 颜色 / 颜色2 (RasterCache keys a look by its shape and
        /// handles a colour-only change (a 换手颜色 fade) without new key strings).</summary>
        public RasterChangeDetector(bool withColours) { colours = withColours; }

        /// <summary>Forget the last frame: the next Changed() returns true.</summary>
        public void Reset() { has = false; }

        private static bool Eq(double a, double b) { return a == b || (double.IsNaN(a) && double.IsNaN(b)); }

        /// <summary>true when (style, S, cx, cy) differs from the previous call (always true after Reset); then remembers it.</summary>
        public bool Changed(RingStyle p, int S, double cX, double cY)
        {
            string id = p.Png == null ? "" : p.Png.Id;
            if (has && s == S && Eq(cx, cX) && Eq(cy, cY)
                && shape == p.Shape && gradient == p.Gradient && kind == p.Kind && pngId == id
                && Eq(diameter, p.Diameter) && Eq(thickness, p.Thickness) && Eq(feather, p.Feather) && Eq(outerThickness, p.OuterThickness)
                && Eq(centerDotSize, p.CenterDotSize) && Eq(crossLength, p.CrossLength) && Eq(crossThickness, p.CrossThickness)
                && Eq(crossGap, p.CrossGap) && Eq(dashGapPct, p.DashGapPct) && Eq(glowPx, p.GlowPx) && Eq(glowOpacityPct, p.GlowOpacityPct)
                && Eq(rotationDeg, p.RotationDeg) && Eq(sGap, p.SGap) && Eq(sLength, p.SLength) && Eq(sSpread, p.SSpread) && Eq(hole, p.Hole)
                && centerDot == p.CenterDot && crossTop == p.CrossTop && pngTint == p.PngTint
                && (!colours || (r1 == p.R1 && g1 == p.G1 && b1 == p.B1 && r2 == p.R2 && g2 == p.G2 && b2 == p.B2)) && dashes == p.Dashes && sCount == p.SCount)
                return false;
            has = true; s = S; cx = cX; cy = cY;
            shape = p.Shape; gradient = p.Gradient; kind = p.Kind; pngId = id;
            diameter = p.Diameter; thickness = p.Thickness; feather = p.Feather; outerThickness = p.OuterThickness;
            centerDotSize = p.CenterDotSize; crossLength = p.CrossLength; crossThickness = p.CrossThickness; crossGap = p.CrossGap;
            dashGapPct = p.DashGapPct; glowPx = p.GlowPx; glowOpacityPct = p.GlowOpacityPct; rotationDeg = p.RotationDeg;
            sGap = p.SGap; sLength = p.SLength; sSpread = p.SSpread; hole = p.Hole;
            centerDot = p.CenterDot; crossTop = p.CrossTop; pngTint = p.PngTint;
            r1 = p.R1; g1 = p.G1; b1 = p.B1; r2 = p.R2; g2 = p.G2; b2 = p.B2; dashes = p.Dashes; sCount = p.SCount;
            return true;
        }
    }
}
