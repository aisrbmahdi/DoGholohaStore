using DoGholoha.Application.Common;
using DoGholoha.Application.Interfaces;
using DoGholoha.Domain.Enums;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DoGholoha.Web.Pages.Admin.Categories;

public class IndexModel(IAdminProductService products) : PageModel
{
    public IReadOnlyList<CategoryStat> Items { get; private set; } = [];
    public int TotalProducts { get; private set; }
    public int ActiveProducts { get; private set; }

    public async Task OnGetAsync(CancellationToken ct)
    {
        ViewData["Title"] = "دسته‌بندی‌ها";
        ViewData["ActivePage"] = "Categories";

        var all = await products.ListAsync(ct: ct);
        TotalProducts = all.Count;
        ActiveProducts = all.Count(p => p.IsActive);

        Items = Enum.GetValues<ProductCategory>()
            .Select(cat =>
            {
                var inCat = all.Where(p => p.Category == cat).ToList();
                return new CategoryStat(
                    cat,
                    CategoryNames.ToPersian(cat),
                    inCat.Count,
                    inCat.Count(p => p.IsActive));
            })
            .OrderByDescending(c => c.Count)
            .ToList();
    }

    public record CategoryStat(ProductCategory Category, string Name, int Count, int ActiveCount);
}
