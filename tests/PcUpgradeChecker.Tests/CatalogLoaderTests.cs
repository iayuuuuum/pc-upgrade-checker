using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PcUpgradeChecker.Web.Data;
using PcUpgradeChecker.Web.Logic;
using PcUpgradeChecker.Web.Models;
using static PcUpgradeChecker.Tests.TestParts;

namespace PcUpgradeChecker.Tests;

/// <summary>
/// CatalogLoader(DB → PartCatalog・PcBuild)の単体テスト。
/// ファイルではなくメモリ上の SQLite を使う(テストごとに空の DB から始められ、後片付けもいらない)。
/// IDisposable は、テストが終わったときに Dispose を呼んでもらうための仕組み。
/// </summary>
public class CatalogLoaderTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly AppDbContext _db;
    private readonly CatalogLoader _loader;

    // DB に入れたパーツ(Id は保存したときに DB が決める)
    private readonly Cpu _cpu = Ryzen7_5700X();
    private readonly Cpu _inputOnlyCpu = Ryzen7_5700X3D();
    private readonly Motherboard _motherboard = Am4Ddr4();
    private readonly Memory _memory = Ddr4_32Gb();
    private readonly Gpu _gpu = Rtx5070();
    private readonly PowerSupply _powerSupply = Psu(750).WithPrice(13500);
    private readonly PcCase _pcCase = Case(340).WithPrice(7000);

    public CatalogLoaderTests()
    {
        // メモリ上の SQLite は、接続を開いている間だけ存在する
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options;
        _db = new AppDbContext(options);
        _db.Database.EnsureCreated();

        _db.AddRange(_cpu, _inputOnlyCpu, _motherboard, _memory, _gpu, _powerSupply, _pcCase);
        _db.SaveChanges();

        // 保存したときの読み込み状態が残らないよう、読み込み用には別の DbContext を使う
        _loader = new CatalogLoader(new AppDbContext(options));
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }

    /// <summary>全部そろった選択。</summary>
    private BuildSelection FullSelection() => new()
    {
        CpuId = _cpu.Id,
        MotherboardId = _motherboard.Id,
        MemoryId = _memory.Id,
        GpuId = _gpu.Id,
        PowerSupplyId = _powerSupply.Id,
        CaseId = _pcCase.Id,
    };

    [Fact]
    public void Idがすべて見つかれば構成を作る()
    {
        var result = _loader.LoadBuild(FullSelection());

        Assert.NotNull(result.Build);
        Assert.Empty(result.NotFoundPartTypes);
        Assert.Equal("Ryzen 7 5700X", result.Build.Cpu.Name);
        Assert.Equal(340, result.Build.Case!.MaxGpuLengthMm);
    }

    [Fact]
    public void ケースのIdがnullなら分からないとして構成を作る()
    {
        var selection = FullSelection();
        selection.CaseId = null;

        var result = _loader.LoadBuild(selection);

        Assert.NotNull(result.Build);
        Assert.Null(result.Build.Case);
    }

    [Fact]
    public void 存在しないIdは例外にせず見つからない種類として返す()
    {
        var selection = FullSelection();
        selection.CpuId = 99999;
        selection.CaseId = 88888;

        var result = _loader.LoadBuild(selection);

        Assert.Null(result.Build);
        Assert.Equal(new[] { PartType.Cpu, PartType.Case }, result.NotFoundPartTypes);
    }

    [Fact]
    public void 別の種類のIdは見つからない扱いにする()
    {
        // グラボの Id を CPU として渡す(URL を手で書き換えた場合など)
        var selection = FullSelection();
        selection.CpuId = _gpu.Id;

        var result = _loader.LoadBuild(selection);

        Assert.Null(result.Build);
        Assert.Equal(new[] { PartType.Cpu }, result.NotFoundPartTypes);
    }

    [Fact]
    public void 選ばれていないパーツは見つからない種類として返す()
    {
        var selection = FullSelection();
        selection.MemoryId = null;

        var result = _loader.LoadBuild(selection);

        Assert.Null(result.Build);
        Assert.Equal(new[] { PartType.Memory }, result.NotFoundPartTypes);
    }

    [Fact]
    public void 一覧は価格の記録も一緒に読む()
    {
        var cpus = _loader.LoadCpus();
        var catalog = _loader.LoadCatalog();

        // 入力専用の CPU も一覧には入る(①構成入力で選べるようにするため)。価格の記録は 0 件
        Assert.Equal(2, cpus.Count);
        Assert.True(PriceLookup.HasPrice(cpus.Single(cpu => cpu.Name == "Ryzen 7 5700X")));
        Assert.False(PriceLookup.HasPrice(cpus.Single(cpu => cpu.Name == "Ryzen 7 5700X3D")));
        Assert.Equal(13500, PriceLookup.GetLatest(catalog.PowerSupplies.Single())!.PriceYen);
        Assert.Single(catalog.Cases);
    }
}
