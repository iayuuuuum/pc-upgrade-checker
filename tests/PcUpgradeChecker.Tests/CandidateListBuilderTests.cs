using PcUpgradeChecker.Web.Logic;
using PcUpgradeChecker.Web.Models;
using static PcUpgradeChecker.Tests.TestParts;

namespace PcUpgradeChecker.Tests;

/// <summary>CandidateListBuilder(候補をまとめて作り、総額順に並べる)の単体テスト。</summary>
public class CandidateListBuilderTests
{
    private readonly CandidateListBuilder _builder = new(
        new UpgradePlanner(new CompatibilityChecker(new CompatibilitySettings
        {
            OtherPowerW = 100,
            PowerSafetyFactor = 1.3m,
        })),
        Calculator());

    /// <summary>各プランの候補(1行目のパーツ)の名前を、並び順のまま取り出す。</summary>
    private static string[] CandidateNamesOf(List<UpgradePlan> plans) => plans.Select(plan => plan.Items[0].Part.Name).ToArray();

    private static List<Cpu> AllCpus() => new() { Ryzen7_5700X(), Ryzen7_5800XT(), Ryzen7_5700X3D(), Ryzen7_9700X(), CoreI5_14400F() };

    [Fact]
    public void CPUの候補を総額の安い順に並べる()
    {
        // 5700X から:14400F(25,000 + マザボ 16,500 = 41,500円)、9700X(41,000 + 19,800 + 71,980 = 132,780円)
        // 5800XT(性能が同じ)と 5700X3D(価格なし)は候補に出ない
        var plans = _builder.BuildCpuPlans(Am4Build(), AllCpus(), SeedCatalog());

        Assert.Equal(new[] { "Core i5-14400F", "Ryzen 7 9700X" }, CandidateNamesOf(plans));
        Assert.Equal(new[] { 41500, 132780 }, plans.Select(plan => plan.TotalPriceYen));
    }

    [Fact]
    public void グラボの候補を総額の安い順に並べる()
    {
        // RTX 4060 + 400W + 〜340mm のケースから:
        //   RTX 5060:84,000 + 電源 650W 9,600 = 93,600円
        //   RTX 5070:150,000 + 電源 650W 9,600 = 159,600円
        //   RTX 5090:1,300,000 + ケース 〜400mm 15,000 + 電源 1200W 22,100 = 1,337,100円
        var build = Am4Build();
        build.Gpu = Rtx4060();
        build.PowerSupply = Psu(400);
        var allGpus = new List<Gpu> { Rtx5090(), Rtx4060(), Rtx5070(), Rtx5060() }; // わざと高い順に入れておく

        var plans = _builder.BuildGpuPlans(build, allGpus, SeedCatalog());

        Assert.Equal(new[] { "RTX 5060", "RTX 5070", "RTX 5090" }, CandidateNamesOf(plans));
        Assert.Equal(new[] { 93600, 159600, 1337100 }, plans.Select(plan => plan.TotalPriceYen));
    }

    [Fact]
    public void 未登録のパーツがあるプランは総額が安く見えても最後に回す()
    {
        // AM5 のマザボがないと、9700X のプランは 41,000円(CPU だけ)になり 14400F(41,500円)より安く見える。
        // 実際はマザボとメモリの分が入っていないので、後ろに回す
        var catalog = SeedCatalog();
        catalog.Motherboards.RemoveAll(motherboard => motherboard.Socket == Socket.AM5);

        var plans = _builder.BuildCpuPlans(Am4Build(), AllCpus(), catalog);

        Assert.Equal(new[] { "Core i5-14400F", "Ryzen 7 9700X" }, CandidateNamesOf(plans));
        Assert.Equal(41000, plans[1].TotalPriceYen);
        Assert.Equal(new[] { PartType.Motherboard }, plans[1].MissingPartTypes);
    }

    /// <summary>Id を 1 から順に振った CPU の一覧(DB から読んだときと同じように、Id で候補を選べるようにする)。</summary>
    private static List<Cpu> AllCpusWithIds()
    {
        var cpus = AllCpus();
        for (int i = 0; i < cpus.Count; i++)
        {
            cpus[i].Id = i + 1; // 1:5700X、2:5800XT、3:5700X3D、4:9700X、5:14400F
        }
        return cpus;
    }

