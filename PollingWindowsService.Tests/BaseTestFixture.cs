using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using PollingWindowsService.Data;

namespace PollingWindowsService.Tests.Fixtures
{
    /// <summary>
    /// Base test fixture providing in-memory database for test isolation.
    /// Each test gets its own isolated in-memory database instance.
    /// </summary>
    public abstract class BaseTestFixture
    {
        protected BarCodeDbContext DbContext { get; set; } = null!;

        [SetUp]
        public virtual void SetUp()
        {
            var options = new DbContextOptionsBuilder<BarCodeDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            DbContext = new BarCodeDbContext(options);
            DbContext.Database.EnsureCreated();
        }

        [TearDown]
        public virtual void TearDown()
        {
            DbContext?.Database.EnsureDeleted();
            DbContext?.Dispose();
        }
    }
}
