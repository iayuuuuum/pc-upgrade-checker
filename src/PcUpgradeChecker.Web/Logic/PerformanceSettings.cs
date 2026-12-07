namespace PcUpgradeChecker.Web.Logic;

/// <summary>
/// 性能の計算で使う設定。appsettings.json の "Performance" から読む(設計.md 5.6・5.7)。
/// </summary>
public class PerformanceSettings
{
    /// <summary>正規化の基準にする CPU の製品名(この製品を 100 点とする)。</summary>
    public string BaselineCpuName { get; set; } = "";

    /// <summary>正規化の基準にするグラボの製品名(この製品を 100 点とする)。</summary>
    public string BaselineGpuName { get; set; } = "";

    /// <summary>ボトルネックと判定する、CPU とグラボの点数の差(この値以上の差があればボトルネック)。</summary>
    public double BottleneckThreshold { get; set; }
}
