using BookStore.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace BookStore.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Policy = "AdminOnly")]
public class DashboardController : Controller
{
    private readonly PublisherReportRepository _reportRepo;

    public DashboardController(PublisherReportRepository reportRepo)
    {
        _reportRepo = reportRepo;
    }

    public IActionResult Index()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MergePublishers(int fromId, int toId)
    {
        try
        {
            int moved = await _reportRepo.MergePublishersAsync(fromId, toId);
            TempData["Success"] = $"Scalono wydawców: przeniesiono {moved} książek (usunięto ID {fromId}, docelowe ID {toId}).";
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Index));
    }
}