    [Fact]
    public void 候補のIdを指定すると候補1つ分のプランを作る()
    {
        var plan = _builder.BuildCpuPlan(Am4Build(), AllCpusWithIds(), SeedCatalog(), cpuId: 4);

        Assert.NotNull(plan);
        Assert.Equal("Ryzen 7 9700X", plan.Items[0].Part.Name);
        Assert.Equal(132780, plan.TotalPriceYen);
    }

    [Theory]
    [InlineData(3)]     // 5700X3D:入力専用(価格なし)
    [InlineData(2)]     // 5800XT:性能が今の 5700X と同じ
    [InlineData(99999)] // 存在しない Id
    public void 候補の一覧にないIdならnullを返す(int cpuId)
    {
        var plan = _builder.BuildCpuPlan(Am4Build(), AllCpusWithIds(), SeedCatalog(), cpuId);

        Assert.Null(plan);
    }

    [Fact]
    public void グラボも候補のIdを指定するとプランを作る()
    {
        var build = Am4Build();
        build.Gpu = Rtx4060();
        var gpus = new List<Gpu> { Rtx4060(), Rtx5060() };
        gpus[0].Id = 1;
        gpus[1].Id = 2;

        Assert.Equal("RTX 5060", _builder.BuildGpuPlan(build, gpus, SeedCatalog(), gpuId: 2)!.Items[0].Part.Name);
        Assert.Null(_builder.BuildGpuPlan(build, gpus, SeedCatalog(), gpuId: 1)); // 今のグラボ自身は候補ではない
    }

    // ---- 性能の見積もりとコスパ(段階9) ----

    /// <summary>5700X + RX 9070 XT の構成(作る動機の構成。CPU がボトルネック)。</summary>
    private static PcBuild MyBuild()
    {
        var build = Am4Build();
        build.Gpu = Rx9070Xt();
        return build;
    }

    [Fact]
    public void プランに性能の伸びとコスパが付く()
    {
        // 9700X:伸び 74 ÷ 54 − 1 = 37.0%、総額 132,780円 = 13.278万円 → コスパ 37.04 ÷ 13.278 = 2.79
        // 14400F:伸び 58 ÷ 54 − 1 = 7.407%、総額 41,500円 → コスパ 7.407 ÷ 4.15 = 1.785 → 1.78
        var plans = _builder.BuildCpuPlans(MyBuild(), AllCpus(), SeedCatalog());

        var plan9700X = plans.Single(plan => plan.Items[0].Part.Name == "Ryzen 7 9700X");
        Assert.Equal(37.0, plan9700X.Performance!.GrowthPercent, precision: 1);
        Assert.Equal(2.79, plan9700X.CostPerformance!.Value, precision: 2);

        var plan14400F = plans.Single(plan => plan.Items[0].Part.Name == "Core i5-14400F");
        Assert.Equal(1.78, plan14400F.CostPerformance!.Value, precision: 2);
    }

    [Fact]
    public void コスパ順に並べ替えられる()
    {
        var plans = _builder.BuildCpuPlans(MyBuild(), AllCpus(), SeedCatalog());

        var sorted = CandidateListBuilder.SortByCostPerformance(plans);

        // 総額順では 14400F が先だが、コスパ順では 9700X(2.79)が 14400F(1.78)より先
        Assert.Equal(new[] { "Ryzen 7 9700X", "Core i5-14400F" }, CandidateNamesOf(sorted));
    }

    [Fact]
    public void コスパ順でも未登録のパーツがあるプランは最後に回す()
    {
        // AM5 のマザボがないと、9700X の総額は 41,000円(CPU だけ)になり、コスパが 9.0 と良く見えてしまう
        var catalog = SeedCatalog();
        catalog.Motherboards.RemoveAll(motherboard => motherboard.Socket == Socket.AM5);
        var plans = _builder.BuildCpuPlans(MyBuild(), AllCpus(), catalog);

        var sorted = CandidateListBuilder.SortByCostPerformance(plans);

        Assert.Equal(new[] { "Core i5-14400F", "Ryzen 7 9700X" }, CandidateNamesOf(sorted));
    }

    // ---- おまかせ(段階9) ----

