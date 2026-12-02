# 用途：从指定上游提交在内存中编译基准，确认未触发新增操作时运动和显隐输出一致。
param([string]$BaseRef = 'c291b45', [string]$ExecutablePath)
$ErrorActionPreference = 'Stop'
$repoPath = Split-Path -Parent $PSScriptRoot
if (-not $ExecutablePath) { $ExecutablePath = Join-Path $repoPath 'ci-out/build/TarkovHipAimer.exe' }
$ExecutablePath = (Resolve-Path -LiteralPath $ExecutablePath).Path
[void][Reflection.Assembly]::LoadFrom($ExecutablePath)
$names = @('Settings', 'InputResolver', 'AmmoModel', 'LeanCurve', 'LeoDefaultJson', 'LeoDefaultV52Json',
    'RingRaster', 'StyleShapes', 'AmmoDisplay', 'LookFxSettings', 'OffsetUnits', 'Motion', 'MotionCurve')
$sources = [Collections.Generic.List[string]]::new()
foreach ($name in $names) {
    $source = (& git -C $repoPath show ($BaseRef + ':tarkov-crosshair-v4/src/' + $name + '.cs')) -join "`n"
    if ($LASTEXITCODE -ne 0) { throw ('读取基准失败：' + $name) }
    $sources.Add($source.Replace('TarkovCrosshair', 'BaselineCrosshair'))
}
$sources.Add('namespace BaselineCrosshair { internal static class Program { public static void Log(string text) {} } }')
# 两套引擎接收相同的固定随机输入；排除有意修改的 Shift 顺序和新增物品操作。
$sources.Add(@'
// 用途：把上游与当前引擎的连续输出逐帧比较，避免新版移动曲线在移植时被改变。
using System;
using System.Collections.Generic;
public static class UpstreamMotionComparison
{
    // 用上游实际按键链路复现四个缺失场景，作为 PR 的修改前证据。
    public static string Before()
    {
        int[][][] cases = {
            new int[][] { new int[] {17,82}, new int[0], new int[] {2} },
            new int[][] { new int[] {2}, new int[0], new int[] {164,87} },
            new int[][] { new int[] {2}, new int[0], new int[] {50} },
            new int[][] { new int[] {2}, new int[0], new int[] {160}, new int[] {160,87} }
        };
        string[] names = { "检查期间右键", "盲射关镜", "切枪关镜", "先 Shift 后 W 保留开镜" };
        double[] expected = {1,1,1,0};
        var results = new List<string>();
        for (int index = 0; index < cases.Length; index++)
        {
            var settings = BaselineCrosshair.GlobalSettings.CreateDefault();
            settings.AdsMode = "toggle"; settings.OnlyWhenGameFocused = false;
            settings.ShowFadeMs = settings.HideFadeMs = 0;
            var engine = new BaselineCrosshair.MotionEngine();
            var filter = new BaselineCrosshair.LiveInputFilter();
            var keys = new HashSet<int>();
            Func<int,bool> read = delegate(int key) {
                if (key == 16) return keys.Contains(16) || keys.Contains(160) || keys.Contains(161);
                if (key == 17) return keys.Contains(17) || keys.Contains(162) || keys.Contains(163);
                if (key == 18) return keys.Contains(18) || keys.Contains(164) || keys.Contains(165);
                return keys.Contains(key);
            };
            foreach (int[] frame in cases[index])
            {
                keys.Clear(); foreach (int key in frame) keys.Add(key);
                var input = BaselineCrosshair.MotionEngine.ReadInput(settings, read);
                engine.Update(0, filter.Next(input,true,true), settings.Active, settings, BaselineCrosshair.PreviewMode.Live, 1);
            }
            if (engine.Alpha == expected[index]) throw new Exception("基准已修复，需重新核对移植范围：" + names[index]);
            results.Add("BEFORE：" + names[index] + "，期望 Alpha=" + expected[index] + "，上游实际=" + engine.Alpha);
        }
        return string.Join("\n", results.ToArray());
    }

    public static int Run()
    {
        int checks = 0;
        foreach (string mode in new string[] { "hold", "toggle" })
        {
            var originalSettings = BaselineCrosshair.GlobalSettings.CreateDefault();
            var currentSettings = TarkovCrosshair.GlobalSettings.CreateDefault();
            originalSettings.AdsMode = currentSettings.AdsMode = mode;
            var original = new BaselineCrosshair.MotionEngine();
            var current = new TarkovCrosshair.MotionEngine();
            var random = new Random(32531);
            for (int frame = 0; frame < 2000; frame++)
            {
                int bits = random.Next(1 << 12);
                var a = new BaselineCrosshair.InputState();
                var b = new TarkovCrosshair.InputState();
                a.Fwd = b.Fwd = (bits & 1) != 0; a.Back = b.Back = (bits & 2) != 0;
                a.Left = b.Left = (bits & 4) != 0; a.Right = b.Right = (bits & 8) != 0;
                a.LeanL = b.LeanL = (bits & 16) != 0; a.LeanR = b.LeanR = (bits & 32) != 0;
                a.Fire = b.Fire = (bits & 64) != 0; a.Ads = b.Ads = (bits & 128) != 0;
                a.Jump = b.Jump = (bits & 256) != 0; a.HandSwitch = b.HandSwitch = (bits & 512) != 0;
                a.Boost = b.Boost = (bits & 1024) != 0; a.FreeLook = b.FreeLook = (bits & 2048) != 0;
                double dt = 0.001 + random.NextDouble() * 0.06;
                original.Update(dt, a, originalSettings.Active, originalSettings, BaselineCrosshair.PreviewMode.Live, 1);
                current.Update(dt, b, currentSettings.Active, currentSettings, TarkovCrosshair.PreviewMode.Live, 1);
                double[] before = { original.OffsetX, original.OffsetY, original.Alpha, original.MoveX, original.MoveY,
                    original.Lean, original.HandBlend, original.Debug.Recoil, original.JumpMs, original.JumpOffset };
                double[] after = { current.OffsetX, current.OffsetY, current.Alpha, current.MoveX, current.MoveY,
                    current.Lean, current.HandBlend, current.Debug.Recoil, current.JumpMs, current.JumpOffset };
                for (int index = 0; index < before.Length; index++)
                {
                    if (before[index] != after[index]) throw new Exception(mode + " 帧 " + frame + " 输出 " + index + " 不一致");
                    checks++;
                }
            }
        }
        return checks;
    }
}
'@)
$provider = New-Object Microsoft.CSharp.CSharpCodeProvider
$parameters = New-Object System.CodeDom.Compiler.CompilerParameters
$parameters.GenerateInMemory = $true
foreach ($reference in @($ExecutablePath, 'System.dll', 'System.Core.dll', 'System.Runtime.Serialization.dll', 'System.Xml.dll')) {
    [void]$parameters.ReferencedAssemblies.Add($reference)
}
try {
    $result = $provider.CompileAssemblyFromSource($parameters, $sources.ToArray())
    if ($result.Errors.HasErrors) { throw (($result.Errors | ForEach-Object { $_.ToString() }) -join "`n") }
    $result.CompiledAssembly.GetType('UpstreamMotionComparison').GetMethod('Before').Invoke($null, @())
    $checks = $result.CompiledAssembly.GetType('UpstreamMotionComparison').GetMethod('Run').Invoke($null, @())
    'PASS：上游 {0} 对照 4000 帧，{1} 项输出完全一致' -f $BaseRef, $checks
}
finally { $provider.Dispose() }
