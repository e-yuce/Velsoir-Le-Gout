USE VelsoirLeGoutDB;
GO

INSERT INTO Roles (Name)
VALUES ('Admin'), ('Caterer'), ('User');
GO

DECLARE @AdminRoleId INT = (SELECT RoleId FROM Roles WHERE Name = 'Admin');
DECLARE @CatererRoleId INT = (SELECT RoleId FROM Roles WHERE Name = 'Caterer');
DECLARE @UserRoleId INT = (SELECT RoleId FROM Roles WHERE Name = 'User');

-- Login accounts:
-- Admin: admin@velsoir.com (set your own password hash)
-- User:  user@velsoir.com (set your own password hash)
-- Every caterer account: (set your own password hash)
-- Password hashes below are legacy SHA-256 hashes. Your AccountController fallback upgrades them after successful login.

INSERT INTO Users
(FullName, Email, PasswordHash, Phone, RoleId, CreatedAt, IsActive, Address, Latitude, Longitude, MaxDistanceKm)
VALUES
('Admin User', 'admin@velsoir.com', 'JAvlGPq9JyTdtvBO6x2llnRI1+gxwIyPqCKAn3THIKk=', '05000000000', @AdminRoleId, GETDATE(), 1, NULL, NULL, NULL, 200.00),
('Test Customer', 'user@velsoir.com', '5gbjiw2MGbJM8O44CBgxYup81j/3kS27IrXoAyhrREY=', '05000000002', @UserRoleId, GETDATE(), 1, N'Kızılay, Çankaya, Ankara, Türkiye', 39.9208000, 32.8541000, 200.00);
GO

DECLARE @CatererRoleId2 INT = (SELECT RoleId FROM Roles WHERE Name = 'Caterer');

INSERT INTO Users
(FullName, Email, PasswordHash, Phone, RoleId, CreatedAt, IsActive, Address, Latitude, Longitude, MaxDistanceKm)
VALUES
(N'Azure Plate Company', 'azureplate@velsoir.com', 'qYvqpzCvOQ62TF2OIS1W2h0QX0a/BxMPTGMrLDJHl18=', '05000000001', @CatererRoleId2, GETDATE(), 1, N'Hacı Bayram Mahallesi, Altındağ, Ankara, Türkiye', 39.9411000, 32.8602000, 200.00),
(N'Bosphorus Table', 'bosphorus@velsoir.com', 'qYvqpzCvOQ62TF2OIS1W2h0QX0a/BxMPTGMrLDJHl18=', '05000000002', @CatererRoleId2, GETDATE(), 1, N'Tunalı Hilmi Caddesi, Çankaya, Ankara, Türkiye', 39.9086000, 32.8597000, 200.00),
(N'Etoile Events Catering', 'etoile@velsoir.com', 'qYvqpzCvOQ62TF2OIS1W2h0QX0a/BxMPTGMrLDJHl18=', '05000000003', @CatererRoleId2, GETDATE(), 1, N'Eryaman Mahallesi, Etimesgut, Ankara, Türkiye', 39.9716000, 32.6317000, 200.00),
(N'Golden Apron Events', 'goldenapron@velsoir.com', 'qYvqpzCvOQ62TF2OIS1W2h0QX0a/BxMPTGMrLDJHl18=', '05000000004', @CatererRoleId2, GETDATE(), 1, N'Kalaba Mahallesi, Keçiören, Ankara, Türkiye', 39.9816000, 32.8663000, 200.00),
(N'Grand Saffron Catering', 'saffron@velsoir.com', 'qYvqpzCvOQ62TF2OIS1W2h0QX0a/BxMPTGMrLDJHl18=', '05000000005', @CatererRoleId2, GETDATE(), 1, N'Dikimevi, Mamak, Ankara, Türkiye', 39.9282000, 32.8838000, 200.00),
(N'Luna Banquet House', 'luna@velsoir.com', 'qYvqpzCvOQ62TF2OIS1W2h0QX0a/BxMPTGMrLDJHl18=', '05000000006', @CatererRoleId2, GETDATE(), 1, N'Merkez Mahallesi, Pursaklar, Ankara, Türkiye', 40.0395000, 32.8956000, 200.00),
(N'Maison Elise Catering', 'maisonelise@velsoir.com', 'qYvqpzCvOQ62TF2OIS1W2h0QX0a/BxMPTGMrLDJHl18=', '05000000007', @CatererRoleId2, GETDATE(), 1, N'Lale Meydanı, Sincan, Ankara, Türkiye', 39.9599000, 32.5849000, 200.00),
(N'Noir Banquet Atelier', 'noirbanquet@velsoir.com', 'qYvqpzCvOQ62TF2OIS1W2h0QX0a/BxMPTGMrLDJHl18=', '05000000008', @CatererRoleId2, GETDATE(), 1, N'Batıkent, Yenimahalle, Ankara, Türkiye', 39.9699000, 32.7304000, 200.00),
(N'Opal Garden Catering', 'opalgarden@velsoir.com', 'qYvqpzCvOQ62TF2OIS1W2h0QX0a/BxMPTGMrLDJHl18=', '05000000009', @CatererRoleId2, GETDATE(), 1, N'Atatürk Mahallesi, Kahramankazan, Ankara, Türkiye', 40.1659000, 32.6811000, 200.00),
(N'Pearl Feast Studio', 'pearl@velsoir.com', 'qYvqpzCvOQ62TF2OIS1W2h0QX0a/BxMPTGMrLDJHl18=', '05000000010', @CatererRoleId2, GETDATE(), 1, N'Soğuksu Caddesi, Kızılcahamam, Ankara, Türkiye', 40.4709000, 32.6506000, 200.00),
(N'Velvet Fork Catering', 'velvetfork@velsoir.com', 'qYvqpzCvOQ62TF2OIS1W2h0QX0a/BxMPTGMrLDJHl18=', '05000000011', @CatererRoleId2, GETDATE(), 1, N'Cumhuriyet Mahallesi, Polatlı, Ankara, Türkiye', 39.5842000, 32.1472000, 200.00);
GO

