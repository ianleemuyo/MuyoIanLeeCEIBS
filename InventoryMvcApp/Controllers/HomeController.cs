using System.Diagnostics;
using InventoryMvcApp.Data;
using InventoryMvcApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InventoryMvcApp.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _context;
    public HomeController(ApplicationDbContext context) => _context = context;

    public async Task<IActionResult> Index()
    {
        // Every number comes from a database query, nothing is hardcoded
        ViewBag.TotalCategories = await _context.Categories.CountAsync();
        ViewBag.TotalEquipmentTypes = await _context.Equipments.CountAsync();
        ViewBag.TotalUnits = await _context.Equipments.SumAsync(e => e.TotalQuantity);
        ViewBag.AvailableStock = await _context.Equipments.SumAsync(e => e.AvailableStock);
        ViewBag.ActiveBorrows = await _context.BorrowRecords.CountAsync(r => !r.IsReturned);
        ViewBag.ReturnedBorrows = await _context.BorrowRecords.CountAsync(r => r.IsReturned);
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}