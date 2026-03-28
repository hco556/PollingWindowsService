# Barcode Polling Windows Service

A .NET 9 Windows Service that polls a local SQL Server database for commission records without barcodes and fetches barcode images from the barcode API, storing them in the database.

## Features

- **Scheduled Polling**: Runs every 10 seconds (configurable)
- **Database Integration**: Uses Entity Framework Core with SQL Server
- **Barcode API Integration**: Calls https://barcodeapi.org/api/128/{CommissionName}
- **CRUD Operations**: Reads commissions without barcodes and updates records with barcode images
- **Error Handling**: Comprehensive logging and error management
- **Dependency Injection**: Uses .NET dependency injection for services

## Project Structure

```
PollingWindowsService/
├── Data/
│   └── BarCodeDbContext.cs        # Entity Framework DbContext
├── Models/
│   └── Commission.cs               # Commission entity
├── Services/
│   └── BarcodeService.cs           # Barcode API service
├── Migrations/
│   └── 20240101000000_InitialCreate.cs  # Database migrations
├── Worker.cs                       # Main background service logic
├── Program.cs                      # Application startup configuration
├── appsettings.json               # Production settings
├── appsettings.Development.json   # Development settings
└── PollingWindowsService.csproj   # Project file
```

## Database Setup

### Prerequisites
- SQL Server (Local or Network)
- .NET 9 SDK installed

### Commission Table Schema

```sql
CREATE TABLE [dbo].[Commissions] (
    [CommissionId] INT PRIMARY KEY IDENTITY(1,1),
    [CommissionName] NVARCHAR(255) NOT NULL,
    [CommissionBarCode] VARBINARY(MAX) NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    [UpdatedAt] DATETIME2 NULL
);
```

### Sample Test Data

```sql
INSERT INTO [Commissions] ([CommissionName], [CreatedAt])
VALUES 
    ('ABC123', GETUTCDATE()),
    ('XYZ789', GETUTCDATE()),
    ('DEMO001', GETUTCDATE());
```

## Configuration

### appsettings.json

```json
{
  "ConnectionStrings": {
    "BarCodesDb": "Server=.;Database=BarCodesDb;Trusted_Connection=true;TrustServerCertificate=true;"
  },
  "BarcodeApi": {
    "BaseUrl": "https://barcodeapi.org/api/128",
    "PollingIntervalSeconds": 10
  }
}
```

**Connection String Options:**
- `Server=.` - Local SQL Server
- `Server=YOUR_SERVER_NAME` - Remote SQL Server
- Add `Integrated Security=true;` for Windows Authentication
- Add `User Id=sa;Password=yourpassword;` for SQL Authentication

## Installation & Setup

### 1. Restore NuGet Packages
```bash
dotnet restore
```

### 2. Update Database
```bash
dotnet ef database update
```

This will create the `BarCodesDb` database and `Commissions` table with the initial migration.

### 3. Build the Project
```bash
dotnet build
```

### 4. Install as Windows Service (Optional)

Install as a Windows Service:
```bash
sc create PollingWindowsService binPath= "C:\path\to\PollingWindowsService.exe"
```

Start the service:
```bash
net start PollingWindowsService
```

Stop the service:
```bash
net stop PollingWindowsService
```

Remove the service:
```bash
sc delete PollingWindowsService
```

## How It Works

1. **Initialization**: Service starts and runs on a 10-second interval (configurable)
2. **Query Database**: Retrieves all Commission records where `CommissionBarCode` is NULL
3. **Call Barcode API**: For each commission, calls the API with the commission name
4. **Store Result**: If successful, stores the barcode image (as binary) in the `CommissionBarCode` column
5. **Update Timestamp**: Sets `UpdatedAt` to current UTC time
6. **Log Operations**: Comprehensive logging at each step

## API Integration

### Barcode API Endpoint
```
GET https://barcodeapi.org/api/128/{CommissionName}
```

- **Input**: Commission name (URL encoded)
- **Output**: PNG image of the barcode
- **Error Handling**: Logs failures and continues with next record

## Logging

Logs are configured in `appsettings.json`:

**Development**:
- Default: Debug level
- Entity Framework: Debug level
- Hosting: Information level

**Production**:
- Default: Information level
- Hosting: Information level

View logs in:
- Event Viewer (if running as Windows Service)
- Console output (if running as console app)

## Troubleshooting

### Database Connection Issues
- Verify SQL Server is running
- Check connection string in `appsettings.json`
- Ensure the user account has permissions to the database
- Use SQL Server Management Studio to test the connection

### API Call Failures
- Verify internet connectivity
- Check if the commission name contains special characters (they're URL encoded automatically)
- Review logs for specific error messages
- Test the API manually: https://barcodeapi.org/api/128/TEST

### Migration Issues
```bash
# Drop database and recreate
dotnet ef database drop --force
dotnet ef database update

# View pending migrations
dotnet ef migrations list
```

## Performance Considerations

- **Polling Interval**: Adjust `PollingIntervalSeconds` based on load
- **Batch Processing**: Currently processes one commission per polling cycle
- **HTTP Timeout**: Set to 30 seconds (configurable in Program.cs)
- **Database**: Consider adding an index on the `CommissionBarCode` column for queries

## Security Notes

- Connection string uses Trusted_Connection (Windows Auth) by default
- For SQL Auth, update the connection string with credentials
- Store sensitive data in User Secrets during development:
  ```bash
  dotnet user-secrets set "ConnectionStrings:BarCodesDb" "your-connection-string"
  ```
- For production, use Azure Key Vault or similar

## Example Usage

1. Insert a commission record with null barcode:
```sql
INSERT INTO [Commissions] ([CommissionName], [CreatedAt])
VALUES ('ABC123', GETUTCDATE());
```

2. Start the service - it will automatically:
   - Detect the new record
   - Call the barcode API
   - Store the image
   - Update the `UpdatedAt` timestamp

3. Query to verify:
```sql
SELECT CommissionId, CommissionName, 
       DATALENGTH(CommissionBarCode) as BarcodeSize, 
       UpdatedAt
FROM Commissions
WHERE CommissionBarCode IS NOT NULL;
```

## License

This project is provided as-is for use within your organization.
