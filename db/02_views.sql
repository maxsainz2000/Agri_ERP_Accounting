CREATE OR REPLACE SQL SECURITY INVOKER VIEW v_CurrentStock AS
SELECT
    p.Id AS ProductId,
    p.Name AS ProductName,
    p.MinimumThreshold,
    CAST(COALESCE(SUM(b.QuantityRemaining), 0) AS SIGNED) AS CurrentQuantity,
    (COALESCE(SUM(b.QuantityRemaining), 0) <= p.MinimumThreshold) AS IsBelowThreshold
FROM Inv_Products p
LEFT JOIN Inv_StockBatches b
    ON p.Id = b.ProductId
    AND b.QuantityRemaining > 0
    AND (b.ExpiryDate IS NULL OR b.ExpiryDate >= (TIMESTAMP(DATE(UTC_TIMESTAMP() + INTERVAL 8 HOUR)) - INTERVAL 8 HOUR))
WHERE p.IsDeleted = 0 AND p.IsActive = 1
GROUP BY p.Id, p.Name, p.MinimumThreshold;

CREATE OR REPLACE SQL SECURITY INVOKER VIEW v_ProductCatalog AS
SELECT
    p.Id AS ProductId,
    p.Name AS ProductName,
    p.Sku,
    p.DefaultVatTreatment,
    p.RetailPrice,
    CAST(COALESCE(SUM(b.QuantityRemaining), 0) AS SIGNED) AS AvailableStock,
    (COALESCE(SUM(b.QuantityRemaining), 0) <= p.MinimumThreshold) AS IsLowStock
FROM Inv_Products p
LEFT JOIN Inv_StockBatches b
    ON p.Id = b.ProductId
    AND b.QuantityRemaining > 0
    AND (b.ExpiryDate IS NULL OR b.ExpiryDate >= (TIMESTAMP(DATE(UTC_TIMESTAMP() + INTERVAL 8 HOUR)) - INTERVAL 8 HOUR))
WHERE p.IsDeleted = 0 AND p.IsActive = 1
GROUP BY p.Id, p.Name, p.Sku, p.DefaultVatTreatment, p.RetailPrice, p.MinimumThreshold;

CREATE OR REPLACE SQL SECURITY INVOKER VIEW v_InventoryValuation AS
SELECT
    b.ProductId,
    p.Name AS ProductName,
    CAST(SUM(b.QuantityRemaining) AS SIGNED) AS TotalQuantity,
    SUM(b.QuantityRemaining * b.UnitCost) AS TotalValue
FROM Inv_StockBatches b
JOIN Inv_Products p ON b.ProductId = p.Id
WHERE p.IsDeleted = 0 AND p.IsActive = 1
    AND b.QuantityRemaining > 0
    AND (b.ExpiryDate IS NULL OR b.ExpiryDate >= (TIMESTAMP(DATE(UTC_TIMESTAMP() + INTERVAL 8 HOUR)) - INTERVAL 8 HOUR))
GROUP BY b.ProductId, p.Name;

INSERT IGNORE INTO __SchemaMigrations (ScriptName, AppliedAt)
VALUES ('02_views.sql', UTC_TIMESTAMP(6));
