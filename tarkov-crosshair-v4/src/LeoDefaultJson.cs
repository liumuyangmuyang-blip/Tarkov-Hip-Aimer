// v5.0 (W12, Leo 18 Nov 2026): Leo's own tuned settings.json, the source of the built-in default profile
// (Profile.CreateLeoDefault takes the values of its profile 「Leo默认 (旧)」). Generated from
// tarkov-crosshair-dev/v4-requests/LEO-DEFAULT-v5-settings.json; do not edit by hand.
// v5.1.1 (X5, Leo 21 Nov 2026): profile 「Leo默认 (旧)」 updated to Leo's newly tuned values: 上抬 RecoilMaxPx 28.8 (4.00 %),
// 站立静止偏移 StandAsZero true / StandOffsetX 24.48 / StandOffsetY -25.2 with Dirs and HandCustom stored relative to it
// (every screen position unchanged), from his settings.json of 21 Nov. FOV stays 75. Nothing else changed.
// v5.1.1 (X18, Leo 21 Nov 2026 tuned default): profile 「Leo默认 (旧)」 = every field of his tuned profile 「Leo默认」 (settings.json
// of 21 Nov 23:43: 站立 26.28 / -25.92, 侧身 350 ms, 站立侧身 own targets, 上抬 310 ms, 强化准星 own look, cross look ...),
// SavedDefault left out. Globals of this text unchanged (it is also the "old file" fixture of several tests).
// v5.3 (X21, Leo 30 Nov 2026): profile 「Leo默认 (旧)」 = every PROFILE field of his settings.json of 30 Nov (its active profile
// 「Leo默认 (旧)」: W/S X 0, A 54, D -58.32, 换手 6 X 28.8, 侧身 ±14.4 / 500 ms, Jump.Trigger press, look as file), DefaultsSlotUsed / SavedDefault* left out, plus the X21 启用 switches
// (移动曲线 on, 回正 / 短按和来回快按 / 长按后换向 off). Correction (Leo 30 Nov, his screenshot): both move curves
// (A/D and W/S) 500 ms 0/75/100/75/0 (Leo, later the same day; not the 440 ms curves of the file); 回正曲线 (off) = a copy. Globals of this text unchanged (autostart off, only-when-focused on, screen).
// v5.3 (X25, Leo 30 Nov 2026, his FINAL settings): profile 「Leo默认 (旧)」 = every PROFILE field of profile 「Leo默认」 in his upload
// ec072c29413f4aab8b980b487a44a52c_settings.json (Name kept; SavedDefault / SavedDefaultAt / DefaultsSlotUsed left out): W down
// (OffY -11.52), S 22.32, A/D Y 0, 换手, 侧身 700 ms + 侧头加速曲线 700 ms 0/75/100/75/0, 上抬 54.72, both move curves 500 ms
// 0/75/100/75/0 with 回正曲线 ON (1000 ms, 0/75/100/75/0), 短按和来回快按 / 长按后换向 off; plus the X25 switches 「短按和换向」
// (TapRevOn) and 「侧头短按和换向」 (LeanTapRevOn) on, lean tunables 200 / 250 / 100 / 0. Globals of this text still unchanged (they
// are not the fresh-install globals: GlobalSettings.CreateDefault is; its OnlyWhenGameFocused is false since X25).
namespace TarkovCrosshair
{
    internal static class LeoDefaultJson
    {
        /// <summary>Name of the profile in Text whose values become the built-in default.</summary>
        public const string ProfileName = "Leo默认 (旧)";

