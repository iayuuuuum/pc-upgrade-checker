namespace PcUpgradeChecker.Web.Models;

/// <summary>
/// ケース(規格の代表で登録。例:グラボ最大長 〜340mm)。DB では Cases テーブルになる。
/// クラス名を Case にしないのは、C# の switch 文の case と紛らわしいため。
/// </summary>
public class PcCase : Part
{
    /// <summary>入るグラボの最大長(mm)。</summary>
    public int MaxGpuLengthMm { get; set; }
}
