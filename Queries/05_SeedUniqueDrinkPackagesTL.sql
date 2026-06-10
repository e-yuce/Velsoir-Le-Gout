USE VelsoirLeGoutDB;
GO

------------------------------------------------------------
-- 1. Make sure Description column exists first
------------------------------------------------------------
IF COL_LENGTH('CustomizationOptions', 'Description') IS NULL
BEGIN
    ALTER TABLE CustomizationOptions
    ADD Description NVARCHAR(1000) NULL;
END;
GO

BEGIN TRY
    BEGIN TRANSACTION;

    ------------------------------------------------------------
    -- 2. Normalize all drink groups
    ------------------------------------------------------------
    UPDATE cg
    SET
        cg.GroupName = 'Drink Package',
        cg.SelectionType = 'Single',
        cg.IsRequired = 1,
        cg.MinSelection = 1,
        cg.MaxSelection = 1
    FROM CustomizationGroups cg
    WHERE
        cg.GroupName LIKE '%Drink%' OR
        cg.GroupName LIKE '%Drinks%' OR
        cg.GroupName LIKE '%Beverage%' OR
        cg.GroupName LIKE '%Bar%';

    ------------------------------------------------------------
    -- 3. Target packages
    ------------------------------------------------------------
    DECLARE @TargetPackages TABLE
    (
        PackageName NVARCHAR(150) PRIMARY KEY
    );

    INSERT INTO @TargetPackages (PackageName)
    VALUES
    ('Azure Mediterranean Event Package'),
    ('Bosphorus Seafood Reception Package'),
    ('Etoile Cocktail Reception Package'),
    ('Golden Apron Family Celebration Buffet'),
    ('Grand Saffron Ottoman Celebration Package'),
    ('Luna Corporate Lunch Package'),
    ('Maison Elise Wedding Dinner Package'),
    ('Noir Banquet Gala Dinner Package'),
    ('Opal Garden Vegetarian Package'),
    ('Pearl Feast Premium Brunch Package'),
    ('Velvet Fork Executive Dinner Package');

    ------------------------------------------------------------
    -- 4. Protect old order history before deleting old drink options
    ------------------------------------------------------------
    UPDATE oic
    SET oic.CustomizationOptionId = NULL
    FROM OrderItemCustomizations oic
    INNER JOIN CustomizationOptions co
        ON oic.CustomizationOptionId = co.CustomizationOptionId
    INNER JOIN CustomizationGroups cg
        ON co.CustomizationGroupId = cg.CustomizationGroupId
    INNER JOIN MenuItems mi
        ON cg.MenuItemId = mi.MenuItemId
    INNER JOIN @TargetPackages tp
        ON mi.Name = tp.PackageName
    WHERE cg.GroupName = 'Drink Package';

    ------------------------------------------------------------
    -- 5. Delete old repeated drink options
    ------------------------------------------------------------
    DELETE co
    FROM CustomizationOptions co
    INNER JOIN CustomizationGroups cg
        ON co.CustomizationGroupId = cg.CustomizationGroupId
    INNER JOIN MenuItems mi
        ON cg.MenuItemId = mi.MenuItemId
    INNER JOIN @TargetPackages tp
        ON mi.Name = tp.PackageName
    WHERE cg.GroupName = 'Drink Package';

    ------------------------------------------------------------
    -- 6. Unique drink packages, already priced in realistic TL values
    ------------------------------------------------------------
    DECLARE @DrinkOptions TABLE
    (
        PackageName NVARCHAR(150),
        OptionName NVARCHAR(200),
        Description NVARCHAR(1000),
        PriceChange DECIMAL(10,2),
        IsDefault BIT,
        DisplayOrder INT
    );

    INSERT INTO @DrinkOptions
    (
        PackageName,
        OptionName,
        Description,
        PriceChange,
        IsDefault,
        DisplayOrder
    )
    VALUES

    ------------------------------------------------------------
    -- Azure Plate Company
    ------------------------------------------------------------
    (
        'Azure Mediterranean Event Package',
        'AZURE COASTAL DRINKS PACKAGE A',
        'Cucumber mint lemonade on arrival
Two glasses of chilled white or rosé per guest
Sparkling citrus toast service
Inc. service, chilling, glassware handling and disposal of empties',
        430.00,
        1,
        1
    ),
    (
        'Azure Mediterranean Event Package',
        'AZURE AEGEAN DRINKS PACKAGE B',
        'Pomegranate spritz on arrival
Two glasses of selected Mediterranean white or red wine per guest
Orange blossom fizz for toast
Inc. service, chilling, glassware handling and disposal of empties',
        459.00,
        0,
        2
    ),

    ------------------------------------------------------------
    -- Bosphorus Table
    ------------------------------------------------------------
    (
        'Bosphorus Seafood Reception Package',
        'BOSPHORUS MARINE DRINKS PACKAGE A',
        'Elderflower tonic on arrival
Two glasses of crisp white wine per guest
Sparkling mineral toast service
Inc. service, chilling, glassware handling and disposal of empties',
        470.00,
        1,
        1
    ),
    (
        'Bosphorus Seafood Reception Package',
        'BOSPHORUS SEAFOOD PAIRING PACKAGE B',
        'Citrus marine mocktail on arrival
Two glasses of seafood-paired white or rosé per guest
Fizz for toast
Inc. service, chilling, glassware handling and disposal of empties',
        519.00,
        0,
        2
    ),

    ------------------------------------------------------------
    -- Etoile Events Catering
    ------------------------------------------------------------
    (
        'Etoile Cocktail Reception Package',
        'ETOILE PARISIAN DRINKS PACKAGE A',
        'Lavender citrus cooler on arrival
Two glasses of French-style white or red wine per guest
Sparkling toast pour
Inc. service, chilling, glassware handling and disposal of empties',
        455.00,
        1,
        1
    ),
    (
        'Etoile Cocktail Reception Package',
        'ETOILE SIGNATURE COCKTAIL PACKAGE B',
        'French orchard cocktail on arrival
Two glasses of red or white wine per guest
Champagne-style fizz for toast
Inc. service, chilling, glassware handling and disposal of empties',
        530.00,
        0,
        2
    ),

    ------------------------------------------------------------
    -- Golden Apron Events
    ------------------------------------------------------------
    (
        'Golden Apron Family Celebration Buffet',
        'GOLDEN FAMILY DRINKS PACKAGE A',
        'Homemade berry iced tea on arrival
Two glasses of house red or white wine per guest
Gentle sparkling toast service
Inc. service, chilling, glassware handling and disposal of empties',
        399.00,
        1,
        1
    ),
    (
        'Golden Apron Family Celebration Buffet',
        'GOLDEN CELEBRATION DRINKS PACKAGE B',
        'Apple mint cooler on arrival
Two glasses of selected red or white wine per guest
Family celebration fizz for toast
Inc. service, chilling, glassware handling and disposal of empties',
        435.00,
        0,
        2
    ),

    ------------------------------------------------------------
    -- Grand Saffron Catering
    ------------------------------------------------------------
    (
        'Grand Saffron Ottoman Celebration Package',
        'GRAND SAFFRON SHERBET PACKAGE A',
        'Tamarind sherbet on arrival
Two glasses of selected red or white wine per guest
Rosewater fizz for toast
Inc. service, chilling, glassware handling and disposal of empties',
        439.00,
        1,
        1
    ),
    (
        'Grand Saffron Ottoman Celebration Package',
        'GRAND OTTOMAN DRINKS PACKAGE B',
        'Ottoman rose cooler on arrival
Two glasses of premium red or white wine per guest
Saffron sparkling toast service
Inc. service, chilling, glassware handling and disposal of empties',
        495.00,
        0,
        2
    ),

    ------------------------------------------------------------
    -- Luna Banquet House
    ------------------------------------------------------------
    (
        'Luna Corporate Lunch Package',
        'LUNA CORPORATE REFRESHMENT PACKAGE A',
        'Still and sparkling water reception
Two glasses of fresh juice or soft drink per guest
Cold brew coffee finish
Inc. service, chilling, setup and disposal of empties',
        339.00,
        1,
        1
    ),
    (
        'Luna Corporate Lunch Package',
        'LUNA EXECUTIVE DRINKS PACKAGE B',
        'Fresh juice welcome service
Two glasses of selected wine or premium soft drink per guest
Sparkling non-alcoholic toast
Inc. service, chilling, setup and disposal of empties',
        410.00,
        0,
        2
    ),

    ------------------------------------------------------------
    -- Maison Elise Catering
    ------------------------------------------------------------
    (
        'Maison Elise Wedding Dinner Package',
        'MAISON ELISE WEDDING DRINKS PACKAGE A',
        'White peach mocktail on arrival
Two glasses of red or white wine per guest
Fizz for wedding toast
Inc. service, chilling, glassware handling and disposal of empties',
        499.00,
        1,
        1
    ),
    (
        'Maison Elise Wedding Dinner Package',
        'MAISON ELISE SIGNATURE WEDDING PACKAGE B',
        'French garden cocktail on arrival
Two glasses of premium red or white wine per guest
Elegant sparkling toast service
Inc. service, chilling, glassware handling and disposal of empties',
        570.00,
        0,
        2
    ),

    ------------------------------------------------------------
    -- Noir Banquet Atelier
    ------------------------------------------------------------
    (
        'Noir Banquet Gala Dinner Package',
        'NOIR BLACK-TIE DRINKS PACKAGE A',
        'Blackberry cooler on arrival
Two glasses of selected red or white wine per guest
Midnight fizz for toast
Inc. service, chilling, glassware handling and disposal of empties',
        519.00,
        1,
        1
    ),
    (
        'Noir Banquet Gala Dinner Package',
        'NOIR GALA COCKTAIL PACKAGE B',
        'Smoked citrus cocktail on arrival
Two glasses of premium red or white wine per guest
Gold-service sparkling toast
Inc. service, chilling, glassware handling and disposal of empties',
        630.00,
        0,
        2
    ),

    ------------------------------------------------------------
    -- Opal Garden Catering
    ------------------------------------------------------------
    (
        'Opal Garden Vegetarian Package',
        'OPAL GARDEN BOTANICAL PACKAGE A',
        'Garden basil lemonade on arrival
Two glasses of organic white or rosé per guest
Cucumber elderflower toast service
Inc. service, chilling, glassware handling and disposal of empties',
        419.00,
        1,
        1
    ),
    (
        'Opal Garden Vegetarian Package',
        'OPAL GREENHOUSE DRINKS PACKAGE B',
        'Green apple mint spritz on arrival
Two glasses of botanical wine or premium soft drink per guest
Sparkling elderflower toast
Inc. service, chilling, glassware handling and disposal of empties',
        479.00,
        0,
        2
    ),

    ------------------------------------------------------------
    -- Pearl Feast Studio
    ------------------------------------------------------------
    (
        'Pearl Feast Premium Brunch Package',
        'PEARL BRUNCH DRINKS PACKAGE A',
        'Fresh orange juice carafes on arrival
Two glasses of brunch mimosa or iced coffee per guest
Sparkling citrus toast service
Inc. service, chilling, glassware handling and disposal of empties',
        379.00,
        1,
        1
    ),
    (
        'Pearl Feast Premium Brunch Package',
        'PEARL PREMIUM MORNING PACKAGE B',
        'Strawberry basil mocktail on arrival
Two glasses of mimosa, iced coffee or premium soft drink per guest
Pearl brunch fizz for toast
Inc. service, chilling, glassware handling and disposal of empties',
        450.00,
        0,
        2
    ),

    ------------------------------------------------------------
    -- Velvet Fork Catering
    ------------------------------------------------------------
    (
        'Velvet Fork Executive Dinner Package',
        'VELVET EXECUTIVE DRINKS PACKAGE A',
        'Velvet citrus cooler on arrival
Two glasses of selected red or white wine per guest
Sparkling toast service
Inc. service, chilling, glassware handling and disposal of empties',
        490.00,
        1,
        1
    ),
    (
        'Velvet Fork Executive Dinner Package',
        'VELVET PRIVATE DINING PACKAGE B',
        'Blackberry mocktail on arrival
Two glasses of premium red or white wine per guest
Ginger pear fizz for toast
Inc. service, chilling, glassware handling and disposal of empties',
        599.00,
        0,
        2
    );

    ------------------------------------------------------------
    -- 7. Insert new unique drink packages
    ------------------------------------------------------------
    INSERT INTO CustomizationOptions
    (
        CustomizationGroupId,
        OptionName,
        Description,
        PriceChange,
        IsDefault,
        IsAvailable,
        DisplayOrder
    )
    SELECT
        cg.CustomizationGroupId,
        d.OptionName,
        d.Description,
        d.PriceChange,
        d.IsDefault,
        1,
        d.DisplayOrder
    FROM @DrinkOptions d
    INNER JOIN MenuItems mi
        ON d.PackageName = mi.Name
    INNER JOIN CustomizationGroups cg
        ON cg.MenuItemId = mi.MenuItemId
        AND cg.GroupName = 'Drink Package';

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
    BEGIN
        ROLLBACK TRANSACTION;
    END;

    DECLARE @ErrorMessage NVARCHAR(4000);
    SET @ErrorMessage = ERROR_MESSAGE();

    THROW 50100, @ErrorMessage, 1;
END CATCH;
GO

------------------------------------------------------------
-- 8. Verification
------------------------------------------------------------
SELECT
    cp.BrandName,
    mi.Name AS PackageName,
    cg.GroupName,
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
WHERE cg.GroupName = 'Drink Package'
ORDER BY
    cp.BrandName,
    mi.Name,
    co.DisplayOrder;
GO

------------------------------------------------------------
-- 9. Duplicate check
-- This should return no rows.
------------------------------------------------------------
SELECT
    co.OptionName,
    COUNT(*) AS DuplicateCount
FROM CustomizationGroups cg
INNER JOIN CustomizationOptions co
    ON cg.CustomizationGroupId = co.CustomizationGroupId
WHERE cg.GroupName = 'Drink Package'
GROUP BY co.OptionName
HAVING COUNT(*) > 1
ORDER BY co.OptionName;
GO
