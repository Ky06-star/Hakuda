using Hakuda.Models;

namespace Hakuda.Utilities;

// Xác định sản phẩm nào thuộc một danh mục (tính cả mọi cấp danh mục con):
// sản phẩm được xếp thẳng vào danh mục, hoặc có thương hiệu / loại sản phẩm mà danh mục đó gom.
public class CategoryMatch
{
    public const string BrandRootAlias = "thuong-hieu";   // danh mục cha của các thương hiệu

    private readonly List<int> _ids;
    private readonly List<string> _brands;
    private readonly List<string> _types;

    public CategoryMatch(TbProductCategory category, IEnumerable<TbProductCategory> all)
    {
        var group = Tree(category, all);
        _ids = group.Select(c => c.CategoryProductId).ToList();
        _brands = group.Where(c => !string.IsNullOrEmpty(c.Brand)).Select(c => c.Brand).ToList();
        _types = group.Where(c => !string.IsNullOrEmpty(c.ProductType)).Select(c => c.ProductType).ToList();
    }

    // Danh mục và mọi cấp con của nó, con đứng ngay dưới cha, theo thứ tự "Vị trí"
    public static List<TbProductCategory> Tree(TbProductCategory root, IEnumerable<TbProductCategory> all)
    {
        var children = all.OrderBy(c => c.Position).ThenBy(c => c.CategoryProductId).ToLookup(c => c.ParentId);
        var result = new List<TbProductCategory>();
        var added = new HashSet<int>();   // tránh lặp vô hạn khi cha và con trỏ vòng vào nhau
        void Add(TbProductCategory c)
        {
            if (!added.Add(c.CategoryProductId)) return;
            result.Add(c);
            foreach (var child in children[c.CategoryProductId]) Add(child);
        }
        Add(root);
        return result;
    }

    // Lọc trong SQL
    public IQueryable<TbProduct> Apply(IQueryable<TbProduct> q)
    {
        return q.Where(p => (p.CategoryProductId != null && _ids.Contains(p.CategoryProductId.Value))
            || _brands.Contains(p.Brand) || _types.Contains(p.ProductType));
    }

    // Kiểm tra một sản phẩm đã nạp sẵn (không phân biệt hoa thường, giống SQL Server)
    public bool Contains(TbProduct p)
    {
        return (p.CategoryProductId != null && _ids.Contains(p.CategoryProductId.Value))
            || _brands.Contains(p.Brand, StringComparer.OrdinalIgnoreCase)
            || _types.Contains(p.ProductType, StringComparer.OrdinalIgnoreCase);
    }
}
