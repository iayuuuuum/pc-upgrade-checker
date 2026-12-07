using PcUpgradeChecker.Web.Logic;
using PcUpgradeChecker.Web.Models;
using static PcUpgradeChecker.Tests.TestParts;

namespace PcUpgradeChecker.Tests;

/// <summary>
/// PerformanceCalculator(正規化・実効性能・性能の伸び・ボトルネック判定)の単体テスト。
/// 基準は 9800X3D(97.0)と RTX 5090(100.0)、しきい値は 20(appsettings.json と同じ)。
/// </summary>
public class PerformanceCalculatorTests
{
    private readonly PerformanceCalculator _calculator = Calculator();

    // ---- 正規化 ----

    [Fact]
    public void 基準の製品は100点になる()
    {
        Assert.Equal(100, _calculator.GetCpuPoints(Ryzen7_9800X3D()), precision: 6);
        Assert.Equal(100, _calculator.GetGpuPoints(Rtx5090()), precision: 6);
    }

    [Fact]
    public void CPUの点数は基準のCPUのスコアとの比で決まる()
    {
        // 5700X:54 ÷ 97.0 × 100 = 55.67…
        Assert.Equal(55.7, _calculator.GetCpuPoints(Ryzen7_5700X()), precision: 1);
        Assert.Equal(76.9, _calculator.GetGpuPoints(Rx9070Xt()), precision: 1);
    }

    [Fact]
    public void 基準製品のスコアが0以下なら作れない()
    {
        Assert.Throws<ArgumentException>(() => new PerformanceCalculator(0, 100, 20));
    }

    // ---- 実効性能と性能の伸び ----

    [Fact]
    public void ボトルネックのCPUを替えると実効性能が伸びる()
    {
        // 5700X(55.7)+ 9070 XT(76.9)→ 9700X(76.3)。実効性能は 55.7 → 76.3
        // 伸び = 74 ÷ 54 − 1 = 37.0%
        var estimate = _calculator.Estimate(Ryzen7_5700X(), Rx9070Xt(), Ryzen7_9700X(), Rx9070Xt());

        Assert.Equal(55.7, estimate.BeforeEffectivePoints, precision: 1);
        Assert.Equal(76.3, estimate.AfterEffectivePoints, precision: 1);
        Assert.Equal(37.0, estimate.GrowthPercent, precision: 1);
    }

    [Fact]
    public void ボトルネックでない側を強化しても伸びは0パーセント()
    {
        // CPU がボトルネック(5700X)のまま、グラボを RTX 5090 にしても、実効性能は CPU の 55.7 のまま
        var estimate = _calculator.Estimate(Ryzen7_5700X(), Rx9070Xt(), Ryzen7_5700X(), Rtx5090());

        Assert.Equal(0, estimate.GrowthPercent, precision: 6);
    }

    [Fact]
    public void 実効性能を超えて強化した分は伸びに入らない()
    {
        // 9070 XT(76.9)のまま CPU を 9800X3D(100)にしても、実効性能はグラボの 76.9 で頭打ち
        // 伸び = 76.9 ÷ 55.67 − 1 = 38.1%
        var estimate = _calculator.Estimate(Ryzen7_5700X(), Rx9070Xt(), Ryzen7_9800X3D(), Rx9070Xt());

        Assert.Equal(76.9, estimate.AfterEffectivePoints, precision: 1);
        Assert.Equal(38.1, estimate.GrowthPercent, precision: 1);
    }

    // ---- ボトルネック判定 ----

    [Fact]
    public void グラボがCPUより20以上強ければCPUがボトルネック()
    {
        // 5700X(55.7)+ 9070 XT(76.9):差 21.2(設計.md 2章の動機の構成)
        var judgement = _calculator.JudgeBottleneck(Ryzen7_5700X(), Rx9070Xt());

        Assert.Equal(PartType.Cpu, judgement.Bottleneck);
        Assert.Equal(21.2, judgement.Difference, precision: 6);
    }

    [Fact]
    public void CPUがグラボより20以上強ければグラボがボトルネック()
    {
        // 9800X3D(100)+ RTX 5060(43.4):差 −56.6
        var judgement = _calculator.JudgeBottleneck(Ryzen7_9800X3D(), Rtx5060());

        Assert.Equal(PartType.Gpu, judgement.Bottleneck);
    }

    [Fact]
    public void 差が20未満なら大きな偏りなし()
    {
        // 9700X(76.3)+ 9070 XT(76.9):差 0.6
        var judgement = _calculator.JudgeBottleneck(Ryzen7_9700X(), Rx9070Xt());

        Assert.Null(judgement.Bottleneck);
    }

    // 境目を確かめるため、基準を 100 / 100 にして、スコアがそのまま点数になるようにする
    [Theory]
    [InlineData(56.9, 76.9, PartType.Cpu)]  // 差 20.0 ちょうど → ボトルネック(double の計算では 20.000000000000007。誤差でずれても小数第1位で丸めて判定する)
    [InlineData(57.0, 76.9, null)]          // 差 19.9 → 偏りなし
    [InlineData(96.9, 76.9, PartType.Gpu)]  // 差 −20.0 ちょうど → グラボがボトルネック
    [InlineData(96.8, 76.9, null)]          // 差 −19.9 → 偏りなし
    public void しきい値ちょうどならボトルネックと判定する(double cpuScore, double gpuScore, PartType? expected)
    {
        var calculator = new PerformanceCalculator(100, 100, 20);
        var cpu = new Cpu { Name = "テスト用", PerformanceScore = cpuScore };
        var gpu = new Gpu { Name = "テスト用", PerformanceScore = gpuScore };

        Assert.Equal(expected, calculator.JudgeBottleneck(cpu, gpu).Bottleneck);
    }
}
