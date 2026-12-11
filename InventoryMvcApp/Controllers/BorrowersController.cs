using InventoryMvcApp.Data;
using InventoryMvcApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InventoryMvcApp.Controllers;

public class BorrowersController : Controller
{
    private const string Fields = "Id,FullName,IdNumber";
    private readonly ApplicationDbContext _context;
    public BorrowersController(ApplicationDbContext context) => _context = context;

    public async Task<IActionResult> Index() =>
        View(await _context.Borrowers.Include(b => b.BorrowRecords)
            .OrderBy(b => b.FullName).ToListAsync());

    public async Task<IActionResult> Details(int id) => await Show(id);

    public IActionResult Create() => View(new Borrower());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind(Fields)] Borrower borrower)
    {
        if (!ModelState.IsValid) return View(borrower);
        _context.Add(borrower);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id) => await Show(id);

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind(Fields)] Borrower borrower)
    {
        if (id != borrower.Id) return NotFound();
        if (!ModelState.IsValid) return View(borrower);
        _context.Update(borrower);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id) => await Show(id);

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var borrower = await _context.Borrowers.Include(b => b.BorrowRecords)
            .FirstOrDefaultAsync(b => b.Id == id);
        if (borrower == null) return NotFound();

        if (borrower.BorrowRecords.Any())
        {
            ModelState.AddModelError("", "This borrower has borrowing records and cannot be deleted.");
            return View(borrower);
        }
        _context.Borrowers.Remove(borrower);
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> Show(int id)
    {
        var borrower = await _context.Borrowers
            .Include(b => b.BorrowRecords).ThenInclude(r => r.Equipment)
            .FirstOrDefaultAsync(b => b.Id == id);
        return borrower == null ? NotFound() : View(borrower);
    }
}