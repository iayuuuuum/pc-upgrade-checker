using PcUpgradeChecker.Web.Logic;
using PcUpgradeChecker.Web.Models;

namespace PcUpgradeChecker.Tests;

/// <summary>
/// CompatibilityChecker(互換性チェック)の単体テスト。
/// パーツの数値はシードデータ(Data/Seed/)と同じ値を使い、実際の判定に近い形で確かめる。
/// </summary>
public class CompatibilityCheckerTests
{
    // 設定値は appsettings.json と同じ値をここで固定する。
    // appsettings.json を読まないのは、設定を調整してもテストの期待値が変わらないようにするため。
    private readonly CompatibilityChecker _checker = new(new CompatibilitySettings
    {
        OtherPowerW = 100,
        PowerSafetyFactor = 1.3m,
    });

    // ---- テストで使うパーツ(シードデータと同じ値) ----

    private static Cpu Ryzen7_5700X() => new() { Name = "Ryzen 7 5700X", Socket = Socket.AM4, MaxPowerW = 88, PerformanceScore = 54 };
    private static Cpu Ryzen7_5800XT() => new() { Name = "Ryzen 7 5800XT", Socket = Socket.AM4, MaxPowerW = 142, PerformanceScore = 54 };
    private static Cpu Ryzen7_9700X() => new() { Name = "Ryzen 7 9700X", Socket = Socket.AM5, MaxPowerW = 88, PerformanceScore = 74 };

    private static Gpu Rtx5070() => new() { Name = "RTX 5070", PowerW = 250, LengthMm = 292, PerformanceScore = 65.1 };
    private static Gpu Rtx5090() => new() { Name = "RTX 5090", PowerW = 575, LengthMm = 357, PerformanceScore = 100.0 };

    private static Motherboard Am4Ddr4() => new() { Name = "AM4・DDR4", Socket = Socket.AM4, MemoryType = MemoryType.DDR4 };
    private static Motherboard Am5Ddr5() => new() { Name = "AM5・DDR5", Socket = Socket.AM5, MemoryType = MemoryType.DDR5 };

    private static Memory Ddr4_32Gb() => new() { Name = "DDR4 32GB", MemoryType = MemoryType.DDR4, CapacityGb = 32 };
    private static Memory Ddr5_32Gb() => new() { Name = "DDR5 32GB", MemoryType = MemoryType.DDR5, CapacityGb = 32 };

    private static PowerSupply Psu(int capacityW) => new() { Name = $"{capacityW}W", CapacityW = capacityW };
    private static PcCase Case(int maxGpuLengthMm) => new() { Name = $"〜{maxGpuLengthMm}mm", MaxGpuLengthMm = maxGpuLengthMm };

    /// <summary>5700X + AM4・DDR4 + DDR4 32GB + RTX 5070 + 750W + 〜340mm のケース(問題のない構成)。</summary>
    private static PcBuild Am4Build() => new()
    {
        Cpu = Ryzen7_5700X(),
        Motherboard = Am4Ddr4(),
        Memory = Ddr4_32Gb(),
        Gpu = Rtx5070(),
        PowerSupply = Psu(750),
        Case = Case(340),
    };

    // ---- ① ソケット ----

    [Fact]
    public void ソケットが同じなら合う()
    {
        Assert.True(_checker.IsSocketCompatible(Ryzen7_5700X(), Am4Ddr4()));
    }

    [Fact]
    public void ソケットが違えば合わない()
    {
        Assert.False(_checker.IsSocketCompatible(Ryzen7_9700X(), Am4Ddr4()));
    }

    // ---- ② メモリ規格 ----

    [Fact]
    public void メモリ規格が同じなら合う()
    {
        Assert.True(_checker.IsMemoryCompatible(Am4Ddr4(), Ddr4_32Gb()));
    }

    [Fact]
    public void メモリ規格が違えば合わない()
    {
        Assert.False(_checker.IsMemoryCompatible(Am5Ddr5(), Ddr4_32Gb()));
    }

    // ---- ③ ケース ----

    // [Theory] は、同じテストを [InlineData] の値ごとに繰り返し実行する書き方。
    // 境目(ちょうど同じ長さ)の前後を確かめる。
    [Theory]
    [InlineData(299, true)]
    [InlineData(300, true)]   // ちょうど同じ長さなら入る
    [InlineData(301, false)]
    public void グラボの長さがケースの最大長以下なら入る(int gpuLengthMm, bool expected)
    {
        var gpu = new Gpu { Name = "テスト用", LengthMm = gpuLengthMm };

        Assert.Equal(expected, _checker.FitsInCase(gpu, Case(300)));
    }

    // ---- ④ 電源 ----

    [Fact]
    public void 必要な電源容量は小数点以下を切り上げる()
    {
        // (88 + 250 + 100) × 1.3 = 569.4 → 570
        Assert.Equal(570, _checker.GetRequiredPowerSupplyW(Ryzen7_5700X(), Rtx5070()));
    }

    [Fact]
    public void 割り切れるときは切り上げで1W増えない()
    {
        // (150 + 250 + 100) × 1.3 = 650 ちょうど
        var cpu = new Cpu { Name = "テスト用", MaxPowerW = 150 };

        Assert.Equal(650, _checker.GetRequiredPowerSupplyW(cpu, Rtx5070()));
    }

