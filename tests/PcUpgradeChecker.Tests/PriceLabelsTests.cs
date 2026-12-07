using PcUpgradeChecker.Web.Logic;
using PcUpgradeChecker.Web.Pages;
using static PcUpgradeChecker.Tests.TestParts;

namespace PcUpgradeChecker.Tests;

/// <summary>PriceLabels(価格の表示の仕方。設計.md 7.1)の単体テスト。</summary>
public class PriceLabelsTests
{
    [Fact]
    public void CPUとグラボは製品の目安価格として時点を付ける()
    {
        Assert.Equal("約41,000円(2026年12月時点の目安)", PriceLabels.FormatPartPrice(PartType.Cpu, Ryzen7_9700X()));
        Assert.Equal("約150,000円(2026年12月時点の目安)", PriceLabels.FormatPartPrice(PartType.Gpu, Rtx5070()));
    }

    [Fact]
    public void 規格の代表は相場の目安として出す()
    {
        Assert.Equal("約19,800円〜(相場の目安)", PriceLabels.FormatPartPrice(PartType.Motherboard, Am5Ddr5()));
        Assert.Equal("約71,980円〜(相場の目安)", PriceLabels.FormatPartPrice(PartType.Memory, Ddr5_32Gb()));
    }

    [Fact]
    public void 価格の記録がないパーツは価格なしと出す()
    {
        Assert.Equal("価格なし(生産終了など)", PriceLabels.FormatPartPrice(PartType.Cpu, Ryzen7_5700X3D()));
    }

    [Fact]
    public void 価格はいちばん新しい記録を使う()
    {
        var cpu = Ryzen7_9700X().WithPrice(39000, new DateOnly(2027, 1, 10)); // 2026-12-06 の 41,000円より新しい

        Assert.Equal("約39,000円(2027年1月時点の目安)", PriceLabels.FormatPartPrice(PartType.Cpu, cpu));
    }

    [Fact]
    public void 価格の時点は月がばらばらなら範囲で出す()
    {
        var items = new[]
        {
            new PlanItem { PartType = PartType.Cpu, Part = Ryzen7_9700X(), PriceYen = 41000, PriceRecordedOn = new DateOnly(2026, 12, 6) },
            new PlanItem { PartType = PartType.Memory, Part = Ddr5_32Gb(), PriceYen = 71980, PriceRecordedOn = new DateOnly(2026, 11, 20) },
        };

        Assert.Equal("2026年11月〜2026年12月", PriceLabels.FormatMonth(items));
        Assert.Equal("2026年12月", PriceLabels.FormatMonth(items.Take(1)));
    }
}
