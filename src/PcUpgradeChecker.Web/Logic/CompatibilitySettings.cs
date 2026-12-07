namespace PcUpgradeChecker.Web.Logic;

/// <summary>
/// 互換性チェックで使う数値の設定。appsettings.json の "Compatibility" から読む。
/// 数値をコードに直接書かないのは、調整したくなったときにコードを変えずに済むようにするため。
/// </summary>
public class CompatibilitySettings
{
    /// <summary>CPU・グラボ以外(マザボ、メモリ、ストレージ、ファンなど)の消費電力の見込み(W)。</summary>
    public int OtherPowerW { get; set; }

    /// <summary>
    /// 電源の余裕の倍率(例:1.3 なら、見積もった消費電力の 1.3 倍の容量を求める)。
    /// double だと倍率によっては 650 × 1.1 が 715.00000000000011 のようにわずかにずれ、
    /// 切り上げで 1W 多くなってしまう。設定値を変えてもずれないよう、小数を正確に扱える decimal にしている。
    /// </summary>
    public decimal PowerSafetyFactor { get; set; }
}
