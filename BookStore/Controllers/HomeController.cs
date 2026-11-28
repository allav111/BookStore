
using BookStore.Data;
using BookStore.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookStore.Controllers
{
    public class HomeController : Controller
    {
        private readonly BookStoreContext _context;

        public HomeController(BookStoreContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            // Останні 6 книг каталогу
            var books = await _context.Books
                .Include(b => b.Author)
                .Include(b => b.Category)
                .OrderByDescending(b => b.Id)
                .Take(6)
                .ToListAsync();

            // Загальна статистика
            ViewBag.BookCount = await _context.Books.CountAsync();

            ViewBag.AuthorCount = await _context.Authors.CountAsync();

            ViewBag.CategoryCount = await _context.Categories.CountAsync();

            ViewBag.StockCount = await _context.Books
                .SumAsync(b => (int?)b.Stock) ?? 0;

            ViewBag.OrderCount = await _context.Orders.CountAsync();

            // Пошук найпопулярнішої книги
            // Враховуємо оплачені, відправлені та виконані замовлення

            var popularBookData = await _context.OrderItems
                .Where(i =>
                    i.Order.Status == "Оплачене" ||
                    i.Order.Status == "Відправлене" ||
                    i.Order.Status == "Виконане")
                .GroupBy(i => i.BookId)
                .Select(g => new
                {
                    BookId = g.Key,
                    SoldCount = g.Sum(i => i.Quantity)
                })
                .OrderByDescending(g => g.SoldCount)
                .FirstOrDefaultAsync();

            if (popularBookData != null)
            {
                var popularBook = await _context.Books
                    .Include(b => b.Author)
                    .Include(b => b.Category)
                    .FirstOrDefaultAsync(b =>
                        b.Id == popularBookData.BookId);

                ViewBag.PopularBook = popularBook;
                ViewBag.PopularBookSold = popularBookData.SoldCount;
            }
            else
            {
                ViewBag.PopularBook = null;
                ViewBag.PopularBookSold = 0;
            }

            return View(books);
        }
    }
}
