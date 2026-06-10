USE VelsoirLeGoutDB;
GO

SELECT * FROM Roles ORDER BY RoleId;
GO

SELECT
    u.UserId,
    u.FullName,
    u.Email,
    r.Name AS RoleName,
    u.IsActive,
    u.Address,
    u.Latitude,
    u.Longitude,
    u.MaxDistanceKm
FROM Users u
INNER JOIN Roles r
    ON u.RoleId = r.RoleId
ORDER BY r.Name, u.Email;
GO

SELECT
    cp.CatererProfileId,
    cp.BrandName,
    u.Email AS LoginEmail,
    cp.Address,
    cp.Latitude,
    cp.Longitude,
    cp.ProfileImagePath,
    cp.IsApproved
FROM CatererProfiles cp
INNER JOIN Users u
    ON cp.UserId = u.UserId
ORDER BY cp.BrandName;
GO

SELECT
    cp.BrandName,
    mi.Name AS PackageName,
    mi.BasePrice,
    mi.MinimumOrderQuantity,
    mi.ImagePath,
    mi.IsAvailable
FROM MenuItems mi
INNER JOIN CatererProfiles cp
    ON mi.CatererProfileId = cp.CatererProfileId
ORDER BY cp.BrandName;
GO

SELECT
    cp.BrandName,
    mi.Name AS PackageName,
    cg.GroupName,
    cg.SelectionType,
    cg.IsRequired,
    cg.MinSelection,
    cg.MaxSelection,
    co.OptionName,
    co.Description,
    co.PriceChange,
    co.IsDefault,
    co.IsAvailable
FROM MenuItems mi
INNER JOIN CatererProfiles cp
    ON mi.CatererProfileId = cp.CatererProfileId
INNER JOIN CustomizationGroups cg
    ON mi.MenuItemId = cg.MenuItemId
INNER JOIN CustomizationOptions co
    ON cg.CustomizationGroupId = co.CustomizationGroupId
ORDER BY
    cp.BrandName,
    mi.Name,
    cg.DisplayOrder,
    co.DisplayOrder;
GO

SELECT
    co.OptionName,
    COUNT(*) AS DuplicateDrinkOptionCount
FROM CustomizationGroups cg
INNER JOIN CustomizationOptions co
    ON cg.CustomizationGroupId = co.CustomizationGroupId
WHERE cg.GroupName = 'Drink Package'
GROUP BY co.OptionName
HAVING COUNT(*) > 1;
GO

SELECT
    cp.BrandName,
    COUNT(r.RatingId) AS RatingCount,
    CAST(AVG(CAST(r.MenuRating AS DECIMAL(10,2))) AS DECIMAL(10,2)) AS AvgMenuRating,
    CAST(AVG(CAST(r.CatererRating AS DECIMAL(10,2))) AS DECIMAL(10,2)) AS AvgCatererRating
FROM CatererProfiles cp
LEFT JOIN Ratings r
    ON cp.CatererProfileId = r.CatererProfileId
GROUP BY cp.BrandName
ORDER BY cp.BrandName;
GO

SELECT COUNT(*) AS TotalUsers FROM Users;
GO
SELECT COUNT(*) AS TotalCaterers FROM CatererProfiles;
GO
SELECT COUNT(*) AS TotalMenuItems FROM MenuItems;
GO
SELECT COUNT(*) AS TotalCustomizationGroups FROM CustomizationGroups;
GO
SELECT COUNT(*) AS TotalCustomizationOptions FROM CustomizationOptions;
GO
SELECT COUNT(*) AS TotalOrders FROM Orders;
GO
SELECT COUNT(*) AS TotalRatings FROM Ratings;
GO
SELECT COUNT(*) AS TotalLogs FROM SystemLogs;
GO
