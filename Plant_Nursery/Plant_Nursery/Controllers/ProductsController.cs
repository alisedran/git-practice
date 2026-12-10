using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Plant_Nursery.Data;
using Plant_Nursery.Models;

namespace Plant_Nursery.Controllers;

// إدارة المنتجات والخدمات متاحة للمدير والعامل المصرح لهما بالتسجيل.
[Authorize]
public sealed class ProductsController(PlantNurseryDbContext db) : Controller
{
    // عرض جميع السلع والخدمات.
    public async Task<IActionResult> Index(string? search, CancellationToken cancellationToken)
    {
        if (!PermissionNames.HasPermission(User, PermissionNames.Products))
        {
            return Forbid();
        }
        var query = db.Products.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(x => x.Name.Contains(search) || x.Category.Contains(search));
        }

        ViewBag.Search = search;
        return View(await query.OrderBy(x => x.Category).ThenBy(x => x.Name).ToListAsync(cancellationToken));
    }

    [HttpGet]
    public IActionResult Create()
    {
        if (!PermissionNames.HasPermission(User, PermissionNames.Products))
        {
            return Forbid();
        }
        return View(new Product());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Name,Category,Price,IsService")] Product product)
    {
        if (!PermissionNames.HasPermission(User, PermissionNames.Products))
        {
            return Forbid();
        }
        product.Name = product.Name.Trim();
        product.Category = product.Category.Trim();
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
            return View(product);
        }
        TempData["Success"] = "تمت إضافة المنتج أو الخدمة بنجاح";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        if (!PermissionNames.HasPermission(User, PermissionNames.Products))
        {
            return Forbid();
        }
        var product = await db.Products.FindAsync(id);
        return product is null ? NotFound() : View(product);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Name,Category,Price,IsService")] Product product)
    {
        if (!PermissionNames.HasPermission(User, PermissionNames.Products))
        {
            return Forbid();
        }
        if (id != product.Id)
        {
            return BadRequest();
        }

        product.Name = product.Name.Trim();
        product.Category = product.Category.Trim();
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
            return View(product);
        }

        try
        {
            db.Products.Update(product);
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(nameof(product.Name), "تعذر حفظ التعديل؛ تحقق من الاسم والتصنيف.");
            return View(product);
        }
        TempData["Success"] = "تم تعديل بيانات المنتج أو الخدمة بنجاح";
        return RedirectToAction(nameof(Index));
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
