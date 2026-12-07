using PcUpgradeChecker.Web.Models;

namespace PcUpgradeChecker.Web.Logic;

/// <summary>
/// 替えたい種類(CPU / グラボ / おまかせ)の候補を全部集め、候補ごとの交換プランを作って並べる。
/// 候補の絞り込みとプラン作りは UpgradePlanner に、性能の計算は PerformanceCalculator に任せ、
/// このクラスは「まとめて作って、性能の見積もりを付けて、並べる」だけを行う。
/// </summary>
public class CandidateListBuilder
{
    private readonly UpgradePlanner _planner;
    private readonly PerformanceCalculator _performanceCalculator;

    public CandidateListBuilder(UpgradePlanner planner, PerformanceCalculator performanceCalculator)
    {
        _planner = planner;
        _performanceCalculator = performanceCalculator;
    }

    /// <summary>CPU を替える候補のプランを、総額の安い順に並べて返す。候補がなければ空のリスト。</summary>
    public List<UpgradePlan> BuildCpuPlans(PcBuild currentBuild, IEnumerable<Cpu> allCpus, PartCatalog catalog)
    {
        var plans = new List<UpgradePlan>();
        foreach (var cpu in _planner.FindCpuCandidates(currentBuild.Cpu, allCpus))
        {
            plans.Add(CreateCpuPlanWithPerformance(currentBuild, cpu, catalog));
        }
        return SortByTotalPrice(plans);
    }

    /// <summary>グラボを替える候補のプランを、総額の安い順に並べて返す。候補がなければ空のリスト。</summary>
    public List<UpgradePlan> BuildGpuPlans(PcBuild currentBuild, IEnumerable<Gpu> allGpus, PartCatalog catalog)
    {
        var plans = new List<UpgradePlan>();
        foreach (var gpu in _planner.FindGpuCandidates(currentBuild.Gpu, allGpus))
        {
            plans.Add(CreateGpuPlanWithPerformance(currentBuild, gpu, catalog));
        }
        return SortByTotalPrice(plans);
    }

    /// <summary>
    /// おまかせ:ボトルネックを判定し、替えるべき種類の候補を返す(設計.md 5.7)。
    /// CPU がボトルネックなら CPU の候補、グラボがボトルネックならグラボの候補(どちらも総額順)。
    /// 大きな偏りがなければ、CPU とグラボの両方の候補をコスパ順に並べる。
    /// </summary>
    public AutoPlanResult BuildAutoPlans(PcBuild currentBuild, IEnumerable<Cpu> allCpus, IEnumerable<Gpu> allGpus, PartCatalog catalog)
    {
        var judgement = _performanceCalculator.JudgeBottleneck(currentBuild.Cpu, currentBuild.Gpu);

        List<UpgradePlan> plans;
        if (judgement.Bottleneck == PartType.Cpu)
        {
            plans = BuildCpuPlans(currentBuild, allCpus, catalog);
        }
        else if (judgement.Bottleneck == PartType.Gpu)
        {
            plans = BuildGpuPlans(currentBuild, allGpus, catalog);
        }
        else
        {
            var bothPlans = BuildCpuPlans(currentBuild, allCpus, catalog)
                .Concat(BuildGpuPlans(currentBuild, allGpus, catalog));
            plans = SortByCostPerformance(bothPlans);
        }

        return new AutoPlanResult { Judgement = judgement, Plans = plans };
    }

    /// <summary>
    /// 候補1つ分(③候補の詳細)のプランを作る。
    /// cpuId が候補の一覧にないとき(入力専用・性能が上がらない・存在しない Id)は null。
    /// 一覧と同じ絞り込みを通すので、URL を書き換えても候補にならない製品のプランは作られない。
    /// </summary>
    public UpgradePlan? BuildCpuPlan(PcBuild currentBuild, IEnumerable<Cpu> allCpus, PartCatalog catalog, int cpuId)
    {
        var cpu = _planner.FindCpuCandidates(currentBuild.Cpu, allCpus).FirstOrDefault(c => c.Id == cpuId);
        return cpu == null ? null : CreateCpuPlanWithPerformance(currentBuild, cpu, catalog);
    }

