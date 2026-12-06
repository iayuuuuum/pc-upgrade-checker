namespace PcUpgradeChecker.Web.Models;

/// <summary>グラボ(製品ごとに登録)。DB では Gpus テーブルになる。</summary>
public class Gpu : Part
{
    /// <summary>消費電力(W)。電源容量のチェックに使う。</summary>
    public int PowerW { get; set; }

    /// <summary>カードの長さ(mm)。ケースに入るかのチェックに使う。</summary>
    public int LengthMm { get; set; }

    /// <summary>
    /// 性能スコア(公開ベンチマークを参考に手入力)。
    /// レビュー記事の値が 43.4 のような小数なので、小数を入れられる double にしている。
    /// </summary>
    public double PerformanceScore { get; set; }
}
