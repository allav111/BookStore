
using BookStore.Data;
using BookStore.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookStore.Controllers
{
    public class CustomersController : Controller
    {
        private readonly BookStoreContext _context;

        public CustomersController(BookStoreContext context)
        {
            _context = context;
        }

        // Список покупців
        public async Task<IActionResult> Index()
        {
            var customers = await _context.Customers
                .Include(c => c.Orders)
                .OrderBy(c => c.FullName)
                .ToListAsync();

            return View(customers);
        }

        // Інформація про покупця
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var customer = await _context.Customers
                .Include(c => c.Orders)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (customer == null)
                return NotFound();

            return View(customer);
        }

        // Сторінка додавання
        public IActionResult Create()
        {
            return View();
        }

        // Збереження покупця
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Customer customer)
        {
            if (ModelState.IsValid)
            {
                _context.Customers.Add(customer);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Покупця успішно додано!";
                return RedirectToAction(nameof(Index));
            }

            return View(customer);
        }

        // Сторінка редагування
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var customer = await _context.Customers.FindAsync(id);

            if (customer == null)
                return NotFound();

            return View(customer);
        }

        // Збереження змін
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Customer customer)
        {
            if (id != customer.Id)
                return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Entry(customer).Property(c => c.FullName).IsModified = true;
                    _context.Entry(customer).Property(c => c.Email).IsModified = true;
                    _context.Entry(customer).Property(c => c.Phone).IsModified = true;

                    await _context.SaveChangesAsync();

                    TempData["Success"] = "Дані покупця успішно оновлено!";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.Customers.Any(c => c.Id == customer.Id))
                        return NotFound();

                    throw;
                }

                return RedirectToAction(nameof(Index));
            }

            return View(customer);
        }

        // Сторінка видалення
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var customer = await _context.Customers
                .Include(c => c.Orders)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (customer == null)
                return NotFound();

            return View(customer);
        }

        // Підтвердження видалення
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var customer = await _context.Customers
                .Include(c => c.Orders)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (customer == null)
                return NotFound();

            if (customer.Orders.Any())
            {
                TempData["Error"] =
                    "Неможливо видалити покупця, оскільки він має замовлення.";

                return RedirectToAction(nameof(Index));
            }

            _context.Customers.Remove(customer);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Покупця успішно видалено!";

            return RedirectToAction(nameof(Index));
        }
    }
}
