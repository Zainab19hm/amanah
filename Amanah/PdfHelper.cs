using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Amanah
{
    public class PdfHelper
    {
        private static readonly string[] Fonts = ["Segoe UI", "Arial", "Tahoma"];
        private const string Ink = "#1F2328";
        private const string Red = "#C62828";
        private const string Green = "#2E7D32";
        private const string Border = "#D0D7DE";
        private const string HeaderBg = "#EEF2F6";

        static PdfHelper()
        {
            // QuestPDF free license for small businesses
            QuestPDF.Settings.License = LicenseType.Community;
        }

        // Export the customer statement to PDF
        public static void ExportStatement(int customerId, string filePath)
        {
            Customer customer = DatabaseHelper.GetCustomer(customerId)!;
            List<Transaction> transactions = DatabaseHelper.LoadTransactions(customerId);
            LedgerHelper.Calculate(customer, transactions, DateTime.Today);
            Settings settings = DatabaseHelper.LoadSettings();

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
                            c.Item().Text(settings.ShopName).FontSize(18).Bold();
                            c.Item().Text("كشف حساب زبون").FontSize(13).FontColor(Colors.Grey.Darken2);
                        });
                        row.ConstantItem(150).AlignLeft().Column(c =>
                        {
                            c.Item().AlignLeft().Text($"تاريخ الكشف: {DateTime.Now:dd/MM/yyyy}");
                            c.Item().AlignLeft().Text($"العملة: {settings.Currency}");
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
                            t.Span(customer.Phone == "" ? "—" : customer.PhoneText);
                        });
                        row.RelativeItem().Text(t =>
                        {
                            t.Span("مؤشر الالتزام: ").SemiBold();
                            t.Span(customer.RatingText)
                             .FontColor(customer.OverdueDays == 0 ? Green : Red);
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

                        if (transactions.Count == 0)
                        {
                            table.Cell().ColumnSpan(7).Padding(10).AlignCenter()
                                 .Text("لا توجد حركات لهذا الزبون.").FontColor(Colors.Grey.Darken1);
                        }

                        foreach (Transaction r in transactions)
                        {
                            var color = r.IsOverdue ? Red : Ink;
                            Cell(table).AlignCenter().Text(r.DateText).FontColor(color);
                            Cell(table).AlignCenter().Text(r.TypeText).FontColor(color);
                            Cell(table).Text(r.Note != "" ? r.Note : (r.IsOverdue ? "متأخر" : "")).FontColor(color);
                            Cell(table).AlignLeft().Text(r.DebtText).FontColor(color);
                            Cell(table).AlignLeft().Text(r.PaymentText).FontColor(r.IsDebt ? color : Green);
                            Cell(table).AlignCenter().Text(r.DueDateText).FontColor(color);
                            Cell(table).AlignLeft().Text(r.RunningBalanceText).SemiBold();
                        }
                    });

                    col.Item().PaddingTop(14).AlignLeft().Width(240).Table(t =>
                    {
                        t.ColumnsDefinition(c => { c.RelativeColumn(); c.RelativeColumn(); });
                        SummaryRow(t, "مجموع الديون", MoneyHelper.Format(customer.TotalDebts), Ink);
                        SummaryRow(t, "مجموع الدفعات", MoneyHelper.Format(customer.TotalPayments), Green);
                        if (customer.OverdueAmount > 0)
                            SummaryRow(t, "منه متأخر", MoneyHelper.Format(customer.OverdueAmount), Red);
                        SummaryRow(t, "الرصيد المستحق", $"{MoneyHelper.Format(customer.Balance)} {settings.Currency}",
                            customer.Balance > 0 ? Red : Green, bold: true);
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
}
