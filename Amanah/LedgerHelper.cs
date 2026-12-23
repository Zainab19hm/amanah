namespace Amanah
{
    public class LedgerHelper
    {
        // Calculate balance and overdue amounts.
        // Payments pay the oldest debts first. Transactions must be ordered oldest first.
        public static void Calculate(Customer customer, List<Transaction> transactions, DateTime today)
        {
            customer.TotalDebts = transactions.Where(t => t.IsDebt).Sum(t => t.Amount);
            customer.TotalPayments = transactions.Where(t => !t.IsDebt).Sum(t => t.Amount);
            customer.OverdueAmount = 0;
            customer.OverdueDays = 0;

            long unusedPayments = customer.TotalPayments;
            long runningBalance = 0;

            foreach (Transaction item in transactions)
            {
                runningBalance += item.IsDebt ? item.Amount : -item.Amount;
                item.RunningBalance = runningBalance;

                if (!item.IsDebt) continue;

                long paid = Math.Min(item.Amount, unusedPayments);
                unusedPayments -= paid;
                item.Remaining = item.Amount - paid;

                item.IsOverdue = item.Remaining > 0 &&
                                 item.DueDate.HasValue &&
                                 item.DueDate.Value.Date < today.Date;

                if (item.IsOverdue)
                {
                    customer.OverdueAmount += item.Remaining;
                    customer.OverdueDays = Math.Max(customer.OverdueDays,
                        (today.Date - item.DueDate!.Value.Date).Days);
                }
            }
        }

        // Commitment rating by the oldest overdue debt
        public static string GetRating(int overdueDays)
        {
            if (overdueDays <= 0) return "ممتاز";
            if (overdueDays <= 30) return "وسط";
            return "متعثر";
        }
    }
}
