using DoGholoha.Domain.Enums;

namespace DoGholoha.Application.Common;

public static class CategoryNames
{
    private static readonly Dictionary<ProductCategory, string> Fa = new()
    {
        [ProductCategory.Clothing] = "لباس",
        [ProductCategory.Pants] = "شلوار",
        [ProductCategory.Socks] = "جوراب",
        [ProductCategory.Glasses] = "عینک",
        [ProductCategory.Sneakers] = "کفش و کتونی",
        [ProductCategory.Jacket] = "کت و ژاکت",
        [ProductCategory.Accessories] = "اکسسوری",
        [ProductCategory.Hat] = "کلاه",
        [ProductCategory.Belt] = "کمربند",
        [ProductCategory.Watch] = "ساعت"
    };

    public static string ToPersian(ProductCategory category) =>
        Fa.TryGetValue(category, out var name) ? name : category.ToString();
}