
using BookStore.Data;
using BookStore.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookStore.Controllers
{
    public class DashboardController : Controller
    {
        private readonly BookStoreContext _context;

        public DashboardController(BookStoreContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var paidStatuses = new[]
            {
                "Оплачене",
                "Відправлене",
                "Виконане"
            };

            var paidItems = _context.OrderItems
                .Where(i => paidStatuses.Contains(i.Order.Status));

            var validItems = _context.OrderItems
                .Where(i => i.Order.Status != "Скасоване");

            var model = new DashboardViewModel
            {
                // Основна статистика
                TotalRevenue = await paidItems
                    .SumAsync(i => (decimal?)(i.UnitPrice * i.Quantity)) ?? 0,

                TotalOrders = await _context.Orders.CountAsync(),

                TotalSoldCopies = await validItems
                    .SumAsync(i => (int?)i.Quantity) ?? 0,

                TotalCustomers = await _context.Customers.CountAsync(),

                TotalBooksInStock = await _context.Books
                    .SumAsync(b => (int?)b.Stock) ?? 0,

                LowStockCount = await _context.Books
                    .CountAsync(b => b.Stock <= 5)
            };

            // Найпопулярніші книги
            model.TopBooks = await paidItems
                .GroupBy(i => new
                {
                    i.BookId,
                    i.Book.Title
                })
                .Select(g => new TopBookViewModel
                {
                    Title = g.Key.Title,
                    Quantity = g.Sum(i => i.Quantity),
                    Revenue = g.Sum(i => i.UnitPrice * i.Quantity)
                })
                .OrderByDescending(b => b.Quantity)
                .Take(5)
                .ToListAsync();

            // Найактивніші покупці
            model.TopCustomers = await paidItems
                .GroupBy(i => new
                {
                    i.Order.CustomerId,
                    i.Order.Customer.FullName
                })
                .Select(g => new TopCustomerViewModel
                {
                    FullName = g.Key.FullName,
                    BooksCount = g.Sum(i => i.Quantity),
                    OrdersCount = g.Select(i => i.OrderId)
                        .Distinct()
                        .Count(),
                    Revenue = g.Sum(i => i.UnitPrice * i.Quantity)
                })
                .OrderByDescending(c => c.Revenue)
                .Take(5)
                .ToListAsync();

            // Продажі за категоріями
            model.CategorySales = await paidItems
                .GroupBy(i => i.Book.Category.Name)
                .Select(g => new CategorySalesViewModel
                {
                    CategoryName = g.Key,
                    Quantity = g.Sum(i => i.Quantity),
                    Revenue = g.Sum(i => i.UnitPrice * i.Quantity)
                })
                .OrderByDescending(c => c.Revenue)
                .ToListAsync();

            // Книги з малими залишками
            model.LowStockBooks = await _context.Books
                .Where(b => b.Stock <= 5)
                .OrderBy(b => b.Stock)
                .Select(b => new LowStockBookViewModel
                {
                    Title = b.Title,
                    AuthorName = b.Author.FullName,
                    CategoryName = b.Category.Name,
                    Stock = b.Stock,
                    Price = b.Price
                })
                .ToListAsync();

            return View(model);
        }
    }
}
