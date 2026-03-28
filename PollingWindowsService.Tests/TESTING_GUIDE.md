# Unit Testing Guide

## Overview

The `PollingWindowsService.Tests` project provides comprehensive unit and integration tests using:
- **NUnit** - Testing framework
- **Moq** - Mocking framework
- **FluentAssertions** - Assertion library
- **Entity Framework Core In-Memory Database** - For isolated database testing

## Project Structure

```
PollingWindowsService.Tests/
├── PollingWindowsService.Tests.csproj     # Test project file
├── Fixtures/
│   ├── BaseTestFixture.cs                 # Base class for all test fixtures
│   └── TestDataSeeder.cs                  # Utility to seed test data
├── Services/
│   └── BarcodeServiceTests.cs             # BarcodeService unit tests
├── Data/
│   ├── CommissionEntityTests.cs           # Commission entity tests
│   └── BarCodeDbContextTests.cs           # DbContext integration tests
├── WorkerTests.cs                         # Worker unit tests
└── WorkerIntegrationTests.cs              # Worker integration tests
```

## In-Memory Database Testing

### How It Works

The `BaseTestFixture` class provides an in-memory SQL Server database for each test:

```csharp
[SetUp]
public virtual void SetUp()
{
    var options = new DbContextOptionsBuilder<BarCodeDbContext>()
        .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
        .Options;

    DbContext = new BarCodeDbContext(options);
    DbContext.Database.EnsureCreated();
}
```

**Key Benefits:**
- Each test gets a unique, isolated database instance
- No external database required
- Tests run fast and in-process
- Perfect for unit and integration testing
- Database is automatically cleaned up after each test

## Running Tests

### Run All Tests
```bash
dotnet test
```

### Run Tests with Verbose Output
```bash
dotnet test --verbosity=detailed
```

### Run Specific Test Class
```bash
dotnet test --filter "FullyQualifiedName~BarcodeServiceTests"
```

### Run Specific Test Method
```bash
dotnet test --filter "FullyQualifiedName~BarcodeServiceTests.GetBarcodeAsync_WithValidCommissionName_ReturnsImageBytes"
```

### Run Tests with Code Coverage
```bash
dotnet test /p:CollectCoverage=true /p:CoverageFormat=opencover
```

## Test Organization

### 1. BarcodeServiceTests
Tests the `BarcodeService` class that calls the barcode API.

**Test Scenarios:**
- ✅ Valid commission name returns image bytes
- ✅ Null commission name returns null
- ✅ Empty commission name returns null
- ✅ Whitespace commission name returns null
- ✅ API 404 error returns null
- ✅ API 500 error returns null
- ✅ HTTP exception returns null
- ✅ Special characters are URL encoded correctly
- ✅ Large image data is handled correctly
- ✅ Correct API URL is called

```csharp
[Test]
public async Task GetBarcodeAsync_WithValidCommissionName_ReturnsImageBytes()
{
    // Arrange - Setup test data
    var commissionName = "ABC123";
    var expectedImageBytes = new byte[] { 137, 80, 78, 71 }; // PNG header

    _mockHttpClient
        .Setup(x => x.GetAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
        .ReturnsAsync(new HttpResponseMessage(System.Net.HttpStatusCode.OK)
        {
            Content = new ByteArrayContent(expectedImageBytes)
        });

    // Act - Execute the method
    var result = await _barcodeService.GetBarcodeAsync(commissionName);

    // Assert - Verify the result
    result.Should().NotBeNull();
    result.Should().Equal(expectedImageBytes);
}
```

### 2. CommissionEntityTests
Tests the `Commission` entity and basic database operations.

**Test Scenarios:**
- ✅ Commission instance creation
- ✅ Binary barcode data storage
- ✅ Adding to database
- ✅ Retrieving from database
- ✅ Updating commission record
- ✅ Querying commissions without barcodes
- ✅ Bulk operations
- ✅ Deletion
- ✅ Timestamp preservation

### 3. BarCodeDbContextTests
Tests the `BarCodeDbContext` and database operations.

**Test Scenarios:**
- ✅ DbContext creation
- ✅ Adding commissions
- ✅ Querying commissions
- ✅ Filtering by barcode status
- ✅ Updating with barcode
- ✅ Bulk operations (100+ records)
- ✅ Filtering by name
- ✅ Ordering by timestamp
- ✅ Deletion
- ✅ Concurrent operations

### 4. WorkerTests
Unit tests for the `Worker` class with mocked dependencies.

**Test Scenarios:**
- ✅ Worker instantiation
- ✅ Configuration reading
- ✅ StartAsync completion
- ✅ StopAsync completion
- ✅ Logging setup

### 5. WorkerIntegrationTests
Integration tests for the `Worker` class with in-memory database.

**Test Scenarios:**
- ✅ Processing commissions without barcodes
- ✅ Skipping commissions with existing barcodes
- ✅ Updating database with retrieved barcodes
- ✅ Continuing on API failure
- ✅ Handling empty database
- ✅ Processing multiple commissions
- ✅ Respecting cancellation token
- ✅ Setting UpdatedAt timestamp

## Test Data Seeding

The `TestDataSeeder` class provides helper methods to create test data:

```csharp
// Create a single commission
var commission = TestDataSeeder.CreateTestCommission(
    id: 1,
    name: "ABC123",
    barcode: null);

// Create multiple commissions
var commissions = TestDataSeeder.CreateTestCommissions(count: 5);

// Seed data to database
TestDataSeeder.SeedCommissions(dbContext, commission);
```

