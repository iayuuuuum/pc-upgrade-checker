using PcUpgradeChecker.Web.Logic;
using PcUpgradeChecker.Web.Models;
using static PcUpgradeChecker.Tests.TestParts;

namespace PcUpgradeChecker.Tests;

/// <summary>
/// UpgradePlanner(候補の絞り込み、連鎖で買うパーツの選び方、総額、警告)の単体テスト。
/// パーツと価格はシードデータと同じ値(TestParts.cs)を使う。
/// </summary>
public class UpgradePlannerTests
{
    private readonly UpgradePlanner _planner = new(new CompatibilityChecker(new CompatibilitySettings
    {
        OtherPowerW = 100,
        PowerSafetyFactor = 1.3m,
    }));

    /// <summary>プランの買うパーツの種類を、並び順のまま取り出す(比べやすくするため)。</summary>
    private static PartType[] TypesOf(UpgradePlan plan) => plan.Items.Select(item => item.PartType).ToArray();

    /// <summary>プランから、指定の種類の買うパーツの名前を取り出す。</summary>
    private static string NameOf(UpgradePlan plan, PartType partType) => plan.Items.Single(item => item.PartType == partType).Part.Name;

    // ---- 候補の絞り込み(設計.md 5.2) ----

    [Fact]
    public void CPUの候補は今より性能が高く価格の記録があるものだけ()
    {
        var allCpus = new List<Cpu> { Ryzen7_5700X(), Ryzen7_5800XT(), Ryzen7_5700X3D(), Ryzen7_9700X(), CoreI5_14400F() };

        var candidates = _planner.FindCpuCandidates(Ryzen7_5700X(), allCpus);

        // 5700X3D は性能は高いが価格の記録がない(入力専用)ので出ない(設計.md 5.8 の例)。
        // 5800XT は性能スコアが 5700X と同じ 54 なので出ない。
        Assert.Equal(new[] { "Ryzen 7 9700X", "Core i5-14400F" }, candidates.Select(cpu => cpu.Name));
    }

    [Fact]
    public void グラボの候補は今より性能が高く価格の記録があるものだけ()
    {
        var inputOnlyGpu = new Gpu { Name = "入力専用のテスト用", PerformanceScore = 90 }; // 価格なし
        var allGpus = new List<Gpu> { Rtx4060(), Rtx5060(), Rtx5070(), inputOnlyGpu };

        var candidates = _planner.FindGpuCandidates(Rtx4060(), allGpus);

        Assert.Equal(new[] { "RTX 5060", "RTX 5070" }, candidates.Select(gpu => gpu.Name));
    }

    // ---- CPU を替える(設計.md 5.8 の例) ----

    [Fact]
    public void 同じソケットのCPUならCPUだけ買いBIOS更新の警告を出す()
    {
        var plan = _planner.CreateCpuPlan(Am4Build(), Ryzen7_5800XT(), SeedCatalog());

        Assert.Equal(new[] { PartType.Cpu }, TypesOf(plan));
        Assert.Equal(40000, plan.TotalPriceYen);
        Assert.Empty(plan.MissingPartTypes);
        Assert.Contains(plan.Warnings, warning => warning.Contains("BIOS"));
        Assert.DoesNotContain(plan.Warnings, warning => warning.Contains("CPUクーラー"));
    }

    [Fact]
    public void AM5のCPUならマザボとDDR5メモリも買う()
    {
        // 5700X(AM4・DDR4 32GB)→ 9700X(AM5)。AM5 のマザボは DDR5 なので、32GB 以上の DDR5 も必要
        var plan = _planner.CreateCpuPlan(Am4Build(), Ryzen7_9700X(), SeedCatalog());

        Assert.Equal(new[] { PartType.Cpu, PartType.Motherboard, PartType.Memory }, TypesOf(plan));
        Assert.Equal("AM5・DDR5", NameOf(plan, PartType.Motherboard));
        Assert.Equal("DDR5 32GB", NameOf(plan, PartType.Memory));
        Assert.Equal(41000 + 19800 + 71980, plan.TotalPriceYen);
        Assert.Contains(plan.Warnings, warning => warning.Contains("CPUクーラー"));
        Assert.DoesNotContain(plan.Warnings, warning => warning.Contains("BIOS"));
    }

