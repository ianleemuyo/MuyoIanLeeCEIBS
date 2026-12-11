using InventoryMvcApp.Data;
using InventoryMvcApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace InventoryMvcApp.Controllers;

public class EquipmentsController : Controller
{
    private const string Fields = "Id,AssetTag,ItemName,Brand,CategoryId,UnitCost,TotalQuantity,AvailableStock,DateAcquired,IsOperational";
    private readonly ApplicationDbContext _context;
    public EquipmentsController(ApplicationDbContext context) => _context = context;

    public async Task<IActionResult> Index() =>
        View(await _context.Equipments.Include(e => e.Category).ToListAsync());

    public async Task<IActionResult> Details(int id) => await Show(id);

    public async Task<IActionResult> Create()
    {
        await LoadCategories();
        return View(new Equipment { IsOperational = true });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind(Fields)] Equipment equipment)
    {
        await Check(equipment);
        if (!ModelState.IsValid)
        {
            await LoadCategories();
            return View(equipment);
        }
        _context.Add(equipment);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        await LoadCategories();
        return await Show(id);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind(Fields)] Equipment equipment)
    {
        if (id != equipment.Id) return NotFound();
        await Check(equipment);
        if (!ModelState.IsValid)
        {
            await LoadCategories();
            return View(equipment);
        }
        _context.Update(equipment);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id) => await Show(id);

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var equipment = await _context.Equipments.Include(e => e.Category)
            .FirstOrDefaultAsync(e => e.Id == id);
        if (equipment == null) return NotFound();

        if (await _context.BorrowRecords.AnyAsync(r => r.EquipmentId == id))
        {
            ModelState.AddModelError("", "This equipment has borrowing history and cannot be deleted.");
            return View(equipment);
        }
        _context.Equipments.Remove(equipment);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> Show(int id)
    {
        var equipment = await _context.Equipments.Include(e => e.Category)
            .FirstOrDefaultAsync(e => e.Id == id);
        return equipment == null ? NotFound() : View(equipment);
    }

    private async Task LoadCategories() =>
        ViewBag.Categories = new SelectList(
            await _context.Categories.OrderBy(c => c.Name).ToListAsync(), "Id", "Name");

private async Task Check(Equipment e)
{
    if (!await _context.Categories.AnyAsync(c => c.Id == e.CategoryId))
        ModelState.AddModelError("CategoryId", "Please select a category.");

    if (await _context.Equipments.AnyAsync(x => x.AssetTag == e.AssetTag && x.Id != e.Id))
        ModelState.AddModelError("AssetTag", "This Asset Tag is already in use.");

    if (e.AvailableStock > e.TotalQuantity)
        ModelState.AddModelError("AvailableStock",
            "Available Stock cannot be greater than Total Quantity.");

    var borrowed = await _context.BorrowRecords
        .Where(r => r.EquipmentId == e.Id && !r.IsReturned)
        .SumAsync(r => r.Quantity);
    if (borrowed > 0 && e.AvailableStock + borrowed > e.TotalQuantity)
        ModelState.AddModelError("AvailableStock",
            $"{borrowed} unit(s) are currently borrowed, so Available Stock is too high.");
}
}