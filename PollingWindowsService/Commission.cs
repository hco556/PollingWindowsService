namespace PollingWindowsService.Data
{
    public class Commission
    {
        public int CommissionId { get; set; }
        public string CommissionName { get; set; } = null!;
        public byte[]? CommissionBarCode { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }
}
