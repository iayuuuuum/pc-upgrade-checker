using PcUpgradeChecker.Web.Logic;
using PcUpgradeChecker.Web.Models;
using static PcUpgradeChecker.Tests.TestParts;

namespace PcUpgradeChecker.Tests;

/// <summary>CandidateListBuilder(候補をまとめて作り、総額順に並べる)の単体テスト。</summary>
public class CandidateListBuilderTests
{
    private readonly CandidateListBuilder _builder = new(new UpgradePlanner(new CompatibilityChecker(new CompatibilitySettings
    {
        OtherPowerW = 100,
        PowerSafetyFactor = 1.3m,
    })));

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
