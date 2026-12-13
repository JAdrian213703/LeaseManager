SET NOCOUNT ON;
GO

PRINT '==========================================';
PRINT 'LEASE MANAGER - DATABASE VERIFICATION';
PRINT '==========================================';

-- 1. Liczba rekordow

SELECT
    'Users' AS TableName,
    COUNT(*) AS Records
FROM Users

UNION ALL

SELECT
    'Clients',
    COUNT(*)
FROM Clients

UNION ALL

SELECT
    'LeaseContracts',
    COUNT(*)
FROM LeaseContracts;

GO

-- 2. Uzytkownicy

SELECT
    Id,
    Username,
    Role,
    CreatedAt
FROM Users
ORDER BY Id;

GO

-- 3. Struktura portfela

SELECT
    Status,
    COUNT(*) AS ContractCount,
    SUM(NetValue) AS TotalNetValue,
    CAST(AVG(NetValue) AS DECIMAL(18,2)) AS AverageNetValue
FROM LeaseContracts
GROUP BY Status
ORDER BY ContractCount DESC;

GO

-- 4. Przykladowe umowy z klientami i autorami

SELECT TOP 10
    lc.Id,
    lc.Name AS ContractNumber,
    c.Name AS ClientName,
    lc.AssetName,
    lc.NetValue,
    lc.InitialPaymentPercent,
    lc.ResidualValuePercent,
    lc.Status,
    u.Username AS CreatedBy
FROM LeaseContracts lc
INNER JOIN Clients c
    ON lc.ClientId = c.Id
INNER JOIN Users u
    ON lc.CreatedById = u.Id
ORDER BY lc.Id;

GO

-- 5. Liczba umow i wartosc aktywow wedlug klienta

SELECT TOP 10
    c.Name AS ClientName,
    COUNT(lc.Id) AS ContractCount,
    SUM(lc.NetValue) AS TotalNetValue
FROM Clients c
INNER JOIN LeaseContracts lc
    ON c.Id = lc.ClientId
GROUP BY
    c.Id,
    c.Name
ORDER BY TotalNetValue DESC;

GO

-- 6. Historia migracji

SELECT
    MigrationId,
    ProductVersion
FROM __EFMigrationsHistory;

GO

-- 7. Sprawdzenie kluczy obcych

SELECT
    name AS ForeignKeyName,
    OBJECT_NAME(parent_object_id) AS SourceTable,
    OBJECT_NAME(referenced_object_id) AS TargetTable
FROM sys.foreign_keys;

GO

-- 8. Sprawdzenie indeksow

SELECT
    OBJECT_NAME(object_id) AS TableName,
    name AS IndexName,
    is_unique AS IsUnique
FROM sys.indexes
WHERE OBJECT_NAME(object_id) IN
(
    'Users',
    'Clients',
    'LeaseContracts'
)
AND name IS NOT NULL
ORDER BY TableName, IndexName;

GO