        public const string Text = @"{
  ""ActiveProfile"": ""Leo默认 (旧)"",
  ""AdsCancelRun"": true,
  ""AdsCancelTabEsc"": true,
  ""AdsIgnoreAltCtrl"": true,
  ""AdsMode"": ""hold"",
  ""Autostart"": false,
  ""BoostEnabled"": true,
  ""CenterOffsetX"": 0,
  ""CenterOffsetY"": 0,
  ""Enabled"": true,
  ""Fps"": 360,
  ""FrameMode"": ""vsync"",
  ""GameWindowTitle"": ""EscapeFromTarkov"",
  ""HandEnabled"": true,
  ""HandMode"": ""toggle"",
  ""HideFadeMs"": 0,
  ""HideOnFreeLook"": true,
  ""Keys"": {
    ""Ads"": 2,
    ""AdsMods"": 0,
    ""Back"": 83,
    ""Boost"": 6,
    ""BoostMods"": 0,
    ""Fire"": 1,
    ""FireMods"": 0,
    ""Forward"": 87,
    ""FreeLook"": 4,
    ""FreeLookMods"": 0,
    ""HandSwitch"": 5,
    ""HandSwitchMods"": 0,
    ""Jump"": 32,
    ""JumpMods"": 0,
    ""LeanLeft"": 81,
    ""LeanLeftMods"": 0,
    ""LeanRight"": 69,
    ""LeanRightMods"": 0,
    ""Left"": 65,
    ""Right"": 68,
    ""Toggle"": 123,
    ""ToggleMods"": 0
  },
  ""LeanCancelRun"": true,
  ""LeanMode"": ""hold"",
  ""MonitorIndex"": -1,
  ""OnlyWhenGameFocused"": true,
  ""Profiles"": [
    {
      ""Boost"": {
        ""Color"": ""#00FF00"",
        ""Color2"": ""#000000"",
        ""Diameter"": 15,
        ""FollowHandColor"": true,
        ""GlowOpacityPct"": 45,
        ""GlowPx"": 5,
        ""OpacityPct"": 90,
        ""OuterThickness"": 2.5,
        ""Thickness"": 1
      },
      ""CenterDot"": false,
      ""CenterDotSize"": 2,
      ""Color"": ""#00DF00"",
      ""Color2"": ""#000000"",
      ""CrossGap"": 4,
      ""CrossLength"": 6,
      ""CrossThickness"": 1.5,
      ""CrossTop"": true,
      ""CurveAD"": {
        ""DurationMs"": 380,
        ""Speeds"": [
          0,
          25,
          50,
          75,
          100
        ]
      },
      ""CurveWS"": {
        ""DurationMs"": 380,
        ""Speeds"": [
          0,
          25,
          50,
          75,
          100
        ]
      },
      ""DashGapPct"": 30,
      ""Dashes"": 0,
      ""Diameter"": 12,
      ""Dirs"": [
        {
          ""OffX"": 0,
          ""OffY"": -33
        },
        {
          ""OffX"": 0,
          ""OffY"": 11
        },
        {
          ""OffX"": 75,
          ""OffY"": 0
        },
        {
          ""OffX"": -30,
          ""OffY"": 3
        },
        {
          ""OffX"": 53.0325,
          ""OffY"": -23.3343
        },
        {
          ""OffX"": -21.212999999999997,
          ""OffY"": -21.212999999999997
        },
        {
          ""OffX"": 53.0325,
          ""OffY"": 7.7780999999999993
        },
        {
          ""OffX"": -21.212999999999997,
          ""OffY"": 9.8994
        }
      ],
      ""Feather"": 1,
      ""GlowOpacityPct"": 40,
      ""GlowPx"": 0,
      ""Gradient"": ""twotone"",
      ""HandColor"": ""#FF9500"",
      ""HandColor2"": ""#000000"",
      ""HandColorOn"": true,
      ""HandCustom"": [
        {
          ""Custom"": false,
          ""X"": 0,
          ""Y"": 0
        },
        {
          ""Custom"": false,
          ""X"": 0,
          ""Y"": 0
        },
        {
          ""Custom"": false,
          ""X"": 0,
          ""Y"": 0
        },
        {
          ""Custom"": false,
          ""X"": 0,
          ""Y"": 0
        },
        {
          ""Custom"": false,
          ""X"": 0,
          ""Y"": 0
        },
        {
          ""Custom"": false,
          ""X"": 0,
          ""Y"": 0
        },
        {
          ""Custom"": false,
          ""X"": 0,
          ""Y"": 0
        },
        {
          ""Custom"": false,
          ""X"": 0,
          ""Y"": 0
        }
      ],
      ""HandSwitchMs"": 400,
      ""Jump"": {
        ""Enabled"": true,
        ""Phases"": [
          {
            ""Curve"": ""smooth"",
            ""EndPx"": -300,
            ""Ms"": 200
          },
          {
            ""Curve"": ""smooth"",
            ""EndPx"": 0,
            ""Ms"": 305
          },
          {
            ""Curve"": ""in"",
            ""EndPx"": 0,
            ""Ms"": 295
          }
        ],
        ""TotalMs"": 800
      },
      ""LeanEX"": 12,
      ""LeanEY"": -17,
      ""LeanMs"": 280,
      ""LeanQX"": -5,
      ""LeanQY"": -22,
      ""Name"": ""Leo默认"",
      ""OpacityPct"": 65,
      ""OuterThickness"": 1.5,
      ""RecoilClickKickPx"": 8,
      ""RecoilDelayMs"": 30,
      ""RecoilDriftX"": 0,
      ""RecoilFallMs"": 180,
      ""RecoilMaxPx"": 24,
      ""RecoilRiseMs"": 300,
      ""RotationDeg"": 0,
      ""Shape"": ""ring"",
      ""StandOffsetX"": 0,
      ""StandOffsetY"": 0,
      ""Style"": {
        ""Count"": 3,
        ""Gap"": 4,
        ""Hole"": 3,
        ""Kind"": """",
        ""Length"": 7,
        ""PngFile"": """",
        ""PngTint"": false,
        ""Spread"": 120
      },
      ""Thickness"": 1.2
    },
    {
      ""Boost"": {
        ""CenterDot"": false,
        ""CenterDotSize"": 2,
        ""Color"": ""#00FF00"",
        ""Color2"": ""#000000"",
        ""CrossGap"": 4,
        ""CrossLength"": 6,
        ""CrossThickness"": 1.5,
        ""CrossTop"": true,
        ""DashGapPct"": 30,
        ""Dashes"": 0,
        ""Diameter"": 15,
        ""Feather"": 1,
        ""FollowHandColor"": true,
        ""GlowOpacityPct"": 45,
        ""GlowPx"": 4,
        ""Gradient"": ""twotone"",
        ""OpacityPct"": 90,
        ""OuterThickness"": 2.5,
        ""OwnLook"": false,
        ""RotationDeg"": 0,
        ""Shape"": ""ring"",
        ""Style"": {
          ""Count"": 3,
          ""Gap"": 4,
          ""Hole"": 3,
          ""Kind"": """",
          ""Length"": 7,
          ""PngFile"": """",
          ""PngTint"": false,
          ""Spread"": 120
        },
        ""Thickness"": 1.8
      },
      ""CenterDot"": false,
      ""CenterDotSize"": 2,
      ""Color"": ""#00DF00"",
      ""Color2"": ""#000000"",
      ""CrossGap"": 5.5,
      ""CrossLength"": 6.5,
      ""CrossThickness"": 1.6,
      ""CrossTop"": false,
      ""CurveAD"": {
        ""AltDampPct"": 100,
        ""AltMaxSpeed"": 2,
        ""AltOn"": false,
        ""AltWindowMs"": 300,
        ""DurationMs"": 600,
        ""MoveOn"": true,
        ""OnVer"": 1,
        ""ReturnMs"": 900,
        ""ReturnOwn"": true,
        ""ReturnSpeeds"": [
          0,
          75,
          100,
          75,
          0
        ],
        ""RevHoldBackPct"": 100,
        ""RevHoldOutPct"": 100,
        ""RevHoldPauseMs"": 0,
        ""RevOn"": false,
        ""RevTapBackPct"": 100,
        ""RevTapOutPct"": 100,
        ""RevTapPauseMs"": 0,
        ""Speeds"": [
          0,
          75,
          100,
          75,
          0
        ],
        ""TapBackPct"": 100
      },
      ""CurveWS"": {
        ""AltDampPct"": 100,
        ""AltMaxSpeed"": 2,
        ""AltOn"": false,
        ""AltWindowMs"": 300,
        ""DurationMs"": 600,
        ""MoveOn"": true,
        ""OnVer"": 1,
        ""ReturnMs"": 900,
        ""ReturnOwn"": true,
        ""ReturnSpeeds"": [
          0,
          75,
          100,
          75,
          0
        ],
        ""RevHoldBackPct"": 100,
        ""RevHoldOutPct"": 100,
        ""RevHoldPauseMs"": 0,
        ""RevOn"": false,
        ""RevTapBackPct"": 100,
        ""RevTapOutPct"": 100,
        ""RevTapPauseMs"": 0,
        ""Speeds"": [
          0,
          75,
          100,
          75,
          0
        ],
        ""TapBackPct"": 100
      },
      ""DashGapPct"": 30,
      ""Dashes"": 0,
      ""Diameter"": 12,
      ""Dirs"": [
        {
          ""OffX"": 0,
          ""OffY"": -11.520000000000007
        },
        {
          ""OffX"": 0,
          ""OffY"": 22.32
        },
        {
          ""OffX"": 54,
          ""OffY"": 0
        },
        {
          ""OffX"": -58.32,
          ""OffY"": 0
        },
        {
          ""OffX"": 49.068575999999993,
          ""OffY"": -18.881856000000006
        },
        {
          ""OffX"": -30.352896,
          ""OffY"": -18.881856000000006
        },
        {
          ""OffX"": 49.068575999999993,
          ""OffY"": 5.046408
        },
        {
          ""OffX"": -30.352896,
          ""OffY"": 5.046408
        }
      ],
      ""Feather"": 1,
      ""GlowOpacityPct"": 40,
      ""GlowPx"": 0,
      ""Gradient"": ""twotone"",
      ""HandColor"": ""#FF9500"",
      ""HandColor2"": ""#000000"",
      ""HandColorOn"": true,
      ""HandCustom"": [
        {
          ""Custom"": false,
          ""X"": 0,
          ""Y"": 0
        },
        {
          ""Custom"": false,
          ""X"": 0,
          ""Y"": 0
        },
        {
          ""Custom"": true,
          ""X"": 46.440000000000005,
          ""Y"": 0
        },
        {
          ""Custom"": true,
          ""X"": -45.720000000000013,
          ""Y"": 0
        },
        {
          ""Custom"": false,
          ""X"": 0,
          ""Y"": 0
        },
        {
          ""Custom"": true,
          ""X"": -25.92,
          ""Y"": 5.7600000000000007
        },
        {
          ""Custom"": true,
          ""X"": 28.8,
          ""Y"": -4.32
        },
        {
          ""Custom"": false,
          ""X"": 0,
          ""Y"": 0
        }
      ],
      ""HandSwitchMs"": 450,
      ""Jump"": {
        ""Enabled"": true,
        ""Phases"": [
          {
            ""Curve"": ""smooth"",
            ""EndPx"": -300,
            ""Ms"": 200
          },
          {
            ""Curve"": ""smooth"",
            ""EndPx"": 0,
            ""Ms"": 305
          },
          {
            ""Curve"": ""in"",
            ""EndPx"": 0,
            ""Ms"": 295
          }
        ],
        ""TotalMs"": 800,
        ""Trigger"": ""press""
      },
      ""LeanCurveMs"": 700,
      ""LeanCurveOn"": true,
      ""LeanCurveSpeeds"": [
        0,
        75,
        100,
        75,
        0
      ],
      ""LeanEX"": 14.4,
      ""LeanEY"": -16.56,
      ""LeanMs"": 700,
      ""LeanQX"": -14.4,
      ""LeanQY"": -18,
      ""LeanReturnTimePct"": 100,
      ""LeanReverseMinMs"": 250,
      ""LeanReversePauseMs"": 0,
      ""LeanTapRevOn"": true,
      ""LeanTapThresholdMs"": 200,
      ""Name"": ""Leo默认 (旧)"",
      ""OpacityPct"": 65,
      ""OuterThickness"": 1.8,
      ""RecoilClickKickPx"": 8,
      ""RecoilDelayMs"": 30,
      ""RecoilDriftX"": 0,
      ""RecoilFallMs"": 380,
      ""RecoilMaxPx"": 54.72,
      ""RecoilRiseMs"": 500,
      ""RotationDeg"": 0,
      ""Shape"": ""cross"",
      ""StandAsZero"": true,
      ""StandLeanEX"": 20.16,
      ""StandLeanEY"": -21.6,
      ""StandLeanHand"": [
        {
          ""Custom"": true,
          ""X"": -16.56,
          ""Y"": -28.08
        },
        {
          ""Custom"": true,
          ""X"": -16.56,
          ""Y"": -28.8
        }
      ],
      ""StandLeanQX"": 15.840000000000002,
      ""StandLeanQY"": -28.8,
      ""StandLeanSame"": false,
      ""StandOffsetX"": 26.28,
      ""StandOffsetY"": -25.92,
      ""Style"": {
        ""Count"": 3,
        ""Gap"": 4,
        ""Hole"": 4.5,
        ""Kind"": """",
        ""Length"": 9.5,
        ""PngFile"": """",
        ""PngTint"": false,
        ""Spread"": 70
      },
      ""TapRevOn"": true,
      ""Thickness"": 1.2
    }
  ],
  ""ResAspect"": ""4:3"",
  ""ResBaseAspect"": ""auto"",
  ""ResBaseFov"": 75,
  ""ResBaseH"": 1440,
  ""ResBaseW"": 2160,
  ""ResFov"": 75,
  ""ResFovType"": ""v"",
  ""ResGameH"": 1440,
  ""ResGameW"": 1920,
  ""ResV41"": true,
  ""SettingsTopMost"": true,
  ""ShowFadeMs"": 50,
  ""ShowSettingsOnStart"": true,
  ""SplashOnStart"": true,
  ""TutorialDone"": true,
  ""Version"": 2
}";
    }
}
