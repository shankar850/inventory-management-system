using System.ComponentModel.DataAnnotations;

namespace InventoryManagementSystem.DTO
{
    public class StockAdjustmentDto
    {
        [Range(-1000000, 1000000)]
        public int QuantityChange { get; set; }

        [Required, StringLength(200)]
        public string Reason { get; set; } = string.Empty;
    }
}
