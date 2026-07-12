namespace SupportPlatform.Infrastructure.Caching;

public static class CacheKeys
{
    public const string ProductsListPrefix = "Products_List";

    public const string ProductByIdPrefix = "Product_ById";

    public const string CategoriesListKey = "Categories_All";

    public const string CategoryByIdPrefix = "Category_ById";

    public static string ProductById(Guid id) => $"{ProductByIdPrefix}_{id}";

    public static string CategoryById(Guid id) => $"{CategoryByIdPrefix}_{id}";

    public static string ProductsList(string queryHash) => $"{ProductsListPrefix}_{queryHash}";

    public static string ProductsListAll() => ProductsListPrefix;
}
