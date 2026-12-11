using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Plant_Nursery.Data;
using Plant_Nursery.Models;

namespace Plant_Nursery.Controllers;

[Authorize]
public sealed class DailyOperationsController(PlantNurseryDbContext db) : Controller
{
    private static readonly OperationType[] OperationTypes =
    [
        OperationType.Purchase,
        OperationType.Sale,
        OperationType.Expense,
        OperationType.Withdrawal,
        OperationType.Repayment
    ];

    [HttpGet]
    public async Task<IActionResult> Index(DateTime? date)
    {
        if (!CanManageDailyOperations())
        {
            return Forbid();
        }

        var selectedDate = date?.Date ?? DateTime.Today;
        var model = CreateViewModel(selectedDate);
        var sheet = await db.DailyOperationSheets.AsNoTracking()
            .SingleOrDefaultAsync(x => x.OperationDate == selectedDate);

        if (sheet is not null)
        {
            var operations = await db.Operations.AsNoTracking()
                .Where(x => x.DailyOperationSheetId == sheet.Id && !x.IsDeleted)
                .ToListAsync();
            if (operations.Any(x => x.IsConfidential)
                && !PermissionNames.HasPermission(User, PermissionNames.PrivateOperations))
            {
                return Forbid();
            }
            LoadRows(model, operations);
        }

        if (selectedDate > DateTime.Today)
        {
            ModelState.AddModelError(nameof(model.OperationDate), "لا يمكن تسجيل عمليات بتاريخ مستقبلي");
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(DailyOperationsViewModel model)
    {
        if (!CanManageDailyOperations())
        {
            return Forbid();
        }

        NormalizeRows(model);
        model.OperationDate = model.OperationDate.Date;
        if (model.OperationDate > DateTime.Today)
        {
            ModelState.AddModelError(nameof(model.OperationDate), "لا يمكن تسجيل عمليات بتاريخ مستقبلي");
        }

        var rowsWithAmounts = model.Rows.Where(HasAmounts).ToList();
        if (rowsWithAmounts.Count == 0)
        {
            ModelState.AddModelError(string.Empty, "أدخل مبلغًا واحدًا على الأقل");
        }

        foreach (var row in model.Rows)
        {
            if (row.Type == OperationType.Withdrawal && (row.TabbyAmount != 0 || row.TamaraAmount != 0))
            {
                ModelState.AddModelError(string.Empty, "تابي وتمارا غير متاحين للسحوبات");
            }
            if ((row.Type == OperationType.Withdrawal || row.Type == OperationType.Repayment)
                && row.CreditAmount != 0)
            {
                ModelState.AddModelError(string.Empty, "السحوبات والتسديدات لا تقبل مبلغًا آجلًا");
            }
        }

        if (!ModelState.IsValid)
        {
            return View("Index", model);
        }

        var userName = User.Identity?.Name ?? "غير معروف";
        var now = DateTime.UtcNow;
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var sheet = await db.DailyOperationSheets
            .SingleOrDefaultAsync(x => x.OperationDate == model.OperationDate);
        var isNewSheet = sheet is null;
        if (sheet is null)
        {
            sheet = new DailyOperationSheet
            {
                OperationDate = model.OperationDate,
                CreatedBy = userName,
                CreatedAt = now
            };
            db.DailyOperationSheets.Add(sheet);
        }
        else
        {
            sheet.UpdatedBy = userName;
            sheet.UpdatedAt = now;
        }

        List<Operation> existingOperations = isNewSheet
            ? []
            : await db.Operations
                .Where(x => x.DailyOperationSheetId == sheet.Id)
                .ToListAsync();

        if (existingOperations.Any(x => x.IsConfidential)
            && !PermissionNames.HasPermission(User, PermissionNames.PrivateOperations))
        {
            return Forbid();
        }

        foreach (var row in model.Rows)
        {
            var operation = existingOperations.FirstOrDefault(x => x.Type == row.Type);
            if (!HasAmounts(row))
            {
                if (operation is not null && !operation.IsDeleted)
                {
                    operation.IsDeleted = true;
                    operation.UpdatedBy = userName;
                    operation.UpdatedAt = now;
                }
                continue;
            }

            if (operation is null)
            {
                operation = new Operation
                {
                    Type = row.Type,
                    CreatedBy = userName,
                    CreatedAt = now,
                    DailyOperationSheet = sheet
                };
                db.Operations.Add(operation);
            }
            else
            {
                operation.UpdatedBy = userName;
                operation.UpdatedAt = now;
                operation.IsDeleted = false;
            }

            operation.OperationDate = model.OperationDate;
            operation.Category = row.Type == OperationType.Withdrawal
                ? "سحوبات المالك"
                : "غير محدد";
            operation.Description = NormalizeOptionalText(row.Description);
            operation.CashAmount = row.CashAmount;
            operation.BankAmount = row.BankAmount;
            operation.CreditAmount = row.Type is OperationType.Withdrawal or OperationType.Repayment
                ? 0
                : row.CreditAmount;
            operation.TabbyAmount = row.TabbyAmount;
            operation.TamaraAmount = row.TamaraAmount;
            operation.Party = null;
        }

        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        TempData["Success"] = "تم حفظ العمليات اليومية";
        return RedirectToAction(nameof(Index), new { date = model.OperationDate.ToString("yyyy-MM-dd") });
    }

    private bool CanManageDailyOperations()
    {
        return PermissionNames.HasPermission(User, PermissionNames.DailyOperations);
    }

    private static DailyOperationsViewModel CreateViewModel(DateTime date)
    {
        return new DailyOperationsViewModel
        {
            OperationDate = date,
            Rows = OperationTypes.Select(type => new DailyOperationRowViewModel
            {
                Type = type,
                Label = LabelFor(type)
            }).ToList()
        };
    }

    private void NormalizeRows(DailyOperationsViewModel model)
    {
        var submittedRows = model.Rows ?? [];
        if (submittedRows.Count != OperationTypes.Length)
        {
            ModelState.AddModelError(nameof(model.Rows), "يجب إدخال صفوف العمليات الخمسة");
        }

        var rows = CreateViewModel(model.OperationDate).Rows;
        for (var index = 0; index < Math.Min(submittedRows.Count, rows.Count); index++)
        {
            var submitted = submittedRows[index];
            rows[index].CashAmount = submitted.CashAmount;
            rows[index].BankAmount = submitted.BankAmount;
            rows[index].CreditAmount = submitted.CreditAmount;
            rows[index].TabbyAmount = submitted.TabbyAmount;
            rows[index].TamaraAmount = submitted.TamaraAmount;
            rows[index].Description = submitted.Description;
        }
        model.Rows = rows;
    }

    private static void LoadRows(DailyOperationsViewModel model, IEnumerable<Operation> operations)
    {
        foreach (var operation in operations)
        {
            var row = model.Rows.FirstOrDefault(x => x.Type == operation.Type);
            if (row is null)
            {
                continue;
            }

            row.CashAmount = operation.CashAmount;
            row.BankAmount = operation.BankAmount;
            row.CreditAmount = operation.CreditAmount;
            row.TabbyAmount = operation.TabbyAmount;
            row.TamaraAmount = operation.TamaraAmount;
            row.Description = operation.Description;
        }
    }

    private static bool HasAmounts(DailyOperationRowViewModel row)
    {
        return row.CashAmount > 0
            || row.BankAmount > 0
            || row.CreditAmount > 0
            || row.TabbyAmount > 0
            || row.TamaraAmount > 0;
    }

    private static string LabelFor(OperationType type) => type switch
    {
        OperationType.Sale => "مبيعات",
        OperationType.Purchase => "مشتريات",
        OperationType.Expense => "مصروفات",
        OperationType.Withdrawal => "سحوبات",
        OperationType.Repayment => "تسديدات",
        _ => "عملية"
    };

    private static string? NormalizeOptionalText(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
