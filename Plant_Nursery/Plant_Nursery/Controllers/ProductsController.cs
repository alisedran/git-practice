using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Plant_Nursery.Data;
using Plant_Nursery.Models;

namespace Plant_Nursery.Controllers;

// إدارة المنتجات والخدمات متاحة للمدير والعامل المصرح لهما بالتسجيل.
[Authorize(Roles = "مدير,عامل,عامل سري")]
public sealed class ProductsController(PlantNurseryDbContext db) : Controller
{
    // عرض جميع السلع والخدمات.
    public async Task<IActionResult> Index(string? search)
    {
        var query = db.Products.AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(x => x.Name.Contains(search) || x.Category.Contains(search));
        }

        ViewBag.Search = search;
        return View(await query.OrderBy(x => x.Category).ThenBy(x => x.Name).ToListAsync());
    }

    [HttpGet]
    public IActionResult Create() => View(new Product());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Product product)
    {
        if (product.Price < 0)
        {
            ModelState.AddModelError(nameof(product.Price), "يجب أن يكون سعر البيع صفرًا أو أكبر.");
            product.Price = 0;
        }
        if (!ModelState.IsValid)
        {
            return View(product);
        }

        db.Products.Add(product);
        await db.SaveChangesAsync();
        TempData["Success"] = "تمت إضافة المنتج أو الخدمة بنجاح";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var product = await db.Products.FindAsync(id);
        return product is null ? NotFound() : View(product);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Product product)
    {
        if (id != product.Id)
        {
            return BadRequest();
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

        db.Products.Update(product);
        await db.SaveChangesAsync();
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
