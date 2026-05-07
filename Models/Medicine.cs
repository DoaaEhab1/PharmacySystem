namespace PharmacySystem.Models
{
    public class Medicine
    { 
        public int Id { get; set; } 
        public string Name { get; set; } = string.Empty; 
        public string Category { get; set; } = string.Empty; 
        public Decimal Price { get; set; } 
        public DateTime ExpiryDate { get; set; } 
        public int Quantity { get; set; } 
        public bool IsControlled { get; set; }
        public int NumberOfStrips {  get; set; }
        public int RemainingStrips { get; set; } = 0;
        public ICollection<SaleItem> ?SaleItem { get; set; } = new List<SaleItem>();
    }
}
