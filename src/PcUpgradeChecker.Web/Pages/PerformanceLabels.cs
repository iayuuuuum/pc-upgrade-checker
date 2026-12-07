using System.Globalization;
using PcUpgradeChecker.Web.Logic;

namespace PcUpgradeChecker.Web.Pages;

/// <summary>
/// 性能の点数・伸び・コスパ・ボトルネック判定の表示の仕方をまとめる(②③で同じ書き方にするため)。
/// 小数は InvariantCulture(地域の設定に左右されない書式)で「55.7」のようにそろえる。
/// </summary>
public static class PerformanceLabels
{
    /// <summary>点数(例:「55.7」)。</summary>
    public static string FormatPoints(double points)
    {
        return points.ToString("0.0", CultureInfo.InvariantCulture);
    }

    /// <summary>性能の伸び(例:「+37.0%」)。</summary>
    public static string FormatGrowth(double growthPercent)
    {
        return growthPercent.ToString("+0.0;-0.0;+0.0", CultureInfo.InvariantCulture) + "%";
    }

    /// <summary>コスパ(例:「+2.79%」= 1万円あたり 2.79% 伸びる)。計算できないときは「-」。</summary>
    public static string FormatCostPerformance(double? costPerformance)
    {
        if (costPerformance == null)
        {
            return "-";
        }
        return costPerformance.Value.ToString("+0.00;-0.00;+0.00", CultureInfo.InvariantCulture) + "%";
    }

    /// <summary>
    /// ボトルネック判定の結論の文。
    /// 例:「CPU がボトルネックになっている可能性があります」
    /// </summary>
    public static string DescribeBottleneck(BottleneckJudgement judgement)
    {
        return judgement.Bottleneck switch
        {
            PartType.Cpu => "CPU がボトルネックになっている可能性があります(グラボの性能を CPU が活かしきれていない)。",
            PartType.Gpu => "グラボがボトルネックになっている可能性があります(CPU の性能をグラボが活かしきれていない)。",
            _ => "CPU とグラボに大きな偏りはありません。",
        };
    }

    /// <summary>
    /// ボトルネック判定の根拠の文。
    /// 例:「CPU 55.7点 / グラボ 76.9点。差(グラボ − CPU)は +21.2 で、しきい値 20 以上」
    /// </summary>
    public static string ExplainBottleneck(BottleneckJudgement judgement)
    {
        string difference = judgement.Difference.ToString("+0.0;-0.0;0.0", CultureInfo.InvariantCulture);
        string threshold = judgement.Threshold.ToString("0.#", CultureInfo.InvariantCulture);
        string comparison = judgement.Bottleneck == null ? $"しきい値 {threshold} 未満" : $"しきい値 {threshold} 以上";

        return $"CPU {FormatPoints(judgement.CpuPoints)}点 / グラボ {FormatPoints(judgement.GpuPoints)}点。"
            + $"差(グラボ − CPU)は {difference} で、差の大きさが{comparison}。";
    }
}
