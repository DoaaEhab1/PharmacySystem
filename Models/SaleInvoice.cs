namespace PharmacySystem.Models
{
    public class SaleInvoice
    {
        public int Id { get; set; }
        public DateTime Date {  get; set; }
        public int TotalAmount {  get; set; }
        public Decimal TotalPrice {  get; set; }
        public int PharmacistId {  get; set; }
        public Pharmacist? Pharmacist { get; set; }
        public int? CustomerId {  get; set; }
        public Customer? Customer { get; set; }
        public ICollection<SaleItem>? SaleItems { get; set; } = new List<SaleItem>();
    }
}