    private static List<Gpu> AllGpus() => new() { Rtx4060(), Rtx5060(), Rtx5070(), Rx9070Xt(), Rtx5090() };

    [Fact]
    public void おまかせでCPUがボトルネックならCPUの候補を出す()
    {
        var result = _builder.BuildAutoPlans(MyBuild(), AllCpus(), AllGpus(), SeedCatalog());

        Assert.Equal(PartType.Cpu, result.Judgement.Bottleneck);
        Assert.NotEmpty(result.Plans);
        Assert.All(result.Plans, plan => Assert.Equal(PartType.Cpu, plan.Items[0].PartType));
    }

    [Fact]
    public void おまかせでグラボがボトルネックならグラボの候補を出す()
    {
        // 9800X3D(100)+ RTX 5060(43.4)
        var build = new PcBuild
        {
            Cpu = Ryzen7_9800X3D(),
            Motherboard = Am5Ddr5(),
            Memory = Ddr5_32Gb(),
            Gpu = Rtx5060(),
            PowerSupply = Psu(750),
            Case = Case(340),
        };

        var result = _builder.BuildAutoPlans(build, AllCpus(), AllGpus(), SeedCatalog());

        Assert.Equal(PartType.Gpu, result.Judgement.Bottleneck);
        Assert.NotEmpty(result.Plans);
        Assert.All(result.Plans, plan => Assert.Equal(PartType.Gpu, plan.Items[0].PartType));
    }

    [Fact]
    public void おまかせで偏りがなければCPUとグラボの両方をコスパ順に出す()
    {
        // 9700X(76.3)+ 9070 XT(76.9)。差 0.6 で偏りなし
        //   CPU 候補 9800X3D:実効性能 76.3 → 76.9(グラボで頭打ち)、伸び 0.8%、60,000円 → コスパ 0.13
        //   グラボ候補 RTX 5090:実効性能 76.3 のまま(CPU で頭打ち)、伸び 0% → コスパ 0
        var build = new PcBuild
        {
            Cpu = Ryzen7_9700X(),
            Motherboard = Am5Ddr5(),
            Memory = Ddr5_32Gb(),
            Gpu = Rx9070Xt(),
            PowerSupply = Psu(750),
            Case = Case(340),
        };
        var allCpus = new List<Cpu>(AllCpus()) { Ryzen7_9800X3D() };

        var result = _builder.BuildAutoPlans(build, allCpus, AllGpus(), SeedCatalog());

        Assert.Null(result.Judgement.Bottleneck);
        Assert.Equal(new[] { "Ryzen 7 9800X3D", "RTX 5090" }, CandidateNamesOf(result.Plans));
        Assert.Equal(0.13, result.Plans[0].CostPerformance!.Value, precision: 2);
        Assert.Equal(0, result.Plans[1].CostPerformance!.Value, precision: 6);
    }

    [Fact]
    public void おまかせの候補1つ分はおまかせの一覧に出る候補からだけ作る()
    {
        // 5700X + 9070 XT は CPU がボトルネックなので、おまかせの一覧は CPU の候補だけ
        var cpus = AllCpusWithIds(); // 4:9700X
        var gpus = AllGpus();
        for (int i = 0; i < gpus.Count; i++)
        {
            gpus[i].Id = 100 + i; // 104:RTX 5090(CPU と重ならない Id にする)
        }

        var cpuPlan = _builder.BuildAutoPlan(MyBuild(), cpus, gpus, SeedCatalog(), candidateId: 4);
        var gpuPlan = _builder.BuildAutoPlan(MyBuild(), cpus, gpus, SeedCatalog(), candidateId: 104);

        Assert.Equal("Ryzen 7 9700X", cpuPlan!.Items[0].Part.Name);
        Assert.Null(gpuPlan); // グラボはおまかせの一覧に出ないので null
    }

    [Fact]
    public void 候補がなければ空のリストを返す()
    {
        // 今の CPU が一番性能が高い場合
        var build = Am4Build();
        build.Cpu = Ryzen7_9700X();
        build.Motherboard = Am5Ddr5();
        build.Memory = Ddr5_32Gb();

        var plans = _builder.BuildCpuPlans(build, AllCpus(), SeedCatalog());

        Assert.Empty(plans);
    }
}
