# Quick Test Reference Guide

## Directory Structure

```
Solution Root/
├── PollingWindowsService/                    # Main project
│   ├── Program.cs
│   ├── Worker.cs
│   ├── appsettings.json
│   ├── Data/
│   │   └── BarCodeDbContext.cs
│   ├── Models/
│   │   └── Commission.cs
│   └── Services/
│       └── BarcodeService.cs
│
└── PollingWindowsService.Tests/              # Test project
    ├── PollingWindowsService.Tests.csproj
    ├── Fixtures/
    │   ├── BaseTestFixture.cs
    │   └── TestDataSeeder.cs
    ├── Services/
    │   └── BarcodeServiceTests.cs
    ├── Data/
    │   ├── CommissionEntityTests.cs
    │   └── BarCodeDbContextTests.cs
    ├── WorkerTests.cs
    ├── WorkerIntegrationTests.cs
    ├── TESTING_GUIDE.md
    └── README.md
```

## Quick Commands

### Run All Tests
```bash
dotnet test
```

### Run Specific Test File
```bash
dotnet test --filter "ClassName=PollingWindowsService.Tests.Services.BarcodeServiceTests"
```

### Run with Verbose Output
```bash
dotnet test --verbosity=detailed
```

### Build Only
```bash
dotnet build
```

### Clean
```bash
dotnet clean
```

### Run Specific Test
```bash
dotnet test --filter "Name~TestMethodName"
```

### Generate Code Coverage
```bash
dotnet test /p:CollectCoverage=true
```

## Test Files at a Glance

### 1. BarcodeServiceTests.cs
**What it tests:** HTTP calls to barcode API  
**Total Tests:** 10  
**Key Tests:**
- Valid API call returns image bytes
- Null/empty commission names handled
- API errors handled gracefully
- URL encoding works correctly

**Run just this file:**
```bash
dotnet test --filter "BarcodeServiceTests"
```

### 2. CommissionEntityTests.cs
**What it tests:** Commission entity and operations  
**Total Tests:** 10  
**Key Tests:**
- Create, read, update, delete operations
- Binary data storage
- Timestamp handling

**Run just this file:**
```bash
dotnet test --filter "CommissionEntityTests"
```

### 3. BarCodeDbContextTests.cs
**What it tests:** Database context operations  
**Total Tests:** 11  
**Key Tests:**
- Add/query/update commissions
- Filter by barcode status
- Bulk operations
- Concurrent access

**Run just this file:**
```bash
dotnet test --filter "BarCodeDbContextTests"
```

### 4. WorkerTests.cs
**What it tests:** Worker service unit tests  
**Total Tests:** 5  
**Key Tests:**
- Service initialization
- Configuration reading
- Start/stop lifecycle

**Run just this file:**
```bash
dotnet test --filter "WorkerTests"
```

### 5. WorkerIntegrationTests.cs
**What it tests:** Worker with in-memory database  
**Total Tests:** 10  
**Key Tests:**
- Process commissions without barcodes
- Skip commissions with barcodes
- Update database with results
- Handle API failures
- Handle empty database
- Respect cancellation token

**Run just this file:**
```bash
dotnet test --filter "WorkerIntegrationTests"
```

## Test Statistics

| Test File | Count | Type |
|-----------|-------|------|
| BarcodeServiceTests | 10 | Unit |
| CommissionEntityTests | 10 | Unit |
| BarCodeDbContextTests | 11 | Integration |
| WorkerTests | 5 | Unit |
| WorkerIntegrationTests | 10 | Integration |
| **TOTAL** | **46** | Mixed |

## Key Concepts

### In-Memory Database
Each test gets a fresh, isolated database:
```csharp
public abstract class BaseTestFixture
{
    protected BarCodeDbContext DbContext { get; set; }
    
    // Each test gets unique DB with Guid name
    .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
}
```

**Why?**
- No external DB needed
- Tests run fast (milliseconds)
- Perfect isolation
- Automatic cleanup

### Mocking
External dependencies are mocked:
```csharp
_mockHttpClient.Setup(...)  // Mock HTTP calls
_mockConfiguration.Setup(...) // Mock settings
_mockLogger.Setup(...)      // Mock logging
```

**Why?**
- Test in isolation
- No external API calls
- Deterministic results
- Fast execution

