using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using BookStore.Web.Gravity.Data;
using BookStore.Web.Gravity.Models;
using BookStore.Web.Services;

namespace BookStore.Web.Areas.Gravity.Controllers
{
    [Area("Gravity")]
    public class BooksController : Controller
    {
        private readonly GravityContext _context;

        public BooksController(GravityContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(int page = 1, string? search = null)
        {
            const int pageSize = 20;
            IQueryable<Book> q = _context.Books.AsNoTracking();
            if (!string.IsNullOrWhiteSpace(search))
            {
                var pattern = $"%{search.Trim()}%";
                q = q.Where(b => EF.Functions.Like(b.Title!, pattern) ||
                                 b.Authors.Any(a => EF.Functions.Like(a.AuthorName!, pattern)));
            }
            var total = await q.CountAsync();
            page = Math.Clamp(page, 1, Math.Max(1, (int)Math.Ceiling(total / (double)pageSize)));
            var items = await q.Include(b => b.Language).Include(b => b.Publisher).Include(b => b.Authors)
                .OrderBy(b => b.Title).ThenBy(b => b.BookId)
                .Skip((page - 1) * pageSize).Take(pageSize)
                .AsSplitQuery()
                .ToListAsync();
            ViewBag.Search = search;
            return View(new PagedResult<Book> { Items = items, Page = page, PageSize = pageSize, TotalCount = total });
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var book = await _context.Books
                .AsNoTrackingWithIdentityResolution()
                .Include(b => b.Language)
                .Include(b => b.Publisher)
                .Include(b => b.Authors).ThenInclude(a => a.Books)
                .AsSplitQuery()
                .FirstOrDefaultAsync(m => m.BookId == id);

            if (book == null)
            {
                return NotFound();
            }

            return View(book);
        }

        public IActionResult Create()
        {
            ViewData["LanguageId"] = new SelectList(
                _context.BookLanguages.OrderBy(l => l.LanguageName), "LanguageId", "LanguageName");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("Title,Isbn13,LanguageId,NumPages,PublicationDate,PublisherId")] Book book,
            int[] authorIds)
        {
            if (book.PublisherId is int pid && !await _context.Publishers.AnyAsync(p => p.PublisherId == pid))
                ModelState.AddModelError(nameof(Book.PublisherId), "Wybrany wydawca nie istnieje");

            var distinctIds = authorIds.Distinct().ToArray();
            var authors = distinctIds.Length == 0
                ? new List<Author>()
                : await _context.Authors.Where(a => distinctIds.Contains(a.AuthorId)).ToListAsync();

            if (authors.Count != distinctIds.Length)
                ModelState.AddModelError("AuthorIds", "Jeden lub więcej wybranych autorów nie istnieje.");

            if (ModelState.IsValid)
            {
                book.Authors = authors;
                _context.Add(book);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            ViewData["LanguageId"] = new SelectList(
                _context.BookLanguages.OrderBy(l => l.LanguageName), "LanguageId", "LanguageName", book.LanguageId);
            ViewBag.PublisherName = await _context.Publishers
                .Where(p => p.PublisherId == book.PublisherId)
                .Select(p => p.PublisherName)
                .FirstOrDefaultAsync();
            ViewBag.SelectedAuthors = authors;
            return View(book);
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var book = await _context.Books
                .Include(b => b.Authors)
                .FirstOrDefaultAsync(b => b.BookId == id);
            if (book == null)
            {
                return NotFound();
            }

            ViewData["LanguageId"] = new SelectList(
                _context.BookLanguages.OrderBy(l => l.LanguageName), "LanguageId", "LanguageName", book.LanguageId);
            ViewBag.PublisherName = await _context.Publishers
                .Where(p => p.PublisherId == book.PublisherId)
                .Select(p => p.PublisherName)
                .FirstOrDefaultAsync();
            return View(book);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("BookId,Title,Isbn13,LanguageId,NumPages,PublicationDate,PublisherId")] Book book,
            int[] authorIds)
        {
            if (id != book.BookId)
            {
                return NotFound();
            }

            if (book.PublisherId is int pid && !await _context.Publishers.AnyAsync(p => p.PublisherId == pid))
                ModelState.AddModelError(nameof(Book.PublisherId), "Wybrany wydawca nie istnieje");

            var distinctIds = authorIds.Distinct().ToArray();
            var authors = distinctIds.Length == 0
                ? new List<Author>()
                : await _context.Authors.Where(a => distinctIds.Contains(a.AuthorId)).ToListAsync();

            if (authors.Count != distinctIds.Length)
                ModelState.AddModelError("AuthorIds", "Jeden lub więcej wybranych autorów nie istnieje.");

            if (ModelState.IsValid)
            {
                var existing = await _context.Books
                    .Include(b => b.Authors)
                    .FirstOrDefaultAsync(b => b.BookId == id);
                if (existing is null)
                {
                    return NotFound();
                }

                existing.Title = book.Title;
                existing.Isbn13 = book.Isbn13;
                existing.LanguageId = book.LanguageId;
                existing.NumPages = book.NumPages;
                existing.PublicationDate = book.PublicationDate;
                existing.PublisherId = book.PublisherId;

                existing.Authors.Clear();
                foreach (var a in authors)
                {
                    existing.Authors.Add(a);
                }

                try
                {
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!BookExists(book.BookId))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }

            ViewData["LanguageId"] = new SelectList(
                _context.BookLanguages.OrderBy(l => l.LanguageName), "LanguageId", "LanguageName", book.LanguageId);
            ViewBag.PublisherName = await _context.Publishers
                .Where(p => p.PublisherId == book.PublisherId)
                .Select(p => p.PublisherName)
                .FirstOrDefaultAsync();
            ViewBag.SelectedAuthors = authors;
            return View(book);
        }

        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var book = await _context.Books
                .Include(b => b.Language)
                .Include(b => b.Publisher)
                .FirstOrDefaultAsync(m => m.BookId == id);
            if (book == null)
            {
                return NotFound();
            }

            return View(book);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var book = await _context.Books.Include(b => b.Authors).FirstOrDefaultAsync(b => b.BookId == id);
            if (book == null) return NotFound();
            book.Authors.Clear();
            _context.Books.Remove(book);
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                TempData["Error"] = $"Nie można usunąć książki „{book.Title}” – występuje w zamówieniach.";
                return RedirectToAction(nameof(Details), new { id });
            }
            return RedirectToAction(nameof(Index));
        }

        private bool BookExists(int id)
        {
            return _context.Books.Any(e => e.BookId == id);
        }
    }
}
