using PcUpgradeChecker.Web.Logic;
using PcUpgradeChecker.Web.Models;

namespace PcUpgradeChecker.Tests;

/// <summary>
/// テストで使うパーツ。数値と価格はシードデータ(Data/Seed/、2026-12-06 時点)と同じにして、
/// 実際の判定に近い形で確かめる。呼ぶたびに新しいオブジェクトを作るので、テスト同士で影響し合わない。
/// </summary>
public static class TestParts
{
    /// <summary>シードデータの価格の日付。</summary>
    public static readonly DateOnly SeedDate = new(2026, 12, 6);

    /// <summary>パーツに価格の記録を1つ追加して、そのパーツを返す。</summary>
    public static T WithPrice<T>(this T part, int priceYen, DateOnly? recordedOn = null) where T : Part
    {
        part.PriceRecords.Add(new PriceRecord
        {
            PriceYen = priceYen,
            RecordedOn = recordedOn ?? SeedDate,
            Source = "手入力",
        });
        return part;
    }

    // ---- CPU ----
    public static Cpu Ryzen5_5600() => new Cpu { Name = "Ryzen 5 5600", Socket = Socket.AM4, MaxPowerW = 88, PerformanceScore = 50 }.WithPrice(19000);
    public static Cpu Ryzen7_9800X3D() => new Cpu { Name = "Ryzen 7 9800X3D", Socket = Socket.AM5, MaxPowerW = 162, PerformanceScore = 97.0 }.WithPrice(60000); // 正規化の基準
    public static Cpu Ryzen7_5700X() => new Cpu { Name = "Ryzen 7 5700X", Socket = Socket.AM4, MaxPowerW = 88, PerformanceScore = 54 }.WithPrice(30000);
    public static Cpu Ryzen7_5800XT() => new Cpu { Name = "Ryzen 7 5800XT", Socket = Socket.AM4, MaxPowerW = 142, PerformanceScore = 54 }.WithPrice(40000);
    public static Cpu Ryzen7_5700X3D() => new() { Name = "Ryzen 7 5700X3D", Socket = Socket.AM4, MaxPowerW = 142, PerformanceScore = 65 }; // 入力専用(価格なし)
    public static Cpu Ryzen7_9700X() => new Cpu { Name = "Ryzen 7 9700X", Socket = Socket.AM5, MaxPowerW = 88, PerformanceScore = 74 }.WithPrice(41000);
    public static Cpu CoreI5_14400F() => new Cpu { Name = "Core i5-14400F", Socket = Socket.LGA1700, MaxPowerW = 148, PerformanceScore = 58.0 }.WithPrice(25000);

    // ---- グラボ ----
    public static Gpu Rtx4060() => new() { Name = "RTX 4060", PowerW = 115, LengthMm = 247, PerformanceScore = 35.1 }; // 入力専用(価格なし)
    public static Gpu Rtx5060() => new Gpu { Name = "RTX 5060", PowerW = 145, LengthMm = 329, PerformanceScore = 43.4 }.WithPrice(84000);
    public static Gpu Rtx5070() => new Gpu { Name = "RTX 5070", PowerW = 250, LengthMm = 292, PerformanceScore = 65.1 }.WithPrice(150000);
    public static Gpu Rtx5090() => new Gpu { Name = "RTX 5090", PowerW = 575, LengthMm = 357, PerformanceScore = 100.0 }.WithPrice(1300000); // 正規化の基準
    public static Gpu Rx9070Xt() => new Gpu { Name = "RX 9070 XT", PowerW = 304, LengthMm = 330, PerformanceScore = 76.9 }.WithPrice(160000);

    // ---- 性能の計算 ----

    /// <summary>appsettings.json と同じ設定の PerformanceCalculator(基準 9800X3D = 97.0、RTX 5090 = 100.0、しきい値 20)。</summary>
    public static PerformanceCalculator Calculator() => new(baselineCpuScore: 97.0, baselineGpuScore: 100.0, bottleneckThreshold: 20);

