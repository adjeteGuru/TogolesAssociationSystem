namespace TogoleseSolidarity.Web.Extensions;

/// <summary>
/// Quick Reference for Currency Conversions
/// 
/// IMPORTANT: The system stores amounts in PENCE (smallest currency unit) for precision.
/// Always use these extension methods when displaying amounts to users.
/// 
/// Examples:
///   - Database: 1500 pence → Display: £15.00
///   - Database: 2050 pence → Display: £20.50
///   - Database: 725 pence → Display: £7.25
/// 
/// Usage in Razor:
///   @using TogoleseSolidarity.Web.Extensions
///   
///   <!-- Display contribution amount -->
///   <div>@contribution.Amount.ToPounds()</div>
///   
///   <!-- Display total -->
///   <h4>Total: @totalAmount.ToPounds()</h4>
/// 
/// Usage in C#:
///   using TogoleseSolidarity.Web.Extensions;
///   
///   // Display
///   string display = amountInPence.ToPounds(); // "£15.00"
///   
///   // Convert for API
///   long pence = pounds.ToPence(); // 1500
/// </summary>
public static class CurrencyExtensions
{
    /// <summary>
    /// Converts pence (smallest currency unit) to pounds and formats as currency
    /// </summary>
    /// <param name="pence">Amount in pence (e.g., 1500 = £15.00)</param>
    /// <returns>Formatted currency string (e.g., "£15.00")</returns>
    public static string ToPounds(this long pence)
    {
        decimal pounds = pence / 100m;
        return $"£{pounds:N2}";
    }

    /// <summary>
    /// Converts pence (smallest currency unit) to pounds as decimal
    /// </summary>
    /// <param name="pence">Amount in pence (e.g., 1500 = £15.00)</param>
    /// <returns>Decimal value in pounds (e.g., 15.00)</returns>
    public static decimal ToPoundsDecimal(this long pence)
    {
        return pence / 100m;
    }

    /// <summary>
    /// Converts nullable pence to pounds and formats as currency
    /// </summary>
    /// <param name="pence">Amount in pence or null</param>
    /// <returns>Formatted currency string or "£0.00" if null</returns>
    public static string ToPounds(this long? pence)
    {
        return pence.HasValue ? pence.Value.ToPounds() : "£0.00";
    }

    /// <summary>
    /// Converts decimal pence to pounds and formats as currency
    /// </summary>
    /// <param name="pence">Amount in pence (e.g., 1500 = £15.00)</param>
    /// <returns>Formatted currency string (e.g., "£15.00")</returns>
    public static string ToPounds(this decimal pence)
    {
        decimal pounds = pence / 100m;
        return $"£{pounds:N2}";
    }

    /// <summary>
    /// Converts pounds to pence (smallest currency unit)
    /// </summary>
    /// <param name="pounds">Amount in pounds (e.g., 15.00)</param>
    /// <returns>Amount in pence (e.g., 1500)</returns>
    public static long ToPence(this decimal pounds)
    {
        return (long)(pounds * 100);
    }
}
