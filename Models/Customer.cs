namespace PharmacySystem.Models
{
    public class Customer
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public string PrescriptionImage { get; set; } = string.Empty;
        public string DrName {  get; set; } = string.Empty;
        public DateTime Date { get; set; }
        public ICollection<SaleInvoice>? SaleInvoices { get; set; } = new List<SaleInvoice>();
    }
}
