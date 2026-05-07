namespace PharmacySystem.DTOs
{
        public class SaleItemRequestDto
        {
            public int MedicineId { get; set; }
            public string MedicineName { get; set; } = string.Empty;
            public int Quantity { get; set; }
            public string Unit { get; set; }= string.Empty;


    }

        public class SaleRequestDto
        {
            public int PharmacistId { get; set; }
            public string PharmacistName { get; set; } = string.Empty;
            public int? CustomerId { get; set; }
            public List<SaleItemRequestDto> Items { get; set; } = new();
        }
    public class ReturnRequestDto
    {
        public string MedicineName { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public string Unit { get; set; } = "Box";
        public int? InvoiceId { get; set; }
        public DateTime ReturnDate { get; set; } = DateTime.Today;
    }
}