INSERT INTO CatererProfiles
(UserId, BrandName, Description, Address, Latitude, Longitude, ProfileImagePath, IsApproved)
SELECT UserId, N'Azure Plate Company', N'Mediterranean-inspired catering with coastal refinement, polished service, and elegant event packages.', N'Hacı Bayram Mahallesi, Altındağ, Ankara, Türkiye', 39.9411000, 32.8602000, N'/uploads/caterers/azure-plate-company.png', 1 FROM Users WHERE Email = 'azureplate@velsoir.com'
UNION ALL
SELECT UserId, N'Bosphorus Table', N'Seafood-focused reception catering with refined table service and sophisticated Turkish hospitality.', N'Tunalı Hilmi Caddesi, Çankaya, Ankara, Türkiye', 39.9086000, 32.8597000, N'/uploads/caterers/bosphorus-table.png', 1 FROM Users WHERE Email = 'bosphorus@velsoir.com'
UNION ALL
SELECT UserId, N'Etoile Events Catering', N'Parisian-style event catering for cocktail receptions, launches, and elegant evening gatherings.', N'Eryaman Mahallesi, Etimesgut, Ankara, Türkiye', 39.9716000, 32.6317000, N'/uploads/caterers/etoile-events-catering.png', 1 FROM Users WHERE Email = 'etoile@velsoir.com'
UNION ALL
SELECT UserId, N'Golden Apron Events', N'Warm but premium catering for family celebrations, refined buffets, and polished social events.', N'Kalaba Mahallesi, Keçiören, Ankara, Türkiye', 39.9816000, 32.8663000, N'/uploads/caterers/golden-apron-events.png', 1 FROM Users WHERE Email = 'goldenapron@velsoir.com'
UNION ALL
SELECT UserId, N'Grand Saffron Catering', N'Regal Ottoman-inspired catering with rich spices, classic dishes, and grand banquet presentation.', N'Dikimevi, Mamak, Ankara, Türkiye', 39.9282000, 32.8838000, N'/uploads/caterers/grand-saffron-catering.png', 1 FROM Users WHERE Email = 'saffron@velsoir.com'
UNION ALL
SELECT UserId, N'Luna Banquet House', N'Modern banquet and corporate lunch catering with efficient service and refined presentation.', N'Merkez Mahallesi, Pursaklar, Ankara, Türkiye', 40.0395000, 32.8956000, N'/uploads/caterers/luna-banquet-house.png', 1 FROM Users WHERE Email = 'luna@velsoir.com'
UNION ALL
SELECT UserId, N'Maison Elise Catering', N'French-inspired luxury catering for weddings, romantic dinners, and high-end private events.', N'Lale Meydanı, Sincan, Ankara, Türkiye', 39.9599000, 32.5849000, N'/uploads/caterers/maison-elise-catering.png', 1 FROM Users WHERE Email = 'maisonelise@velsoir.com'
UNION ALL
SELECT UserId, N'Noir Banquet Atelier', N'Black-tie gala catering with dramatic presentation, artistic menus, and formal banquet service.', N'Batıkent, Yenimahalle, Ankara, Türkiye', 39.9699000, 32.7304000, N'/uploads/caterers/noir-banquet-atelier.png', 1 FROM Users WHERE Email = 'noirbanquet@velsoir.com'
UNION ALL
SELECT UserId, N'Opal Garden Catering', N'Botanical and vegetarian-focused luxury catering for garden events and elegant outdoor receptions.', N'Atatürk Mahallesi, Kahramankazan, Ankara, Türkiye', 40.1659000, 32.6811000, N'/uploads/caterers/opal-garden-catering.png', 1 FROM Users WHERE Email = 'opalgarden@velsoir.com'
UNION ALL
SELECT UserId, N'Pearl Feast Studio', N'Luminous premium brunch and event catering with polished displays and refined morning menus.', N'Soğuksu Caddesi, Kızılcahamam, Ankara, Türkiye', 40.4709000, 32.6506000, N'/uploads/caterers/pearl-feast-studio.png', 1 FROM Users WHERE Email = 'pearl@velsoir.com'
UNION ALL
SELECT UserId, N'Velvet Fork Catering', N'Exclusive executive dinner catering with velvet-rich presentation and refined private dining packages.', N'Cumhuriyet Mahallesi, Polatlı, Ankara, Türkiye', 39.5842000, 32.1472000, N'/uploads/caterers/velvet-fork-catering.png', 1 FROM Users WHERE Email = 'velvetfork@velsoir.com';
GO
