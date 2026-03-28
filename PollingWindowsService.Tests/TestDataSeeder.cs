using PollingWindowsService.Data;

namespace PollingWindowsService.Tests.Fixtures
{
    /// <summary>
    /// Helper class to seed the in-memory database with test data.
    /// </summary>
    public class TestDataSeeder
    {
        public static void SeedCommissions(BarCodeDbContext context, params Commission[] commissions)
        {
            context.Commissions.AddRange(commissions);
            context.SaveChanges();
        }

        public static Commission CreateTestCommission(
            int id = 1,
            string name = "TEST001",
            byte[]? barcode = null,
            DateTime? createdAt = null,
            DateTime? updatedAt = null)
        {
            return new Commission
            {
                CommissionId = id,
                CommissionName = name,
                CommissionBarCode = barcode,
                CreatedAt = createdAt ?? DateTime.UtcNow,
                UpdatedAt = updatedAt
            };
        }

        public static List<Commission> CreateTestCommissions(int count)
        {
            var commissions = new List<Commission>();
            for (int i = 1; i <= count; i++)
            {
                commissions.Add(new Commission
                {
                    CommissionId = i,
                    CommissionName = $"TEST{i:D3}",
                    CommissionBarCode = null,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = null
                });
            }
            return commissions;
        }
    }
}