    /// <summary>候補1つ分(③候補の詳細)のグラボのプランを作る。候補の一覧にない Id なら null。</summary>
    public UpgradePlan? BuildGpuPlan(PcBuild currentBuild, IEnumerable<Gpu> allGpus, PartCatalog catalog, int gpuId)
    {
        var gpu = _planner.FindGpuCandidates(currentBuild.Gpu, allGpus).FirstOrDefault(g => g.Id == gpuId);
        return gpu == null ? null : CreateGpuPlanWithPerformance(currentBuild, gpu, catalog);
    }

    /// <summary>
    /// おまかせのときの候補1つ分(③候補の詳細)のプラン。
    /// おまかせの一覧(BuildAutoPlans)に出る候補の中から、Id が一致するものを返す。一覧にない Id なら null。
    /// CPU とグラボの Id は DB の Parts テーブルで通し番号なので、Id だけでどちらか区別できる。
    /// </summary>
    public UpgradePlan? BuildAutoPlan(PcBuild currentBuild, IEnumerable<Cpu> allCpus, IEnumerable<Gpu> allGpus, PartCatalog catalog, int candidateId)
    {
        var result = BuildAutoPlans(currentBuild, allCpus, allGpus, catalog);
        return result.Plans.FirstOrDefault(plan => plan.Items[0].Part.Id == candidateId);
    }

    // ---- 並べ替え ----

    /// <summary>
    /// 総額の安い順に並べる。
    /// ただし、合う製品が未登録のパーツがあるプランは最後に回す。
    /// 未登録の分の価格が総額に入っておらず、実際より安く見えてしまうため。
    /// 総額が同じときは、元の並び(DB の登録順)のまま。
    /// </summary>
    public static List<UpgradePlan> SortByTotalPrice(IEnumerable<UpgradePlan> plans)
    {
        return plans
            .OrderBy(plan => plan.MissingPartTypes.Count > 0) // false(未登録なし)が先、true が後
            .ThenBy(plan => plan.TotalPriceYen)
            .ToList();
    }

    /// <summary>
    /// コスパの良い順(1万円あたりの伸びが大きい順)に並べる。コスパが同じなら総額の安い順。
    /// 未登録のパーツがあるプランは、総額が小さく見えてコスパが良く見えてしまうので最後に回す。
    /// </summary>
    public static List<UpgradePlan> SortByCostPerformance(IEnumerable<UpgradePlan> plans)
    {
        return plans
            .OrderBy(plan => plan.MissingPartTypes.Count > 0)
            .ThenByDescending(plan => plan.CostPerformance ?? double.MinValue)
            .ThenBy(plan => plan.TotalPriceYen)
            .ToList();
    }

    // ---- プランに性能の見積もりを付ける ----

    private UpgradePlan CreateCpuPlanWithPerformance(PcBuild currentBuild, Cpu newCpu, PartCatalog catalog)
    {
        var plan = _planner.CreateCpuPlan(currentBuild, newCpu, catalog);
        // グラボは替えないので、今のグラボのまま
        plan.Performance = _performanceCalculator.Estimate(currentBuild.Cpu, currentBuild.Gpu, newCpu, currentBuild.Gpu);
        return plan;
    }

    private UpgradePlan CreateGpuPlanWithPerformance(PcBuild currentBuild, Gpu newGpu, PartCatalog catalog)
    {
        var plan = _planner.CreateGpuPlan(currentBuild, newGpu, catalog);
        // CPU は替えないので、今の CPU のまま
        plan.Performance = _performanceCalculator.Estimate(currentBuild.Cpu, currentBuild.Gpu, currentBuild.Cpu, newGpu);
        return plan;
    }
}

/// <summary>おまかせの結果(ボトルネック判定と、候補のプラン)。</summary>
public class AutoPlanResult
{
    public required BottleneckJudgement Judgement { get; init; }
    public required List<UpgradePlan> Plans { get; init; }
}
