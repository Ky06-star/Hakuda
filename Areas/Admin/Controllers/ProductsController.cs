using Hakuda.Models;
using Hakuda.Utilities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Hakuda.Areas.Admin.Controllers;

[Area("Admin")]
[AdminAuthorize]
public class ProductsController : Controller
{
    private readonly HakudaContext _context;
    private readonly IWebHostEnvironment _env;

    public ProductsController(HakudaContext context, IWebHostEnvironment env)
    {
        _context = context;
        _env = env;
    }

   
    public async Task<IActionResult> Index(string q, int page = 1)
    {
        const int pageSize = 20;
        var query = _context.TbProducts.Include(m => m.CategoryProduct).AsQueryable();
        if (!string.IsNullOrWhiteSpace(q))
        {
            query = query.Where(m => m.Title.Contains(q) || m.Sku.Contains(q) || m.Brand.Contains(q) || m.ProductType.Contains(q));
        }
        if (page < 1) page = 1;
        int total = await query.CountAsync();
        var items = await query.OrderByDescending(m => m.ProductId).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        ViewBag.Q = q;
        ViewBag.Page = page;
        ViewBag.PageSize = pageSize;
        ViewBag.Total = total;
        ViewBag.TotalPages = (int)Math.Ceiling(total / (double)pageSize);
        return View(items);
    }

