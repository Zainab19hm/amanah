using Amanah.Core.Domain;
using Amanah.Core.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Amanah.Core.Services;

/// <summary>تصدير كشف حساب زبون إلى PDF عبر QuestPDF (FR-08).</summary>
public sealed class ReportService(
    CustomerService customers,
    TransactionService transactions,
    SettingsService settings,
    Func<DateTime>? clock = null)
{
    private static readonly string[] Fonts = ["Segoe UI", "Arial", "Tahoma"];
    private const string Ink = "#1F2328";
    private const string Red = "#C62828";
    private const string Green = "#2E7D32";
    private const string Border = "#D0D7DE";
    private const string HeaderBg = "#EEF2F6";

    static ReportService()
    {
        // رخصة QuestPDF المجانية للمحلات والمشاريع الصغيرة.
        QuestPDF.Settings.License = LicenseType.Community;
    }

    private readonly Func<DateTime> _now = clock ?? (() => DateTime.Now);

    public void ExportStatementPdf(int customerId, string filePath)
    {
        var customer = customers.Get(customerId) ?? throw new AmanahException("الزبون غير موجود.");
        var list = transactions.GetTransactions(customerId);
        var ledger = new Ledger(list, _now().Date);
        var rows = StatementRow.Build(list, ledger);
        var shop = settings.Get();

        var document = Document.Create(container => container.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(32);
            page.ContentFromRightToLeft();
            page.DefaultTextStyle(t => t.FontFamily(Fonts).FontSize(10));

            page.Header().Column(col =>
            {
                col.Item().Row(row =>
                {
                    row.RelativeItem().Column(c =>
                    {
                        c.Item().Text(shop.ShopName).FontSize(18).Bold();
                        c.Item().Text("كشف حساب زبون").FontSize(13).FontColor(Colors.Grey.Darken2);
                    });
                    row.ConstantItem(150).AlignLeft().Column(c =>
                    {
                        c.Item().AlignLeft().Text($"تاريخ الكشف: {_now():dd/MM/yyyy}");
                        c.Item().AlignLeft().Text($"العملة: {shop.Currency}");
                    });
                });

                col.Item().PaddingVertical(8).LineHorizontal(1).LineColor(Border);

                col.Item().Row(row =>
                {
                    row.RelativeItem().Text(t =>
                    {
                        t.Span("الزبون: ").SemiBold();
                        t.Span(customer.Name);
                    });
                    row.RelativeItem().Text(t =>
                    {
                        t.Span("الهاتف: ").SemiBold();
                        t.Span(customer.Phone is null ? "—" : Domain.Phone.Display(customer.Phone));
                    });
                    row.RelativeItem().Text(t =>
                    {
                        t.Span("مؤشر الالتزام: ").SemiBold();
                        t.Span(ledger.Rating.ToArabic())
                         .FontColor(ledger.Rating == Rating.Excellent ? Green : Red);
                    });
                });
                col.Item().Height(10);
            });

            page.Content().Column(col =>
            {
                col.Item().Table(table =>
                {
                    table.ColumnsDefinition(c =>
                    {
                        c.ConstantColumn(68);  // التاريخ
                        c.ConstantColumn(40);  // النوع
                        c.RelativeColumn(3);   // البيان
                        c.RelativeColumn(2);   // دين
                        c.RelativeColumn(2);   // دفعة
                        c.ConstantColumn(68);  // الاستحقاق
                        c.RelativeColumn(2);   // الرصيد
                    });

                    table.Header(h =>
                    {
                        foreach (var title in new[] { "التاريخ", "النوع", "البيان", "دين", "دفعة", "الاستحقاق", "الرصيد" })
                            h.Cell().Background(HeaderBg).Border(0.5f).BorderColor(Border)
                             .Padding(4).AlignCenter().Text(title).SemiBold();
                    });

                    if (rows.Count == 0)
                    {
                        table.Cell().ColumnSpan(7).Padding(10).AlignCenter()
                             .Text("لا توجد حركات لهذا الزبون.").FontColor(Colors.Grey.Darken1);
                    }

                    foreach (var r in rows)
                    {
                        var color = r.IsOverdue ? Red : Ink;
                        Cell(table).AlignCenter().Text(r.DateText).FontColor(color);
                        Cell(table).AlignCenter().Text(r.TypeText).FontColor(color);
                        Cell(table).Text(r.Note ?? (r.IsOverdue ? "متأخر" : "")).FontColor(color);
                        Cell(table).AlignLeft().Text(r.DebtText).FontColor(color);
                        Cell(table).AlignLeft().Text(r.PaymentText).FontColor(r.IsDebt ? color : Green);
                        Cell(table).AlignCenter().Text(r.DueDateText).FontColor(color);
                        Cell(table).AlignLeft().Text(r.RunningBalanceText).SemiBold();
                    }
                });

                col.Item().PaddingTop(14).AlignLeft().Width(240).Table(t =>
                {
                    t.ColumnsDefinition(c => { c.RelativeColumn(); c.RelativeColumn(); });
                    SummaryRow(t, "مجموع الديون", Money.Format(ledger.TotalDebts), Ink);
                    SummaryRow(t, "مجموع الدفعات", Money.Format(ledger.TotalPayments), Green);
                    if (ledger.IsOverdue)
                        SummaryRow(t, "منه متأخر", Money.Format(ledger.OverdueAmount), Red);
                    SummaryRow(t, "الرصيد المستحق", $"{Money.Format(ledger.Balance)} {shop.Currency}",
                        ledger.Balance > 0 ? Red : Green, bold: true);
                });
            });

            page.Footer().AlignCenter().Text(t =>
            {
                t.DefaultTextStyle(s => s.FontSize(8).FontColor(Colors.Grey.Darken1));
                t.Span("أمانة · صفحة ");
                t.CurrentPageNumber();
                t.Span(" من ");
                t.TotalPages();
            });
        }));

        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(filePath))!);
        document.GeneratePdf(filePath);
    }

    private static IContainer Cell(TableDescriptor table) =>
        table.Cell().BorderBottom(0.5f).BorderColor(Border).PaddingVertical(3).PaddingHorizontal(4);

    private static void SummaryRow(TableDescriptor t, string label, string value, string color, bool bold = false)
    {
        var l = t.Cell().BorderBottom(0.5f).BorderColor(Border).Padding(4).Text(label);
        var v = t.Cell().BorderBottom(0.5f).BorderColor(Border).Padding(4).AlignLeft().Text(value).FontColor(color);
        if (bold) { l.Bold(); v.Bold(); }
    }
}
