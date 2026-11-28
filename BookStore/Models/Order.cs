
using System.ComponentModel.DataAnnotations;

namespace BookStore.Models
{
    public class Order
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Оберіть покупця")]
        [Display(Name = "Покупець")]
        public int CustomerId { get; set; }

        [Display(Name = "Покупець")]
        public Customer Customer { get; set; } = null!;

        [Display(Name = "Дата замовлення")]
        public DateTime OrderDate { get; set; } = DateTime.Now;

        [Required(ErrorMessage = "Оберіть статус замовлення")]
        [StringLength(50)]
        [Display(Name = "Статус")]
        public string Status { get; set; } = "Нове";

        public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
    }
}
