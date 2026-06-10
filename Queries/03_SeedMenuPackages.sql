USE VelsoirLeGoutDB;
GO

DECLARE @Packages TABLE
(
    BrandName NVARCHAR(150),
    PackageName NVARCHAR(150),
    PackageDescription NVARCHAR(1000),
    BasePrice DECIMAL(10,2),
    MinimumOrderQuantity INT,
    ImagePath NVARCHAR(500)
);

INSERT INTO @Packages
(BrandName, PackageName, PackageDescription, BasePrice, MinimumOrderQuantity, ImagePath)
VALUES
(N'Azure Plate Company', N'Azure Mediterranean Event Package', N'A refined Mediterranean event package with coastal starters, elegant mains, fresh sides, dessert, drinks, and polished service.', 1050.00, 20, N'/uploads/caterers/azure-plate-company.png'),
(N'Bosphorus Table', N'Bosphorus Seafood Reception Package', N'A seafood-focused reception package for elegant events with fresh starters, premium seafood mains, drinks, and formal service.', 1650.00, 25, N'/uploads/caterers/bosphorus-table.png'),
(N'Etoile Events Catering', N'Etoile Cocktail Reception Package', N'A Parisian cocktail reception package with refined bites, elegant mains, sides, desserts, drinks, and reception service.', 1100.00, 20, N'/uploads/caterers/etoile-events-catering.png'),
(N'Golden Apron Events', N'Golden Apron Family Celebration Buffet', N'A warm yet premium celebration buffet with family-style dishes, elegant sides, desserts, drinks, and buffet service.', 950.00, 20, N'/uploads/caterers/golden-apron-events.png'),
(N'Grand Saffron Catering', N'Grand Saffron Ottoman Celebration Package', N'A grand Ottoman-inspired celebration package with regal starters, rich mains, traditional desserts, drinks, and banquet service.', 1250.00, 20, N'/uploads/caterers/grand-saffron-catering.png'),
(N'Luna Banquet House', N'Luna Corporate Lunch Package', N'A corporate lunch package designed for professional meetings, with starters, mains, practical sides, desserts, drinks, and service.', 850.00, 15, N'/uploads/caterers/luna-banquet-house.png'),
(N'Maison Elise Catering', N'Maison Elise Wedding Dinner Package', N'A French-inspired wedding dinner package with refined starters, graceful mains, elegant sides, desserts, drinks, and plated service.', 1450.00, 25, N'/uploads/caterers/maison-elise-catering.png'),
(N'Noir Banquet Atelier', N'Noir Banquet Gala Dinner Package', N'A dramatic black-tie gala package with sophisticated starters, statement mains, formal sides, desserts, drinks, and atelier service.', 1550.00, 25, N'/uploads/caterers/noir-banquet-atelier.png'),
(N'Opal Garden Catering', N'Opal Garden Vegetarian Package', N'A botanical vegetarian event package with garden starters, vegetarian mains, fresh sides, desserts, drinks, and green service.', 900.00, 15, N'/uploads/caterers/opal-garden-catering.png'),
(N'Pearl Feast Studio', N'Pearl Feast Premium Brunch Package', N'A luminous premium brunch package with refined morning bites, brunch mains, sides, desserts, drinks, and premium display service.', 780.00, 15, N'/uploads/caterers/pearl-feast-studio.png'),
(N'Velvet Fork Catering', N'Velvet Fork Executive Dinner Package', N'An executive private dining package with rich starters, refined mains, elegant sides, desserts, drinks, and private service.', 1350.00, 20, N'/uploads/caterers/velvet-fork-catering.png');


INSERT INTO MenuItems
(CatererProfileId, Name, Description, BasePrice, MinimumOrderQuantity, ImagePath, IsAvailable, CreatedAt)
SELECT
    cp.CatererProfileId,
    p.PackageName,
    p.PackageDescription,
    p.BasePrice,
    p.MinimumOrderQuantity,
    p.ImagePath,
    1,
    GETDATE()
FROM @Packages p
INNER JOIN CatererProfiles cp
    ON p.BrandName = cp.BrandName;
GO
