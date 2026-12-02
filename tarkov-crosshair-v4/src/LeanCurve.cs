// PURE file: only System. Compiles under net48 (C# 5) and net8.0.
// v5.3 (X22, Leo 30 Nov 2026) 侧头加速曲线: the lean (侧身 Q/E, also standing lean and 换手 lean, which all read the one lean
// value) runs along its own 5-point speed curve over LeanCurveMs, with the same evaluator as the 移动曲线 (MotionCurve).
// Model (like the move curve): the lean sits on a ramp u in [0,1] on one side; lean = side × Progress(speeds, u).
//   * lean in (target = the side): u rises by dt / LeanCurveMs (from rest: full lean exactly at LeanCurveMs);
//   * lean out (target 0): the ramp is played backwards, u falls by dt / LeanCurveMs;
//   * Q <-> E switch: one leg from the current lean to the other side along the curve, over LeanCurveMs × distance / 2
//     (full Q to full E = LeanCurveMs).
// A lean changed from outside (curve off, reset snap) is picked up on the next step from where it is.
using System;

namespace TarkovCrosshair
{
    public sealed class LeanCurve
    {
        public const double MinMs = 20;
        public const double MaxMs = 2000;
        /// <summary>Values behind the switch for new profiles and older files (curve off there). The built-in 最新推荐
        /// (LeoDefaultJson) has its own: on, 500 ms, 0 / 75 / 100 / 75 / 0 (Leo 30 Nov 2026).</summary>
        public const double DefaultMs = 300;
        public static double[] DefaultSpeeds() { return new double[] { 0, 25, 50, 75, 100 }; }

        private int side;          // -1 Q, 0 rest, 1 E
        private double u;          // ramp position on 'side'
        private double last;       // the value returned last step (to see outside changes)
        private bool sw;           // a Q <-> E switch leg is running
        private double swFrom, swTo, swT, swDur;

        public LeanCurve() { Reset(0); }

        public void Reset(double lean)
        {
            sw = false;
            side = lean > 0 ? 1 : (lean < 0 ? -1 : 0);
            last = lean;
            u = 0;
            uDirty = true; // u is found on the next Step, with the curve in use (ProgressInverse of |lean|)
        }

        private bool uDirty;

        /// <summary>One frame. lean = the engine's current lean (-1..1), target = -1 / 0 / 1. Returns the new lean.</summary>
        public double Step(double dtMs, double lean, double target, double ms, double[] speeds)
        {
            if (target > 0) target = 1; else if (target < 0) target = -1; else target = 0;
            if (!(ms > 0)) { Reset(target); last = target; uDirty = false; u = target == 0 ? 0 : 1; return target; }
            if (lean != last) Reset(lean);
            if (uDirty) { u = side == 0 ? 0 : MotionCurve.ProgressInverse(speeds, Math.Min(1.0, Math.Abs(lean))); uDirty = false; }
            if (!(dtMs > 0)) dtMs = 0;
            double res;
            if (sw)
            {
                if (target != swTo) { Reset(lean); u = side == 0 ? 0 : MotionCurve.ProgressInverse(speeds, Math.Min(1.0, Math.Abs(lean))); uDirty = false; }
                else
                {
                    swT += dtMs;
                    if (swT >= swDur - 1e-9) { sw = false; side = (int)swTo; u = 1; res = swTo; last = res; return res; }
                    res = swFrom + (swTo - swFrom) * MotionCurve.Progress(speeds, swT / swDur);
                    last = res;
                    return res;
                }
            }
            if (target != 0 && side != 0 && target != side && u > 0)
            {
                // Q <-> E: one leg along the curve, full Q -> full E = ms
                sw = true; swFrom = lean; swTo = target; swT = dtMs;
                swDur = ms * Math.Abs(target - lean) / 2.0;
                if (swT >= swDur - 1e-9 || !(swDur > 0)) { sw = false; side = (int)target; u = 1; last = target; return target; }
                res = swFrom + (swTo - swFrom) * MotionCurve.Progress(speeds, swT / swDur);
                last = res;
                return res;
            }
            if (target != 0)
            {
                if (side == 0 || u <= 0) side = (int)target;
                u += dtMs / ms;
                if (u >= 1 - 1e-9) u = 1;
            }
            else
            {
                u -= dtMs / ms;
                if (u <= 1e-9) { u = 0; side = 0; }
            }
            res = side * MotionCurve.Progress(speeds, u);
            if (u >= 1) res = side;
            last = res;
            return res;
        }
    }

