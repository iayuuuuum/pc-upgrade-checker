using PcUpgradeChecker.Web.Models;

namespace PcUpgradeChecker.Web.Logic;

/// <summary>
/// 性能の点数・実効性能・性能の伸び・ボトルネックを計算する(設計.md 5.6・5.7)。
/// 結果はすべて「目安」。画面では根拠(点数と計算)を一緒に出す。
/// DB には触らず、基準製品のスコアは作るときに受け取る。
/// </summary>
public class PerformanceCalculator
{
    private readonly double _baselineCpuScore;
    private readonly double _baselineGpuScore;

    /// <summary>ボトルネックと判定する点数の差。</summary>
    public double BottleneckThreshold { get; }

    /// <param name="baselineCpuScore">基準の CPU(Ryzen 7 9800X3D)の性能スコア。この値を 100 点にする</param>
    /// <param name="baselineGpuScore">基準のグラボ(RTX 5090)の性能スコア。この値を 100 点にする</param>
    /// <param name="bottleneckThreshold">ボトルネックと判定する点数の差</param>
    public PerformanceCalculator(double baselineCpuScore, double baselineGpuScore, double bottleneckThreshold)
    {
        // 0 以下で割ると計算が壊れるので、作るときに止める
        if (baselineCpuScore <= 0 || baselineGpuScore <= 0)
        {
            throw new ArgumentException("基準製品の性能スコアは 0 より大きい必要があります。");
        }

        _baselineCpuScore = baselineCpuScore;
        _baselineGpuScore = baselineGpuScore;
        BottleneckThreshold = bottleneckThreshold;
    }

    // ---- 正規化(基準の製品を 100 点とした点数に直す) ----

    /// <summary>CPU の点数。例:5700X(54)÷ 9800X3D(97.0)× 100 = 55.7</summary>
    public double GetCpuPoints(Cpu cpu)
    {
        return cpu.PerformanceScore / _baselineCpuScore * 100;
    }

    /// <summary>グラボの点数。例:RX 9070 XT(76.9)÷ RTX 5090(100.0)× 100 = 76.9</summary>
    public double GetGpuPoints(Gpu gpu)
    {
        return gpu.PerformanceScore / _baselineGpuScore * 100;
    }

    // ---- 性能の伸び ----

    /// <summary>
    /// 今の CPU・グラボから、新しい CPU・グラボに替えたときの性能の見積もり。
    /// 替えない側は、今のものをそのまま渡す。
    /// </summary>
    public PerformanceEstimate Estimate(Cpu currentCpu, Gpu currentGpu, Cpu newCpu, Gpu newGpu)
    {
        return new PerformanceEstimate
        {
            BeforeCpuPoints = GetCpuPoints(currentCpu),
            BeforeGpuPoints = GetGpuPoints(currentGpu),
            AfterCpuPoints = GetCpuPoints(newCpu),
            AfterGpuPoints = GetGpuPoints(newGpu),
        };
    }

    // ---- ボトルネック判定 ----

    /// <summary>
    /// CPU とグラボのどちらが足を引っ張っているかを判定する(設計.md 5.7)。
    /// グラボの点数 − CPU の点数 が しきい値以上 → CPU がボトルネック、
    /// CPU の点数 − グラボの点数 が しきい値以上 → グラボがボトルネック、どちらでもなければ大きな偏りなし。
    /// </summary>
    public BottleneckJudgement JudgeBottleneck(Cpu cpu, Gpu gpu)
    {
        double cpuPoints = GetCpuPoints(cpu);
        double gpuPoints = GetGpuPoints(gpu);

        // 点数は小数で、計算にわずかな誤差が出る(例:76.9 − 56.9 は 20.000000000000007)。
        // 画面には小数第1位で出すので、判定も同じく小数第1位で丸めてから比べ、表示と判定が食い違わないようにする
        double difference = Math.Round(gpuPoints - cpuPoints, 1);

        PartType? bottleneck = null;
        if (difference >= BottleneckThreshold)
        {
            bottleneck = PartType.Cpu;
        }
        else if (-difference >= BottleneckThreshold)
        {
            bottleneck = PartType.Gpu;
        }

        return new BottleneckJudgement
        {
            CpuPoints = cpuPoints,
            GpuPoints = gpuPoints,
            Difference = difference,
            Threshold = BottleneckThreshold,
            Bottleneck = bottleneck,
        };
    }
}

/// <summary>性能の見積もり(交換前と交換後の点数)。</summary>
public class PerformanceEstimate
{
    public required double BeforeCpuPoints { get; init; }
    public required double BeforeGpuPoints { get; init; }
    public required double AfterCpuPoints { get; init; }
    public required double AfterGpuPoints { get; init; }

    /// <summary>
    /// 交換前の実効性能 = CPU とグラボの点数の小さいほう。
    /// フレームは遅いほうに合わせて決まるため(設計.md 5.6)。
    /// </summary>
    public double BeforeEffectivePoints => Math.Min(BeforeCpuPoints, BeforeGpuPoints);

    /// <summary>交換後の実効性能。</summary>
    public double AfterEffectivePoints => Math.Min(AfterCpuPoints, AfterGpuPoints);

    /// <summary>
    /// 性能の伸び(%)= 交換後の実効性能 ÷ 交換前の実効性能 − 1。
    /// ボトルネックでない側を強化しても実効性能は変わらないので、伸びは 0% になる。
    /// </summary>
    public double GrowthPercent => (AfterEffectivePoints / BeforeEffectivePoints - 1) * 100;
}

/// <summary>ボトルネック判定の結果と根拠。</summary>
public class BottleneckJudgement
{
    public required double CpuPoints { get; init; }
    public required double GpuPoints { get; init; }

    /// <summary>グラボの点数 − CPU の点数(小数第1位で丸めた値)。プラスなら CPU が弱い。</summary>
    public required double Difference { get; init; }

    public required double Threshold { get; init; }

    /// <summary>ボトルネックの種類(Cpu か Gpu)。大きな偏りがなければ null。</summary>
    public required PartType? Bottleneck { get; init; }
}
