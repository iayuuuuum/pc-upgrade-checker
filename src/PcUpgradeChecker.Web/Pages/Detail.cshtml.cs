using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using PcUpgradeChecker.Web.Data;
using PcUpgradeChecker.Web.Logic;

namespace PcUpgradeChecker.Web.Pages;

/// <summary>
/// ③ 候補の詳細(URL は /Detail)。②と同じクエリ文字列に CandidateId を足して受け取り、
/// 候補1つ分の内訳・互換性チェックの結果と根拠・要確認の警告を表示する。
/// </summary>
public class DetailModel : BuildQueryPageModel
{
    private readonly CatalogLoader _loader;
    private readonly CandidateListBuilder _candidateListBuilder;

    public DetailModel(CatalogLoader loader, CandidateListBuilder candidateListBuilder, PerformanceSettings performanceSettings)
    {
        _loader = loader;
        _candidateListBuilder = candidateListBuilder;
        PerformanceSettings = performanceSettings;
    }

    /// <summary>詳細を見る候補(CPU またはグラボ)の Id。</summary>
    [BindProperty(SupportsGet = true)] public int? CandidateId { get; set; }

    // ---- 画面に出すもの ----

    /// <summary>正規化の基準製品の名前など(性能の根拠の説明に使う)。</summary>
    public PerformanceSettings PerformanceSettings { get; }

    /// <summary>表示できないときのエラー。null なら Plan を表示する。</summary>
    public string? ErrorMessage { get; private set; }

    /// <summary>候補1つ分の交換プラン。</summary>
    public UpgradePlan? Plan { get; private set; }

    public void OnGet()
    {
        if (!AreTargetAndSortValid())
        {
            ErrorMessage = "替えたいパーツか並べ方の指定が正しくありません。";
            return;
        }

        var loadResult = _loader.LoadBuild(ToSelection());
        if (loadResult.Build == null)
        {
            var names = loadResult.NotFoundPartTypes.Select(PartTypeNames.ToJapanese);
            ErrorMessage = $"次のパーツが選ばれていないか、見つかりませんでした:{string.Join("、", names)}";
            return;
        }

        if (CandidateId == null)
        {
            ErrorMessage = "候補が選ばれていません。";
            return;
        }

        var catalog = _loader.LoadCatalog();
        if (Target == UpgradeTarget.Cpu)
        {
            Plan = _candidateListBuilder.BuildCpuPlan(loadResult.Build, _loader.LoadCpus(), catalog, CandidateId.Value);
        }
        else if (Target == UpgradeTarget.Gpu)
        {
            Plan = _candidateListBuilder.BuildGpuPlan(loadResult.Build, _loader.LoadGpus(), catalog, CandidateId.Value);
        }
        else
        {
            // おまかせ:②の一覧に出る候補(ボトルネックの側)の中から探す
            Plan = _candidateListBuilder.BuildAutoPlan(loadResult.Build, _loader.LoadCpus(), _loader.LoadGpus(), catalog, CandidateId.Value);
        }

        // 候補の一覧にない製品(入力専用・今より性能が上がらない・存在しない Id)は表示しない
        if (Plan == null)
        {
            ErrorMessage = "この候補は見つかりません。今の構成の候補の一覧にない製品です。";
        }
    }

    /// <summary>②診断結果(候補の一覧)に戻るリンクの URL。</summary>
    public string GetResultUrl() => GetPageUrl("/Result");

    /// <summary>
    /// 性能の伸びの計算式(例:「76.3 ÷ 55.7 − 1 = +37.0%」)。
    /// </summary>
    public static string ExplainGrowth(PerformanceEstimate estimate)
    {
        return $"{PerformanceLabels.FormatPoints(estimate.AfterEffectivePoints)} ÷ {PerformanceLabels.FormatPoints(estimate.BeforeEffectivePoints)} − 1"
            + $" = {PerformanceLabels.FormatGrowth(estimate.GrowthPercent)}";
    }

    /// <summary>
    /// コスパの計算式(例:「37.0 ÷ 13.28万円 = +2.79%(1万円あたり)」)。
    /// </summary>
    public static string ExplainCostPerformance(UpgradePlan plan)
    {
        if (plan.Performance == null || plan.CostPerformance == null)
        {
            return "-";
        }
        string growth = plan.Performance.GrowthPercent.ToString("0.0", CultureInfo.InvariantCulture);
        string totalManYen = (plan.TotalPriceYen / 10000.0).ToString("0.00", CultureInfo.InvariantCulture);
        return $"{growth} ÷ {totalManYen}万円 = {PerformanceLabels.FormatCostPerformance(plan.CostPerformance)}(1万円あたり)";
    }

    /// <summary>チェックの結果を、画面に出す言葉と色(Bootstrap の CSS クラス)にする。</summary>
    public static (string Label, string CssClass) DescribeOutcome(CheckOutcome outcome)
    {
        return outcome switch
        {
            CheckOutcome.Compatible => ("合う", "text-success"),
            CheckOutcome.Replaced => ("交換する", "text-primary"),
            CheckOutcome.NotRegistered => ("交換が必要(対応する製品が未登録)", "text-danger"),
            CheckOutcome.NeedsCheck => ("要確認", "text-warning-emphasis"),
            CheckOutcome.NotChecked => ("判定できない", "text-muted"),
            _ => (outcome.ToString(), ""),
        };
    }
}
