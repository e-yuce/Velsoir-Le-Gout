USE VelsoirLeGoutDB;
GO

BEGIN TRY
    BEGIN TRANSACTION;

    ------------------------------------------------------------
    -- Food/course groups:
    -- Allow users to split guests between multiple options.
    -- Example: 22 guests starter A, 1 guest starter B, 2 guests starter C.
    ------------------------------------------------------------
    UPDATE CustomizationGroups
    SET
        SelectionType = 'Multiple',
        MinSelection = CASE
            WHEN IsRequired = 1 THEN 1
            ELSE 0
        END,
        MaxSelection = 3
    WHERE
        GroupName NOT LIKE '%Drink%'
        AND GroupName NOT LIKE '%Service%';

    ------------------------------------------------------------
    -- Drink Package:
    -- Must stay one event-level choice.
    ------------------------------------------------------------
    UPDATE CustomizationGroups
    SET
        SelectionType = 'Single',
        IsRequired = 1,
        MinSelection = 1,
        MaxSelection = 1
    WHERE GroupName LIKE '%Drink%';

    ------------------------------------------------------------
    -- Service Style:
    -- Must stay one event-level choice.
    ------------------------------------------------------------
    UPDATE CustomizationGroups
    SET
        SelectionType = 'Single',
        IsRequired = 1,
        MinSelection = 1,
        MaxSelection = 1
    WHERE GroupName LIKE '%Service%';

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
    BEGIN
        ROLLBACK TRANSACTION;
    END;

    DECLARE @ErrorMessage NVARCHAR(4000);
    SET @ErrorMessage = ERROR_MESSAGE();

    THROW 50104, @ErrorMessage, 1;
END CATCH;
GO

------------------------------------------------------------
-- Verification
------------------------------------------------------------
SELECT
    mi.Name AS PackageName,
    cg.GroupName,
    cg.SelectionType,
    cg.IsRequired,
    cg.MinSelection,
    cg.MaxSelection
FROM CustomizationGroups cg
INNER JOIN MenuItems mi
    ON cg.MenuItemId = mi.MenuItemId
ORDER BY
    mi.Name,
    cg.DisplayOrder;
GO