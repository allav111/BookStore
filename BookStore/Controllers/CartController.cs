
using BookStore.Data;
using BookStore.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace BookStore.Controllers
{
    public class CartController : Controller
    {
        private readonly BookStoreContext _context;

        private const string CartSessionKey = "BookStoreCart";

        public CartController(BookStoreContext context)
        {
            _context = context;
        }

        // Отримання кошика із сесії
        private Dictionary<int, int> GetCart()
        {
            var json = HttpContext.Session.GetString(CartSessionKey);

            if (string.IsNullOrEmpty(json))
                return new Dictionary<int, int>();

            try
            {
                return JsonSerializer.Deserialize<Dictionary<int, int>>(json)
                    ?? new Dictionary<int, int>();
            }
            catch (JsonException)
            {
                return new Dictionary<int, int>();
            }
        }

        // Збереження кошика
        private void SaveCart(Dictionary<int, int> cart)
        {
            if (cart.Count == 0)
            {
                HttpContext.Session.Remove(CartSessionKey);
                return;
            }

            HttpContext.Session.SetString(
                CartSessionKey,
                JsonSerializer.Serialize(cart)
            );
        }

        // Перегляд кошика
        public async Task<IActionResult> Index()
        {
            var cart = GetCart();

            var model = new CartViewModel();

            if (cart.Count == 0)
                return View(model);

            var ids = cart.Keys.ToList();

            var books = await _context.Books
                .Where(b => ids.Contains(b.Id))
                .ToListAsync();

            foreach (var id in ids)
            {
                var book = books.FirstOrDefault(b => b.Id == id);

                if (book == null)
                {
                    cart.Remove(id);
                    continue;
                }

                model.Items.Add(new CartItemViewModel
                {
                    Book = book,
                    Quantity = cart[id]
                });
            }

            SaveCart(cart);

            return View(model);
        }

        // Додавання книги
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(
            int bookId,
            int quantity = 1,
            string? returnUrl = null)
        {
            var book = await _context.Books.FindAsync(bookId);

            if (book == null)
                return NotFound();

            if (quantity < 1)
                quantity = 1;

            if (book.Stock <= 0)
            {
                TempData["Error"] = "Цієї книги немає в наявності.";
                return RedirectToAction("Index", "Books");
            }

            var cart = GetCart();

            int currentQuantity = cart.GetValueOrDefault(bookId, 0);

            if (currentQuantity + quantity > book.Stock)
            {
                TempData["Error"] =
                    $"Доступно лише {book.Stock} примірників цієї книги.";

                return RedirectToLocal(returnUrl);
            }

            cart[bookId] = currentQuantity + quantity;

            SaveCart(cart);

            TempData["Success"] =
                $"Книгу «{book.Title}» додано до кошика!";

            return RedirectToLocal(returnUrl);
        }

        // Зміна кількості
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Update(int bookId, int quantity)
        {
            var cart = GetCart();

            if (!cart.ContainsKey(bookId))
                return RedirectToAction(nameof(Index));

            if (quantity < 1)
            {
                TempData["Error"] = "Кількість повинна бути не меншою за 1.";
                return RedirectToAction(nameof(Index));
            }

            var book = await _context.Books.FindAsync(bookId);

            if (book == null || book.Stock <= 0)
            {
                cart.Remove(bookId);
                SaveCart(cart);

                TempData["Error"] = "Книга більше недоступна.";
                return RedirectToAction(nameof(Index));
            }

            if (quantity > book.Stock)
            {
                cart[bookId] = book.Stock;

                TempData["Error"] =
                    $"Доступно лише {book.Stock} примірників.";
            }
            else
            {
                cart[bookId] = quantity;

                TempData["Success"] = "Кількість оновлено.";
            }

            SaveCart(cart);

            return RedirectToAction(nameof(Index));
        }

        // Видалення книги з кошика
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Remove(int bookId)
        {
            var cart = GetCart();

            cart.Remove(bookId);

            SaveCart(cart);

            TempData["Success"] = "Книгу видалено з кошика.";

            return RedirectToAction(nameof(Index));
        }

        // Сторінка оформлення
        public IActionResult Checkout()
        {
            if (GetCart().Count == 0)
                return RedirectToAction(nameof(Index));

            return View(new CheckoutViewModel());
        }

        // Оформлення замовлення
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Checkout(CheckoutViewModel model)
        {
            var cart = GetCart();

            if (cart.Count == 0)
                return RedirectToAction(nameof(Index));

            if (!ModelState.IsValid)
                return View(model);

            var ids = cart.Keys.ToList();

            var books = await _context.Books
                .Where(b => ids.Contains(b.Id))
                .ToListAsync();

            // Перевірка наявності всіх книг
            foreach (var item in cart)
            {
                var book = books.FirstOrDefault(b => b.Id == item.Key);

                if (book == null)
                {
                    ModelState.AddModelError(
                        "",
                        "Одна з книг більше недоступна."
                    );

                    continue;
                }

                if (book.Stock < item.Value)
                {
                    ModelState.AddModelError(
                        "",
                        $"Для книги «{book.Title}» доступно лише {book.Stock} шт."
                    );
                }
            }

            if (!ModelState.IsValid)
                return View(model);

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                string email = model.Email.Trim();

                // Пошук наявного покупця
                var customer = await _context.Customers
                    .FirstOrDefaultAsync(c => c.Email == email);

                if (customer == null)
                {
                    customer = new Customer
                    {
                        FullName = model.FullName.Trim(),
                        Email = email,
                        Phone = model.Phone?.Trim()
                    };

                    _context.Customers.Add(customer);

                    await _context.SaveChangesAsync();
                }
                else
                {
                    customer.FullName = model.FullName.Trim();
                    customer.Phone = model.Phone?.Trim();
                }

                // Створення замовлення
                var order = new Order
                {
                    CustomerId = customer.Id,
                    OrderDate = DateTime.Now,
                    Status = "Нове",
                    OrderItems = new List<OrderItem>()
                };

                // Додавання книг до замовлення
                foreach (var item in cart)
                {
                    var book = books.First(b => b.Id == item.Key);

                    int quantity = item.Value;

                    order.OrderItems.Add(new OrderItem
                    {
                        BookId = book.Id,
                        Book = book,
                        Quantity = quantity,
                        UnitPrice = book.Price
                    });

                    // Зменшення залишку
                    book.Stock -= quantity;
                }

                _context.Orders.Add(order);

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                // Очищення кошика
                HttpContext.Session.Remove(CartSessionKey);

                TempData["Success"] =
                    "Ваше замовлення успішно оформлено!";

                return RedirectToAction(
                    "Details",
                    "Orders",
                    new { id = order.Id }
                );
            }
            catch
            {
                await transaction.RollbackAsync();

                ModelState.AddModelError(
                    "",
                    "Не вдалося оформити замовлення. Спробуйте ще раз."
                );

                return View(model);
            }
        }

        // Безпечне повернення на попередню сторінку
        private IActionResult RedirectToLocal(string? returnUrl)
        {
            if (!string.IsNullOrEmpty(returnUrl) &&
                Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction("Index", "Books");
        }
    }
}
