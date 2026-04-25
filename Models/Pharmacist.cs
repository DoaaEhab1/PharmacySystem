namespace PharmacySystem.Models
{
    public class Pharmacist
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string PhoneNumber {  get; set; } = string.Empty;
        public ICollection<SaleInvoice>? SaleInvoices { get; set; } = new List<SaleInvoice>();
    }
}
