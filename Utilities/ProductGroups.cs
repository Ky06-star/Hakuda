using Hakuda.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Hakuda.Utilities;

// Bốn ô chọn nhóm trong form sản phẩm (Areas/Admin/Views/Products/_ProductGroup.cshtml).
// Mỗi sản phẩm thuộc đúng một ô, ba ô còn lại là "Không thuộc".
public class ProductGroupInput
{
    public string ModelKit { get; set; }   // tên danh mục, có thể là tên mới
    public int? MetalBuild { get; set; }   // mã danh mục; 0 = "Không thuộc", null = chưa chọn
    public int? Accessory { get; set; }
    public int? Figure { get; set; }
}

// Danh sách để chọn trong form
public class ProductGroupOptions
{
    public List<string> Brands { get; set; }
    public List<(string Title, string Parent)> ModelKits { get; set; }
    public List<SelectListItem> MetalBuilds { get; set; }
    public List<SelectListItem> Accessories { get; set; }
    public List<SelectListItem> Figures { get; set; }
}

// Đổi qua lại giữa danh mục của sản phẩm và các ô trong form; tự tạo thương hiệu, model kit mới.
public class ProductGroups
{
    public const string None = "Không thuộc";
    private const string ModelKitAlias = "model-kit", MetalBuildAlias = "metal-build", AccessoryAlias = "phu-tro", FigureAlias = "figure";
    private const string OtherBrandAlias = "thuong-hieu-khac";   // hãng mới được xếp vào đây

    private readonly HakudaContext _context;
    private readonly List<TbProductCategory> _cats;
    private readonly List<string> _brands;   // hãng đã có, theo thứ tự trên menu

