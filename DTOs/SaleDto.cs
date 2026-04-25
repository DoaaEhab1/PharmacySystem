namespace PharmacySystem.DTOs
{
        public class SaleItemRequestDto
        {
            public int MedicineId { get; set; }
            public string MedicineName { get; set; } = string.Empty;
            public int Quantity { get; set; }
            

        }

        public class SaleRequestDto
        {
            public int PharmacistId { get; set; }
            public string PharmacistName { get; set; } = string.Empty;
            public int? CustomerId { get; set; }
            public List<SaleItemRequestDto> Items { get; set; } = new();
        }
    }