    // ---- マザボ ----
    public static Motherboard Am4Ddr4() => new Motherboard { Name = "AM4・DDR4", Socket = Socket.AM4, MemoryType = MemoryType.DDR4 }.WithPrice(10800);
    public static Motherboard Am5Ddr5() => new Motherboard { Name = "AM5・DDR5", Socket = Socket.AM5, MemoryType = MemoryType.DDR5 }.WithPrice(19800);
    public static Motherboard Lga1700Ddr4() => new Motherboard { Name = "LGA1700・DDR4", Socket = Socket.LGA1700, MemoryType = MemoryType.DDR4 }.WithPrice(16500);
    public static Motherboard Lga1700Ddr5() => new Motherboard { Name = "LGA1700・DDR5", Socket = Socket.LGA1700, MemoryType = MemoryType.DDR5 }.WithPrice(8190);
    public static Motherboard Lga1851Ddr5() => new Motherboard { Name = "LGA1851・DDR5", Socket = Socket.LGA1851, MemoryType = MemoryType.DDR5 }.WithPrice(25980);

    // ---- メモリ ----
    public static Memory Ddr4_16Gb() => new Memory { Name = "DDR4 16GB", MemoryType = MemoryType.DDR4, CapacityGb = 16 }.WithPrice(15980);
    public static Memory Ddr4_32Gb() => new Memory { Name = "DDR4 32GB", MemoryType = MemoryType.DDR4, CapacityGb = 32 }.WithPrice(34800);
    public static Memory Ddr4_64Gb() => new Memory { Name = "DDR4 64GB", MemoryType = MemoryType.DDR4, CapacityGb = 64 }.WithPrice(100800);
    public static Memory Ddr5_16Gb() => new Memory { Name = "DDR5 16GB", MemoryType = MemoryType.DDR5, CapacityGb = 16 }.WithPrice(34980);
    public static Memory Ddr5_32Gb() => new Memory { Name = "DDR5 32GB", MemoryType = MemoryType.DDR5, CapacityGb = 32 }.WithPrice(71980);
    public static Memory Ddr5_64Gb() => new Memory { Name = "DDR5 64GB", MemoryType = MemoryType.DDR5, CapacityGb = 64 }.WithPrice(200119);

    // ---- 電源・ケース(今の構成に使う、価格なしのもの) ----
    public static PowerSupply Psu(int capacityW) => new() { Name = $"{capacityW}W", CapacityW = capacityW };
    public static PcCase Case(int maxGpuLengthMm) => new() { Name = $"〜{maxGpuLengthMm}mm", MaxGpuLengthMm = maxGpuLengthMm };

    /// <summary>連鎖で買うパーツの一覧(シードデータと同じ。電源とマザボには価格の逆転がある)。</summary>
    public static PartCatalog SeedCatalog() => new()
    {
        Motherboards = new() { Am4Ddr4(), Am5Ddr5(), Lga1700Ddr4(), Lga1700Ddr5(), Lga1851Ddr5() },
        Memories = new() { Ddr4_16Gb(), Ddr4_32Gb(), Ddr4_64Gb(), Ddr5_16Gb(), Ddr5_32Gb(), Ddr5_64Gb() },
        PowerSupplies = new()
        {
            Psu(550).WithPrice(14000),
            Psu(650).WithPrice(9600),   // 550W より安い
            Psu(750).WithPrice(13500),
            Psu(850).WithPrice(14900),
            Psu(1000).WithPrice(24000),
            Psu(1200).WithPrice(22100), // 1000W より安い
            Psu(1300).WithPrice(28000),
        },
        Cases = new() { Case(300).WithPrice(3500), Case(340).WithPrice(7000), Case(400).WithPrice(15000) },
    };

    /// <summary>5700X + AM4・DDR4 + DDR4 32GB + RTX 5070 + 750W + 〜340mm のケース(問題のない構成)。</summary>
    public static PcBuild Am4Build() => new()
    {
        Cpu = Ryzen7_5700X(),
        Motherboard = Am4Ddr4(),
        Memory = Ddr4_32Gb(),
        Gpu = Rtx5070(),
        PowerSupply = Psu(750),
        Case = Case(340),
    };
}
