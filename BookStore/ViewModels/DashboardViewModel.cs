
namespace BookStore.ViewModels
{
    public class DashboardViewModel
    {
        public decimal TotalRevenue { get; set; }
        public int TotalOrders { get; set; }
        public int TotalSoldCopies { get; set; }
        public int TotalCustomers { get; set; }
        public int TotalBooksInStock { get; set; }
        public int LowStockCount { get; set; }

        public List<TopBookViewModel> TopBooks { get; set; } = new();
        public List<TopCustomerViewModel> TopCustomers { get; set; } = new();
        public List<CategorySalesViewModel> CategorySales { get; set; } = new();
        public List<LowStockBookViewModel> LowStockBooks { get; set; } = new();
    }

    public class TopBookViewModel
    {
        public string Title { get; set; } = "";
        public int Quantity { get; set; }
        public decimal Revenue { get; set; }
    }

    public class TopCustomerViewModel
    {
        public string FullName { get; set; } = "";
        public int BooksCount { get; set; }
        public int OrdersCount { get; set; }
        public decimal Revenue { get; set; }
    }

    public class CategorySalesViewModel
    {
        public string CategoryName { get; set; } = "";
        public int Quantity { get; set; }
        public decimal Revenue { get; set; }
    }

    public class LowStockBookViewModel
    {
        public string Title { get; set; } = "";
        public string AuthorName { get; set; } = "";
        public string CategoryName { get; set; } = "";
        public int Stock { get; set; }
        public decimal Price { get; set; }
    }
}
