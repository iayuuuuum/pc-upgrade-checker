using Microsoft.AspNetCore.Mvc.RazorPages;
using PcUpgradeChecker.Web.Logic;

namespace PcUpgradeChecker.Web.Pages;

/// <summary>
/// 「このアプリについて」のページ。判定のしくみ・データの出典・個人情報の扱いを説明する。
/// 説明の中の数字(電源の余裕など)は appsettings.json の設定から表示し、実際の判定とずれないようにする。
/// </summary>
public class AboutModel : PageModel
{
    public CompatibilitySettings CompatibilitySettings { get; }
    public PerformanceSettings PerformanceSettings { get; }

    public AboutModel(CompatibilitySettings compatibilitySettings, PerformanceSettings performanceSettings)
    {
        CompatibilitySettings = compatibilitySettings;
        PerformanceSettings = performanceSettings;
    }

    public void OnGet()
    {
    }
}
