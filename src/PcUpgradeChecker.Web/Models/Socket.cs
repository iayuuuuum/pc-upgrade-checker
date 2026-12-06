namespace PcUpgradeChecker.Web.Models;

/// <summary>
/// CPU のソケット(CPU とマザボをつなぐ差し込み口の規格)。
/// CPU とマザボのソケットが同じでないと取り付けられない。
/// </summary>
public enum Socket
{
    AM4,
    AM5,
    LGA1700,
    LGA1851,
}