    [Fact]
    public void マザボは単体ではなく連鎖全体で一番安いものを選ぶ()
    {
        // 5700X(DDR4 32GB)→ 14400F(LGA1700)
        //   LGA1700・DDR4:16,500円(今のメモリを使える)
        //   LGA1700・DDR5: 8,190円 + DDR5 32GB 71,980円 = 80,170円
        // マザボ単体では DDR5 用が安いが、連鎖全体では DDR4 用が安い
        var plan = _planner.CreateCpuPlan(Am4Build(), CoreI5_14400F(), SeedCatalog());

        Assert.Equal(new[] { PartType.Cpu, PartType.Motherboard }, TypesOf(plan));
        Assert.Equal("LGA1700・DDR4", NameOf(plan, PartType.Motherboard));
        Assert.Equal(25000 + 16500, plan.TotalPriceYen);
    }

    [Fact]
    public void メモリまでそろうマザボを優先する()
    {
        // DDR5 のメモリが1つも登録されていない場合、LGA1700・DDR5(8,190円)は安く見えるがメモリが買えない。
        // メモリまでそろう LGA1700・DDR4(16,500円)を選ぶ
        var catalog = SeedCatalog();
        catalog.Memories.RemoveAll(memory => memory.MemoryType == MemoryType.DDR5);

        var plan = _planner.CreateCpuPlan(Am4Build(), CoreI5_14400F(), catalog);

        Assert.Equal("LGA1700・DDR4", NameOf(plan, PartType.Motherboard));
        Assert.Empty(plan.MissingPartTypes);
    }

    [Theory]
    [InlineData(16, "DDR5 16GB")]
    [InlineData(32, "DDR5 32GB")]
    [InlineData(64, "DDR5 64GB")]
    public void 新しいメモリは今の容量以上で一番安いもの(int currentCapacityGb, string expectedMemoryName)
    {
        var build = Am4Build();
        build.Memory = new Memory { Name = "今のメモリ", MemoryType = MemoryType.DDR4, CapacityGb = currentCapacityGb };

        var plan = _planner.CreateCpuPlan(build, Ryzen7_9700X(), SeedCatalog());

        Assert.Equal(expectedMemoryName, NameOf(plan, PartType.Memory));
    }

    // ---- 合う製品が未登録 ----

    [Fact]
    public void 合うマザボが未登録なら候補は残して未登録として記録する()
    {
        var catalog = SeedCatalog();
        catalog.Motherboards.RemoveAll(motherboard => motherboard.Socket == Socket.AM5);

        var plan = _planner.CreateCpuPlan(Am4Build(), Ryzen7_9700X(), catalog);

        Assert.Equal(new[] { PartType.Cpu }, TypesOf(plan));
        Assert.Equal(new[] { PartType.Motherboard }, plan.MissingPartTypes);
        // 交換が必要なことは変わらないので、マザボ交換の警告は出す
        Assert.Contains(plan.Warnings, warning => warning.Contains("CPUクーラー"));
    }

    [Fact]
    public void 合うメモリが未登録なら未登録として記録する()
    {
        var catalog = SeedCatalog();
        catalog.Memories.RemoveAll(memory => memory.MemoryType == MemoryType.DDR5);

        var plan = _planner.CreateCpuPlan(Am4Build(), Ryzen7_9700X(), catalog);

        Assert.Equal(new[] { PartType.Cpu, PartType.Motherboard }, TypesOf(plan));
        Assert.Equal(new[] { PartType.Memory }, plan.MissingPartTypes);
    }

    // ---- グラボを替える ----

    [Fact]
    public void グラボがケースに入らなければ入るケースのうち一番安いものを買う()
    {
        // 長さ 320mm のグラボ + 最大 280mm のケース(設計.md 5.8 の例)→ 〜340mm(7,000円)
        var build = Am4Build();
        build.Case = Case(280);
        var newGpu = new Gpu { Name = "長さ320mmのテスト用", PowerW = 250, LengthMm = 320, PerformanceScore = 70 }.WithPrice(100000);

        var plan = _planner.CreateGpuPlan(build, newGpu, SeedCatalog());

        Assert.Equal(new[] { PartType.Gpu, PartType.Case }, TypesOf(plan));
        Assert.Equal("〜340mm", NameOf(plan, PartType.Case));
        Assert.Equal(100000 + 7000, plan.TotalPriceYen);
        Assert.Contains(plan.Warnings, warning => warning.Contains("買うモデルの長さ"));
    }

