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

    /// <summary>必要な電源容量(W)。判定の根拠として画面に出す。</summary>
    public int RequiredPowerSupplyW { get; set; }

    /// <summary>
    /// 総額(円)。買うパーツの価格の合計。
    /// 未登録の種類があるときは、その分が入っていないので、画面では注意を添える。
    /// </summary>
    public int TotalPriceYen => Items.Sum(item => item.PriceYen);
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
