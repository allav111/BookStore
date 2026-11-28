
namespace BookStore.Models
{
    public class CartItemViewModel
    {
        public Book Book { get; set; } = null!;

        public int Quantity { get; set; }

        public decimal Subtotal => Book.Price * Quantity;
    }

    public class CartViewModel
    {
        public List<CartItemViewModel> Items { get; set; } = new();

        public decimal Total => Items.Sum(i => i.Subtotal);

        public int Count => Items.Sum(i => i.Quantity);
    }
}
