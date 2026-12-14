using Amanah.App.Services;
using Amanah.Core;
using Amanah.Core.Services;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Amanah.App.ViewModels;

/// <summary>أساس كل صفحة: عنوان، تحميل البيانات، وعرض الأخطاء برسالة واضحة.</summary>
public abstract class PageViewModel(IDialogService dialogs) : ObservableObject
{
    protected IDialogService Dialogs { get; } = dialogs;

    public abstract string Title { get; }

    /// <summary>يُستدعى عند فتح الصفحة.</summary>
    public virtual void Load() { }

    /// <summary>
    /// ينفّذ عملية: الأخطاء المتوقعة (AmanahException) تُعرض كما هي،
    /// وغيرها يُسجَّل في ملف الأخطاء وتظهر رسالة عامة (التصميم 2.7).
    /// </summary>
    protected async Task<bool> TryAsync(Action action, string context)
    {
        try
        {
            action();
            return true;
        }
        catch (AmanahException ex)
        {
            await Dialogs.ErrorAsync(ex.Message);
        }
        catch (Exception ex)
        {
            ErrorLog.Write(ex, context);
            await Dialogs.ErrorAsync(
                $"حدث خطأ غير متوقع أثناء {context}.\nسُجّل الخطأ في مجلد السجلات:\n{AppPaths.LogsFolder}");
        }
        return false;
    }
}
