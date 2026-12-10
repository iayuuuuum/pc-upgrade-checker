using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace PcUpgradeChecker.Web.Pages;

/// <summary>
/// エラーのページ。公開した環境(Development 以外)で使う。
/// 例外が起きたとき(UseExceptionHandler)と、404 などのとき(UseStatusCodePagesWithReExecute)にここが表示される。
/// </summary>
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
[IgnoreAntiforgeryToken]
public class ErrorModel : PageModel
{
    public string? RequestId { get; set; }

    public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);

    /// <summary>404 などの状態コード。例外のときは null。Program.cs で ?statusCode=404 のように渡す。
    /// (PageModel にはすでに StatusCode というメソッドがあるので、名前を変えている)</summary>
    [BindProperty(SupportsGet = true, Name = "statusCode")]
    public int? ErrorStatusCode { get; set; }

    public bool IsNotFound => ErrorStatusCode == 404;

    public void OnGet()
    {
        RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier;
    }
}
