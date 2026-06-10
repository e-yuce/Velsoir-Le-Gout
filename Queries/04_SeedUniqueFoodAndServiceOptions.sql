USE VelsoirLeGoutDB;
GO

BEGIN TRY
    BEGIN TRANSACTION;

    ------------------------------------------------------------
    -- 1. Target active catering packages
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
    -- 2. Protect old order history before deleting old options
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
        ON mi.Name = tp.PackageName;

    ------------------------------------------------------------
    -- 3. Remove old repeated customization options/groups
    ------------------------------------------------------------
    DELETE co
    FROM CustomizationOptions co
    INNER JOIN CustomizationGroups cg
        ON co.CustomizationGroupId = cg.CustomizationGroupId
    INNER JOIN MenuItems mi
        ON cg.MenuItemId = mi.MenuItemId
    INNER JOIN @TargetPackages tp
        ON mi.Name = tp.PackageName;

    DELETE cg
    FROM CustomizationGroups cg
    INNER JOIN MenuItems mi
        ON cg.MenuItemId = mi.MenuItemId
    INNER JOIN @TargetPackages tp
        ON mi.Name = tp.PackageName;

    ------------------------------------------------------------
    -- 4. Recreate standard catering option groups
    ------------------------------------------------------------
    INSERT INTO CustomizationGroups
    (
        MenuItemId,
        GroupName,
        SelectionType,
        IsRequired,
        MinSelection,
        MaxSelection,
        DisplayOrder
    )
    SELECT
        mi.MenuItemId,
        groups.GroupName,
        groups.SelectionType,
        groups.IsRequired,
        groups.MinSelection,
        groups.MaxSelection,
        groups.DisplayOrder
    FROM MenuItems mi
    INNER JOIN @TargetPackages tp
        ON mi.Name = tp.PackageName
    CROSS APPLY
    (
        VALUES
        ('Starter Selection', 'Multiple', 1, 1, 3, 1),
        ('Main Course Selection', 'Multiple', 1, 1, 3, 2),
        ('Side Dish Selection', 'Multiple', 1, 1, 3, 3),
        ('Dessert Selection', 'Multiple', 1, 1, 3, 4),
        ('Drink Package', 'Single', 1, 1, 1, 5),
        ('Service Style', 'Single', 1, 1, 1, 6)
    ) AS groups(GroupName, SelectionType, IsRequired, MinSelection, MaxSelection, DisplayOrder)
    WHERE mi.IsAvailable = 1;

    ------------------------------------------------------------
    -- 5. Unique options for each caterer/package
    ------------------------------------------------------------
    DECLARE @Options TABLE
    (
        PackageName NVARCHAR(150),
        GroupName NVARCHAR(100),
        OptionName NVARCHAR(200),
        PriceChange DECIMAL(10,2),
        IsDefault BIT,
        DisplayOrder INT
    );

    INSERT INTO @Options
    (PackageName, GroupName, OptionName, PriceChange, IsDefault, DisplayOrder)
    VALUES

    ------------------------------------------------------------
    -- Azure Plate Company
    ------------------------------------------------------------
    ('Azure Mediterranean Event Package', 'Starter Selection', 'Aegean Artichoke Tartlets', 0.00, 1, 1),
    ('Azure Mediterranean Event Package', 'Starter Selection', 'Sun-Dried Tomato Labneh Cups', 55.00, 0, 2),
    ('Azure Mediterranean Event Package', 'Starter Selection', 'Charred Aubergine Caviar Crostini', 80.00, 0, 3),

    ('Azure Mediterranean Event Package', 'Main Course Selection', 'Lemon Oregano Chicken Souvlaki', 0.00, 1, 1),
    ('Azure Mediterranean Event Package', 'Main Course Selection', 'Sea Bass with Caper Olive Relish', 210.00, 0, 2),
    ('Azure Mediterranean Event Package', 'Main Course Selection', 'Rosemary Lamb Kofta Skewers', 165.00, 0, 3),

    ('Azure Mediterranean Event Package', 'Side Dish Selection', 'Olive Oil Baby Potatoes', 0.00, 1, 1),
    ('Azure Mediterranean Event Package', 'Side Dish Selection', 'Herbed Bulgur with Pomegranate', 45.00, 0, 2),
    ('Azure Mediterranean Event Package', 'Side Dish Selection', 'Zucchini Ribbon Salad', 65.00, 0, 3),

    ('Azure Mediterranean Event Package', 'Dessert Selection', 'Orange Blossom Revani Squares', 0.00, 1, 1),
    ('Azure Mediterranean Event Package', 'Dessert Selection', 'Fig Mascarpone Tartlets', 70.00, 0, 2),
    ('Azure Mediterranean Event Package', 'Dessert Selection', 'Almond Semolina Petit Cakes', 60.00, 0, 3),

    ('Azure Mediterranean Event Package', 'Drink Package', 'Cucumber Mint Ayran Station', 0.00, 1, 1),
    ('Azure Mediterranean Event Package', 'Drink Package', 'Pomegranate Spritz Bar', 120.00, 0, 2),
    ('Azure Mediterranean Event Package', 'Drink Package', 'Iced Sage Lemonade Service', 95.00, 0, 3),

    ('Azure Mediterranean Event Package', 'Service Style', 'Azure Coastal Buffet', 0.00, 1, 1),
    ('Azure Mediterranean Event Package', 'Service Style', 'Azure Mezze Table Service', 180.00, 0, 2),
    ('Azure Mediterranean Event Package', 'Service Style', 'Azure Terrace Plated Service', 280.00, 0, 3),

    ------------------------------------------------------------
    -- Bosphorus Table
    ------------------------------------------------------------
    ('Bosphorus Seafood Reception Package', 'Starter Selection', 'Chilled Shrimp Cucumber Cups', 0.00, 1, 1),
    ('Bosphorus Seafood Reception Package', 'Starter Selection', 'Smoked Mackerel Rye Bites', 75.00, 0, 2),
    ('Bosphorus Seafood Reception Package', 'Starter Selection', 'Crab Dill Mini Tartlets', 130.00, 0, 3),

    ('Bosphorus Seafood Reception Package', 'Main Course Selection', 'Black Sea Salmon Fillet', 0.00, 1, 1),
    ('Bosphorus Seafood Reception Package', 'Main Course Selection', 'Saffron Mussel Pilaf Bowls', 170.00, 0, 2),
    ('Bosphorus Seafood Reception Package', 'Main Course Selection', 'Lobster Butter Sea Bass', 340.00, 0, 3),

    ('Bosphorus Seafood Reception Package', 'Side Dish Selection', 'Fennel Citrus Salad', 0.00, 1, 1),
    ('Bosphorus Seafood Reception Package', 'Side Dish Selection', 'Sesame Green Beans', 55.00, 0, 2),
    ('Bosphorus Seafood Reception Package', 'Side Dish Selection', 'Lemon Herb Couscous', 65.00, 0, 3),

    ('Bosphorus Seafood Reception Package', 'Dessert Selection', 'Sea Salt Caramel Eclairs', 0.00, 1, 1),
    ('Bosphorus Seafood Reception Package', 'Dessert Selection', 'Lemon Posset Cups', 70.00, 0, 2),
    ('Bosphorus Seafood Reception Package', 'Dessert Selection', 'Pistachio Rose Meringues', 90.00, 0, 3),

    ('Bosphorus Seafood Reception Package', 'Drink Package', 'Elderflower Tonic Service', 0.00, 1, 1),
    ('Bosphorus Seafood Reception Package', 'Drink Package', 'Citrus Marine Mocktail Bar', 140.00, 0, 2),
    ('Bosphorus Seafood Reception Package', 'Drink Package', 'Sparkling Mineral Pairing', 85.00, 0, 3),

    ('Bosphorus Seafood Reception Package', 'Service Style', 'Bosphorus Pier Buffet', 0.00, 1, 1),
    ('Bosphorus Seafood Reception Package', 'Service Style', 'Bosphorus Yacht Canape Pass', 220.00, 0, 2),
    ('Bosphorus Seafood Reception Package', 'Service Style', 'Bosphorus Silver Plated Service', 320.00, 0, 3),

    ------------------------------------------------------------
    -- Etoile Events Catering
    ------------------------------------------------------------
    ('Etoile Cocktail Reception Package', 'Starter Selection', 'Goat Cheese Chive Profiteroles', 0.00, 1, 1),
    ('Etoile Cocktail Reception Package', 'Starter Selection', 'Duck Rillette Brioche Coins', 115.00, 0, 2),
    ('Etoile Cocktail Reception Package', 'Starter Selection', 'Pear Walnut Endive Boats', 65.00, 0, 3),

    ('Etoile Cocktail Reception Package', 'Main Course Selection', 'Mini Beef Bourguignon Cups', 0.00, 1, 1),
    ('Etoile Cocktail Reception Package', 'Main Course Selection', 'Truffle Chicken Vol-au-Vent', 155.00, 0, 2),
    ('Etoile Cocktail Reception Package', 'Main Course Selection', 'Seared Tuna Sesame Bites', 220.00, 0, 3),

    ('Etoile Cocktail Reception Package', 'Side Dish Selection', 'Parmesan Polenta Cubes', 0.00, 1, 1),
    ('Etoile Cocktail Reception Package', 'Side Dish Selection', 'Asparagus Almond Spears', 70.00, 0, 2),
    ('Etoile Cocktail Reception Package', 'Side Dish Selection', 'Rosemary Potato Galettes', 55.00, 0, 3),

    ('Etoile Cocktail Reception Package', 'Dessert Selection', 'Raspberry Opera Petit Fours', 0.00, 1, 1),
    ('Etoile Cocktail Reception Package', 'Dessert Selection', 'Champagne Grape Panna Cotta', 95.00, 0, 2),
    ('Etoile Cocktail Reception Package', 'Dessert Selection', 'Hazelnut Paris-Brest Bites', 85.00, 0, 3),

    ('Etoile Cocktail Reception Package', 'Drink Package', 'Lavender Citrus Mocktail Trays', 0.00, 1, 1),
    ('Etoile Cocktail Reception Package', 'Drink Package', 'French Orchard Spritz Service', 135.00, 0, 2),
    ('Etoile Cocktail Reception Package', 'Drink Package', 'Etoile Herbal Cooler Bar', 105.00, 0, 3),

    ('Etoile Cocktail Reception Package', 'Service Style', 'Etoile Standing Reception', 0.00, 1, 1),
    ('Etoile Cocktail Reception Package', 'Service Style', 'Etoile Passed Canape Service', 210.00, 0, 2),
    ('Etoile Cocktail Reception Package', 'Service Style', 'Etoile Salon Presentation', 300.00, 0, 3),

    ------------------------------------------------------------
    -- Golden Apron Events
    ------------------------------------------------------------
    ('Golden Apron Family Celebration Buffet', 'Starter Selection', 'Roasted Pepper Feta Pinwheels', 0.00, 1, 1),
    ('Golden Apron Family Celebration Buffet', 'Starter Selection', 'Mini Spinach Borek Parcels', 55.00, 0, 2),
    ('Golden Apron Family Celebration Buffet', 'Starter Selection', 'Honey Mustard Chicken Skewers', 90.00, 0, 3),

    ('Golden Apron Family Celebration Buffet', 'Main Course Selection', 'Apricot Glazed Roast Turkey', 0.00, 1, 1),
    ('Golden Apron Family Celebration Buffet', 'Main Course Selection', 'Braised Beef with Garden Herbs', 170.00, 0, 2),
    ('Golden Apron Family Celebration Buffet', 'Main Course Selection', 'Creamy Mushroom Chicken Bake', 120.00, 0, 3),

    ('Golden Apron Family Celebration Buffet', 'Side Dish Selection', 'Buttered Sweet Corn Salad', 0.00, 1, 1),
    ('Golden Apron Family Celebration Buffet', 'Side Dish Selection', 'Garlic Herb Roast Potatoes', 45.00, 0, 2),
    ('Golden Apron Family Celebration Buffet', 'Side Dish Selection', 'Warm Couscous Vegetable Bowl', 55.00, 0, 3),

    ('Golden Apron Family Celebration Buffet', 'Dessert Selection', 'Caramel Apple Crumble Cups', 0.00, 1, 1),
    ('Golden Apron Family Celebration Buffet', 'Dessert Selection', 'Vanilla Custard Berry Pots', 65.00, 0, 2),
    ('Golden Apron Family Celebration Buffet', 'Dessert Selection', 'Cinnamon Walnut Cake Slices', 55.00, 0, 3),

    ('Golden Apron Family Celebration Buffet', 'Drink Package', 'Homemade Berry Iced Tea', 0.00, 1, 1),
    ('Golden Apron Family Celebration Buffet', 'Drink Package', 'Apple Mint Cooler Service', 80.00, 0, 2),
    ('Golden Apron Family Celebration Buffet', 'Drink Package', 'Family Lemonade Dispensers', 60.00, 0, 3),

    ('Golden Apron Family Celebration Buffet', 'Service Style', 'Golden Family Buffet', 0.00, 1, 1),
    ('Golden Apron Family Celebration Buffet', 'Service Style', 'Golden Warm Tray Service', 130.00, 0, 2),
    ('Golden Apron Family Celebration Buffet', 'Service Style', 'Golden Celebration Table Setup', 220.00, 0, 3),

    ------------------------------------------------------------
    -- Grand Saffron Catering
    ------------------------------------------------------------
    ('Grand Saffron Ottoman Celebration Package', 'Starter Selection', 'Saffron Lentil Soup Cups', 0.00, 1, 1),
    ('Grand Saffron Ottoman Celebration Package', 'Starter Selection', 'Walnut Circassian Chicken Spoons', 95.00, 0, 2),
    ('Grand Saffron Ottoman Celebration Package', 'Starter Selection', 'Stuffed Vine Leaf Towers', 70.00, 0, 3),

    ('Grand Saffron Ottoman Celebration Package', 'Main Course Selection', 'Pomegranate Glazed Lamb Tandır', 0.00, 1, 1),
    ('Grand Saffron Ottoman Celebration Package', 'Main Course Selection', 'Ottoman Almond Chicken Pilaf', 135.00, 0, 2),
    ('Grand Saffron Ottoman Celebration Package', 'Main Course Selection', 'Royal Beef Hunkar Begendi', 220.00, 0, 3),

    ('Grand Saffron Ottoman Celebration Package', 'Side Dish Selection', 'Saffron Rice with Currants', 0.00, 1, 1),
    ('Grand Saffron Ottoman Celebration Package', 'Side Dish Selection', 'Charred Eggplant Yoghurt Salad', 60.00, 0, 2),
    ('Grand Saffron Ottoman Celebration Package', 'Side Dish Selection', 'Sumac Onion Parsley Plate', 40.00, 0, 3),

    ('Grand Saffron Ottoman Celebration Package', 'Dessert Selection', 'Pistachio Palace Baklava', 0.00, 1, 1),
    ('Grand Saffron Ottoman Celebration Package', 'Dessert Selection', 'Rose Milk Pudding Cups', 65.00, 0, 2),
    ('Grand Saffron Ottoman Celebration Package', 'Dessert Selection', 'Clotted Cream Semolina Bites', 75.00, 0, 3),

    ('Grand Saffron Ottoman Celebration Package', 'Drink Package', 'Tamarind Sherbet Service', 0.00, 1, 1),
    ('Grand Saffron Ottoman Celebration Package', 'Drink Package', 'Ottoman Rose Cooler Bar', 95.00, 0, 2),
    ('Grand Saffron Ottoman Celebration Package', 'Drink Package', 'Saffron Spiced Lemonade', 110.00, 0, 3),

    ('Grand Saffron Ottoman Celebration Package', 'Service Style', 'Grand Saffron Banquet Buffet', 0.00, 1, 1),
    ('Grand Saffron Ottoman Celebration Package', 'Service Style', 'Ottoman Courtyard Family Service', 190.00, 0, 2),
    ('Grand Saffron Ottoman Celebration Package', 'Service Style', 'Royal Ottoman Plated Service', 320.00, 0, 3),

    ------------------------------------------------------------
    -- Luna Banquet House
    ------------------------------------------------------------
    ('Luna Corporate Lunch Package', 'Starter Selection', 'Executive Lentil Cappuccino Cups', 0.00, 1, 1),
    ('Luna Corporate Lunch Package', 'Starter Selection', 'Avocado Chickpea Toast Bites', 60.00, 0, 2),
    ('Luna Corporate Lunch Package', 'Starter Selection', 'Smoked Turkey Mini Wraps', 75.00, 0, 3),

    ('Luna Corporate Lunch Package', 'Main Course Selection', 'Boardroom Grilled Chicken Plate', 0.00, 1, 1),
    ('Luna Corporate Lunch Package', 'Main Course Selection', 'Teriyaki Beef Rice Bowls', 140.00, 0, 2),
    ('Luna Corporate Lunch Package', 'Main Course Selection', 'Lemon Thyme Salmon Lunch Box', 210.00, 0, 3),

    ('Luna Corporate Lunch Package', 'Side Dish Selection', 'Quinoa Office Salad', 0.00, 1, 1),
    ('Luna Corporate Lunch Package', 'Side Dish Selection', 'Roasted Broccoli Almond Tray', 55.00, 0, 2),
    ('Luna Corporate Lunch Package', 'Side Dish Selection', 'Mini Potato Herb Pots', 45.00, 0, 3),

    ('Luna Corporate Lunch Package', 'Dessert Selection', 'Espresso Brownie Squares', 0.00, 1, 1),
    ('Luna Corporate Lunch Package', 'Dessert Selection', 'Lemon Cheesecake Cubes', 60.00, 0, 2),
    ('Luna Corporate Lunch Package', 'Dessert Selection', 'Coconut Chia Dessert Cups', 55.00, 0, 3),

    ('Luna Corporate Lunch Package', 'Drink Package', 'Still Water Meeting Pack', 0.00, 1, 1),
    ('Luna Corporate Lunch Package', 'Drink Package', 'Cold Brew Coffee Station', 90.00, 0, 2),
    ('Luna Corporate Lunch Package', 'Drink Package', 'Corporate Fresh Juice Set', 110.00, 0, 3),

    ('Luna Corporate Lunch Package', 'Service Style', 'Luna Office Drop-Off', 0.00, 1, 1),
    ('Luna Corporate Lunch Package', 'Service Style', 'Luna Meeting Room Buffet', 120.00, 0, 2),
    ('Luna Corporate Lunch Package', 'Service Style', 'Luna Executive Lunch Service', 240.00, 0, 3),

    ------------------------------------------------------------
    -- Maison Elise Catering
    ------------------------------------------------------------
    ('Maison Elise Wedding Dinner Package', 'Starter Selection', 'Brie Fig Vol-au-Vent', 0.00, 1, 1),
    ('Maison Elise Wedding Dinner Package', 'Starter Selection', 'Champagne Pear Salad Cups', 85.00, 0, 2),
    ('Maison Elise Wedding Dinner Package', 'Starter Selection', 'Smoked Duck Cherry Canapes', 140.00, 0, 3),

    ('Maison Elise Wedding Dinner Package', 'Main Course Selection', 'Tarragon Cream Chicken Supreme', 0.00, 1, 1),
    ('Maison Elise Wedding Dinner Package', 'Main Course Selection', 'Burgundy Braised Beef Medallions', 240.00, 0, 2),
    ('Maison Elise Wedding Dinner Package', 'Main Course Selection', 'Dover Sole Almondine', 310.00, 0, 3),

    ('Maison Elise Wedding Dinner Package', 'Side Dish Selection', 'Dauphinoise Potato Gratin', 0.00, 1, 1),
    ('Maison Elise Wedding Dinner Package', 'Side Dish Selection', 'French Bean Hazelnut Bundles', 75.00, 0, 2),
    ('Maison Elise Wedding Dinner Package', 'Side Dish Selection', 'Butter Glazed Baby Carrots', 55.00, 0, 3),

    ('Maison Elise Wedding Dinner Package', 'Dessert Selection', 'Vanilla Mille-Feuille Slices', 0.00, 1, 1),
    ('Maison Elise Wedding Dinner Package', 'Dessert Selection', 'Strawberry Macaron Towers', 120.00, 0, 2),
    ('Maison Elise Wedding Dinner Package', 'Dessert Selection', 'Chocolate Praline Dome Cups', 140.00, 0, 3),

    ('Maison Elise Wedding Dinner Package', 'Drink Package', 'Maison Citrus Rose Punch', 0.00, 1, 1),
    ('Maison Elise Wedding Dinner Package', 'Drink Package', 'White Peach Mocktail Service', 130.00, 0, 2),
    ('Maison Elise Wedding Dinner Package', 'Drink Package', 'French Garden Cooler Bar', 110.00, 0, 3),

    ('Maison Elise Wedding Dinner Package', 'Service Style', 'Maison Classic Wedding Buffet', 0.00, 1, 1),
    ('Maison Elise Wedding Dinner Package', 'Service Style', 'Maison Elise Plated Dinner', 280.00, 0, 2),
    ('Maison Elise Wedding Dinner Package', 'Service Style', 'Maison Grand Reception Service', 420.00, 0, 3),

    ------------------------------------------------------------
    -- Noir Banquet Atelier
    ------------------------------------------------------------
    ('Noir Banquet Gala Dinner Package', 'Starter Selection', 'Black Truffle Mushroom Tartlets', 0.00, 1, 1),
    ('Noir Banquet Gala Dinner Package', 'Starter Selection', 'Charcoal Brioche Salmon Bites', 135.00, 0, 2),
    ('Noir Banquet Gala Dinner Package', 'Starter Selection', 'Gold Beet Carpaccio Plates', 85.00, 0, 3),

    ('Noir Banquet Gala Dinner Package', 'Main Course Selection', 'Noir Peppercorn Beef Tenderloin', 0.00, 1, 1),
    ('Noir Banquet Gala Dinner Package', 'Main Course Selection', 'Black Garlic Glazed Chicken', 165.00, 0, 2),
    ('Noir Banquet Gala Dinner Package', 'Main Course Selection', 'Miso Butter Cod Loin', 270.00, 0, 3),

    ('Noir Banquet Gala Dinner Package', 'Side Dish Selection', 'Charred Asparagus with Sesame', 0.00, 1, 1),
    ('Noir Banquet Gala Dinner Package', 'Side Dish Selection', 'Black Rice Pilaf with Herbs', 70.00, 0, 2),
    ('Noir Banquet Gala Dinner Package', 'Side Dish Selection', 'Smoked Potato Puree Rosettes', 90.00, 0, 3),

    ('Noir Banquet Gala Dinner Package', 'Dessert Selection', 'Dark Velvet Chocolate Cubes', 0.00, 1, 1),
    ('Noir Banquet Gala Dinner Package', 'Dessert Selection', 'Blackcurrant Panna Cotta Glasses', 95.00, 0, 2),
    ('Noir Banquet Gala Dinner Package', 'Dessert Selection', 'Espresso Gold Leaf Tiramisu', 135.00, 0, 3),

    ('Noir Banquet Gala Dinner Package', 'Drink Package', 'Noir Blackberry Cooler', 0.00, 1, 1),
    ('Noir Banquet Gala Dinner Package', 'Drink Package', 'Smoked Citrus Mocktail Bar', 150.00, 0, 2),
    ('Noir Banquet Gala Dinner Package', 'Drink Package', 'Midnight Mint Tonic Service', 120.00, 0, 3),

    ('Noir Banquet Gala Dinner Package', 'Service Style', 'Noir Formal Buffet', 0.00, 1, 1),
    ('Noir Banquet Gala Dinner Package', 'Service Style', 'Noir Gala Plated Service', 320.00, 0, 2),
    ('Noir Banquet Gala Dinner Package', 'Service Style', 'Noir Black-Tie Presentation', 460.00, 0, 3),

    ------------------------------------------------------------
    -- Opal Garden Catering
    ------------------------------------------------------------
    ('Opal Garden Vegetarian Package', 'Starter Selection', 'Pea Mint Garden Veloute', 0.00, 1, 1),
    ('Opal Garden Vegetarian Package', 'Starter Selection', 'Beetroot Walnut Tartlets', 60.00, 0, 2),
    ('Opal Garden Vegetarian Package', 'Starter Selection', 'Cucumber Dill Yoghurt Cups', 45.00, 0, 3),

    ('Opal Garden Vegetarian Package', 'Main Course Selection', 'Wild Mushroom Barley Risotto', 0.00, 1, 1),
    ('Opal Garden Vegetarian Package', 'Main Course Selection', 'Stuffed Courgette with Herbed Rice', 90.00, 0, 2),
    ('Opal Garden Vegetarian Package', 'Main Course Selection', 'Roasted Cauliflower Tahini Steaks', 110.00, 0, 3),

    ('Opal Garden Vegetarian Package', 'Side Dish Selection', 'Baby Spinach Citrus Bowl', 0.00, 1, 1),
    ('Opal Garden Vegetarian Package', 'Side Dish Selection', 'Grilled Halloumi Herb Plate', 80.00, 0, 2),
    ('Opal Garden Vegetarian Package', 'Side Dish Selection', 'Carrot Ginger Couscous', 55.00, 0, 3),

    ('Opal Garden Vegetarian Package', 'Dessert Selection', 'Matcha Pear Verrines', 0.00, 1, 1),
    ('Opal Garden Vegetarian Package', 'Dessert Selection', 'Opal Pistachio Date Bites', 65.00, 0, 2),
    ('Opal Garden Vegetarian Package', 'Dessert Selection', 'Lavender Honey Cakelets', 75.00, 0, 3),

    ('Opal Garden Vegetarian Package', 'Drink Package', 'Garden Basil Lemonade', 0.00, 1, 1),
    ('Opal Garden Vegetarian Package', 'Drink Package', 'Green Apple Mint Spritz', 90.00, 0, 2),
    ('Opal Garden Vegetarian Package', 'Drink Package', 'Cucumber Elderflower Cooler', 105.00, 0, 3),

    ('Opal Garden Vegetarian Package', 'Service Style', 'Opal Garden Buffet', 0.00, 1, 1),
    ('Opal Garden Vegetarian Package', 'Service Style', 'Opal Botanical Table Service', 160.00, 0, 2),
    ('Opal Garden Vegetarian Package', 'Service Style', 'Opal Greenhouse Presentation', 260.00, 0, 3),

    ------------------------------------------------------------
    -- Pearl Feast Studio
    ------------------------------------------------------------
    ('Pearl Feast Premium Brunch Package', 'Starter Selection', 'Mini Croissant Smoked Turkey Bites', 0.00, 1, 1),
    ('Pearl Feast Premium Brunch Package', 'Starter Selection', 'Avocado Quail Egg Toasts', 85.00, 0, 2),
    ('Pearl Feast Premium Brunch Package', 'Starter Selection', 'Ricotta Honey Fig Spoons', 70.00, 0, 3),

    ('Pearl Feast Premium Brunch Package', 'Main Course Selection', 'Pearl Brioche French Toast Stack', 0.00, 1, 1),
    ('Pearl Feast Premium Brunch Package', 'Main Course Selection', 'Eggs Florentine Brunch Plates', 120.00, 0, 2),
    ('Pearl Feast Premium Brunch Package', 'Main Course Selection', 'Smoked Salmon Bagel Boards', 180.00, 0, 3),

    ('Pearl Feast Premium Brunch Package', 'Side Dish Selection', 'Greek Yoghurt Granola Cups', 0.00, 1, 1),
    ('Pearl Feast Premium Brunch Package', 'Side Dish Selection', 'Breakfast Potato Herb Skillet', 45.00, 0, 2),
    ('Pearl Feast Premium Brunch Package', 'Side Dish Selection', 'Seasonal Fruit Pearl Platters', 65.00, 0, 3),

    ('Pearl Feast Premium Brunch Package', 'Dessert Selection', 'Mini Pancake Berry Towers', 0.00, 1, 1),
    ('Pearl Feast Premium Brunch Package', 'Dessert Selection', 'Pearl Cream Profiteroles', 75.00, 0, 2),
    ('Pearl Feast Premium Brunch Package', 'Dessert Selection', 'Citrus Almond Tea Cakes', 60.00, 0, 3),

    ('Pearl Feast Premium Brunch Package', 'Drink Package', 'Fresh Orange Juice Carafes', 0.00, 1, 1),
    ('Pearl Feast Premium Brunch Package', 'Drink Package', 'Pearl Iced Coffee Bar', 100.00, 0, 2),
    ('Pearl Feast Premium Brunch Package', 'Drink Package', 'Strawberry Basil Mocktail Brunch', 120.00, 0, 3),

    ('Pearl Feast Premium Brunch Package', 'Service Style', 'Pearl Brunch Buffet', 0.00, 1, 1),
    ('Pearl Feast Premium Brunch Package', 'Service Style', 'Pearl Morning Table Service', 150.00, 0, 2),
    ('Pearl Feast Premium Brunch Package', 'Service Style', 'Pearl Premium Brunch Display', 250.00, 0, 3),

    ------------------------------------------------------------
    -- Velvet Fork Catering
    ------------------------------------------------------------
    ('Velvet Fork Executive Dinner Package', 'Starter Selection', 'Velvet Pumpkin Sage Soup', 0.00, 1, 1),
    ('Velvet Fork Executive Dinner Package', 'Starter Selection', 'Blue Cheese Pear Tartlets', 85.00, 0, 2),
    ('Velvet Fork Executive Dinner Package', 'Starter Selection', 'Beef Carpaccio Rocket Rolls', 145.00, 0, 3),

    ('Velvet Fork Executive Dinner Package', 'Main Course Selection', 'Velvet Red Wine Beef Cheeks', 0.00, 1, 1),
    ('Velvet Fork Executive Dinner Package', 'Main Course Selection', 'Maple Dijon Duck Breast', 230.00, 0, 2),
    ('Velvet Fork Executive Dinner Package', 'Main Course Selection', 'Herb Butter Halibut Fillet', 280.00, 0, 3),

    ('Velvet Fork Executive Dinner Package', 'Side Dish Selection', 'Silken Potato Mousseline', 0.00, 1, 1),
    ('Velvet Fork Executive Dinner Package', 'Side Dish Selection', 'Charred Broccolini Almond Dust', 70.00, 0, 2),
    ('Velvet Fork Executive Dinner Package', 'Side Dish Selection', 'Wild Rice Cranberry Pilaf', 85.00, 0, 3),

    ('Velvet Fork Executive Dinner Package', 'Dessert Selection', 'Velvet Chocolate Ganache Slices', 0.00, 1, 1),
    ('Velvet Fork Executive Dinner Package', 'Dessert Selection', 'Pear Almond Frangipane Tartlets', 90.00, 0, 2),
    ('Velvet Fork Executive Dinner Package', 'Dessert Selection', 'Espresso Mascarpone Glasses', 95.00, 0, 3),

    ('Velvet Fork Executive Dinner Package', 'Drink Package', 'Velvet Citrus Cooler Service', 0.00, 1, 1),
    ('Velvet Fork Executive Dinner Package', 'Drink Package', 'Executive Blackberry Mocktail Bar', 130.00, 0, 2),
    ('Velvet Fork Executive Dinner Package', 'Drink Package', 'Ginger Pear Sparkling Service', 115.00, 0, 3),

    ('Velvet Fork Executive Dinner Package', 'Service Style', 'Velvet Executive Buffet', 0.00, 1, 1),
    ('Velvet Fork Executive Dinner Package', 'Service Style', 'Velvet Boardroom Plated Service', 280.00, 0, 2),
    ('Velvet Fork Executive Dinner Package', 'Service Style', 'Velvet Private Dining Setup', 420.00, 0, 3);

    ------------------------------------------------------------
    -- 6. Insert unique options
    ------------------------------------------------------------
    INSERT INTO CustomizationOptions
    (
        CustomizationGroupId,
        OptionName,
        PriceChange,
        IsDefault,
        IsAvailable,
        DisplayOrder
    )
    SELECT
        cg.CustomizationGroupId,
        o.OptionName,
        o.PriceChange,
        o.IsDefault,
        1,
        o.DisplayOrder
    FROM @Options o
    INNER JOIN MenuItems mi
        ON o.PackageName = mi.Name
    INNER JOIN CustomizationGroups cg
        ON cg.MenuItemId = mi.MenuItemId
        AND cg.GroupName = o.GroupName
    WHERE mi.IsAvailable = 1;

    COMMIT TRANSACTION;

    ------------------------------------------------------------
    -- 7. Verification: active package option list
    ------------------------------------------------------------
    SELECT
        cp.BrandName,
        mi.Name AS PackageName,
        cg.GroupName,
        co.OptionName,
        co.PriceChange,
        co.IsDefault
    FROM MenuItems mi
    INNER JOIN CatererProfiles cp
        ON mi.CatererProfileId = cp.CatererProfileId
    INNER JOIN CustomizationGroups cg
        ON mi.MenuItemId = cg.MenuItemId
    INNER JOIN CustomizationOptions co
        ON cg.CustomizationGroupId = co.CustomizationGroupId
    INNER JOIN @TargetPackages tp
        ON mi.Name = tp.PackageName
    WHERE mi.IsAvailable = 1
    ORDER BY
        cp.BrandName,
        mi.Name,
        cg.DisplayOrder,
        co.DisplayOrder;

    ------------------------------------------------------------
    -- 8. Verification: should return no duplicate option names
    ------------------------------------------------------------
    SELECT
        co.OptionName,
        COUNT(*) AS DuplicateCount
    FROM MenuItems mi
    INNER JOIN CustomizationGroups cg
        ON mi.MenuItemId = cg.MenuItemId
    INNER JOIN CustomizationOptions co
        ON cg.CustomizationGroupId = co.CustomizationGroupId
    INNER JOIN @TargetPackages tp
        ON mi.Name = tp.PackageName
    WHERE mi.IsAvailable = 1
    GROUP BY co.OptionName
    HAVING COUNT(*) > 1
    ORDER BY co.OptionName;

END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
    BEGIN
        ROLLBACK TRANSACTION;
    END;

    DECLARE @ErrorMessage NVARCHAR(4000);
    SET @ErrorMessage = ERROR_MESSAGE();

    THROW 50099, @ErrorMessage, 1;
END CATCH;
GO