    [Fact]
    public void 電源は容量が足りるもののうち一番安いものを選ぶ()
    {
        // RTX 4060 + 400W → RTX 5060。(88 + 145 + 100) × 1.3 = 432.9 → 433W 必要。
        // 550W(14,000円)より 650W(9,600円)のほうが安いので 650W を選ぶ
        var build = Am4Build();
        build.Gpu = Rtx4060();
        build.PowerSupply = Psu(400);

        var plan = _planner.CreateGpuPlan(build, Rtx5060(), SeedCatalog());

        Assert.Equal(433, plan.RequiredPowerSupplyW);
        Assert.Equal(new[] { PartType.Gpu, PartType.PowerSupply }, TypesOf(plan));
        Assert.Equal("650W", NameOf(plan, PartType.PowerSupply));
        Assert.Equal(84000 + 9600, plan.TotalPriceYen);
    }

    [Fact]
    public void ケースと電源の両方が必要なときは順番どおりに買う()
    {
        // RTX 5090(357mm・575W)。ケース 〜340mm では入らず、(88 + 575 + 100) × 1.3 = 991.9 → 992W 必要。
        // 電源は 1000W(24,000円)より 1200W(22,100円)のほうが安い
        var plan = _planner.CreateGpuPlan(Am4Build(), Rtx5090(), SeedCatalog());

        Assert.Equal(new[] { PartType.Gpu, PartType.Case, PartType.PowerSupply }, TypesOf(plan));
        Assert.Equal("〜400mm", NameOf(plan, PartType.Case));
        Assert.Equal("1200W", NameOf(plan, PartType.PowerSupply));
        Assert.Equal(992, plan.RequiredPowerSupplyW);
        Assert.Equal(1300000 + 15000 + 22100, plan.TotalPriceYen);
    }

    [Fact]
    public void ケースが分からないときはケースを買わず要確認の警告を出す()
    {
        var build = Am4Build();
        build.Case = null;

        var plan = _planner.CreateGpuPlan(build, Rtx5090(), SeedCatalog());

        Assert.DoesNotContain(PartType.Case, TypesOf(plan));
        Assert.Contains(plan.Warnings, warning => warning.Contains("分からない"));
    }

    [Fact]
    public void CPUだけ替えるときはケースが分からなくてもケースの警告は出さない()
    {
        // グラボは今のものがケースに入っているので、CPU だけ替えるならケースの確認はいらない
        var build = Am4Build();
        build.Case = null;

        var plan = _planner.CreateCpuPlan(build, Ryzen7_5800XT(), SeedCatalog());

        Assert.DoesNotContain(plan.Warnings, warning => warning.Contains("分からない"));
        Assert.DoesNotContain(plan.Warnings, warning => warning.Contains("買うモデルの長さ"));
    }

    [Fact]
    public void 入るケースが未登録なら未登録として記録する()
    {
        var catalog = SeedCatalog();
        catalog.Cases.RemoveAll(pcCase => pcCase.MaxGpuLengthMm >= 357);

        var plan = _planner.CreateGpuPlan(Am4Build(), Rtx5090(), catalog);

        Assert.Contains(PartType.Case, plan.MissingPartTypes);
    }

    [Fact]
    public void 足りる電源が未登録なら未登録として記録する()
    {
        var catalog = SeedCatalog();
        catalog.PowerSupplies.RemoveAll(powerSupply => powerSupply.CapacityW >= 992);

        var plan = _planner.CreateGpuPlan(Am4Build(), Rtx5090(), catalog);

        Assert.Contains(PartType.PowerSupply, plan.MissingPartTypes);
    }

    // ---- メモリ容量の警告 ----

    [Fact]
    public void メモリが16GB未満なら警告する()
    {
        var build = Am4Build();
        build.Memory = new Memory { Name = "DDR4 8GB", MemoryType = MemoryType.DDR4, CapacityGb = 8 };

        var plan = _planner.CreateCpuPlan(build, Ryzen7_5800XT(), SeedCatalog());

        Assert.Contains(plan.Warnings, warning => warning.Contains("8GB"));
    }

    [Fact]
    public void メモリを買い替えて16GB以上になれば容量の警告は出さない()
    {
        // DDR4 8GB → 9700X で DDR5 16GB を買う
        var build = Am4Build();
        build.Memory = new Memory { Name = "DDR4 8GB", MemoryType = MemoryType.DDR4, CapacityGb = 8 };

        var plan = _planner.CreateCpuPlan(build, Ryzen7_9700X(), SeedCatalog());

        Assert.Equal("DDR5 16GB", NameOf(plan, PartType.Memory));
        Assert.DoesNotContain(plan.Warnings, warning => warning.Contains("容量が足りない"));
    }

    // ---- 互換性チェックの結果と根拠(③候補の詳細で表示する) ----

