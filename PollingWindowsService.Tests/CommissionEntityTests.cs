using FluentAssertions;
using NUnit.Framework;
using PollingWindowsService.Data;
using PollingWindowsService.Tests.Fixtures;

namespace PollingWindowsService.Tests.Data
{
    [TestFixture]
    public class CommissionEntityTests : BaseTestFixture
    {
        [Test]
        public void Commission_CanCreateNewInstance()
        {
            // Arrange & Act
            var commission = new Commission
            {
                CommissionId = 1,
                CommissionName = "TEST001",
                CommissionBarCode = null,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = null
            };

            // Assert
            commission.Should().NotBeNull();
            commission.CommissionId.Should().Be(1);
            commission.CommissionName.Should().Be("TEST001");
            commission.CommissionBarCode.Should().BeNull();
        }

        [Test]
        public void Commission_WithBarcodeImage_StoresBinaryData()
        {
            // Arrange
            var imageBytes = new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }; // PNG header

            // Act
            var commission = new Commission
            {
                CommissionId = 1,
                CommissionName = "TEST001",
                CommissionBarCode = imageBytes,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            // Assert
            commission.CommissionBarCode.Should().Equal(imageBytes);
            commission.CommissionBarCode.Length.Should().Be(8);
        }

        [Test]
        public async Task Commission_CanBeAddedToDatabase()
        {
            // Arrange
            var commission = TestDataSeeder.CreateTestCommission(id: 1, name: "TEST001");

            // Act
            DbContext.Commissions.Add(commission);
            await DbContext.SaveChangesAsync();

            // Assert
            DbContext.Commissions.Should().HaveCount(1);
            var savedCommission = await DbContext.Commissions.FindAsync(1);
            savedCommission.Should().NotBeNull();
            savedCommission!.CommissionName.Should().Be("TEST001");
        }

        [Test]
        public async Task Commission_CanBeRetrievedFromDatabase()
        {
            // Arrange
            var commission = TestDataSeeder.CreateTestCommission(id: 1, name: "TEST001");
            TestDataSeeder.SeedCommissions(DbContext, commission);

            // Act
            var retrievedCommission = await DbContext.Commissions.FindAsync(1);

            // Assert
            retrievedCommission.Should().NotBeNull();
            retrievedCommission!.CommissionName.Should().Be("TEST001");
            retrievedCommission.CommissionBarCode.Should().BeNull();
        }

        [Test]
        public async Task Commission_CanBeUpdated()
        {
            // Arrange
            var commission = TestDataSeeder.CreateTestCommission(id: 1, name: "TEST001");
            TestDataSeeder.SeedCommissions(DbContext, commission);
            var imageBytes = new byte[] { 137, 80, 78, 71 };

            // Act
            var toUpdate = await DbContext.Commissions.FindAsync(1);
            toUpdate!.CommissionBarCode = imageBytes;
            toUpdate.UpdatedAt = DateTime.UtcNow;
            await DbContext.SaveChangesAsync();

            // Assert
            var updated = await DbContext.Commissions.FindAsync(1);
            updated!.CommissionBarCode.Should().Equal(imageBytes);
            updated.UpdatedAt.Should().NotBeNull();
        }

        [Test]
        public async Task Commission_QueryWithoutBarcode_ReturnsOnlyNullBarcodes()
        {
            // Arrange
            var commission1 = TestDataSeeder.CreateTestCommission(id: 1, name: "TEST001", barcode: null);
            var commission2 = TestDataSeeder.CreateTestCommission(id: 2, name: "TEST002", barcode: new byte[] { 1, 2, 3 });
            var commission3 = TestDataSeeder.CreateTestCommission(id: 3, name: "TEST003", barcode: null);
            TestDataSeeder.SeedCommissions(DbContext, commission1, commission2, commission3);

            // Act
            var result = DbContext.Commissions
                .Where(c => c.CommissionBarCode == null)
                .ToList();

            // Assert
            result.Should().HaveCount(2);
            result.Should().AllSatisfy(c => c.CommissionBarCode.Should().BeNull());
            result.Select(c => c.CommissionId).Should().Contain(new[] { 1, 3 });
        }

        [Test]
        public async Task Commission_MultipleRecords_CanBeAdded()
        {
            // Arrange
            var commissions = TestDataSeeder.CreateTestCommissions(5);

            // Act
            TestDataSeeder.SeedCommissions(DbContext, commissions.ToArray());

            // Assert
            DbContext.Commissions.Should().HaveCount(5);
            DbContext.Commissions.Select(c => c.CommissionName).Should()
                .Contain(new[] { "TEST001", "TEST002", "TEST003", "TEST004", "TEST005" });
        }

        [Test]
        public async Task Commission_CanBeDeleted()
        {
            // Arrange
            var commission = TestDataSeeder.CreateTestCommission(id: 1, name: "TEST001");
            TestDataSeeder.SeedCommissions(DbContext, commission);

            // Act
            var toDelete = await DbContext.Commissions.FindAsync(1);
            DbContext.Commissions.Remove(toDelete!);
            await DbContext.SaveChangesAsync();

            // Assert
            DbContext.Commissions.Should().HaveCount(0);
            var deleted = await DbContext.Commissions.FindAsync(1);
            deleted.Should().BeNull();
        }

        [Test]
        public async Task Commission_TimestampsArePreserved()
        {
            // Arrange
            var createdAt = new DateTime(2024, 1, 15, 10, 30, 0, DateTimeKind.Utc);
            var updatedAt = new DateTime(2024, 1, 16, 14, 45, 0, DateTimeKind.Utc);
            var commission = TestDataSeeder.CreateTestCommission(
                id: 1,
                name: "TEST001",
                createdAt: createdAt,
                updatedAt: updatedAt);
            TestDataSeeder.SeedCommissions(DbContext, commission);

            // Act
            var retrieved = await DbContext.Commissions.FindAsync(1);

            // Assert
            retrieved!.CreatedAt.Should().Be(createdAt);
            retrieved.UpdatedAt.Should().Be(updatedAt);
        }
    }
}
