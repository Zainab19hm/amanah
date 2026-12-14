namespace Amanah.Core.Domain;

/// <summary>عرض رقم الهاتف داخل نص من اليمين لليسار.</summary>
public static class Phone
{
    /// <summary>
    /// يسبق الرقم بعلامتي اتجاه (LRM) حتى لا تنعكس مجموعاته،
    /// وإلا ظهر "+963 944 111" بالشكل "111 944 963+".
    /// </summary>
    public static string Display(string? phone) =>
        string.IsNullOrWhiteSpace(phone) ? "" : "\u200E" + phone.Trim();
}
