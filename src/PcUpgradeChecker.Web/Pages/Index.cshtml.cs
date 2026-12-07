using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using PcUpgradeChecker.Web.Data;
using PcUpgradeChecker.Web.Logic;

namespace PcUpgradeChecker.Web.Pages;

/// <summary>
/// ① 構成入力(URL は /)。今の構成と替えたい種類を選び、GET で /Result に送る。
/// 入力の受け取りと表示だけを行い、判定はしない。
/// </summary>
public class IndexModel : PageModel
{
    private readonly CatalogLoader _loader;

    public IndexModel(CatalogLoader loader)
    {
        _loader = loader;
    }

    // ---- 選ばれている値 ----
    // SupportsGet = true で、URL のクエリ文字列(?CpuId=2 など)からも値を受け取る。
    // ②診断結果の「構成を直す」から戻ってきたときに、前の選択を残しておくため。

    [BindProperty(SupportsGet = true)] public int? CpuId { get; set; }
    [BindProperty(SupportsGet = true)] public int? MotherboardId { get; set; }
    [BindProperty(SupportsGet = true)] public int? MemoryId { get; set; }
    [BindProperty(SupportsGet = true)] public int? GpuId { get; set; }
    [BindProperty(SupportsGet = true)] public int? PowerSupplyId { get; set; }

    /// <summary>ケース。空欄(null)は「分からない」。</summary>
    [BindProperty(SupportsGet = true)] public int? CaseId { get; set; }

    /// <summary>替えたい種類(CPU / グラボ)。おまかせは段階9で追加する。</summary>
    [BindProperty(SupportsGet = true)] public PartType Target { get; set; } = PartType.Cpu;

    // ---- プルダウンの選択肢 ----

    public List<SelectListItem> CpuOptions { get; private set; } = new();
    public List<SelectListItem> MotherboardOptions { get; private set; } = new();
    public List<SelectListItem> MemoryOptions { get; private set; } = new();
    public List<SelectListItem> GpuOptions { get; private set; } = new();
    public List<SelectListItem> PowerSupplyOptions { get; private set; } = new();
    public List<SelectListItem> CaseOptions { get; private set; } = new();

    public void OnGet()
    {
        // 入力専用(価格なし)の製品も、今の構成としては選べるようにする(設計.md 5.2)
        CpuOptions = _loader.LoadCpus()
            .Select(cpu => new SelectListItem($"{cpu.Name}({cpu.Socket})", cpu.Id.ToString()))
            .ToList();
        GpuOptions = _loader.LoadGpus()
            .Select(gpu => new SelectListItem(gpu.Name, gpu.Id.ToString()))
            .ToList();

        var catalog = _loader.LoadCatalog();
        MotherboardOptions = catalog.Motherboards.Select(m => new SelectListItem(m.Name, m.Id.ToString())).ToList();
        MemoryOptions = catalog.Memories.Select(m => new SelectListItem(m.Name, m.Id.ToString())).ToList();
        PowerSupplyOptions = catalog.PowerSupplies.Select(p => new SelectListItem(p.Name, p.Id.ToString())).ToList();
        CaseOptions = catalog.Cases.Select(c => new SelectListItem(c.Name, c.Id.ToString())).ToList();
    }
}
