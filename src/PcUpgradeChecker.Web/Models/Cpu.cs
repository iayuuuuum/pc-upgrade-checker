namespace PcUpgradeChecker.Web.Models;

/// <summary>CPU(製品ごとに登録)。DB では Cpus テーブルになる。</summary>
public class Cpu : Part
{
    public Socket Socket { get; set; }

    /// <summary>
    /// 最大消費電力(W)。電源容量のチェックに使う。
    /// AMD は PPT(TDP×1.35)、Intel は Maximum Turbo Power の値を入れる。
    /// TDP はメーカーによって意味が違い、そのままだと電源を少なく見積もるため、最大値にそろえている。
    /// </summary>
    public int MaxPowerW { get; set; }

    /// <summary>
    /// 性能スコア(公開ベンチマークを参考に手入力)。
    /// レビュー記事の値が 72.6 のような小数なので、小数を入れられる double にしている。
    /// </summary>
    public double PerformanceScore { get; set; }
}
