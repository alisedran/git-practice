using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Plant_Nursery.Data;
using Plant_Nursery.Models;
using Plant_Nursery.Services;

namespace Plant_Nursery.Controllers;

// إدارة المنتجات والخدمات متاحة للمدير والعامل المصرح لهما بالتسجيل.
[Authorize]
/// <summary>
/// يدير قائمة السلع والخدمات والإجراءات الإضافية الخاصة بها بحسب صلاحيات المستخدم.
/// </summary>
public sealed class ProductsController(PlantNurseryDbContext db) : Controller
{
    /// <summary>يعرض السلع والخدمات ويطبق البحث بالاسم والتصنيف على استعلام مقروء فقط.</summary>
    public async Task<IActionResult> Index(string? search, CancellationToken cancellationToken)
    {
        if (!PermissionNames.HasPermission(User, PermissionNames.Products))
        {
            return Forbid();
        }
        IQueryable<Product> query = db.Products.AsNoTracking().Include(x => x.Category);

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(x => x.Name.Contains(search) || x.Category!.Name.Contains(search));
        }

        ViewBag.Search = search;
        return View(await query
            .OrderBy(x => x.Category!.SortOrder)
            .ThenBy(x => x.Name)
            .ToListAsync(cancellationToken));
    }

    [HttpGet]
    /// <summary>يعرض نموذج إنشاء سلعة أو خدمة جديدة بعد التحقق من الصلاحية.</summary>
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        if (!PermissionNames.HasPermission(User, PermissionNames.Products))
        {
            return Forbid();
        }
        var categories = await GetCategoriesAsync(null, cancellationToken);
        ViewBag.CategoryOptions = new SelectList(categories, nameof(Category.Id), nameof(Category.Name), categories[0].Id);
        return View(new Product { CategoryId = categories[0].Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    /// <summary>يتحقق من بيانات المنتج ويمنع تكرار الاسم ويعامل أخطاء الحفظ بأمان.</summary>
    public async Task<IActionResult> Create([Bind("Name,CategoryId,Price")] Product product, CancellationToken cancellationToken)
    {
        if (!PermissionNames.HasPermission(User, PermissionNames.Products))
        {
            return Forbid();
        }
        EmptyAmountModelStateNormalizer.Normalize(ModelState);
        product.Name = product.Name.Trim();
        var category = await db.Categories.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == product.CategoryId, cancellationToken);
        if (category is null || !category.IsActive)
        {
            ModelState.AddModelError(nameof(product.CategoryId), "اختر تصنيفًا موجودًا");
        }
        else
        {
            product.LegacyCategory = category.Name;
        }
        if (await db.Products.AsNoTracking().AnyAsync(x => x.Name == product.Name))
        {
            ModelState.AddModelError(nameof(product.Name), "اسم المنتج موجود مسبقا");
        }
        if (product.Price < 0)
        {
            ModelState.AddModelError(nameof(product.Price), "يجب أن يكون سعر البيع صفرًا أو أكبر.");
            product.Price = 0;
        }
        if (!ModelState.IsValid)
        {
            await PrepareCategoryOptionsAsync(product.CategoryId, cancellationToken);
            return View(product);
        }

        try
        {
            db.Products.Add(product);
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(nameof(product.Name), "تعذر حفظ المنتج؛ تحقق من الاسم والتصنيف.");
            await PrepareCategoryOptionsAsync(product.CategoryId, cancellationToken);
            return View(product);
        }
        TempData["Success"] = "تمت إضافة المنتج أو الخدمة بنجاح";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    /// <summary>يجلب بيانات المنتج المطلوب للتعديل ويرفض الطلب إذا لم يوجد السجل.</summary>
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        if (!PermissionNames.HasPermission(User, PermissionNames.Products))
        {
            return Forbid();
        }
        var product = await db.Products.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id);
        if (product is null)
        {
            return NotFound();
        }
        await PrepareCategoryOptionsAsync(product.CategoryId, cancellationToken);
        return View(product);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    /// <summary>يحدث سجلًا موجودًا ويمنع تعارض الاسم مع منتج آخر ويعرض الأخطاء عربية.</summary>
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name,CategoryId,Price")] Product product, CancellationToken cancellationToken)
    {
        if (!PermissionNames.HasPermission(User, PermissionNames.Products))
        {
            return Forbid();
        }
        EmptyAmountModelStateNormalizer.Normalize(ModelState);
        if (id != product.Id)
        {
            return BadRequest();
        }

        var existingProduct = await db.Products.SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (existingProduct is null)
        {
            return NotFound();
        }

        product.Name = product.Name.Trim();
        var category = await db.Categories.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == product.CategoryId, cancellationToken);
        if (category is null || (!category.IsActive && category.Id != existingProduct.CategoryId))
        {
            ModelState.AddModelError(nameof(product.CategoryId), "اختر تصنيفًا موجودًا");
        }
        else
        {
            product.LegacyCategory = category.Name;
        }
        if (await db.Products.AsNoTracking().AnyAsync(x => x.Id != id && x.Name == product.Name))
        {
            ModelState.AddModelError(nameof(product.Name), "اسم المنتج موجود مسبقا");
        }
        if (product.Price < 0)
        {
            ModelState.AddModelError(nameof(product.Price), "يجب أن يكون سعر البيع صفرًا أو أكبر.");
            product.Price = 0;
        }
        if (!ModelState.IsValid)
        {
            await PrepareCategoryOptionsAsync(product.CategoryId, cancellationToken);
            return View(product);
        }

        existingProduct.Name = product.Name;
        existingProduct.CategoryId = product.CategoryId;
        existingProduct.LegacyCategory = product.LegacyCategory;
        existingProduct.Price = product.Price;
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(nameof(product.Name), "تعذر حفظ التعديل؛ تحقق من الاسم والتصنيف.");
            await PrepareCategoryOptionsAsync(product.CategoryId, cancellationToken);
            return View(product);
        }
        TempData["Success"] = "تم تعديل بيانات المنتج أو الخدمة بنجاح";
        return RedirectToAction(nameof(Index));
    }

    private async Task<List<Category>> GetCategoriesAsync(
        int? selectedCategoryId,
        CancellationToken cancellationToken)
    {
        var categories = await db.Categories.AsNoTracking()
            .Where(x => x.IsActive || x.Id == selectedCategoryId)
            .OrderBy(x => x.SortOrder)
            .ThenBy(x => x.Id)
            .ToListAsync(cancellationToken);
        if (categories.Count == 0)
        {
            throw new InvalidOperationException("لم يتم إعداد تصنيفات المنتجات في قاعدة البيانات.");
        }
        return categories;
    }

    private async Task PrepareCategoryOptionsAsync(int? selectedCategoryId, CancellationToken cancellationToken)
    {
        var categories = await GetCategoriesAsync(selectedCategoryId, cancellationToken);
        ViewBag.CategoryOptions = new SelectList(
            categories,
            nameof(Category.Id),
            nameof(Category.Name),
            selectedCategoryId ?? categories[0].Id);
    }

    [Authorize(Roles = "مدير")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var product = await db.Products.FindAsync(id);
        if (product is null)
        {
            return NotFound();
        }

        db.Products.Remove(product);
        await db.SaveChangesAsync();
        TempData["Success"] = "تم حذف المنتج أو الخدمة";
        return RedirectToAction(nameof(Index));
    }
}
