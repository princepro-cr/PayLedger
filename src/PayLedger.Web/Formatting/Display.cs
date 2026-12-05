using PayLedger.Web.Models;

namespace PayLedger.Web.Formatting;

/// <summary>Small display helpers shared by several pages.</summary>
public static class Display
{
    /// <summary>"3f9a0c1e-…-c21e" -> "3f9a…c21e" (easy to read, still recognisable).</summary>
    public static string ShortId(Guid id)
    {
        var s = id.ToString("N");
        return $"{s[..4]}…{s[^4..]}";
    }

    public static string WalletName(WalletDto wallet) => $"{wallet.Currency} wallet {ShortId(wallet.Id)}";

    /// <summary>"Today, 18:42" / "Yesterday, 13:02" / "1 Dec, 20:11" in the user's local time.</summary>
    public static string When(DateTime utc)
    {
        var local = utc.ToLocalTime();
        var today = DateTime.Now.Date;
        if (local.Date == today) return $"Today, {local:HH:mm}";
        if (local.Date == today.AddDays(-1)) return $"Yesterday, {local:HH:mm}";
        return local.ToString("d MMM, HH:mm");
    }

    /// <summary>Good morning / afternoon / evening.</summary>
    public static string Greeting()
    {
        var hour = DateTime.Now.Hour;
        return hour < 12 ? "Good morning" : hour < 18 ? "Good afternoon" : "Good evening";
    }

    /// <summary>"Transfer in: Lunch" -> "Between your wallets: Lunch".</summary>
    public static string InternalTransfer(string description)
    {
        var colon = description.IndexOf(':');
        return colon >= 0 ? "Between your wallets" + description[colon..] : "Between your wallets";
    }
}