    private ProductGroups(HakudaContext context, List<TbProductCategory> cats, List<string> productBrands)
    {
        _context = context;
        _cats = cats;
        _brands = TreeOf(CategoryMatch.BrandRootAlias).Select(c => c.Brand).Concat(cats.Select(c => c.Brand)).Concat(productBrands)
            .Where(b => !string.IsNullOrWhiteSpace(b)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    public static async Task<ProductGroups> LoadAsync(HakudaContext context)
    {
        var cats = await context.TbProductCategories.ToListAsync();
        var brands = await context.TbProducts.Where(p => p.Brand != null && p.Brand != "").Select(p => p.Brand).Distinct().OrderBy(b => b).ToListAsync();
        return new ProductGroups(context, cats, brands);
    }

    // ---------------------------------------------------------------- Dữ liệu cho form
    // current: danh mục hiện tại của sản phẩm, luôn có trong danh sách dù đang ẩn
    public ProductGroupOptions Options(int? current)
    {
        bool Show(TbProductCategory c) => c.IsActive || c.CategoryProductId == current;
        List<SelectListItem> Select(IEnumerable<TbProductCategory> items) =>
            items.Select(c => new SelectListItem(c.Title, c.CategoryProductId.ToString())).ToList();

        var metal = TreeOf(MetalBuildAlias).Where(Show).ToList();
        return new ProductGroupOptions
        {
            Brands = _brands,
            ModelKits = TreeOf(ModelKitAlias).Skip(1).Where(Show).Select(c => (c.Title, Parent(c)?.Title)).ToList(),
            // Danh mục gốc "Metal Build" chỉ để nhóm, trừ khi chưa có danh mục con
            MetalBuilds = Select(metal.Where(c => c.ParentId != null || metal.Count == 1 || c.CategoryProductId == current)),
            // "Giá trưng bày", "Áo choàng" tự gom sản phẩm theo loại nên không phải chỗ để xếp sản phẩm
            Accessories = Select(TreeOf(AccessoryAlias).Where(c => Show(c) && (string.IsNullOrEmpty(c.ProductType) || c.CategoryProductId == current))
                .OrderBy(c => c.ParentId == null)),
            Figures = Select(TreeOf(FigureAlias).Where(Show))
        };
    }

    // Các ô đang chọn của một sản phẩm đã có
    public ProductGroupInput InputOf(int? categoryId)
    {
        var cat = _cats.Find(c => c.CategoryProductId == categoryId);
        var root = cat == null ? null : Ancestors(cat).Last();
        if (root?.Alias is not (ModelKitAlias or MetalBuildAlias or AccessoryAlias or FigureAlias) || (root.Alias == ModelKitAlias && cat == root))
            return new ProductGroupInput();
        return new ProductGroupInput
        {
            ModelKit = root.Alias == ModelKitAlias ? cat.Title : None,
            MetalBuild = root.Alias == MetalBuildAlias ? cat.CategoryProductId : 0,
            Accessory = root.Alias == AccessoryAlias ? cat.CategoryProductId : 0,
            Figure = root.Alias == FigureAlias ? cat.CategoryProductId : 0
        };
    }

    // ---------------------------------------------------------------- Lưu
    // Gán thương hiệu, danh mục, loại cho sản phẩm theo form; lỗi thì ghi vào modelState và không đổi danh mục.
    // Thương hiệu, model kit mới được lưu cùng lúc với sản phẩm (nơi gọi tự SaveChanges).
    public async Task ApplyAsync(TbProduct product, ProductGroupInput input, ModelStateDictionary modelState, string user)
    {
        void Error(string field, string message) => modelState.AddModelError("Group." + field, message);

        product.Brand = Clean(product.Brand);
        input.ModelKit = Clean(input.ModelKit);
        bool newBrand = false;
        if (product.Brand.Length > 0)
        {
            var known = _brands.Find(b => Same(b, product.Brand));
            if (known != null) product.Brand = known;
            else if (Function.TitleSlugGenerationAlias(product.Brand).Length == 0)
                modelState.AddModelError("Brand", "Thương hiệu phải có chữ hoặc số");
            else if (Same(product.Brand, None) || TreeOf(CategoryMatch.BrandRootAlias).Any(c => Same(c.Title, product.Brand)))
                modelState.AddModelError("Brand", $"\"{product.Brand}\" không phải tên một hãng, vui lòng chọn hoặc nhập một hãng cụ thể");
            else newBrand = true;
        }

        bool isKit = input.ModelKit.Length > 0 && !Same(input.ModelKit, None);
        var picks = new[] { ("MetalBuild", input.MetalBuild, MetalBuildAlias), ("Accessory", input.Accessory, AccessoryAlias), ("Figure", input.Figure, FigureAlias) }
            .Where(p => p.Item2 > 0).ToList();
        if (picks.Count + (isKit ? 1 : 0) != 1)
        {
            Error("ModelKit", isKit || picks.Count > 1
                ? "Mỗi sản phẩm chỉ thuộc một trong các ô Model Kit, Metal Build, Phụ trợ, Figure. Các ô còn lại chọn \"Không thuộc\"."
                : "Vui lòng chọn một trong các ô Model Kit, Metal Build, Phụ trợ, Figure");
            return;
        }

        string field = isKit ? "ModelKit" : picks[0].Item1;
        TbProductCategory category;
        if (isKit)
        {
            if (input.ModelKit.Length > 150) { Error(field, "Model Kit tối đa 150 ký tự"); return; }
            category = FindModelKit(input.ModelKit);
            if (category == null)
            {
                var root = Root(ModelKitAlias);
                if (root == null) { Error(field, "Chưa có danh mục gốc \"Model Kit\" (alias model-kit)"); return; }
                if (Function.TitleSlugGenerationAlias(input.ModelKit).Length == 0) { Error(field, "Tên Model Kit phải có chữ hoặc số"); return; }
                if (Same(input.ModelKit, root.Title)) { Error(field, "Vui lòng chọn hoặc nhập một mục cụ thể, ví dụ \"Model Kit khác\""); return; }
                category = NewModelKit(input.ModelKit, product.Brand, root, user);
            }
        }
        else
        {
            category = TreeOf(picks[0].Item3).Find(c => c.CategoryProductId == picks[0].Item2);
            if (category == null) { Error(field, "Mục đã chọn không còn tồn tại, vui lòng chọn lại"); return; }
        }

        // "Metal Build Moshow" chỉ dành cho hãng Moshow, các dòng trong "Model Kit BANDAI" chỉ dành cho Bandai
        var owner = BrandOf(category, newBrand ? product.Brand : null);
        if (product.Brand.Length > 0 && owner != null && !Same(owner, product.Brand))
        {
            Error(field, $"\"{category.Title}\" là của hãng {owner}, không khớp với thương hiệu {product.Brand}");
        }
        if (!modelState.IsValid) return;

        if (newBrand) AddBrand(product.Brand, user);
        bool isNew = category.CategoryProductId == 0;
        if (isNew || product.CategoryProductId != category.CategoryProductId || string.IsNullOrEmpty(product.ProductType))
            product.ProductType = await TypeOfAsync(category);
        if (isNew)
        {
            _context.TbProductCategories.Add(category);
            product.CategoryProduct = category;
        }
        else product.CategoryProductId = category.CategoryProductId;
    }

    // Tìm theo tên, bỏ qua dấu và hoa thường; gõ "Moshow" cũng ra "Model Kit Moshow"
    private TbProductCategory FindModelKit(string name)
    {
        var items = TreeOf(ModelKitAlias).Skip(1).ToList();
        return items.Find(c => Same(c.Title, name)) ?? items.Find(c => Same(c.Title, Root(ModelKitAlias).Title + " " + name));
    }

    private TbProductCategory NewModelKit(string name, string brand, TbProductCategory root, string user)
    {
        // Tên là một hãng: đặt theo mẫu "Model Kit <hãng>". Tên là một dòng của hãng đã có mục riêng: nằm trong mục của hãng đó.
        string bare = WithoutPrefix(name, root.Title);
        var known = _brands.Find(b => Same(b, bare)) ?? (Same(brand, bare) ? brand : null);
        var parent = root;
        if (known != null) name = root.Title + " " + known;
        else if (bare == name && brand.Length > 0) parent = FindModelKit(root.Title + " " + brand) ?? root;
        return NewCategory(name, parent, user);
    }

    private void AddBrand(string brand, string user)
    {
        var parent = Root(OtherBrandAlias) ?? Root(CategoryMatch.BrandRootAlias);
        if (parent == null) return;
        var item = NewCategory(brand, parent, user);
        item.Brand = brand;
        _context.TbProductCategories.Add(item);
    }

    private TbProductCategory NewCategory(string title, TbProductCategory parent, string user)
    {
        // Trùng alias với danh mục khác (hoặc trang /collection có sẵn) thì thêm số vào sau
        string alias = Function.TitleSlugGenerationAlias(title), unique = alias;
        for (int i = 2; _cats.Any(c => string.Equals(c.Alias, unique, StringComparison.OrdinalIgnoreCase)) || unique is "all" or "pre-order" or "flash-sale" or "san-pham-noi-bat"; i++)
            unique = $"{alias}-{i}";
        var item = new TbProductCategory
        {
            Title = title, Alias = unique, ParentId = parent.CategoryProductId, Position = (_cats.Max(c => c.Position) ?? 0) + 1,
            CreatedDate = DateTime.Now, CreatedBy = user, IsActive = true
        };
        _cats.Add(item);
        return item;
    }

    // Loại sản phẩm hiện ở trang chi tiết: loại của danh mục, nếu không ghi thì theo các sản phẩm đang nằm trong danh mục
    private async Task<string> TypeOfAsync(TbProductCategory c)
    {
        if (!string.IsNullOrEmpty(c.ProductType)) return c.ProductType;
        var root = Ancestors(c).Last();
        string common = c == root || c.CategoryProductId == 0 ? null : await _context.TbProducts
            .Where(p => p.CategoryProductId == c.CategoryProductId && p.ProductType != null && p.ProductType != "")
            .GroupBy(p => p.ProductType).OrderByDescending(g => g.Count()).Select(g => g.Key).FirstOrDefaultAsync();
        return common ?? root.Title;
    }

    // Hãng của một danh mục kiểu "Metal Build Moshow" (lấy phần tên sau "Metal Build"), tính cả danh mục cha; null = hãng nào cũng được
    private string BrandOf(TbProductCategory category, string newBrand)
    {
        var line = Ancestors(category);
        string prefix = line.Last().Title;
        foreach (var c in line.SkipLast(1))
        {
            string name = WithoutPrefix(c.Title, prefix);
            if (name == c.Title) continue;
            var brand = _brands.Find(b => Same(b, name)) ?? (newBrand != null && Same(newBrand, name) ? newBrand : null);
            if (brand != null) return brand;
        }
        return null;
    }

    // ---------------------------------------------------------------- Tiện ích
    private TbProductCategory Root(string alias) => _cats.Find(c => string.Equals(c.Alias, alias, StringComparison.OrdinalIgnoreCase));

    private List<TbProductCategory> TreeOf(string alias)
    {
        var root = Root(alias);
        return root == null ? new List<TbProductCategory>() : CategoryMatch.Tree(root, _cats);
    }

    private TbProductCategory Parent(TbProductCategory c) => c.ParentId == null ? null : _cats.Find(x => x.CategoryProductId == c.ParentId);

    // Danh mục, cha của nó... đến danh mục gốc
    private List<TbProductCategory> Ancestors(TbProductCategory c)
    {
        var line = new List<TbProductCategory>();
        for (; c != null && !line.Contains(c); c = Parent(c)) line.Add(c);
        return line;
    }

    private static string WithoutPrefix(string name, string prefix) =>
        name.StartsWith(prefix + " ", StringComparison.OrdinalIgnoreCase) ? name[(prefix.Length + 1)..].Trim() : name;

    // Bỏ khoảng trắng thừa
    private static string Clean(string s) => string.Join(' ', (s ?? "").Split((char[])null, StringSplitOptions.RemoveEmptyEntries));

    private static bool Same(string a, string b)
    {
        if (string.Equals(a, b, StringComparison.OrdinalIgnoreCase)) return true;
        string slug = Function.TitleSlugGenerationAlias(a);
        return slug.Length > 0 && slug == Function.TitleSlugGenerationAlias(b);
    }
}