    /// <summary>
    /// v5.3 (X25, Leo 30 Nov 2026) 「侧头短按和换向」: the movement 短按 / 换向 rule for the lean (Q/E). It sits on top of the normal lean
    /// step (the old ease or the lean curve, passed in as 'step'); while nothing below applies it just calls that step, so a held
    /// lean and its release are exactly the normal lean:
    ///   * 短按: Q (or E) let go before LeanTapMs: the lean goes back to 0 along its own way out played backwards, in the time it
    ///     took to get there (at most the time the key was held) × LeanReturnPct / 100;
    ///   * Q &lt;-> E: first back to 0 the same way (after a hold: the time it took to get there), rest LeanPauseMs at 0, then out
    ///     to the other side with the normal step; the first leg is stretched so the whole switch takes at least LeanReverseMinMs
    ///     (the way out counted as one 过渡时间, or one curve 总时长 with the lean curve on).
    /// A lean changed from outside (reset snap, the switch turned on) is picked up on the next step.
    /// </summary>
    public sealed class LeanTapRev
    {
        // starting values = the A/D movement ones (Leo 30 Nov 2026)
        public const double DefaultTapMs = 200, DefaultReverseMinMs = 250, DefaultReturnPct = 100, DefaultPauseMs = 0;

        private int mode;          // 0 = the normal step, 1 = way back to 0, 2 = rest at 0 before the out leg
        private double from, dur, t, rest;
        private int pend;          // side of the out leg after the way back (0 = none: a short tap)
        private double pressMs;    // how long the current target side has been held
        private int prevTarget;
        private double last = double.NaN;
        private bool curveOn;
        private double[] speeds;
        private double reachMs;    // time it takes the normal lean to get from 0 to |from| (shape of the way back)
        private double easeMs;

        public LeanTapRev() { Reset(); }

        public void Reset() { mode = 0; pend = 0; pressMs = 0; prevTarget = 0; last = double.NaN; t = 0; dur = 0; rest = 0; }

        /// <summary>True while a way back or the rest of a switch runs (tests / dashboard).</summary>
        public bool Running { get { return mode != 0; } }

        /// <summary>Time the normal lean needs from 0 to |l| (ease: 1 − e^(−t/τ), τ = ms / 3, capped at ms; curve: ms × u).</summary>
        public static double ReachMs(double l, bool curve, double curveMs, double[] sp, double leanMs)
        {
            double a = Math.Abs(l);
            if (a > 1) a = 1;
            if (curve) return curveMs > 0 ? curveMs * MotionCurve.ProgressInverse(sp, a) : 0;
            if (!(leanMs > 0)) return 0;
            if (a >= 1) return leanMs;
            double r = -(leanMs / 3.0) * Math.Log(1 - a);
            return r > leanMs ? leanMs : r;
        }