    [Fact]
    public void 倍率を変えても計算の誤差で1W増えない()
    {
        // (300 + 250 + 100) × 1.1 = 715 ちょうど。
        // double で計算すると 715.00000000000011 になり、切り上げで 716 になってしまう(decimal にした理由)
        var checker = new CompatibilityChecker(new CompatibilitySettings { OtherPowerW = 100, PowerSafetyFactor = 1.1m });
        var cpu = new Cpu { Name = "テスト用", MaxPowerW = 300 };

        Assert.Equal(715, checker.GetRequiredPowerSupplyW(cpu, Rtx5070()));
    }

    [Theory]
    [InlineData(649, false)]
    [InlineData(650, true)]   // ちょうど同じ容量なら足りる
    [InlineData(651, true)]
    public void 電源容量が必要な容量以上なら足りる(int capacityW, bool expected)
    {
        var cpu = new Cpu { Name = "テスト用", MaxPowerW = 150 }; // 必要な容量は 650W

        Assert.Equal(expected, _checker.IsPowerSupplySufficient(cpu, Rtx5070(), Psu(capacityW)));
    }

    // ---- 構成全体のチェック(設計.md 5.8 の例) ----

    [Fact]
    public void 同じソケットのCPUに替えるだけなら交換は不要()
    {
        // 5700X → 5800XT。(142 + 250 + 100) × 1.3 = 639.6 → 640W なので 750W で足りる
        var build = Am4Build();
        build.Cpu = Ryzen7_5800XT();

        var result = _checker.Check(build);

        Assert.Empty(result.PartsToReplace);
        Assert.False(result.CaseNeedsCheck);
        Assert.Equal(640, result.RequiredPowerSupplyW);
    }

    [Fact]
    public void ソケットが違うCPUに替えるとマザボの交換が必要()
    {
        // 5700X → 9700X(AM5)。マザボは AM4 のまま
        var build = Am4Build();
        build.Cpu = Ryzen7_9700X();

        var result = _checker.Check(build);

        // メモリは今のマザボ(DDR4)とは合っているので、ここではマザボだけ。
        // 新しいマザボを選んだあとのメモリの判定は、段階7で行う。
        Assert.Equal(new[] { PartType.Motherboard }, result.PartsToReplace);
    }

    [Fact]
    public void マザボをDDR5用に替えてDDR4メモリのままならメモリの交換が必要()
    {
        var build = Am4Build();
        build.Cpu = Ryzen7_9700X();
        build.Motherboard = Am5Ddr5();

        var result = _checker.Check(build);

        Assert.Equal(new[] { PartType.Memory }, result.PartsToReplace);
    }

    [Fact]
    public void マザボとメモリをDDR5にそろえれば交換は不要()
    {
        var build = Am4Build();
        build.Cpu = Ryzen7_9700X();
        build.Motherboard = Am5Ddr5();
        build.Memory = Ddr5_32Gb();

        var result = _checker.Check(build);

        Assert.Empty(result.PartsToReplace);
    }

    [Fact]
    public void グラボがケースに入らなければケースの交換が必要()
    {
        // 長さ 320mm のグラボ + 最大 280mm のケース
        var build = Am4Build();
        build.Gpu = new Gpu { Name = "テスト用", PowerW = 250, LengthMm = 320 };
        build.Case = Case(280);

        var result = _checker.Check(build);

        Assert.Equal(new[] { PartType.Case }, result.PartsToReplace);
    }

    [Fact]
    public void ケースが分からないときは交換扱いにせず要確認にする()
    {
        var build = Am4Build();
        build.Case = null;

        var result = _checker.Check(build);

        Assert.True(result.CaseNeedsCheck);
        Assert.DoesNotContain(PartType.Case, result.PartsToReplace);
    }

    [Fact]
    public void 電源が足りなければ電源の交換が必要()
    {
        // RTX 5090 にすると (88 + 575 + 100) × 1.3 = 991.9 → 992W 必要。750W では足りない。
        // ケースは 〜400mm にして、ケースの判定には引っかからないようにする
        var build = Am4Build();
        build.Gpu = Rtx5090();
        build.Case = Case(400);

        var result = _checker.Check(build);

        Assert.Equal(new[] { PartType.PowerSupply }, result.PartsToReplace);
        Assert.Equal(992, result.RequiredPowerSupplyW);
    }

    [Fact]
    public void 全部合わないときは設計どおりの順番で返す()
    {
        // AM5 の CPU + AM4・DDR4 マザボ + DDR5 メモリ + RTX 5090(357mm)+ 〜340mm ケース + 550W
        var build = new PcBuild
        {
            Cpu = Ryzen7_9700X(),
            Motherboard = Am4Ddr4(),
            Memory = Ddr5_32Gb(),
            Gpu = Rtx5090(),
            PowerSupply = Psu(550),
            Case = Case(340),
        };

        var result = _checker.Check(build);

        Assert.Equal(
            new[] { PartType.Motherboard, PartType.Memory, PartType.Case, PartType.PowerSupply },
            result.PartsToReplace);
    }
}
