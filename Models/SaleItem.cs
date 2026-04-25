namespace PharmacySystem.Models
{
    public class SaleItem
    {
        public int Id { get; set; }
        public Decimal Price { get; set; }
        public string Item { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public int MedicineId { get; set; }
        public Medicine? Medicine { get; set; }
        public int SaleInvoiceId { get; set; }
        public  SaleInvoice? SaleInvoice {  get; set; }
    }
}
