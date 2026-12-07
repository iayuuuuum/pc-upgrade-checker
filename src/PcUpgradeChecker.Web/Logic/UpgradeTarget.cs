namespace PcUpgradeChecker.Web.Logic;

/// <summary>替えたいパーツの種類(①構成入力で選ぶ)。</summary>
public enum UpgradeTarget
{
    /// <summary>おまかせ:ボトルネックを判定して、替える種類を決める(設計.md 5.7)。</summary>
    Auto,

    Cpu,
    Gpu,
}

/// <summary>UpgradeTarget を画面に出すための日本語名に変える。</summary>
public static class UpgradeTargetNames
{
    public static string ToJapanese(UpgradeTarget target)
    {
        return target switch
        {
            UpgradeTarget.Auto => "おまかせ",
            UpgradeTarget.Cpu => "CPU",
            UpgradeTarget.Gpu => "グラボ",
            _ => target.ToString(),
        };
    }
}