        /// <summary>One frame. dt in seconds (as the engine), lean = the current lean, target -1 / 0 / 1. step(dt, lean, target)
        /// = the normal lean step. Returns the new lean.</summary>
        public double Step(double dt, double lean, double target, double tapMs, double revMinMs, double retPct, double pauseMs,
            bool curve, double curveMs, double[] sp, double leanMs, Func<double, double, double, double> step)
        {
            int tg = target > 0 ? 1 : (target < 0 ? -1 : 0);
            if (!(dt > 0)) dt = 0;
            double dtMs = dt * 1000.0;
            if (!double.IsNaN(last) && lean != last) mode = 0; // changed from outside: follow it
            curveOn = curve; speeds = sp; easeMs = leanMs;
            double k = retPct > 0 ? retPct / 100.0 : 1.0;
            int ls = lean > 0 ? 1 : (lean < 0 ? -1 : 0);
            if (tg != prevTarget)
            {
                if (mode == 0)
                {
                    if (tg == 0 && prevTarget != 0 && ls == prevTarget && pressMs < tapMs)
                        StartBack(lean, BackMs(k, pressMs, ReachMs(lean, curve, curveMs, sp, leanMs)), 0, 0); // 短按
                    else if (tg != 0 && ls == -tg)
                    {
                        double d1 = BackMs(k, prevTarget == ls ? pressMs : double.PositiveInfinity, ReachMs(lean, curve, curveMs, sp, leanMs));
                        double outMs = curve ? curveMs : leanMs;
                        double p = pauseMs > 0 ? pauseMs : 0;
                        if (d1 + p + outMs < revMinMs) d1 = revMinMs - p - outMs;
                        StartBack(lean, d1, p, tg); // Q <-> E
                    }
                }
                else
                {
                    // a key change while going back / resting
                    if (tg == 0) { pend = 0; if (mode == 2) mode = 0; }
                    else if (mode == 1 && tg == (from > 0 ? 1 : -1)) mode = 0; // the same side again: on from here
                    else { if (pend == 0) rest = pauseMs > 0 ? pauseMs : 0; pend = tg; }
                }
                pressMs = 0;
                prevTarget = tg;
            }
            double res = lean;
            if (mode == 1)
            {
                t += dtMs;
                if (t < dur) { res = from * Back(t / dur); last = res; Count(tg, dtMs); return res; }
                double over = t - dur;
                res = 0;
                if (pend == 0) { mode = 0; dtMs = over; }
                else { mode = 2; t = over; dtMs = 0; }
                if (mode == 0) { dt = dtMs / 1000.0; res = step(dt, 0, tg); last = res; Count(tg, dtMs); return res; }
            }
            if (mode == 2)
            {
                if (dtMs > 0) t += dtMs;
                if (t < rest) { last = 0; Count(tg, dtMs); return 0; }
                double over = t - rest;
                mode = 0; pend = 0;
                res = step(over / 1000.0, 0, tg);
                last = res;
                pressMs = over;
                return res;
            }
            res = step(dt, lean, target);
            last = res;
            Count(tg, dtMs);
            return res;
        }

        /// <summary>As the movement (MotionEngine.BackMs, 回去最快倍数 2): the way back takes the time it took to get there × k, at most
        /// the time the key was held × k, but never faster than twice the normal speed.</summary>
        public const double MaxBackSpeed = 2.0;
        private static double BackMs(double k, double heldMs, double reach)
        {
            double full = k * reach, cap = k * heldMs;
            if (!(cap < full)) return full;
            return Math.Max(cap, full / MaxBackSpeed);
        }

        private void Count(int tg, double dtMs) { if (tg != 0) pressMs += dtMs; }

        private void StartBack(double l, double d, double pause, int side)
        {
            from = l; t = 0; dur = d > 0 ? d : 0; rest = pause; pend = side;
            reachMs = ReachMs(l, curveOn, 1.0, speeds, easeMs);
            mode = 1;
        }

        /// <summary>Lean fraction left (1 -> 0) at s = elapsed / duration: the way out played backwards.</summary>
        private double Back(double s)
        {
            if (s <= 0) return 1;
            if (s >= 1) return 0;
            if (curveOn)
            {
                double u0 = reachMs; // curve: ReachMs with ms 1 = u
                double p0 = MotionCurve.Progress(speeds, u0);
                if (!(p0 > 0)) return 1 - s;
                return MotionCurve.Progress(speeds, u0 * (1 - s)) / p0;
            }
            if (!(easeMs > 0) || !(reachMs > 0)) return 1 - s;
            double tau = easeMs / 3.0;
            double o = 1 - Math.Exp(-reachMs / tau);
            if (!(o > 0)) return 1 - s;
            return (1 - Math.Exp(-reachMs * (1 - s) / tau)) / o;
        }
    }
}
