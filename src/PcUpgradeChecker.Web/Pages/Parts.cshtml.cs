using Microsoft.AspNetCore.Mvc.RazorPages;
using PcUpgradeChecker.Web.Data;
using PcUpgradeChecker.Web.Logic;
using PcUpgradeChecker.Web.Models;

namespace PcUpgradeChecker.Web.Pages;

/// <summary>
/// ④ パーツ一覧(URL は /Parts)。判定に使っている登録済みのパーツ・仕様・価格と時点を公開する(設計.md 4.1 の7)。
/// </summary>
public class PartsModel : PageModel
{
    private readonly CatalogLoader _loader;

    public PartsModel(CatalogLoader loader)
    {
        _loader = loader;
    }

    public List<Cpu> Cpus { get; private set; } = new();
    public List<Gpu> Gpus { get; private set; } = new();
    public PartCatalog Catalog { get; private set; } = new();

    public void OnGet()
    {
        // 入力専用(価格なし)の製品も含めて全部出す
        Cpus = _loader.LoadCpus();
        Gpus = _loader.LoadGpus();
        Catalog = _loader.LoadCatalog();
    }
}
