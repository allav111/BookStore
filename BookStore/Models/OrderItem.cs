
using System.ComponentModel.DataAnnotations;

namespace BookStore.Models
{
    public class OrderItem
    {
        public int Id { get; set; }

        [Display(Name = "Замовлення")]
        public int OrderId { get; set; }

        public Order Order { get; set; } = null!;

        [Display(Name = "Книга")]
        public int BookId { get; set; }

        public Book Book { get; set; } = null!;

        [Range(1, 10000, ErrorMessage = "Кількість повинна бути не меншою за 1")]
        [Display(Name = "Кількість")]
        public int Quantity { get; set; }

        [Range(0.01, 1000000, ErrorMessage = "Ціна повинна бути більшою за 0")]
        [Display(Name = "Ціна за одиницю")]
        public decimal UnitPrice { get; set; }
    }
}
