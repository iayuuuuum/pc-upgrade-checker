using PcUpgradeChecker.Web.Pages;
using static PcUpgradeChecker.Tests.TestParts;

namespace PcUpgradeChecker.Tests;

/// <summary>PerformanceLabels(点数・伸び・コスパ・ボトルネック判定の表示)の単体テスト。</summary>
public class PerformanceLabelsTests
{
    [Fact]
    public void 伸びとコスパは符号付きで出す()
    {
        Assert.Equal("+37.0%", PerformanceLabels.FormatGrowth(37.037));
        Assert.Equal("+0.0%", PerformanceLabels.FormatGrowth(0));
        Assert.Equal("+2.79%", PerformanceLabels.FormatCostPerformance(2.7894));
        Assert.Equal("-", PerformanceLabels.FormatCostPerformance(null));
    }

    [Fact]
    public void ボトルネック判定の根拠に点数と差としきい値を出す()
    {
        var judgement = Calculator().JudgeBottleneck(Ryzen7_5700X(), Rx9070Xt());

        Assert.Equal("CPU 55.7点 / グラボ 76.9点。差(グラボ − CPU)は +21.2 で、差の大きさがしきい値 20 以上。",
            PerformanceLabels.ExplainBottleneck(judgement));
        Assert.StartsWith("CPU がボトルネック", PerformanceLabels.DescribeBottleneck(judgement));
    }

    [Fact]
    public void 偏りがなければしきい値未満と出す()
    {
        var judgement = Calculator().JudgeBottleneck(Ryzen7_9700X(), Rx9070Xt());

        Assert.EndsWith("しきい値 20 未満。", PerformanceLabels.ExplainBottleneck(judgement));
        Assert.StartsWith("CPU とグラボに大きな偏りはありません", PerformanceLabels.DescribeBottleneck(judgement));
    }
}
