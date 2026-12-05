using BookStore.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace BookStore.Web.Areas.Gravity.Controllers;

[Area("Gravity")]
public class ReportsController : Controller
{
    private readonly PublisherReportRepository _repo;

    public ReportsController(PublisherReportRepository repo)
    {
        _repo = repo;
    }

    public async Task<IActionResult> Index(string? search = null, int top = 20)
    {
        top = Math.Clamp(top, 1, 500);
        var stats = await _repo.GetStatsAsync(search, top);
        ViewBag.Search = search;
        ViewBag.Top = top;
        return View(stats);
    }
}