namespace YugiohShop
{
    internal readonly record struct CheckoutTotals(
        decimal SubTotal, decimal ManualDiscount, int UsedPoints, decimal Total, int EarnedPoints)
    {
        internal static CheckoutTotals Calculate(
            decimal subTotal, decimal discount, int requestedPoints, int availablePoints, bool hasCustomer)
        {
            subTotal = Math.Max(0, subTotal);
            discount = Math.Clamp(discount, 0, subTotal);
            decimal remaining = subTotal - discount;
            int points = hasCustomer
                ? (int)Math.Min(remaining, Math.Clamp(requestedPoints, 0, Math.Max(0, availablePoints)))
                : 0;
            decimal total = remaining - points;
            int earned = hasCustomer && total >= 100_000
                ? (int)Math.Min(int.MaxValue, decimal.Floor(total / 1000))
                : 0;
            return new(subTotal, discount, points, total, earned);
        }
    }
}
