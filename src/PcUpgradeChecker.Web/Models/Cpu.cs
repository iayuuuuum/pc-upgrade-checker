namespace PcUpgradeChecker.Web.Models;

/// <summary>CPU(製品ごとに登録)。DB では Cpus テーブルになる。</summary>
public class Cpu : Part
{
    public Socket Socket { get; set; }

    /// <summary>TDP(消費電力の目安、W)。電源容量のチェックに使う。</summary>
    public int TdpW { get; set; }

    /// <summary>性能スコア(公開ベンチマークを参考に手入力)。</summary>
    public int PerformanceScore { get; set; }
}