    // Dữ liệu cho các ô Thương hiệu, Model Kit, Metal Build, Phụ trợ, Figure (Views/Products/_ProductGroup.cshtml)
    // input = null: lấy theo danh mục hiện tại của sản phẩm
    private async Task LoadGroupAsync(int? categoryId, ProductGroupInput input)
    {
        var groups = await ProductGroups.LoadAsync(_context);
        ViewBag.Group = input ?? groups.InputOf(categoryId);
        ViewBag.GroupOptions = groups.Options(categoryId);
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();
        var item = await _context.TbProducts.Include(m => m.CategoryProduct).FirstOrDefaultAsync(m => m.ProductId == id);
        if (item == null) return NotFound();
        return View(item);
    }

    
    public async Task<IActionResult> Create()
    {
        await LoadGroupAsync(null, null);
        return View(new TbProduct() { IsActive = true });
    }

    
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Title,Alias,Brand,Image,Description,Detail,Price,PriceSale,Quantity,UnitInStock,Sku,Star,IsNew,IsBestSeller,IsPreOrder,IsActive")] TbProduct model,
        [Bind(Prefix = "Group")] ProductGroupInput group)
    {
        group ??= new ProductGroupInput();
        await (await ProductGroups.LoadAsync(_context)).ApplyAsync(model, group, ModelState, HttpContext.Session.GetString("Username"));
        if (ModelState.IsValid)
        {
            if (string.IsNullOrWhiteSpace(model.Alias))
                model.Alias = Hakuda.Utilities.Function.TitleSlugGenerationAlias(model.Title);
            model.UnitInStock = model.Quantity;
            model.CreatedDate = DateTime.Now;
            model.CreatedBy = HttpContext.Session.GetString("Username");
            _context.Add(model);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        await LoadGroupAsync(null, group);
        return View(model);
    }

    
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        var item = await _context.TbProducts.FindAsync(id);
        if (item == null) return NotFound();
        await LoadGalleryAsync(item);
        await LoadGroupAsync(item.CategoryProductId, null);
        return View(item);
    }

    
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind(Prefix = "Group")] ProductGroupInput group)
    {
        var entity = await _context.TbProducts.FindAsync(id);
        if (entity == null) return NotFound();
        await LoadGalleryAsync(entity);

        group ??= new ProductGroupInput();
        await TryUpdateModelAsync<TbProduct>(entity, "", m => m.Title, m => m.Alias, m => m.Brand, m => m.Image, m => m.Description, m => m.Detail, m => m.Price, m => m.PriceSale, m => m.Quantity, m => m.UnitInStock, m => m.Sku, m => m.Star, m => m.IsNew, m => m.IsBestSeller, m => m.IsPreOrder, m => m.IsActive);
        await (await ProductGroups.LoadAsync(_context)).ApplyAsync(entity, group, ModelState, HttpContext.Session.GetString("Username"));
        if (ModelState.IsValid)
        {
            if (string.IsNullOrWhiteSpace(entity.Alias))
                entity.Alias = Hakuda.Utilities.Function.TitleSlugGenerationAlias(entity.Title);
            entity.UnitInStock = entity.Quantity;
            entity.ModifiedDate = DateTime.Now;
            entity.ModifiedBy = HttpContext.Session.GetString("Username");
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        await LoadGroupAsync(entity.CategoryProductId, group);
        return View(entity);
    }

    
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var item = await _context.TbProducts.Include(m => m.CategoryProduct).FirstOrDefaultAsync(m => m.ProductId == id);
        if (item == null) return NotFound();
        return View(item);
    }

    
    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var item = await _context.TbProducts.FindAsync(id);
        if (item != null)
        {
            // Sản phẩm đã nằm trong đơn hàng thì không xoá được (mất lịch sử đơn) -> gợi ý ẩn sản phẩm
            if (await _context.TbOrderDetails.AnyAsync(d => d.ProductId == id))
            {
                TempData["ProdMsg"] = $"Không thể xoá \"{item.Title}\" vì đã có trong đơn hàng. Hãy bấm Sửa và bỏ tick \"Hiện\" để ẩn sản phẩm khỏi website.";
                return RedirectToAction(nameof(Index));
            }
            _context.TbProducts.Remove(item);
            await _context.SaveChangesAsync();
            TempData["ProdMsg"] = $"Đã xoá sản phẩm \"{item.Title}\".";
        }
        return RedirectToAction(nameof(Index));
    }

    // ---------------------------------------------------------------- Quản lý bộ ảnh sản phẩm
    // Nạp danh sách ảnh; nếu ảnh chính chưa có trong bộ ảnh thì tự thêm vào để quản lý được.
    private async Task LoadGalleryAsync(TbProduct p)
    {
        var images = await _context.TbProductImages.Where(i => i.ProductId == p.ProductId)
            .OrderBy(i => i.Position).ThenBy(i => i.ImageId).ToListAsync();
        if (!string.IsNullOrWhiteSpace(p.Image) && !images.Any(i => i.Image == p.Image))
        {
            var main = new TbProductImage { ProductId = p.ProductId, Image = p.Image };
            _context.TbProductImages.Add(main);
            images.Insert(0, main);
            for (int k = 0; k < images.Count; k++) images[k].Position = k + 1;   // đánh số lại từ 1 để vị trí không bị âm
            await _context.SaveChangesAsync();
        }
        ViewBag.Images = images;
    }

    private IActionResult BackToGallery(int productId)
    {
        return Redirect($"/Admin/Products/Edit/{productId}#gallery");
    }

    private static bool IsSafeImagePath(string path)
    {
        return !string.IsNullOrWhiteSpace(path) && path.StartsWith("/") && !path.StartsWith("//") && !path.Contains("..") && path.Length <= 500;
    }

    // Tải ảnh từ máy tính lên (jpg, png, webp, gif, tối đa 5MB/ảnh)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UploadImages(int productId, List<IFormFile> files)
    {
        var p = await _context.TbProducts.FindAsync(productId);
        if (p == null) return NotFound();

        var allowed = new[] { ".jpg", ".jpeg", ".png", ".webp", ".gif" };
        var dir = Path.Combine(_env.WebRootPath, "assets", "images", "product");
        Directory.CreateDirectory(dir);

        int pos = (await _context.TbProductImages.Where(i => i.ProductId == productId).MaxAsync(i => (int?)i.Position)) ?? 0;
        string baseName = Hakuda.Utilities.Function.TitleSlugGenerationAlias(p.Alias ?? p.Title ?? "sp");
        if (string.IsNullOrEmpty(baseName)) baseName = "sp";
        if (baseName.Length > 60) baseName = baseName.Substring(0, 60);

        int added = 0, skipped = 0;
        foreach (var f in files ?? new List<IFormFile>())
        {
            var ext = Path.GetExtension(f.FileName).ToLowerInvariant();
            if (f.Length == 0 || f.Length > 5 * 1024 * 1024 || !allowed.Contains(ext)) { skipped++; continue; }

            var name = $"{baseName}-{DateTime.Now:yyyyMMddHHmmssfff}-{added}{ext}";
            using (var fs = System.IO.File.Create(Path.Combine(dir, name)))
            {
                await f.CopyToAsync(fs);
            }
            var url = "/assets/images/product/" + name;
            pos++;
            _context.TbProductImages.Add(new TbProductImage { ProductId = productId, Image = url, Position = pos });
            if (string.IsNullOrWhiteSpace(p.Image)) p.Image = url;
            added++;
        }
        await _context.SaveChangesAsync();
        TempData["ImgMsg"] = $"Đã tải lên {added} ảnh." + (skipped > 0 ? $" Bỏ qua {skipped} file không hợp lệ (chỉ nhận jpg, png, webp, gif, tối đa 5MB)." : "");
        return BackToGallery(productId);
    }

    // Thêm ảnh chọn từ thư viện file (elFinder)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddImage(int productId, string imagePath)
    {
        var p = await _context.TbProducts.FindAsync(productId);
        if (p == null) return NotFound();
        if (!IsSafeImagePath(imagePath))
        {
            TempData["ImgMsg"] = "Đường dẫn ảnh không hợp lệ.";
            return BackToGallery(productId);
        }
        if (await _context.TbProductImages.AnyAsync(i => i.ProductId == productId && i.Image == imagePath))
        {
            TempData["ImgMsg"] = "Ảnh này đã có trong sản phẩm.";
            return BackToGallery(productId);
        }
        int pos = (await _context.TbProductImages.Where(i => i.ProductId == productId).MaxAsync(i => (int?)i.Position)) ?? 0;
        _context.TbProductImages.Add(new TbProductImage { ProductId = productId, Image = imagePath, Position = pos + 1 });
        if (string.IsNullOrWhiteSpace(p.Image)) p.Image = imagePath;
        await _context.SaveChangesAsync();
        TempData["ImgMsg"] = "Đã thêm ảnh.";
        return BackToGallery(productId);
    }

    // Đổi một ảnh sang ảnh khác (giữ nguyên vị trí; nếu là ảnh chính thì ảnh chính cũng đổi theo)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ReplaceImage(int id, string imagePath)
    {
        var img = await _context.TbProductImages.FindAsync(id);
        if (img == null) return NotFound();
        if (!IsSafeImagePath(imagePath))
        {
            TempData["ImgMsg"] = "Đường dẫn ảnh không hợp lệ.";
            return BackToGallery(img.ProductId);
        }
        var p = await _context.TbProducts.FindAsync(img.ProductId);
        if (p != null && p.Image == img.Image) p.Image = imagePath;
        img.Image = imagePath;
        await _context.SaveChangesAsync();
        TempData["ImgMsg"] = "Đã đổi ảnh.";
        return BackToGallery(img.ProductId);
    }

    // Xoá ảnh khỏi sản phẩm (không xoá file gốc trong thư mục để tránh ảnh đang dùng ở nơi khác)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteImage(int id)
    {
        var img = await _context.TbProductImages.FindAsync(id);
        if (img == null) return NotFound();
        int productId = img.ProductId;
        var p = await _context.TbProducts.FindAsync(productId);

        _context.TbProductImages.Remove(img);
        await _context.SaveChangesAsync();

        if (p != null && p.Image == img.Image)
        {
            var next = await _context.TbProductImages.Where(i => i.ProductId == productId)
                .OrderBy(i => i.Position).ThenBy(i => i.ImageId).FirstOrDefaultAsync();
            p.Image = next?.Image;
            await _context.SaveChangesAsync();
        }
        TempData["ImgMsg"] = "Đã xoá ảnh.";
        return BackToGallery(productId);
    }

    // Đặt làm ảnh chính (hiển thị ở danh sách sản phẩm) và đưa lên đầu bộ ảnh
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetMainImage(int id)
    {
        var img = await _context.TbProductImages.FindAsync(id);
        if (img == null) return NotFound();
        var p = await _context.TbProducts.FindAsync(img.ProductId);
        if (p == null) return NotFound();

        p.Image = img.Image;
        var list = await _context.TbProductImages.Where(i => i.ProductId == img.ProductId)
            .OrderBy(i => i.Position).ThenBy(i => i.ImageId).ToListAsync();
        list.Remove(list.First(i => i.ImageId == id));
        list.Insert(0, img);
        for (int k = 0; k < list.Count; k++) list[k].Position = k + 1;
        await _context.SaveChangesAsync();
        TempData["ImgMsg"] = "Đã đặt làm ảnh chính.";
        return BackToGallery(img.ProductId);
    }

    // Đổi thứ tự ảnh: dir = -1 (lên trước), +1 (ra sau)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MoveImage(int id, int dir)
    {
        var img = await _context.TbProductImages.FindAsync(id);
        if (img == null) return NotFound();
        var list = await _context.TbProductImages.Where(i => i.ProductId == img.ProductId)
            .OrderBy(i => i.Position).ThenBy(i => i.ImageId).ToListAsync();
        int idx = list.FindIndex(i => i.ImageId == id);
        int j = idx + (dir < 0 ? -1 : 1);
        if (idx >= 0 && j >= 0 && j < list.Count)
        {
            var tmp = list[idx]; list[idx] = list[j]; list[j] = tmp;
        }
        for (int k = 0; k < list.Count; k++) list[k].Position = k + 1;
        await _context.SaveChangesAsync();
        return BackToGallery(img.ProductId);
    }
}
