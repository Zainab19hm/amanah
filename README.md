# أمانة · Amanah

تطبيق ويندوز يدير ديون ودفعات زبائن المحل، ويعمل بدون إنترنت. يستبدل دفتر الدين الورقي لمحل واحد على جهاز واحد.
مبني حسب وثيقة «أمانة - SRS و System Design».

## التشغيل

يتطلب .NET SDK 9 (أو أحدث) على ويندوز 10/11.

```powershell
dotnet run --project src/Amanah.App
```

الاختبارات:

```powershell
dotnet test
```

نسخة جاهزة للتوزيع في مجلد واحد (لا تحتاج تثبيت .NET على جهاز المحل):

```powershell
dotnet publish src/Amanah.App -c Release -r win-x64 --self-contained -o publish
```

ثم انسخ مجلد `publish` إلى جهاز المحل وشغّل `Amanah.exe`.

## مكان البيانات

| الملف | المكان |
|---|---|
| قاعدة البيانات | `%APPDATA%\Amanah\amanah.db` |
| النسخ التلقائية (يومية + قبل كل استعادة، آخر 30) | `%APPDATA%\Amanah\Backups` |
| سجل الأخطاء | `%APPDATA%\Amanah\Logs` |

لتجربة التطبيق على قاعدة أخرى: اضبط متغير البيئة `AMANAH_DATA` على مجلد آخر قبل التشغيل.

## البنية (التصميم 2.1)

كل طبقة تكلّم التي تحتها فقط:

```
src/Amanah.App      الواجهات (WPF Views) و ViewModels    ← WPF UI، CommunityToolkit.Mvvm
src/Amanah.Core     الخدمات (Services) وقواعد العمل       ← QuestPDF، واتساب
                    البيانات (EF Core ← SQLite)
tests/Amanah.Tests  اختبارات xUnit
```

| الطبقة | الملفات |
|---|---|
| النماذج | `Core/Models`: `Customer`، `Transaction`، `Settings`، `Rating` |
| قواعد العمل | `Core/Domain/Ledger.cs` (الرصيد، توزيع الدفعات على أقدم الديون، التأخير، المؤشر)، `Money.cs`، `StatementRow.cs` |
| البيانات | `Core/Data/AmanahDbContext.cs`، `Database.cs` |
| الخدمات | `CustomerService`، `TransactionService`، `ReportService`، `ReminderService`، `BackupService`، `SettingsService` |
| ViewModels | `App/ViewModels`: الملخّص، الزبائن، كشف الزبون، الإعدادات |
| الواجهات | `App/Views` + `MainWindow.xaml` |

## مطابقة المتطلبات

| الرمز | أين |
|---|---|
| FR-01 إضافة/تعديل/بحث بالاسم أو الهاتف | صفحة الزبائن، `CustomerService.Search` (البحث يتجاهل أ/ا، ة/ه، ى/ي والأرقام العربية) |
| FR-02 منع حذف زبون رصيده غير صفري | `CustomerService.Delete` |
| FR-03 / FR-04 تسجيل دين (استحقاق اختياري) ودفعة | كشف الزبون، `TransactionService` |
| FR-05 الرصيد تلقائياً | `Ledger.Balance` |
| FR-06 المتأخرون بالأحمر | لوحة الملخّص، صفوف حمراء في الجداول |
| FR-07 مؤشر الالتزام | `Ledger.Rating`: ممتاز / وسط (1–30 يوماً) / متعثر (أكثر من 30) |
| FR-08 كشف PDF | زر «تصدير PDF»، `ReportService` |
| FR-09 تذكير واتساب | زر «تذكير واتساب» يفتح `wa.me` برسالة جاهزة |
| FR-10 اسم المحل والعملة ونص التذكير | صفحة الإعدادات |
| NFR-01 كشف بـ 10,000 حركة < ثانيتين | فهارس على `CustomerId` و`DueDate`، اختبار `Statement_for_10000_transactions_loads_fast` |
| NFR-02 بدون إنترنت | كل شيء محلي، ما عدا فتح واتساب |
| NFR-03 واجهة عربية من اليمين لليسار | `FlowDirection="RightToLeft"` |
| NFR-04 نسخ احتياطي واستعادة | صفحة الإعدادات، `BackupService` |

معايير القبول (1.6) مغطاة باختبارات في `tests/Amanah.Tests/ServiceTests.cs` و`LedgerTests.cs`.

## ملاحظات

- **المبالغ** تُخزَّن كعدد صحيح بأجزاء المئة (100 = 1.00) لأن SQLite لا يدعم decimal.
- **رقم الهاتف** يجب أن يكون دولياً مع رمز البلد (مثل `+963912345678`) حتى يعمل رابط واتساب.
- **حذف حركة** مسجّلة بالخطأ متاح من زر الحذف بجانبها في الكشف.
- **إطار العمل**: الوثيقة تذكر .NET 10، والمشروع يستهدف .NET 9 لأنه المثبّت حالياً ولأن Visual Studio 2022 لا يفتح مشاريع .NET 10. للانتقال: غيّر `net9.0` إلى `net10.0` في ملفات `csproj` الثلاثة وحدّث حزم EF Core إلى 10.
- **QuestPDF** مستخدم برخصة Community المجانية (للأفراد والشركات التي دخلها السنوي أقل من مليون دولار).