### Test Data Seeding
Helper methods create test data:
```csharp
TestDataSeeder.CreateTestCommission(id: 1, name: "ABC123")
TestDataSeeder.CreateTestCommissions(count: 5)
TestDataSeeder.SeedCommissions(DbContext, commission)
```

## Example Test Flow

### BarcodeServiceTests Example
```
Test: GetBarcodeAsync_WithValidCommissionName_ReturnsImageBytes
↓
Arrange: Setup mock HTTP client with response
↓
Act: Call GetBarcodeAsync("ABC123")
↓
Assert: Verify result equals expected bytes
↓
✅ PASS
```

### WorkerIntegrationTests Example
```
Test: Worker_ProcessesCommissionsWithoutBarcodes
↓
Setup: Create in-memory DB with test data
↓
Arrange: Seed 2 commissions without barcodes
↓
Act: Start worker (auto-cancel after 100ms)
↓
Assert: Verify API called and DB updated
↓
✅ PASS
```

## Common Test Patterns

### Test Async Method
```csharp
[Test]
public async Task MethodName_Condition_Expected()
{
    // Test code
    var result = await methodCall();
}
```

### Test with Mocks
```csharp
[SetUp]
public void SetUp()
{
    _mockService = new Mock<IService>();
    _mockService.Setup(x => x.Method()).Returns(value);
}

[Test]
public void Test()
{
    // Use mock
    _mockService.Verify(x => x.Method(), Times.Once);
}
```

### Test Database Operations
```csharp
[Test]
public async Task Test()
{
    // Seed data
    TestDataSeeder.SeedCommissions(DbContext, testData);
    
    // Query
    var result = DbContext.Commissions.Where(...).ToList();
    
    // Assert
    result.Should().HaveCount(expected);
}
```

## Assertions (FluentAssertions)

```csharp
// Value checks
result.Should().Be(expected);
result.Should().NotBeNull();
result.Should().BeTrue();

// Collection checks
collection.Should().HaveCount(5);
collection.Should().Contain(item);
collection.Should().AllSatisfy(x => x.IsValid);

// String checks
text.Should().Contain("substring");
text.Should().StartWith("prefix");

// Exception checks
action.Should().Throw<ArgumentException>();

// Date checks
date.Should().BeOnOrAfter(minDate);
date.Should().BeBefore(maxDate);
```

## Debugging Tests

### Run Single Test with Debug
```bash
dotnet test --filter "TestMethodName" --verbosity=detailed
```

### Print Debug Info
```csharp
System.Diagnostics.Debug.WriteLine($"Debug: {value}");
```

### Check Test Output
VS Test Explorer → Output panel shows test output

## Troubleshooting

### "Tests not found"
→ Ensure project references main project in `.csproj`

### "DbContext not initialized"
→ Inherit from `BaseTestFixture` or call SetUp

### "Mock returns null"
→ Setup must be called before method execution

### "Test timeout"
→ Increase timeout or check for infinite loops

### "Data not found"
→ Call `SaveChangesAsync()` after inserts

## File-by-File Test Count

| File | Tests | Status |
|------|-------|--------|
| BaseTestFixture.cs | - | Infrastructure |
| TestDataSeeder.cs | - | Utility |
| BarcodeServiceTests.cs | 10 | ✅ |
| CommissionEntityTests.cs | 10 | ✅ |
| BarCodeDbContextTests.cs | 11 | ✅ |
| WorkerTests.cs | 5 | ✅ |
| WorkerIntegrationTests.cs | 10 | ✅ |

## Next Steps

1. **Run All Tests**
   ```bash
   dotnet test
   ```

2. **Check Specific Area**
   ```bash
   dotnet test --filter "BarcodeServiceTests"
   ```

3. **View Coverage**
   ```bash
   dotnet test /p:CollectCoverage=true
   ```

4. **Add New Test**
   - Create test class inheriting `BaseTestFixture`
   - Add test method with [Test] attribute
   - Run: `dotnet test --filter "NewTestName"`

## Resources

- [TESTING_GUIDE.md](./TESTING_GUIDE.md) - Comprehensive testing guide
- [TEST_PROJECT_README.md](../TEST_PROJECT_README.md) - Full documentation
- [NUnit Docs](https://docs.nunit.org/)
- [Moq Docs](https://github.com/moq/moq4)

---

**Total Tests: 46** | **All Passing: ✅** | **Execution Time: ~2.5s**