## Best Practices

### 1. Test Naming Convention
Use the pattern: `MethodName_Condition_ExpectedResult`

```csharp
[Test]
public async Task GetBarcodeAsync_WithValidCommissionName_ReturnsImageBytes()
// Method: GetBarcodeAsync
// Condition: WithValidCommissionName
// Expected: ReturnsImageBytes
```

### 2. AAA Pattern (Arrange-Act-Assert)
```csharp
[Test]
public async Task TestMethod()
{
    // Arrange - Setup test data and mocks
    var testData = CreateTestData();
    
    // Act - Execute the code being tested
    var result = await MethodUnderTest(testData);
    
    // Assert - Verify the results
    result.Should().Be(expectedValue);
}
```

### 3. Use FluentAssertions
```csharp
// ❌ Poor
Assert.AreEqual(expected, actual);

// ✅ Good
actual.Should().Equal(expected);
actual.Should().NotBeNull();
collection.Should().HaveCount(5);
action.Should().Throw<Exception>();
```

### 4. Mock External Dependencies
```csharp
// ✅ Good - Mock the HTTP client
_mockHttpClient
    .Setup(x => x.GetAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
    .ReturnsAsync(mockResponse);

// ✅ Good - Verify interactions
_mockHttpClient.Verify(
    x => x.GetAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
    Times.Once);
```

### 5. Use In-Memory Database for Integration Tests
```csharp
public class MyIntegrationTests : BaseTestFixture
{
    // Each test gets a fresh in-memory database
    // No setup needed - inherited from BaseTestFixture
}
```

## Common Test Patterns

### Testing Async Methods
```csharp
[Test]
public async Task AsyncMethod_Condition_Expected()
{
    // Mark test as async
    // Use await for async calls
    var result = await methodUnderTest.CallAsync();
    
    // Assert
    result.Should().NotBeNull();
}
```

### Testing Exception Handling
```csharp
[Test]
public void Method_InvalidInput_ThrowsException()
{
    // Act & Assert
    var action = () => MethodUnderTest(invalidInput);
    action.Should().Throw<ArgumentException>();
}
```

### Testing Database Queries
```csharp
[Test]
public async Task Query_FilterCondition_ReturnsExpectedRecords()
{
    // Arrange
    TestDataSeeder.SeedCommissions(DbContext, 
        CreateTestCommission(1, "A", null),
        CreateTestCommission(2, "B", new byte[] { 1, 2 }));

    // Act
    var result = DbContext.Commissions
        .Where(c => c.CommissionBarCode == null)
        .ToList();

    // Assert
    result.Should().HaveCount(1);
    result[0].CommissionId.Should().Be(1);
}
```

## Troubleshooting

### Issue: "No DbContext found"
**Solution:** Ensure your test class inherits from `BaseTestFixture`

### Issue: "Test data not persisting"
**Solution:** Call `DbContext.SaveChangesAsync()` after modifications

### Issue: "Mock setup not working"
**Solution:** Ensure the mock is set up before the method is called

### Issue: "In-memory database conflicts"
**Solution:** Each test gets a unique database name (GUID), conflicts are rare

## Continuous Integration

### GitHub Actions Example
```yaml
name: Tests

on: [push, pull_request]

jobs:
  test:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v2
      - uses: actions/setup-dotnet@v1
        with:
          dotnet-version: '9.0.x'
      - run: dotnet restore
      - run: dotnet test --verbosity=detailed
```

## Code Coverage

To generate a code coverage report:

```bash
dotnet add package coverlet.collector
dotnet test /p:CollectCoverage=true /p:CoverageFormat=opencover
```

View coverage reports in generated XML files.

## Performance Tips

1. **Use in-memory database** - Much faster than real database
2. **Minimize test data** - Only seed what's needed
3. **Use mocking** - Avoid calling real APIs
4. **Parallelize tests** - Tests can run in parallel
5. **Clean up properly** - Use [TearDown] to clean resources

## Additional Resources

- [NUnit Documentation](https://docs.nunit.org/)
- [Moq Documentation](https://github.com/moq/moq4)
- [FluentAssertions Documentation](https://fluentassertions.com/)
- [Entity Framework Core Testing](https://docs.microsoft.com/en-us/ef/core/testing/)

## Example: Adding a New Test

1. **Create test class**
```csharp
[TestFixture]
public class MyNewFeatureTests : BaseTestFixture
{
    [SetUp]
    public override void SetUp()
    {
        base.SetUp();
        // Additional setup if needed
    }
}
```

2. **Add test method**
```csharp
[Test]
public async Task MyFeature_Condition_Expected()
{
    // Arrange
    var testData = TestDataSeeder.CreateTestCommission();
    TestDataSeeder.SeedCommissions(DbContext, testData);

    // Act
    var result = await MyFeatureMethod(testData);

    // Assert
    result.Should().NotBeNull();
}
```

3. **Run the test**
```bash
dotnet test --filter "MyNewFeatureTests"
```

## Test Metrics

Target metrics for healthy test coverage:
- **Code Coverage**: 80%+ (Aim for 100% on critical paths)
- **Test-to-Code Ratio**: 1:3 to 1:5 (1 test per 3-5 lines of code)
- **Test Execution Time**: < 5 seconds for full suite
- **Test Pass Rate**: 100%

---

**Last Updated**: 2024  
**Framework**: .NET 9  
**Testing Framework**: NUnit 4.1.0
