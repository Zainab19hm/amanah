namespace Amanah.Core.Services;

/// <summary>خطأ متوقَّع برسالة عربية واضحة تُعرض للمستخدم كما هي (مثل منع حذف زبون عليه رصيد).</summary>
public class AmanahException(string message) : Exception(message);
