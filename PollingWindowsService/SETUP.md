# Quick Setup Guide

## Step 1: Database Preparation

Run this SQL script on your SQL Server instance to create the database and table:

```sql
-- Create the database
CREATE DATABASE BarCodesDb;
GO

-- Use the new database
USE BarCodesDb;
GO

-- Create the Commissions table
CREATE TABLE [dbo].[Commissions] (
    [CommissionId] INT PRIMARY KEY IDENTITY(1,1),
    [CommissionName] NVARCHAR(255) NOT NULL,
    [CommissionBarCode] VARBINARY(MAX) NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    [UpdatedAt] DATETIME2 NULL
);
GO

-- Create an index on CommissionBarCode for query performance
CREATE INDEX IX_Commissions_BarCode 
ON [dbo].[Commissions] (CommissionBarCode) 
WHERE CommissionBarCode IS NULL;
GO

-- Insert sample test data
INSERT INTO [Commissions] ([CommissionName], [CreatedAt])
VALUES 
    ('ABC123', GETUTCDATE()),
    ('XYZ789', GETUTCDATE()),
    ('TEST001', GETUTCDATE()),
    ('DEMO456', GETUTCDATE());
GO

-- Verify the data
SELECT * FROM [Commissions];
GO
```

## Step 2: Update Connection String

Edit `appsettings.json` and update the connection string if needed:

```json
{
  "ConnectionStrings": {
    "BarCodesDb": "Server=YOUR_SERVER_NAME;Database=BarCodesDb;Trusted_Connection=true;TrustServerCertificate=true;"
  }
}
```

**Common values for Server:**
- `.` - Local SQL Server (default)
- `(local)` - Local SQL Server (alternative)
- `YOUR_MACHINE_NAME` - Remote server on network
- `YOUR_MACHINE_NAME\SQLEXPRESS` - SQL Server Express

## Step 3: Build and Run

```bash
# Restore NuGet packages
dotnet restore

# Build the project
dotnet build

# Run as console application (for testing)
dotnet run

# Or build the executable
dotnet publish -c Release -o ./publish
```

## Step 4: Test the Service

When running, monitor the logs to see:
```
Barcode Polling Worker service is starting.
Found X commission(s) without barcodes.
Processing commission: ABC123 (ID: 1)
Requesting barcode for commission: ABC123 from https://barcodeapi.org/api/128/ABC123
Successfully updated commission ABC123 with barcode image. Size: XXXX bytes
```

## Step 5: Install as Windows Service (Optional)

Use these commands to install as a Windows Service:

```powershell
# Open PowerShell as Administrator

# Navigate to your published directory
cd C:\path\to\published\folder

# Create the service
New-Service -Name "PollingWindowsService" `
  -BinaryPathName "C:\path\to\PollingWindowsService.exe" `
  -DisplayName "Barcode Polling Windows Service" `
  -StartupType Automatic `
  -Description "Polls database for commissions without barcodes and retrieves them from barcode API"

# Start the service
Start-Service -Name "PollingWindowsService"

# View service status
Get-Service -Name "PollingWindowsService"

# View recent logs (Event Viewer)
Get-EventLog -LogName Application -Source "PollingWindowsService" -Newest 20
```

### To Remove the Service

```powershell
# Stop the service
Stop-Service -Name "PollingWindowsService"

# Remove the service
Remove-Service -Name "PollingWindowsService"
```

## Verify Everything is Working

Run this SQL query to check if barcodes are being stored:

```sql
USE BarCodesDb;

SELECT 
    CommissionId,
    CommissionName,
    CASE WHEN CommissionBarCode IS NULL THEN 'No Barcode' ELSE 'Has Barcode' END as BarcodeStatus,
    DATALENGTH(CommissionBarCode) as BarcodeSizeInBytes,
    CreatedAt,
    UpdatedAt
FROM Commissions
ORDER BY UpdatedAt DESC;
```

## Troubleshooting Checklist

- [ ] SQL Server is installed and running
- [ ] BarCodesDb database is created
- [ ] Commissions table exists with the correct schema
- [ ] Connection string in appsettings.json is correct
- [ ] .NET 9 SDK is installed
- [ ] Internet connectivity is available for API calls
- [ ] Firewall allows outbound HTTPS to barcodeapi.org
- [ ] Service has read/write permissions to the database
- [ ] No other instance of the service is running

## Environment Variables

To run the service in different environments:

```bash
# Run in Development mode (loads appsettings.Development.json)
dotnet run --environment Development

# Run in Production mode (default, loads appsettings.json)
dotnet run --environment Production
```

## Additional Configuration

### Adjust Polling Interval

Edit `appsettings.json`:

```json
{
  "BarcodeApi": {
    "BaseUrl": "https://barcodeapi.org/api/128",
    "PollingIntervalSeconds": 30  // Change to 30 seconds
  }
}
```

### Adjust Logging Level

Edit `appsettings.json`:

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Debug",  // Change to Debug, Information, Warning, Error, etc.
      "Microsoft.EntityFrameworkCore": "Warning"  // Less verbose EF logging
    }
  }
}
```

## Support Information

If you encounter issues:

1. Check the application logs for specific error messages
2. Verify database connectivity using SQL Server Management Studio
3. Test the API endpoint manually: https://barcodeapi.org/api/128/TEST
4. Review the README.md for detailed documentation
5. Ensure all NuGet packages are properly restored

---

**Version**: 1.0  
**Framework**: .NET 9  
**Database**: SQL Server (2019 or later recommended)
