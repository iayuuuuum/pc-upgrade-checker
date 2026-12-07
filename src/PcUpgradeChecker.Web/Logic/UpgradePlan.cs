using PcUpgradeChecker.Web.Models;

namespace PcUpgradeChecker.Web.Logic;

/// <summary>
/// 候補1つ分の交換プラン(何を買うか、総額、警告)。
/// 段階8で②診断結果・③候補の詳細に表示する。
/// </summary>
public class UpgradePlan
{
    /// <summary>買うパーツ。1行目は候補(替えたいパーツ)、2行目以降は連鎖で必要になったパーツ。</summary>
    public List<PlanItem> Items { get; } = new();

    /// <summary>連鎖で必要になったが、合う製品が DB に登録されていなかった種類。</summary>
    public List<PartType> MissingPartTypes { get; } = new();

    /// <summary>「要確認」などの警告(設計.md 5.5)。</summary>
    public List<string> Warnings { get; } = new();

    /// <summary>互換性チェック ①〜④ の結果と根拠(チェックした順)。③候補の詳細で表示する。</summary>
    public List<CompatibilityCheckRecord> Checks { get; } = new();

    /// <summary>必要な電源容量(W)。判定の根拠として画面に出す。</summary>
    public int RequiredPowerSupplyW { get; set; }

    /// <summary>
    /// 総額(円)。買うパーツの価格の合計。
    /// 未登録の種類があるときは、その分が入っていないので、画面では注意を添える。
    /// </summary>
    public int TotalPriceYen => Items.Sum(item => item.PriceYen);

    /// <summary>性能の見積もり(交換前後の点数と伸び)。CandidateListBuilder が付ける。</summary>
    public PerformanceEstimate? Performance { get; set; }

    /// <summary>
    /// コスパ = 性能の伸び(%)÷ 総額(万円)=「1万円あたり何 % 伸びるか」(設計.md 5.6)。
    /// 性能の見積もりがない、または総額が 0 円のときは null。
    /// </summary>
    public double? CostPerformance
    {
        get
        {
            if (Performance == null || TotalPriceYen <= 0)
            {
                return null;
            }
            double totalManYen = TotalPriceYen / 10000.0;
            return Performance.GrowthPercent / totalManYen;
        }
    }
}

/// <summary>互換性チェック1つ分の結果。</summary>
public class CompatibilityCheckRecord
{
    /// <summary>チェックの名前(例:「① ソケット」)。</summary>
    public required string Name { get; init; }

    public required CheckOutcome Outcome { get; init; }

    /// <summary>判定の根拠(例:「CPU Ryzen 7 9700X:AM5 / マザボ AM4・DDR4:AM4 → AM5・DDR5 に交換」)。</summary>
    public required string Basis { get; init; }
}

/// <summary>互換性チェックの結果の種類。</summary>
public enum CheckOutcome
{
    /// <summary>合う(交換しなくてよい)。</summary>
    Compatible,

    /// <summary>合わないので交換する。</summary>
    Replaced,

    /// <summary>合わないが、合う製品が未登録。</summary>
    NotRegistered,

    /// <summary>判定に必要な情報がないので要確認(ケースが「分からない」など)。</summary>
    NeedsCheck,

    /// <summary>前のチェックの結果が決まらないので判定していない。</summary>
    NotChecked,
}

/// <summary>買うパーツ1つ分。</summary>
public class PlanItem
{
    public required PartType PartType { get; init; }
    public required Part Part { get; init; }

    /// <summary>価格(円)。いちばん新しい価格の記録の値。</summary>
    public required int PriceYen { get; init; }

    /// <summary>いつ時点の価格か。「◯月時点の目安」の表示に使う。</summary>
    public required DateOnly PriceRecordedOn { get; init; }
}
