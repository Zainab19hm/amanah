namespace Amanah.Core.Models;

/// <summary>مؤشر الالتزام، حسب أقدم دين متأخر (قواعد العمل 1.4).</summary>
public enum Rating
{
    /// <summary>ممتاز: لا تأخير.</summary>
    Excellent,

    /// <summary>وسط: أقدم دين متأخر من 1 إلى 30 يوماً.</summary>
    Average,

    /// <summary>متعثر: أكثر من 30 يوماً.</summary>
    Poor,
}

public static class RatingExtensions
{
    public static string ToArabic(this Rating rating) => rating switch
    {
        Rating.Excellent => "ممتاز",
        Rating.Average => "وسط",
        Rating.Poor => "متعثر",
        _ => "",
    };
}
