namespace A_Finner.Core.Models;

/// <summary>Numbers are stored in the vault: never renumber or reuse them.</summary>
public enum Category
{
    Cashback = 1, Salary = 2, Loan = 3, Borrowed = 4, ServiceWage = 5, OtherIncome = 6,

    PersonalShopping = 101, HomeShopping = 102, Entertainment = 103, Food = 104, Investment = 105,
    Lent = 106, PettyCash = 107, Transport = 108, NonEssential = 109, MonthlyFixed = 110,
}

/// <summary>User's own annotation of a transaction, kept apart from the SMS data.</summary>
public sealed record TransactionNote(string TransactionId, Category? Category = null, string? Label = null,
    string? Description = null)
{
    public const int MaxLabel = 40, MaxDescription = 500;
}

public static class Categories
{
    private static readonly Category[] Income =
    [
        Category.Cashback, Category.Salary, Category.Loan, Category.Borrowed, Category.ServiceWage,
        Category.OtherIncome,
    ];

    private static readonly Category[] Outgoing =
    [
        Category.PersonalShopping, Category.HomeShopping, Category.Entertainment, Category.Food,
        Category.Investment, Category.Lent, Category.PettyCash, Category.Transport, Category.NonEssential,
        Category.MonthlyFixed,
    ];

    public static IReadOnlyList<Category> For(TransactionKind kind) =>
        kind == TransactionKind.Withdrawal ? Outgoing : Income;

    public static string Name(Category category) => category switch
    {
        Category.Cashback => "کش بک",
        Category.Salary => "حقوق",
        Category.Loan => "وام/تسهیلات",
        Category.Borrowed => "دریافت قرض",
        Category.ServiceWage => "دستمزد خدمات",
        Category.OtherIncome => "متفرقه",
        Category.PersonalShopping => "خرید شخصی",
        Category.HomeShopping => "خرید برای خانه",
        Category.Entertainment => "تفریح",
        Category.Food => "غذا",
        Category.Investment => "سرمایه گذاری",
        Category.Lent => "قرض دادن",
        Category.PettyCash => "انتقال به تنخواه",
        Category.Transport => "رفت و آمد",
        Category.NonEssential => "غیر ضروری",
        Category.MonthlyFixed => "خرج های ثابت ابتدای ماه",
        _ => throw new ArgumentOutOfRangeException(nameof(category)),
    };
}
