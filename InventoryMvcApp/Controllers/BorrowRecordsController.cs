using InventoryMvcApp.Data;
using InventoryMvcApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace InventoryMvcApp.Controllers;

public class BorrowRecordsController : Controller
{
    private readonly ApplicationDbContext _context;
    public BorrowRecordsController(ApplicationDbContext context) => _context = context;

    public async Task<IActionResult> Index() =>
        View(await _context.BorrowRecords
            .Include(r => r.Borrower).Include(r => r.Equipment)
            .OrderByDescending(r => r.BorrowDate).ThenByDescending(r => r.Id)
            .ToListAsync());

    public async Task<IActionResult> Details(int id)
    {
        var record = await GetRecord(id);
        return record == null ? NotFound() : View(record);
    }

    public async Task<IActionResult> Create()
    {
        await LoadLists();
        return View(new BorrowRecord { Quantity = 1 });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("BorrowerId,EquipmentId,Quantity")] BorrowRecord record)
    {
        // Navigation properties are not posted by the form, so ignore them in validation
        ModelState.Remove("Borrower");
        ModelState.Remove("Equipment");

        // Rule: never allow zero or negative quantities
        if (record.Quantity <= 0 &&
            ModelState.GetFieldValidationState("Quantity") != ModelValidationState.Invalid)
            ModelState.AddModelError("Quantity", "Please enter a valid borrowing quantity.");

        if (!await _context.Borrowers.AnyAsync(b => b.Id == record.BorrowerId))
            ModelState.AddModelError("BorrowerId", "Please select a borrower.");

        var equipment = await _context.Equipments.FirstOrDefaultAsync(e => e.Id == record.EquipmentId);
        if (equipment == null)
            ModelState.AddModelError("EquipmentId", "Please select an equipment item.");
        else if (record.Quantity > 0)
        {
            // Rule: block non-operational equipment, then insufficient stock
            if (!equipment.IsOperational)
                ModelState.AddModelError("", "This equipment is currently under repair and cannot be borrowed.");
            else if (equipment.AvailableStock < record.Quantity)
                ModelState.AddModelError("Quantity",
                    $"Insufficient stock. Only {equipment.AvailableStock} unit(s) are available.");
        }

        // Invalid request: return BEFORE touching the database, so stock never changes
        if (!ModelState.IsValid)
        {
            await LoadLists();
            return View(record);
        }

        // Valid request: save the record and deduct stock as one all-or-nothing unit
        await using var transaction = await _context.Database.BeginTransactionAsync();
        record.BorrowDate = DateTime.Now;
        record.IsReturned = false;
        equipment!.AvailableStock -= record.Quantity;
        _context.BorrowRecords.Add(record);
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        TempData["Success"] = $"Borrowed {record.Quantity} x {equipment.ItemName}. Remaining stock: {equipment.AvailableStock}.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Return(int id)
    {
        var record = await GetRecord(id);
        return record == null ? NotFound() : View(record);
    }

    [HttpPost, ActionName("Return"), ValidateAntiForgeryToken]
    public async Task<IActionResult> ReturnConfirmed(int id)
    {
        var record = await GetRecord(id);
        if (record == null) return NotFound();

        // Rule: a record can only be returned once, so stock is never restored twice
        if (record.IsReturned)
        {
            ModelState.AddModelError("", "This item has already been returned.");
            return View(record);
        }

        await using var transaction = await _context.Database.BeginTransactionAsync();
        record.IsReturned = true;
        var equipment = record.Equipment!;
        // Rule: stock can never go above TotalQuantity
        equipment.AvailableStock = Math.Min(equipment.TotalQuantity, equipment.AvailableStock + record.Quantity);
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        TempData["Success"] = $"Returned {record.Quantity} x {equipment.ItemName}. Available stock: {equipment.AvailableStock}.";
        return RedirectToAction(nameof(Index));
    }

    private Task<BorrowRecord?> GetRecord(int id) =>
        _context.BorrowRecords.Include(r => r.Borrower).Include(r => r.Equipment)
            .FirstOrDefaultAsync(r => r.Id == id);

    private async Task LoadLists()
    {
        var borrowers = await _context.Borrowers.OrderBy(b => b.FullName).ToListAsync();
        ViewBag.Borrowers = new SelectList(
            borrowers.Select(b => new { b.Id, Label = $"{b.FullName} ({b.IdNumber})" }), "Id", "Label");

        var equipments = await _context.Equipments.OrderBy(e => e.ItemName).ToListAsync();
        ViewBag.Equipments = new SelectList(
            equipments.Select(e => new
            {
                e.Id,
                Label = $"{e.AssetTag} - {e.ItemName} (Available: {e.AvailableStock}{(e.IsOperational ? "" : ", Under Repair")})"
            }), "Id", "Label");
    }
}