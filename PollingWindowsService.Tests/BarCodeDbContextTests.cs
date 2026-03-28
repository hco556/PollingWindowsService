using FluentAssertions;
using NUnit.Framework;
using PollingWindowsService.Data;
using PollingWindowsService.Tests.Fixtures;

namespace PollingWindowsService.Tests.Data
{
    [TestFixture]
    public class BarCodeDbContextTests : BaseTestFixture
    {
        [Test]
        public void DbContext_IsCreatedSuccessfully()
        {
            // Assert
            DbContext.Should().NotBeNull();
            DbContext.Commissions.Should().NotBeNull();
        }

        [Test]
        public async Task DbContext_CanAddCommission()
        {
            // Arrange
            var commission = new Commission
            {
                CommissionName = "TEST001",
                CreatedAt = DateTime.UtcNow
            };

            // Act
            DbContext.Commissions.Add(commission);
            var result = await DbContext.SaveChangesAsync();

            // Assert
            result.Should().Be(1);
            DbContext.Commissions.Should().HaveCount(1);
        }

        [Test]
        public async Task DbContext_CanQueryCommissions()
        {
            // Arrange
            TestDataSeeder.SeedCommissions(
                DbContext,
                TestDataSeeder.CreateTestCommission(1, "TEST001"),
                TestDataSeeder.CreateTestCommission(2, "TEST002"),
                TestDataSeeder.CreateTestCommission(3, "TEST003"));

            // Act
            var commissions = DbContext.Commissions.ToList();

            // Assert
            commissions.Should().HaveCount(3);
            commissions.Select(c => c.CommissionName).Should()
                .Contain(new[] { "TEST001", "TEST002", "TEST003" });
        }

        [Test]
        public async Task DbContext_QueryNullBarcodes_ReturnsOnlyRecordsWithoutBarcodes()
        {
            // Arrange
            TestDataSeeder.SeedCommissions(
                DbContext,
                TestDataSeeder.CreateTestCommission(1, "TEST001", null),
                TestDataSeeder.CreateTestCommission(2, "TEST002", new byte[] { 1, 2, 3 }),
                TestDataSeeder.CreateTestCommission(3, "TEST003", null),
                TestDataSeeder.CreateTestCommission(4, "TEST004", new byte[] { 4, 5, 6 }));

            // Act
            var result = DbContext.Commissions
                .Where(c => c.CommissionBarCode == null)
                .ToList();

            // Assert
            result.Should().HaveCount(2);
            result.Select(c => c.CommissionId).Should().Contain(new[] { 1, 3 });
        }

        [Test]
        public async Task DbContext_UpdateCommissionWithBarcode()
        {
            // Arrange
            TestDataSeeder.SeedCommissions(
                DbContext,
                TestDataSeeder.CreateTestCommission(1, "TEST001"));
            var imageBytes = new byte[] { 137, 80, 78, 71 };

            // Act
            var commission = DbContext.Commissions.First(c => c.CommissionId == 1);
            commission.CommissionBarCode = imageBytes;
            commission.UpdatedAt = DateTime.UtcNow;
            await DbContext.SaveChangesAsync();

            // Assert
            var updated = DbContext.Commissions.First(c => c.CommissionId == 1);
            updated.CommissionBarCode.Should().Equal(imageBytes);
            updated.UpdatedAt.Should().NotBeNull();
        }

        [Test]
        public async Task DbContext_BulkAddCommissions()
        {
            // Arrange
            var commissions = TestDataSeeder.CreateTestCommissions(100);

            // Act
            DbContext.Commissions.AddRange(commissions);
            await DbContext.SaveChangesAsync();

            // Assert
            DbContext.Commissions.Should().HaveCount(100);
        }

        [Test]
        public async Task DbContext_FilterByCommissionName()
        {
            // Arrange
            TestDataSeeder.SeedCommissions(
                DbContext,
                TestDataSeeder.CreateTestCommission(1, "ABC123"),
                TestDataSeeder.CreateTestCommission(2, "XYZ789"),
                TestDataSeeder.CreateTestCommission(3, "ABC123")); // Duplicate name

            // Act
            var result = DbContext.Commissions
                .Where(c => c.CommissionName == "ABC123")
                .ToList();

            // Assert
            result.Should().HaveCount(2);
            result.Should().AllSatisfy(c => c.CommissionName.Should().Be("ABC123"));
        }

        [Test]
        public async Task DbContext_OrderByCreatedAt()
        {
            // Arrange
            var now = DateTime.UtcNow;
            TestDataSeeder.SeedCommissions(
                DbContext,
                TestDataSeeder.CreateTestCommission(1, "TEST001", createdAt: now.AddHours(-2)),
                TestDataSeeder.CreateTestCommission(2, "TEST002", createdAt: now),
                TestDataSeeder.CreateTestCommission(3, "TEST003", createdAt: now.AddHours(-1)));

            // Act
            var result = DbContext.Commissions
                .OrderBy(c => c.CreatedAt)
                .ToList();

            // Assert
            result[0].CommissionId.Should().Be(1);
            result[1].CommissionId.Should().Be(3);
            result[2].CommissionId.Should().Be(2);
        }

        [Test]
        public async Task DbContext_DeleteCommission()
        {
            // Arrange
            TestDataSeeder.SeedCommissions(
                DbContext,
                TestDataSeeder.CreateTestCommission(1, "TEST001"));

            // Act
            var toDelete = DbContext.Commissions.First(c => c.CommissionId == 1);
            DbContext.Commissions.Remove(toDelete);
            await DbContext.SaveChangesAsync();

            // Assert
            DbContext.Commissions.Should().HaveCount(0);
        }

        [Test]
        public async Task DbContext_ConcurrentOperations_IsolatedByDatabase()
        {
            // Arrange
            TestDataSeeder.SeedCommissions(
                DbContext,
                TestDataSeeder.CreateTestCommission(1, "TEST001"));

            // Act - Simulate concurrent read and write
            var readTask = Task.Run(() =>
            {
                var commission = DbContext.Commissions.First(c => c.CommissionId == 1);
                return commission.CommissionName;
            });

            var writeTask = Task.Run(async () =>
            {
                var commission = DbContext.Commissions.First(c => c.CommissionId == 1);
                commission.CommissionBarCode = new byte[] { 1, 2, 3 };
                await DbContext.SaveChangesAsync();
            });

            await Task.WhenAll(readTask, writeTask);

            // Assert
            var result = DbContext.Commissions.First(c => c.CommissionId == 1);
            result.CommissionBarCode.Should().NotBeNull();
        }
    }
}