    /// <summary>プランのチェック結果を、①〜④の順のまま取り出す。</summary>
    private static CheckOutcome[] OutcomesOf(UpgradePlan plan) => plan.Checks.Select(check => check.Outcome).ToArray();

    [Fact]
    public void AM5に移るときはソケットとメモリ規格が交換になり根拠を残す()
    {
        var plan = _planner.CreateCpuPlan(Am4Build(), Ryzen7_9700X(), SeedCatalog());

        Assert.Equal(new[] { "① ソケット", "② メモリ規格", "③ ケース", "④ 電源" }, plan.Checks.Select(check => check.Name));
        Assert.Equal(new[] { CheckOutcome.Replaced, CheckOutcome.Replaced, CheckOutcome.Compatible, CheckOutcome.Compatible }, OutcomesOf(plan));
        Assert.Equal("CPU Ryzen 7 9700X:AM5 / マザボ AM4・DDR4:AM4 → AM5・DDR5 に交換", plan.Checks[0].Basis);
        // ② は交換後のマザボ(AM5・DDR5)と今のメモリ(DDR4)で判定する
        Assert.StartsWith("マザボ AM5・DDR5:DDR5 / メモリ DDR4 32GB:DDR4 → DDR5 32GB に交換", plan.Checks[1].Basis);
    }

    [Fact]
    public void 電源の根拠には計算式を出す()
    {
        // RTX 5090:(88 + 575 + 100) × 1.3 = 991.9 → 992W。750W では足りず 1200W に交換
        var plan = _planner.CreateGpuPlan(Am4Build(), Rtx5090(), SeedCatalog());

        Assert.Equal(new[] { CheckOutcome.Compatible, CheckOutcome.Compatible, CheckOutcome.Replaced, CheckOutcome.Replaced }, OutcomesOf(plan));
        Assert.Equal("(88 + 575 + その他 100) × 1.3 = 991.9 → 992W 必要 / 電源 750W → 1200W に交換", plan.Checks[3].Basis);
    }

    [Fact]
    public void マザボが未登録ならメモリ規格は判定できないと記録する()
    {
        var catalog = SeedCatalog();
        catalog.Motherboards.RemoveAll(motherboard => motherboard.Socket == Socket.AM5);

        var plan = _planner.CreateCpuPlan(Am4Build(), Ryzen7_9700X(), catalog);

        Assert.Equal(new[] { CheckOutcome.NotRegistered, CheckOutcome.NotChecked, CheckOutcome.Compatible, CheckOutcome.Compatible }, OutcomesOf(plan));
    }

    [Fact]
    public void ケースが分からないときはケースのチェックを要確認にする()
    {
        var build = Am4Build();
        build.Case = null;

        var plan = _planner.CreateGpuPlan(build, Rtx5060(), SeedCatalog());

        Assert.Equal(CheckOutcome.NeedsCheck, plan.Checks[2].Outcome);
    }

    // ---- 価格・その他 ----

    [Fact]
    public void 価格はいちばん新しい記録を使う()
    {
        // 新しい記録を先に、古い記録をあとに追加しても、日付で新しいほうを選ぶ
        var cpu = new Cpu { Name = "Ryzen 7 9700X", Socket = Socket.AM5, MaxPowerW = 88, PerformanceScore = 74 }
            .WithPrice(41000, new DateOnly(2026, 12, 6))
            .WithPrice(45000, new DateOnly(2026, 11, 1));

        var plan = _planner.CreateCpuPlan(Am4Build(), cpu, SeedCatalog());

        Assert.Equal(41000, plan.Items[0].PriceYen);
        Assert.Equal(new DateOnly(2026, 12, 6), plan.Items[0].PriceRecordedOn);
    }

    [Fact]
    public void 渡した今の構成は書き換えない()
    {
        var build = Am4Build();

        _planner.CreateCpuPlan(build, Ryzen7_9700X(), SeedCatalog());

        Assert.Equal("Ryzen 7 5700X", build.Cpu.Name);
        Assert.Equal("AM4・DDR4", build.Motherboard.Name);
        Assert.Equal("DDR4 32GB", build.Memory.Name);
    }

    [Fact]
    public void 価格の記録がない製品でプランを作ろうとするとエラーにする()
    {
        // 入力専用の製品は候補に出ないので、ここに来るのはプログラムの間違い。静かに 0 円で進めない
        Assert.Throws<ArgumentException>(() => _planner.CreateCpuPlan(Am4Build(), Ryzen7_5700X3D(), SeedCatalog()));
    }
}
