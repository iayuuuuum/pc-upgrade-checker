using PcUpgradeChecker.Web.Data;
using PcUpgradeChecker.Web.Logic;

namespace PcUpgradeChecker.Web.Pages;

/// <summary>
/// ② 診断結果(URL は /Result)。クエリ文字列の Id から今の構成を読み、ボトルネック判定と候補の一覧を表示する。
/// 判定は Logic/ のクラスに任せ、このクラスは受け取りと表示の準備だけを行う。
/// クエリ文字列の値(CpuId など)は親クラス BuildQueryPageModel にある。
/// </summary>
public class ResultModel : BuildQueryPageModel
{
    private readonly CatalogLoader _loader;
    private readonly CandidateListBuilder _candidateListBuilder;
    private readonly PerformanceCalculator _performanceCalculator;

    public ResultModel(CatalogLoader loader, CandidateListBuilder candidateListBuilder,
        PerformanceCalculator performanceCalculator, PerformanceSettings performanceSettings)
    {
        _loader = loader;
        _candidateListBuilder = candidateListBuilder;
        _performanceCalculator = performanceCalculator;
        PerformanceSettings = performanceSettings;
    }

    // ---- 画面に出すもの ----

    /// <summary>正規化の基準製品の名前など(「点数は◯◯を100とした値」の説明に使う)。</summary>
    public PerformanceSettings PerformanceSettings { get; }

    /// <summary>今の構成。読めなかったときは null。</summary>
    public PcBuild? CurrentBuild { get; private set; }

    /// <summary>選ばれていない、または見つからなかった種類(画面でエラーとして出す)。</summary>
    public List<PartType> NotFoundPartTypes { get; private set; } = new();

    /// <summary>替えたい種類が正しくないときのエラー。</summary>
    public string? TargetError { get; private set; }

    /// <summary>今の構成のボトルネック判定(おまかせ・手動のどちらでも、判断材料として出す)。</summary>
    public BottleneckJudgement? Judgement { get; private set; }

    /// <summary>候補ごとの交換プラン(並べ替え済み)。</summary>
    public List<UpgradePlan> Plans { get; private set; } = new();

    /// <summary>実際に使っている並べ方(Sort が選ばれていなければ、種類に応じた初期値)。</summary>
    public PlanSortOrder CurrentSort { get; private set; }

    public void OnGet()
    {
        // URL は手で書き換えられるので、決められた値以外が来ても例外にせずエラー表示にする
        if (!AreTargetAndSortValid())
        {
            TargetError = "替えたいパーツか並べ方の指定が正しくありません。構成を直して、もう一度診断してください。";
            return;
        }

        var loadResult = _loader.LoadBuild(ToSelection());
        if (loadResult.Build == null)
        {
            NotFoundPartTypes = loadResult.NotFoundPartTypes;
            return;
        }

        CurrentBuild = loadResult.Build;
        Judgement = _performanceCalculator.JudgeBottleneck(CurrentBuild.Cpu, CurrentBuild.Gpu);
        var catalog = _loader.LoadCatalog();

        List<UpgradePlan> plans;
        if (Target == UpgradeTarget.Cpu)
        {
            plans = _candidateListBuilder.BuildCpuPlans(CurrentBuild, _loader.LoadCpus(), catalog);
        }
        else if (Target == UpgradeTarget.Gpu)
        {
            plans = _candidateListBuilder.BuildGpuPlans(CurrentBuild, _loader.LoadGpus(), catalog);
        }
        else
        {
            plans = _candidateListBuilder.BuildAutoPlans(CurrentBuild, _loader.LoadCpus(), _loader.LoadGpus(), catalog).Plans;
        }

        // 並べ方:選ばれていなければ、おまかせはコスパ順、手動(CPU・グラボ)は総額順(ユーザー確認済みの決定)
        CurrentSort = Sort ?? (Target == UpgradeTarget.Auto ? PlanSortOrder.CostPerformance : PlanSortOrder.TotalPrice);
        Plans = CurrentSort == PlanSortOrder.CostPerformance
            ? CandidateListBuilder.SortByCostPerformance(plans)
            : CandidateListBuilder.SortByTotalPrice(plans);
    }

    /// <summary>候補が CPU とグラボの両方を含むか(おまかせで偏りなしのとき)。表に種類を出すかどうかに使う。</summary>
    public bool HasMixedPartTypes()
    {
        return Plans.Select(plan => plan.Items[0].PartType).Distinct().Count() > 1;
    }

    /// <summary>価格の時点の表示(例:「2026年12月」)。</summary>
    public string GetPriceMonthLabel()
    {
        return PriceLabels.FormatMonth(Plans.SelectMany(plan => plan.Items));
    }

    /// <summary>③候補の詳細へのリンクの URL。今の選択に、候補の Id を足して渡す。</summary>
    public string GetDetailUrl(UpgradePlan plan)
    {
        return GetPageUrl("/Detail", new { CandidateId = plan.Items[0].Part.Id, Sort = CurrentSort });
    }

    /// <summary>並べ替えのリンクの URL。</summary>
    public string GetSortUrl(PlanSortOrder sort)
    {
        return GetPageUrl("/Result", new { Sort = sort });
    }
}
