using Microsoft.EntityFrameworkCore;
using PcUpgradeChecker.Web.Logic;
using PcUpgradeChecker.Web.Models;

namespace PcUpgradeChecker.Web.Data;

/// <summary>
/// DB からパーツを読み、判定ロジック(Logic/)が使う形(PartCatalog・PcBuild)にする。
/// 判定ロジックを DB から切り離しておくため、DB を読む処理はこのクラスにまとめる。
/// </summary>
public class CatalogLoader
{
    private readonly AppDbContext _db;

    public CatalogLoader(AppDbContext db)
    {
        _db = db;
    }

    // ---- 一覧を読む(価格の記録も一緒に読む) ----
    // Include(x => x.PriceRecords) は「パーツと一緒に価格の記録も読み込む」指定。
    // これがないと PriceRecords が空のままになり、全部「価格なし」と判定されてしまう。

    /// <summary>CPU を全部読む(入力専用も含む。並びは登録順)。</summary>
    public List<Cpu> LoadCpus()
    {
        return _db.Cpus.Include(cpu => cpu.PriceRecords).OrderBy(cpu => cpu.Id).ToList();
    }

    /// <summary>グラボを全部読む(入力専用も含む。並びは登録順)。</summary>
    public List<Gpu> LoadGpus()
    {
        return _db.Gpus.Include(gpu => gpu.PriceRecords).OrderBy(gpu => gpu.Id).ToList();
    }

    /// <summary>マザボ・メモリ・電源・ケースを全部読み、PartCatalog にまとめる。</summary>
    public PartCatalog LoadCatalog()
    {
        return new PartCatalog
        {
            Motherboards = _db.Motherboards.Include(m => m.PriceRecords).OrderBy(m => m.Id).ToList(),
            Memories = _db.Memories.Include(m => m.PriceRecords).OrderBy(m => m.Id).ToList(),
            PowerSupplies = _db.PowerSupplies.Include(p => p.PriceRecords).OrderBy(p => p.Id).ToList(),
            Cases = _db.Cases.Include(c => c.PriceRecords).OrderBy(c => c.Id).ToList(),
        };
    }

    // ---- 性能の計算の準備 ----

    /// <summary>
    /// 設定の基準製品(名前)の性能スコアを DB から読み、PerformanceCalculator を作る。
    /// 名前が DB に見つからないのは設定の書き間違いなので、例外にして気づけるようにする
    /// (起動時に1回だけ呼ぶので、使い始める前に分かる)。
    /// </summary>
    public PerformanceCalculator CreatePerformanceCalculator(PerformanceSettings settings)
    {
        var baselineCpu = _db.Cpus.FirstOrDefault(cpu => cpu.Name == settings.BaselineCpuName)
            ?? throw new InvalidOperationException(
                $"appsettings.json の Performance:BaselineCpuName「{settings.BaselineCpuName}」が DB の CPU にありません。");
        var baselineGpu = _db.Gpus.FirstOrDefault(gpu => gpu.Name == settings.BaselineGpuName)
            ?? throw new InvalidOperationException(
                $"appsettings.json の Performance:BaselineGpuName「{settings.BaselineGpuName}」が DB のグラボにありません。");

        return new PerformanceCalculator(baselineCpu.PerformanceScore, baselineGpu.PerformanceScore, settings.BottleneckThreshold);
    }

    // ---- 今の構成を読む ----

    /// <summary>
    /// 画面で選ばれた Id から、今の構成(PcBuild)を作る。
    /// Id が選ばれていない・DB にない・種類が違う(グラボの Id を CPU として渡した など)ときは、
    /// 例外にせず、見つからなかった種類を結果に入れて返す。
    /// Id は URL のクエリ文字列から来るので、手で書き換えられることがあるため。
    /// ケースは「分からない」を選べるので、CaseId が null なら Case を null にする(見つからない扱いにしない)。
    /// </summary>
    public BuildLoadResult LoadBuild(BuildSelection selection)
    {
        var result = new BuildLoadResult();

        // 種類ごとの DbSet(_db.Cpus など)から探すので、別の種類の Id では見つからない
        var cpu = FindOrRecord(_db.Cpus, selection.CpuId, PartType.Cpu, result);
        var motherboard = FindOrRecord(_db.Motherboards, selection.MotherboardId, PartType.Motherboard, result);
        var memory = FindOrRecord(_db.Memories, selection.MemoryId, PartType.Memory, result);
        var gpu = FindOrRecord(_db.Gpus, selection.GpuId, PartType.Gpu, result);
        var powerSupply = FindOrRecord(_db.PowerSupplies, selection.PowerSupplyId, PartType.PowerSupply, result);

        PcCase? pcCase = null;
        if (selection.CaseId != null)
        {
            pcCase = FindOrRecord(_db.Cases, selection.CaseId, PartType.Case, result);
        }

        // 1つでも見つからなければ、構成は作らない
        if (cpu == null || motherboard == null || memory == null || gpu == null || powerSupply == null
            || result.NotFoundPartTypes.Count > 0)
        {
            return result;
        }

        result.Build = new PcBuild
        {
            Cpu = cpu,
            Motherboard = motherboard,
            Memory = memory,
            Gpu = gpu,
            PowerSupply = powerSupply,
            Case = pcCase,
        };
        return result;
    }

    /// <summary>Id でパーツを探す。Id が null か、見つからなければ種類を結果に記録して null を返す。</summary>
    private static T? FindOrRecord<T>(DbSet<T> parts, int? id, PartType partType, BuildLoadResult result) where T : Part
    {
        T? part = null;
        if (id != null)
        {
            part = parts.FirstOrDefault(p => p.Id == id);
        }

        if (part == null)
        {
            result.NotFoundPartTypes.Add(partType);
        }
        return part;
    }
}

/// <summary>画面で選ばれたパーツの Id(選ばれていないときは null)。</summary>
public class BuildSelection
{
    public int? CpuId { get; set; }
    public int? MotherboardId { get; set; }
    public int? MemoryId { get; set; }
    public int? GpuId { get; set; }
    public int? PowerSupplyId { get; set; }

    /// <summary>null は「分からない」。</summary>
    public int? CaseId { get; set; }
}

/// <summary>LoadBuild の結果。</summary>
public class BuildLoadResult
{
    /// <summary>今の構成。見つからない種類があったときは null。</summary>
    public PcBuild? Build { get; set; }

    /// <summary>選ばれていない、または DB に見つからなかった種類。</summary>
    public List<PartType> NotFoundPartTypes { get; } = new();
}
