USE VelsoirLeGoutDB;
GO

BEGIN TRY
    BEGIN TRANSACTION;

    DECLARE @UserRoleId INT = (SELECT RoleId FROM Roles WHERE Name = 'User');

    IF @UserRoleId IS NULL
    BEGIN
        THROW 50001, 'User role was not found.', 1;
    END;

    DECLARE @Reviews TABLE
    (
        BrandName NVARCHAR(150),
        Email NVARCHAR(150),
        FullName NVARCHAR(150),
        MenuRating INT,
        CatererRating INT,
        Comment NVARCHAR(1000)
    );

    INSERT INTO @Reviews
    (BrandName, Email, FullName, MenuRating, CatererRating, Comment)
    VALUES
(N'Azure Plate Company', N'elite.azureplatecompany.01@velsoir-demo.com', N'Charlotte Wellington', 5, 5, N'The service was exquisite; the lemon oregano chicken and Aegean artichoke tartlets gave the evening a thoroughly distinguished character.'),
(N'Azure Plate Company', N'elite.azureplatecompany.02@velsoir-demo.com', N'Sebastian Harrington', 5, 5, N'We found the lemon oregano chicken and Aegean artichoke tartlets splendid, and the presentation was worthy of a private club dining room.'),
(N'Azure Plate Company', N'elite.azureplatecompany.03@velsoir-demo.com', N'Victoria Beaumont', 5, 5, N'The staff moved with calm assurance, and the lemon oregano chicken and Aegean artichoke tartlets was impeccably composed from first plate to final service.'),
(N'Azure Plate Company', N'elite.azureplatecompany.04@velsoir-demo.com', N'Theodore Cavendish', 5, 5, N'A very refined experience; the lemon oregano chicken and Aegean artichoke tartlets felt beautifully measured and entirely suited to an elegant gathering.'),
(N'Azure Plate Company', N'elite.azureplatecompany.05@velsoir-demo.com', N'Isabella Fairfax', 5, 5, N'The menu was delivered with admirable poise. In particular, the lemon oregano chicken and Aegean artichoke tartlets was quietly magnificent.'),
(N'Azure Plate Company', N'elite.azureplatecompany.06@velsoir-demo.com', N'Edward Montgomery', 5, 5, N'Every detail felt deliberate. the lemon oregano chicken and Aegean artichoke tartlets was polished to a rare standard, and our guests spoke of it long after dinner.'),
(N'Azure Plate Company', N'elite.azureplatecompany.07@velsoir-demo.com', N'Genevieve Whitmore', 4, 5, N'The catering carried a contemporary aristocratic charm; the lemon oregano chicken and Aegean artichoke tartlets was graceful.'),
(N'Azure Plate Company', N'elite.azureplatecompany.08@velsoir-demo.com', N'Frederick Pembroke', 5, 5, N'A polished and dependable service. the lemon oregano chicken and Aegean artichoke tartlets arrived distinguished, beautifully timed, and gracefully presented.'),
(N'Azure Plate Company', N'elite.azureplatecompany.09@velsoir-demo.com', N'Arabella Ellington', 5, 4, N'The event felt elevated without being ostentatious. the lemon oregano chicken and Aegean artichoke tartlets was exceptionally refined.'),
(N'Azure Plate Company', N'elite.azureplatecompany.10@velsoir-demo.com', N'Julian Ashbourne', 5, 5, N'An excellent performance from kitchen to service floor; the lemon oregano chicken and Aegean artichoke tartlets was wonderfully balanced.'),
(N'Bosphorus Table', N'elite.bosphorustable.01@velsoir-demo.com', N'Sebastian Harrington', 5, 5, N'The service was splendid; the black sea salmon and chilled shrimp cups gave the evening a thoroughly distinguished character.'),
(N'Bosphorus Table', N'elite.bosphorustable.02@velsoir-demo.com', N'Victoria Beaumont', 5, 5, N'We found the black sea salmon and chilled shrimp cups impeccably composed, and the presentation was worthy of a private club dining room.'),
(N'Bosphorus Table', N'elite.bosphorustable.03@velsoir-demo.com', N'Theodore Cavendish', 5, 5, N'The staff moved with calm assurance, and the black sea salmon and chilled shrimp cups was beautifully measured from first plate to final service.'),
(N'Bosphorus Table', N'elite.bosphorustable.04@velsoir-demo.com', N'Isabella Fairfax', 5, 5, N'A very refined experience; the black sea salmon and chilled shrimp cups felt quietly magnificent and entirely suited to an elegant gathering.'),
(N'Bosphorus Table', N'elite.bosphorustable.05@velsoir-demo.com', N'Edward Montgomery', 5, 5, N'The menu was delivered with admirable poise. In particular, the black sea salmon and chilled shrimp cups was polished to a rare standard.'),
(N'Bosphorus Table', N'elite.bosphorustable.06@velsoir-demo.com', N'Genevieve Whitmore', 4, 5, N'Every detail felt deliberate. the black sea salmon and chilled shrimp cups was graceful, and our guests spoke of it long after dinner.'),
(N'Bosphorus Table', N'elite.bosphorustable.07@velsoir-demo.com', N'Frederick Pembroke', 5, 5, N'The catering carried a contemporary aristocratic charm; the black sea salmon and chilled shrimp cups was distinguished.'),
(N'Bosphorus Table', N'elite.bosphorustable.08@velsoir-demo.com', N'Arabella Ellington', 5, 4, N'A polished and dependable service. the black sea salmon and chilled shrimp cups arrived exceptionally refined, beautifully timed, and gracefully presented.'),
(N'Bosphorus Table', N'elite.bosphorustable.09@velsoir-demo.com', N'Julian Ashbourne', 5, 5, N'The event felt elevated without being ostentatious. the black sea salmon and chilled shrimp cups was wonderfully balanced.'),
(N'Bosphorus Table', N'elite.bosphorustable.10@velsoir-demo.com', N'Cecilia Wellington', 5, 5, N'An excellent performance from kitchen to service floor; the black sea salmon and chilled shrimp cups was memorable.'),
(N'Bosphorus Table', N'elite.bosphorustable.11@velsoir-demo.com', N'Augustus Harrington', 5, 5, N'The company produced a remarkably composed service, with the black sea salmon and chilled shrimp cups proving elegant beyond expectation.'),
(N'Etoile Events Catering', N'elite.etoileeventscatering.01@velsoir-demo.com', N'Victoria Beaumont', 5, 5, N'The service was impeccably composed; the truffle chicken vol-au-vent and raspberry opera petit fours gave the evening a thoroughly distinguished character.'),
(N'Etoile Events Catering', N'elite.etoileeventscatering.02@velsoir-demo.com', N'Theodore Cavendish', 5, 5, N'We found the truffle chicken vol-au-vent and raspberry opera petit fours beautifully measured, and the presentation was worthy of a private club dining room.'),
(N'Etoile Events Catering', N'elite.etoileeventscatering.03@velsoir-demo.com', N'Isabella Fairfax', 5, 5, N'The staff moved with calm assurance, and the truffle chicken vol-au-vent and raspberry opera petit fours was quietly magnificent from first plate to final service.'),
(N'Etoile Events Catering', N'elite.etoileeventscatering.04@velsoir-demo.com', N'Edward Montgomery', 5, 5, N'A very refined experience; the truffle chicken vol-au-vent and raspberry opera petit fours felt polished to a rare standard and entirely suited to an elegant gathering.'),
(N'Etoile Events Catering', N'elite.etoileeventscatering.05@velsoir-demo.com', N'Genevieve Whitmore', 4, 5, N'The menu was delivered with admirable poise. In particular, the truffle chicken vol-au-vent and raspberry opera petit fours was graceful.'),
(N'Etoile Events Catering', N'elite.etoileeventscatering.06@velsoir-demo.com', N'Frederick Pembroke', 5, 5, N'Every detail felt deliberate. the truffle chicken vol-au-vent and raspberry opera petit fours was distinguished, and our guests spoke of it long after dinner.'),
(N'Etoile Events Catering', N'elite.etoileeventscatering.07@velsoir-demo.com', N'Arabella Ellington', 5, 4, N'The catering carried a contemporary aristocratic charm; the truffle chicken vol-au-vent and raspberry opera petit fours was exceptionally refined.'),
(N'Etoile Events Catering', N'elite.etoileeventscatering.08@velsoir-demo.com', N'Julian Ashbourne', 5, 5, N'A polished and dependable service. the truffle chicken vol-au-vent and raspberry opera petit fours arrived wonderfully balanced, beautifully timed, and gracefully presented.'),
(N'Etoile Events Catering', N'elite.etoileeventscatering.09@velsoir-demo.com', N'Cecilia Wellington', 5, 5, N'The event felt elevated without being ostentatious. the truffle chicken vol-au-vent and raspberry opera petit fours was memorable.'),
(N'Etoile Events Catering', N'elite.etoileeventscatering.10@velsoir-demo.com', N'Augustus Harrington', 5, 5, N'An excellent performance from kitchen to service floor; the truffle chicken vol-au-vent and raspberry opera petit fours was elegant beyond expectation.'),
(N'Etoile Events Catering', N'elite.etoileeventscatering.11@velsoir-demo.com', N'Eleanor Beaumont', 5, 5, N'The company produced a remarkably composed service, with the truffle chicken vol-au-vent and raspberry opera petit fours proving superbly curated.'),
(N'Etoile Events Catering', N'elite.etoileeventscatering.12@velsoir-demo.com', N'Lucian Cavendish', 4, 5, N'Our guests were genuinely pleased; the truffle chicken vol-au-vent and raspberry opera petit fours was rather faultless and the service beautifully disciplined.'),
(N'Golden Apron Events', N'elite.goldenapronevents.01@velsoir-demo.com', N'Theodore Cavendish', 5, 5, N'The service was beautifully measured; the apricot glazed roast turkey and caramel apple crumble cups gave the evening a thoroughly distinguished character.'),
(N'Golden Apron Events', N'elite.goldenapronevents.02@velsoir-demo.com', N'Isabella Fairfax', 5, 5, N'We found the apricot glazed roast turkey and caramel apple crumble cups quietly magnificent, and the presentation was worthy of a private club dining room.'),
(N'Golden Apron Events', N'elite.goldenapronevents.03@velsoir-demo.com', N'Edward Montgomery', 5, 5, N'The staff moved with calm assurance, and the apricot glazed roast turkey and caramel apple crumble cups was polished to a rare standard from first plate to final service.'),
(N'Golden Apron Events', N'elite.goldenapronevents.04@velsoir-demo.com', N'Genevieve Whitmore', 4, 5, N'A very refined experience; the apricot glazed roast turkey and caramel apple crumble cups felt graceful and entirely suited to an elegant gathering.'),
(N'Golden Apron Events', N'elite.goldenapronevents.05@velsoir-demo.com', N'Frederick Pembroke', 5, 5, N'The menu was delivered with admirable poise. In particular, the apricot glazed roast turkey and caramel apple crumble cups was distinguished.'),
(N'Golden Apron Events', N'elite.goldenapronevents.06@velsoir-demo.com', N'Arabella Ellington', 5, 4, N'Every detail felt deliberate. the apricot glazed roast turkey and caramel apple crumble cups was exceptionally refined, and our guests spoke of it long after dinner.'),
(N'Golden Apron Events', N'elite.goldenapronevents.07@velsoir-demo.com', N'Julian Ashbourne', 5, 5, N'The catering carried a contemporary aristocratic charm; the apricot glazed roast turkey and caramel apple crumble cups was wonderfully balanced.'),
(N'Golden Apron Events', N'elite.goldenapronevents.08@velsoir-demo.com', N'Cecilia Wellington', 5, 5, N'A polished and dependable service. the apricot glazed roast turkey and caramel apple crumble cups arrived memorable, beautifully timed, and gracefully presented.'),
(N'Golden Apron Events', N'elite.goldenapronevents.09@velsoir-demo.com', N'Augustus Harrington', 5, 5, N'The event felt elevated without being ostentatious. the apricot glazed roast turkey and caramel apple crumble cups was elegant beyond expectation.'),
(N'Golden Apron Events', N'elite.goldenapronevents.10@velsoir-demo.com', N'Eleanor Beaumont', 5, 5, N'An excellent performance from kitchen to service floor; the apricot glazed roast turkey and caramel apple crumble cups was superbly curated.'),
(N'Golden Apron Events', N'elite.goldenapronevents.11@velsoir-demo.com', N'Lucian Cavendish', 4, 5, N'The company produced a remarkably composed service, with the apricot glazed roast turkey and caramel apple crumble cups proving rather faultless.'),
(N'Golden Apron Events', N'elite.goldenapronevents.12@velsoir-demo.com', N'Seraphina Fairfax', 5, 5, N'Our guests were genuinely pleased; the apricot glazed roast turkey and caramel apple crumble cups was admirably precise and the service beautifully disciplined.'),
(N'Golden Apron Events', N'elite.goldenapronevents.13@velsoir-demo.com', N'Benedict Montgomery', 5, 5, N'The entire arrangement was tasteful, assured, and calm. the apricot glazed roast turkey and caramel apple crumble cups was luxurious without excess.'),
(N'Grand Saffron Catering', N'elite.grandsaffroncatering.01@velsoir-demo.com', N'Isabella Fairfax', 5, 5, N'The service was quietly magnificent; the pomegranate glazed lamb tandır and pistachio palace baklava gave the evening a thoroughly distinguished character.'),
(N'Grand Saffron Catering', N'elite.grandsaffroncatering.02@velsoir-demo.com', N'Edward Montgomery', 5, 5, N'We found the pomegranate glazed lamb tandır and pistachio palace baklava polished to a rare standard, and the presentation was worthy of a private club dining room.'),
(N'Grand Saffron Catering', N'elite.grandsaffroncatering.03@velsoir-demo.com', N'Genevieve Whitmore', 4, 5, N'The staff moved with calm assurance, and the pomegranate glazed lamb tandır and pistachio palace baklava was graceful from first plate to final service.'),
(N'Grand Saffron Catering', N'elite.grandsaffroncatering.04@velsoir-demo.com', N'Frederick Pembroke', 5, 5, N'A very refined experience; the pomegranate glazed lamb tandır and pistachio palace baklava felt distinguished and entirely suited to an elegant gathering.'),
(N'Grand Saffron Catering', N'elite.grandsaffroncatering.05@velsoir-demo.com', N'Arabella Ellington', 5, 4, N'The menu was delivered with admirable poise. In particular, the pomegranate glazed lamb tandır and pistachio palace baklava was exceptionally refined.'),
(N'Grand Saffron Catering', N'elite.grandsaffroncatering.06@velsoir-demo.com', N'Julian Ashbourne', 5, 5, N'Every detail felt deliberate. the pomegranate glazed lamb tandır and pistachio palace baklava was wonderfully balanced, and our guests spoke of it long after dinner.'),
(N'Grand Saffron Catering', N'elite.grandsaffroncatering.07@velsoir-demo.com', N'Cecilia Wellington', 5, 5, N'The catering carried a contemporary aristocratic charm; the pomegranate glazed lamb tandır and pistachio palace baklava was memorable.'),
(N'Grand Saffron Catering', N'elite.grandsaffroncatering.08@velsoir-demo.com', N'Augustus Harrington', 5, 5, N'A polished and dependable service. the pomegranate glazed lamb tandır and pistachio palace baklava arrived elegant beyond expectation, beautifully timed, and gracefully presented.'),
(N'Grand Saffron Catering', N'elite.grandsaffroncatering.09@velsoir-demo.com', N'Eleanor Beaumont', 5, 5, N'The event felt elevated without being ostentatious. the pomegranate glazed lamb tandır and pistachio palace baklava was superbly curated.'),
(N'Grand Saffron Catering', N'elite.grandsaffroncatering.10@velsoir-demo.com', N'Lucian Cavendish', 4, 5, N'An excellent performance from kitchen to service floor; the pomegranate glazed lamb tandır and pistachio palace baklava was rather faultless.'),
(N'Grand Saffron Catering', N'elite.grandsaffroncatering.11@velsoir-demo.com', N'Seraphina Fairfax', 5, 5, N'The company produced a remarkably composed service, with the pomegranate glazed lamb tandır and pistachio palace baklava proving admirably precise.'),
(N'Grand Saffron Catering', N'elite.grandsaffroncatering.12@velsoir-demo.com', N'Benedict Montgomery', 5, 5, N'Our guests were genuinely pleased; the pomegranate glazed lamb tandır and pistachio palace baklava was luxurious without excess and the service beautifully disciplined.'),
(N'Grand Saffron Catering', N'elite.grandsaffroncatering.13@velsoir-demo.com', N'Ophelia Whitmore', 5, 5, N'The entire arrangement was tasteful, assured, and calm. the pomegranate glazed lamb tandır and pistachio palace baklava was delightfully poised.'),
(N'Grand Saffron Catering', N'elite.grandsaffroncatering.14@velsoir-demo.com', N'Maximilian Pembroke', 5, 4, N'A very high standard of catering. the pomegranate glazed lamb tandır and pistachio palace baklava felt strikingly tasteful and the staff were quietly attentive.'),
(N'Luna Banquet House', N'elite.lunabanquethouse.01@velsoir-demo.com', N'Edward Montgomery', 5, 5, N'The service was polished to a rare standard; the boardroom grilled chicken and espresso brownie squares gave the evening a thoroughly distinguished character.'),
(N'Luna Banquet House', N'elite.lunabanquethouse.02@velsoir-demo.com', N'Genevieve Whitmore', 4, 5, N'We found the boardroom grilled chicken and espresso brownie squares graceful, and the presentation was worthy of a private club dining room.'),
(N'Luna Banquet House', N'elite.lunabanquethouse.03@velsoir-demo.com', N'Frederick Pembroke', 5, 5, N'The staff moved with calm assurance, and the boardroom grilled chicken and espresso brownie squares was distinguished from first plate to final service.'),
(N'Luna Banquet House', N'elite.lunabanquethouse.04@velsoir-demo.com', N'Arabella Ellington', 5, 4, N'A very refined experience; the boardroom grilled chicken and espresso brownie squares felt exceptionally refined and entirely suited to an elegant gathering.'),
(N'Luna Banquet House', N'elite.lunabanquethouse.05@velsoir-demo.com', N'Julian Ashbourne', 5, 5, N'The menu was delivered with admirable poise. In particular, the boardroom grilled chicken and espresso brownie squares was wonderfully balanced.'),
(N'Luna Banquet House', N'elite.lunabanquethouse.06@velsoir-demo.com', N'Cecilia Wellington', 5, 5, N'Every detail felt deliberate. the boardroom grilled chicken and espresso brownie squares was memorable, and our guests spoke of it long after dinner.'),
(N'Luna Banquet House', N'elite.lunabanquethouse.07@velsoir-demo.com', N'Augustus Harrington', 5, 5, N'The catering carried a contemporary aristocratic charm; the boardroom grilled chicken and espresso brownie squares was elegant beyond expectation.'),
(N'Luna Banquet House', N'elite.lunabanquethouse.08@velsoir-demo.com', N'Eleanor Beaumont', 5, 5, N'A polished and dependable service. the boardroom grilled chicken and espresso brownie squares arrived superbly curated, beautifully timed, and gracefully presented.'),
(N'Luna Banquet House', N'elite.lunabanquethouse.09@velsoir-demo.com', N'Lucian Cavendish', 4, 5, N'The event felt elevated without being ostentatious. the boardroom grilled chicken and espresso brownie squares was rather faultless.'),
(N'Luna Banquet House', N'elite.lunabanquethouse.10@velsoir-demo.com', N'Seraphina Fairfax', 5, 5, N'An excellent performance from kitchen to service floor; the boardroom grilled chicken and espresso brownie squares was admirably precise.'),
(N'Luna Banquet House', N'elite.lunabanquethouse.11@velsoir-demo.com', N'Benedict Montgomery', 5, 5, N'The company produced a remarkably composed service, with the boardroom grilled chicken and espresso brownie squares proving luxurious without excess.'),
(N'Luna Banquet House', N'elite.lunabanquethouse.12@velsoir-demo.com', N'Ophelia Whitmore', 5, 5, N'Our guests were genuinely pleased; the boardroom grilled chicken and espresso brownie squares was delightfully poised and the service beautifully disciplined.'),
(N'Luna Banquet House', N'elite.lunabanquethouse.13@velsoir-demo.com', N'Maximilian Pembroke', 5, 4, N'The entire arrangement was tasteful, assured, and calm. the boardroom grilled chicken and espresso brownie squares was strikingly tasteful.'),
(N'Luna Banquet House', N'elite.lunabanquethouse.14@velsoir-demo.com', N'Aurelia Ellington', 5, 5, N'A very high standard of catering. the boardroom grilled chicken and espresso brownie squares felt well-orchestrated and the staff were quietly attentive.'),
(N'Luna Banquet House', N'elite.lunabanquethouse.15@velsoir-demo.com', N'Alexander Ashbourne', 5, 5, N'The food and service possessed real polish. the boardroom grilled chicken and espresso brownie squares was most impressive, especially for a formal event.'),
(N'Maison Elise Catering', N'elite.maisonelisecatering.01@velsoir-demo.com', N'Genevieve Whitmore', 4, 5, N'The service was graceful; the tarragon cream chicken supreme and vanilla mille-feuille gave the evening a thoroughly distinguished character.'),
(N'Maison Elise Catering', N'elite.maisonelisecatering.02@velsoir-demo.com', N'Frederick Pembroke', 5, 5, N'We found the tarragon cream chicken supreme and vanilla mille-feuille distinguished, and the presentation was worthy of a private club dining room.'),
(N'Maison Elise Catering', N'elite.maisonelisecatering.03@velsoir-demo.com', N'Arabella Ellington', 5, 4, N'The staff moved with calm assurance, and the tarragon cream chicken supreme and vanilla mille-feuille was exceptionally refined from first plate to final service.'),
(N'Maison Elise Catering', N'elite.maisonelisecatering.04@velsoir-demo.com', N'Julian Ashbourne', 5, 5, N'A very refined experience; the tarragon cream chicken supreme and vanilla mille-feuille felt wonderfully balanced and entirely suited to an elegant gathering.'),
(N'Maison Elise Catering', N'elite.maisonelisecatering.05@velsoir-demo.com', N'Cecilia Wellington', 5, 5, N'The menu was delivered with admirable poise. In particular, the tarragon cream chicken supreme and vanilla mille-feuille was memorable.'),
(N'Maison Elise Catering', N'elite.maisonelisecatering.06@velsoir-demo.com', N'Augustus Harrington', 5, 5, N'Every detail felt deliberate. the tarragon cream chicken supreme and vanilla mille-feuille was elegant beyond expectation, and our guests spoke of it long after dinner.'),
(N'Maison Elise Catering', N'elite.maisonelisecatering.07@velsoir-demo.com', N'Eleanor Beaumont', 5, 5, N'The catering carried a contemporary aristocratic charm; the tarragon cream chicken supreme and vanilla mille-feuille was superbly curated.'),
(N'Maison Elise Catering', N'elite.maisonelisecatering.08@velsoir-demo.com', N'Lucian Cavendish', 4, 5, N'A polished and dependable service. the tarragon cream chicken supreme and vanilla mille-feuille arrived rather faultless, beautifully timed, and gracefully presented.'),
(N'Maison Elise Catering', N'elite.maisonelisecatering.09@velsoir-demo.com', N'Seraphina Fairfax', 5, 5, N'The event felt elevated without being ostentatious. the tarragon cream chicken supreme and vanilla mille-feuille was admirably precise.'),
(N'Maison Elise Catering', N'elite.maisonelisecatering.10@velsoir-demo.com', N'Benedict Montgomery', 5, 5, N'An excellent performance from kitchen to service floor; the tarragon cream chicken supreme and vanilla mille-feuille was luxurious without excess.'),
(N'Maison Elise Catering', N'elite.maisonelisecatering.11@velsoir-demo.com', N'Ophelia Whitmore', 5, 5, N'The company produced a remarkably composed service, with the tarragon cream chicken supreme and vanilla mille-feuille proving delightfully poised.'),
(N'Maison Elise Catering', N'elite.maisonelisecatering.12@velsoir-demo.com', N'Maximilian Pembroke', 5, 4, N'Our guests were genuinely pleased; the tarragon cream chicken supreme and vanilla mille-feuille was strikingly tasteful and the service beautifully disciplined.'),
(N'Maison Elise Catering', N'elite.maisonelisecatering.13@velsoir-demo.com', N'Aurelia Ellington', 5, 5, N'The entire arrangement was tasteful, assured, and calm. the tarragon cream chicken supreme and vanilla mille-feuille was well-orchestrated.'),
(N'Maison Elise Catering', N'elite.maisonelisecatering.14@velsoir-demo.com', N'Alexander Ashbourne', 5, 5, N'A very high standard of catering. the tarragon cream chicken supreme and vanilla mille-feuille felt most impressive and the staff were quietly attentive.'),
(N'Maison Elise Catering', N'elite.maisonelisecatering.15@velsoir-demo.com', N'Charlotte Wellington', 4, 5, N'The food and service possessed real polish. the tarragon cream chicken supreme and vanilla mille-feuille was exquisite, especially for a formal event.'),
(N'Maison Elise Catering', N'elite.maisonelisecatering.16@velsoir-demo.com', N'Sebastian Harrington', 5, 5, N'The presentation was immaculate, and the tarragon cream chicken supreme and vanilla mille-feuille was splendid in both flavour and style.'),
(N'Noir Banquet Atelier', N'elite.noirbanquetatelier.01@velsoir-demo.com', N'Frederick Pembroke', 5, 5, N'The service was distinguished; the Noir peppercorn beef tenderloin and dark velvet chocolate cubes gave the evening a thoroughly distinguished character.'),
(N'Noir Banquet Atelier', N'elite.noirbanquetatelier.02@velsoir-demo.com', N'Arabella Ellington', 5, 4, N'We found the Noir peppercorn beef tenderloin and dark velvet chocolate cubes exceptionally refined, and the presentation was worthy of a private club dining room.'),
(N'Noir Banquet Atelier', N'elite.noirbanquetatelier.03@velsoir-demo.com', N'Julian Ashbourne', 5, 5, N'The staff moved with calm assurance, and the Noir peppercorn beef tenderloin and dark velvet chocolate cubes was wonderfully balanced from first plate to final service.'),
(N'Noir Banquet Atelier', N'elite.noirbanquetatelier.04@velsoir-demo.com', N'Cecilia Wellington', 5, 5, N'A very refined experience; the Noir peppercorn beef tenderloin and dark velvet chocolate cubes felt memorable and entirely suited to an elegant gathering.'),
(N'Noir Banquet Atelier', N'elite.noirbanquetatelier.05@velsoir-demo.com', N'Augustus Harrington', 5, 5, N'The menu was delivered with admirable poise. In particular, the Noir peppercorn beef tenderloin and dark velvet chocolate cubes was elegant beyond expectation.'),
(N'Noir Banquet Atelier', N'elite.noirbanquetatelier.06@velsoir-demo.com', N'Eleanor Beaumont', 5, 5, N'Every detail felt deliberate. the Noir peppercorn beef tenderloin and dark velvet chocolate cubes was superbly curated, and our guests spoke of it long after dinner.'),
(N'Noir Banquet Atelier', N'elite.noirbanquetatelier.07@velsoir-demo.com', N'Lucian Cavendish', 4, 5, N'The catering carried a contemporary aristocratic charm; the Noir peppercorn beef tenderloin and dark velvet chocolate cubes was rather faultless.'),
(N'Noir Banquet Atelier', N'elite.noirbanquetatelier.08@velsoir-demo.com', N'Seraphina Fairfax', 5, 5, N'A polished and dependable service. the Noir peppercorn beef tenderloin and dark velvet chocolate cubes arrived admirably precise, beautifully timed, and gracefully presented.'),
(N'Noir Banquet Atelier', N'elite.noirbanquetatelier.09@velsoir-demo.com', N'Benedict Montgomery', 5, 5, N'The event felt elevated without being ostentatious. the Noir peppercorn beef tenderloin and dark velvet chocolate cubes was luxurious without excess.'),
(N'Noir Banquet Atelier', N'elite.noirbanquetatelier.10@velsoir-demo.com', N'Ophelia Whitmore', 5, 5, N'An excellent performance from kitchen to service floor; the Noir peppercorn beef tenderloin and dark velvet chocolate cubes was delightfully poised.'),
(N'Noir Banquet Atelier', N'elite.noirbanquetatelier.11@velsoir-demo.com', N'Maximilian Pembroke', 5, 4, N'The company produced a remarkably composed service, with the Noir peppercorn beef tenderloin and dark velvet chocolate cubes proving strikingly tasteful.'),
(N'Noir Banquet Atelier', N'elite.noirbanquetatelier.12@velsoir-demo.com', N'Aurelia Ellington', 5, 5, N'Our guests were genuinely pleased; the Noir peppercorn beef tenderloin and dark velvet chocolate cubes was well-orchestrated and the service beautifully disciplined.'),
(N'Noir Banquet Atelier', N'elite.noirbanquetatelier.13@velsoir-demo.com', N'Alexander Ashbourne', 5, 5, N'The entire arrangement was tasteful, assured, and calm. the Noir peppercorn beef tenderloin and dark velvet chocolate cubes was most impressive.'),
(N'Noir Banquet Atelier', N'elite.noirbanquetatelier.14@velsoir-demo.com', N'Charlotte Wellington', 4, 5, N'A very high standard of catering. the Noir peppercorn beef tenderloin and dark velvet chocolate cubes felt exquisite and the staff were quietly attentive.'),
(N'Noir Banquet Atelier', N'elite.noirbanquetatelier.15@velsoir-demo.com', N'Sebastian Harrington', 5, 5, N'The food and service possessed real polish. the Noir peppercorn beef tenderloin and dark velvet chocolate cubes was splendid, especially for a formal event.'),
(N'Noir Banquet Atelier', N'elite.noirbanquetatelier.16@velsoir-demo.com', N'Victoria Beaumont', 5, 5, N'The presentation was immaculate, and the Noir peppercorn beef tenderloin and dark velvet chocolate cubes was impeccably composed in both flavour and style.'),
(N'Noir Banquet Atelier', N'elite.noirbanquetatelier.17@velsoir-demo.com', N'Theodore Cavendish', 5, 5, N'A cultivated event experience; the Noir peppercorn beef tenderloin and dark velvet chocolate cubes brought beautifully measured character to the table.'),
(N'Opal Garden Catering', N'elite.opalgardencatering.01@velsoir-demo.com', N'Arabella Ellington', 5, 4, N'The service was exceptionally refined; the wild mushroom barley risotto and garden basil lemonade gave the evening a thoroughly distinguished character.'),
(N'Opal Garden Catering', N'elite.opalgardencatering.02@velsoir-demo.com', N'Julian Ashbourne', 5, 5, N'We found the wild mushroom barley risotto and garden basil lemonade wonderfully balanced, and the presentation was worthy of a private club dining room.'),
(N'Opal Garden Catering', N'elite.opalgardencatering.03@velsoir-demo.com', N'Cecilia Wellington', 5, 5, N'The staff moved with calm assurance, and the wild mushroom barley risotto and garden basil lemonade was memorable from first plate to final service.'),
(N'Opal Garden Catering', N'elite.opalgardencatering.04@velsoir-demo.com', N'Augustus Harrington', 5, 5, N'A very refined experience; the wild mushroom barley risotto and garden basil lemonade felt elegant beyond expectation and entirely suited to an elegant gathering.'),
(N'Opal Garden Catering', N'elite.opalgardencatering.05@velsoir-demo.com', N'Eleanor Beaumont', 5, 5, N'The menu was delivered with admirable poise. In particular, the wild mushroom barley risotto and garden basil lemonade was superbly curated.'),
(N'Opal Garden Catering', N'elite.opalgardencatering.06@velsoir-demo.com', N'Lucian Cavendish', 4, 5, N'Every detail felt deliberate. the wild mushroom barley risotto and garden basil lemonade was rather faultless, and our guests spoke of it long after dinner.'),
(N'Opal Garden Catering', N'elite.opalgardencatering.07@velsoir-demo.com', N'Seraphina Fairfax', 5, 5, N'The catering carried a contemporary aristocratic charm; the wild mushroom barley risotto and garden basil lemonade was admirably precise.'),
(N'Opal Garden Catering', N'elite.opalgardencatering.08@velsoir-demo.com', N'Benedict Montgomery', 5, 5, N'A polished and dependable service. the wild mushroom barley risotto and garden basil lemonade arrived luxurious without excess, beautifully timed, and gracefully presented.'),
(N'Opal Garden Catering', N'elite.opalgardencatering.09@velsoir-demo.com', N'Ophelia Whitmore', 5, 5, N'The event felt elevated without being ostentatious. the wild mushroom barley risotto and garden basil lemonade was delightfully poised.'),
(N'Opal Garden Catering', N'elite.opalgardencatering.10@velsoir-demo.com', N'Maximilian Pembroke', 5, 4, N'An excellent performance from kitchen to service floor; the wild mushroom barley risotto and garden basil lemonade was strikingly tasteful.'),
(N'Opal Garden Catering', N'elite.opalgardencatering.11@velsoir-demo.com', N'Aurelia Ellington', 5, 5, N'The company produced a remarkably composed service, with the wild mushroom barley risotto and garden basil lemonade proving well-orchestrated.'),
(N'Opal Garden Catering', N'elite.opalgardencatering.12@velsoir-demo.com', N'Alexander Ashbourne', 5, 5, N'Our guests were genuinely pleased; the wild mushroom barley risotto and garden basil lemonade was most impressive and the service beautifully disciplined.'),
(N'Opal Garden Catering', N'elite.opalgardencatering.13@velsoir-demo.com', N'Charlotte Wellington', 4, 5, N'The entire arrangement was tasteful, assured, and calm. the wild mushroom barley risotto and garden basil lemonade was exquisite.'),
(N'Opal Garden Catering', N'elite.opalgardencatering.14@velsoir-demo.com', N'Sebastian Harrington', 5, 5, N'A very high standard of catering. the wild mushroom barley risotto and garden basil lemonade felt splendid and the staff were quietly attentive.'),
(N'Opal Garden Catering', N'elite.opalgardencatering.15@velsoir-demo.com', N'Victoria Beaumont', 5, 5, N'The food and service possessed real polish. the wild mushroom barley risotto and garden basil lemonade was impeccably composed, especially for a formal event.'),
(N'Opal Garden Catering', N'elite.opalgardencatering.16@velsoir-demo.com', N'Theodore Cavendish', 5, 5, N'The presentation was immaculate, and the wild mushroom barley risotto and garden basil lemonade was beautifully measured in both flavour and style.'),
(N'Opal Garden Catering', N'elite.opalgardencatering.17@velsoir-demo.com', N'Isabella Fairfax', 5, 5, N'A cultivated event experience; the wild mushroom barley risotto and garden basil lemonade brought quietly magnificent character to the table.'),
(N'Opal Garden Catering', N'elite.opalgardencatering.18@velsoir-demo.com', N'Edward Montgomery', 5, 5, N'Every course felt carefully considered. the wild mushroom barley risotto and garden basil lemonade was polished to a rare standard, with service to match.'),
(N'Pearl Feast Studio', N'elite.pearlfeaststudio.01@velsoir-demo.com', N'Julian Ashbourne', 5, 5, N'The service was wonderfully balanced; the smoked salmon bagel boards and mini pancake berry towers gave the evening a thoroughly distinguished character.'),
(N'Pearl Feast Studio', N'elite.pearlfeaststudio.02@velsoir-demo.com', N'Cecilia Wellington', 5, 5, N'We found the smoked salmon bagel boards and mini pancake berry towers memorable, and the presentation was worthy of a private club dining room.'),
(N'Pearl Feast Studio', N'elite.pearlfeaststudio.03@velsoir-demo.com', N'Augustus Harrington', 5, 5, N'The staff moved with calm assurance, and the smoked salmon bagel boards and mini pancake berry towers was elegant beyond expectation from first plate to final service.'),
(N'Pearl Feast Studio', N'elite.pearlfeaststudio.04@velsoir-demo.com', N'Eleanor Beaumont', 5, 5, N'A very refined experience; the smoked salmon bagel boards and mini pancake berry towers felt superbly curated and entirely suited to an elegant gathering.'),
(N'Pearl Feast Studio', N'elite.pearlfeaststudio.05@velsoir-demo.com', N'Lucian Cavendish', 4, 5, N'The menu was delivered with admirable poise. In particular, the smoked salmon bagel boards and mini pancake berry towers was rather faultless.'),
(N'Pearl Feast Studio', N'elite.pearlfeaststudio.06@velsoir-demo.com', N'Seraphina Fairfax', 5, 5, N'Every detail felt deliberate. the smoked salmon bagel boards and mini pancake berry towers was admirably precise, and our guests spoke of it long after dinner.'),
(N'Pearl Feast Studio', N'elite.pearlfeaststudio.07@velsoir-demo.com', N'Benedict Montgomery', 5, 5, N'The catering carried a contemporary aristocratic charm; the smoked salmon bagel boards and mini pancake berry towers was luxurious without excess.'),
(N'Pearl Feast Studio', N'elite.pearlfeaststudio.08@velsoir-demo.com', N'Ophelia Whitmore', 5, 5, N'A polished and dependable service. the smoked salmon bagel boards and mini pancake berry towers arrived delightfully poised, beautifully timed, and gracefully presented.'),
(N'Pearl Feast Studio', N'elite.pearlfeaststudio.09@velsoir-demo.com', N'Maximilian Pembroke', 5, 4, N'The event felt elevated without being ostentatious. the smoked salmon bagel boards and mini pancake berry towers was strikingly tasteful.'),
(N'Pearl Feast Studio', N'elite.pearlfeaststudio.10@velsoir-demo.com', N'Aurelia Ellington', 5, 5, N'An excellent performance from kitchen to service floor; the smoked salmon bagel boards and mini pancake berry towers was well-orchestrated.'),
(N'Pearl Feast Studio', N'elite.pearlfeaststudio.11@velsoir-demo.com', N'Alexander Ashbourne', 5, 5, N'The company produced a remarkably composed service, with the smoked salmon bagel boards and mini pancake berry towers proving most impressive.'),
(N'Pearl Feast Studio', N'elite.pearlfeaststudio.12@velsoir-demo.com', N'Charlotte Wellington', 4, 5, N'Our guests were genuinely pleased; the smoked salmon bagel boards and mini pancake berry towers was exquisite and the service beautifully disciplined.'),
(N'Pearl Feast Studio', N'elite.pearlfeaststudio.13@velsoir-demo.com', N'Sebastian Harrington', 5, 5, N'The entire arrangement was tasteful, assured, and calm. the smoked salmon bagel boards and mini pancake berry towers was splendid.'),
(N'Pearl Feast Studio', N'elite.pearlfeaststudio.14@velsoir-demo.com', N'Victoria Beaumont', 5, 5, N'A very high standard of catering. the smoked salmon bagel boards and mini pancake berry towers felt impeccably composed and the staff were quietly attentive.'),
(N'Pearl Feast Studio', N'elite.pearlfeaststudio.15@velsoir-demo.com', N'Theodore Cavendish', 5, 5, N'The food and service possessed real polish. the smoked salmon bagel boards and mini pancake berry towers was beautifully measured, especially for a formal event.'),
(N'Pearl Feast Studio', N'elite.pearlfeaststudio.16@velsoir-demo.com', N'Isabella Fairfax', 5, 5, N'The presentation was immaculate, and the smoked salmon bagel boards and mini pancake berry towers was quietly magnificent in both flavour and style.'),
(N'Pearl Feast Studio', N'elite.pearlfeaststudio.17@velsoir-demo.com', N'Edward Montgomery', 5, 5, N'A cultivated event experience; the smoked salmon bagel boards and mini pancake berry towers brought polished to a rare standard character to the table.'),
(N'Pearl Feast Studio', N'elite.pearlfeaststudio.18@velsoir-demo.com', N'Genevieve Whitmore', 5, 4, N'Every course felt carefully considered. the smoked salmon bagel boards and mini pancake berry towers was graceful, with service to match.'),
(N'Pearl Feast Studio', N'elite.pearlfeaststudio.19@velsoir-demo.com', N'Frederick Pembroke', 4, 5, N'The delivery was punctual, the staff composed, and the smoked salmon bagel boards and mini pancake berry towers was distinguished.'),
(N'Velvet Fork Catering', N'elite.velvetforkcatering.01@velsoir-demo.com', N'Cecilia Wellington', 5, 5, N'The service was memorable; the red wine beef cheeks and velvet chocolate ganache gave the evening a thoroughly distinguished character.'),
(N'Velvet Fork Catering', N'elite.velvetforkcatering.02@velsoir-demo.com', N'Augustus Harrington', 5, 5, N'We found the red wine beef cheeks and velvet chocolate ganache elegant beyond expectation, and the presentation was worthy of a private club dining room.'),
(N'Velvet Fork Catering', N'elite.velvetforkcatering.03@velsoir-demo.com', N'Eleanor Beaumont', 5, 5, N'The staff moved with calm assurance, and the red wine beef cheeks and velvet chocolate ganache was superbly curated from first plate to final service.'),
(N'Velvet Fork Catering', N'elite.velvetforkcatering.04@velsoir-demo.com', N'Lucian Cavendish', 4, 5, N'A very refined experience; the red wine beef cheeks and velvet chocolate ganache felt rather faultless and entirely suited to an elegant gathering.'),
(N'Velvet Fork Catering', N'elite.velvetforkcatering.05@velsoir-demo.com', N'Seraphina Fairfax', 5, 5, N'The menu was delivered with admirable poise. In particular, the red wine beef cheeks and velvet chocolate ganache was admirably precise.'),
(N'Velvet Fork Catering', N'elite.velvetforkcatering.06@velsoir-demo.com', N'Benedict Montgomery', 5, 5, N'Every detail felt deliberate. the red wine beef cheeks and velvet chocolate ganache was luxurious without excess, and our guests spoke of it long after dinner.'),
(N'Velvet Fork Catering', N'elite.velvetforkcatering.07@velsoir-demo.com', N'Ophelia Whitmore', 5, 5, N'The catering carried a contemporary aristocratic charm; the red wine beef cheeks and velvet chocolate ganache was delightfully poised.'),
(N'Velvet Fork Catering', N'elite.velvetforkcatering.08@velsoir-demo.com', N'Maximilian Pembroke', 5, 4, N'A polished and dependable service. the red wine beef cheeks and velvet chocolate ganache arrived strikingly tasteful, beautifully timed, and gracefully presented.'),
(N'Velvet Fork Catering', N'elite.velvetforkcatering.09@velsoir-demo.com', N'Aurelia Ellington', 5, 5, N'The event felt elevated without being ostentatious. the red wine beef cheeks and velvet chocolate ganache was well-orchestrated.'),
(N'Velvet Fork Catering', N'elite.velvetforkcatering.10@velsoir-demo.com', N'Alexander Ashbourne', 5, 5, N'An excellent performance from kitchen to service floor; the red wine beef cheeks and velvet chocolate ganache was most impressive.'),
(N'Velvet Fork Catering', N'elite.velvetforkcatering.11@velsoir-demo.com', N'Charlotte Wellington', 4, 5, N'The company produced a remarkably composed service, with the red wine beef cheeks and velvet chocolate ganache proving exquisite.'),
(N'Velvet Fork Catering', N'elite.velvetforkcatering.12@velsoir-demo.com', N'Sebastian Harrington', 5, 5, N'Our guests were genuinely pleased; the red wine beef cheeks and velvet chocolate ganache was splendid and the service beautifully disciplined.'),
(N'Velvet Fork Catering', N'elite.velvetforkcatering.13@velsoir-demo.com', N'Victoria Beaumont', 5, 5, N'The entire arrangement was tasteful, assured, and calm. the red wine beef cheeks and velvet chocolate ganache was impeccably composed.'),
(N'Velvet Fork Catering', N'elite.velvetforkcatering.14@velsoir-demo.com', N'Theodore Cavendish', 5, 5, N'A very high standard of catering. the red wine beef cheeks and velvet chocolate ganache felt beautifully measured and the staff were quietly attentive.'),
(N'Velvet Fork Catering', N'elite.velvetforkcatering.15@velsoir-demo.com', N'Isabella Fairfax', 5, 5, N'The food and service possessed real polish. the red wine beef cheeks and velvet chocolate ganache was quietly magnificent, especially for a formal event.'),
(N'Velvet Fork Catering', N'elite.velvetforkcatering.16@velsoir-demo.com', N'Edward Montgomery', 5, 5, N'The presentation was immaculate, and the red wine beef cheeks and velvet chocolate ganache was polished to a rare standard in both flavour and style.'),
(N'Velvet Fork Catering', N'elite.velvetforkcatering.17@velsoir-demo.com', N'Genevieve Whitmore', 5, 4, N'A cultivated event experience; the red wine beef cheeks and velvet chocolate ganache brought graceful character to the table.'),
(N'Velvet Fork Catering', N'elite.velvetforkcatering.18@velsoir-demo.com', N'Frederick Pembroke', 4, 5, N'Every course felt carefully considered. the red wine beef cheeks and velvet chocolate ganache was distinguished, with service to match.'),
(N'Velvet Fork Catering', N'elite.velvetforkcatering.19@velsoir-demo.com', N'Arabella Ellington', 5, 5, N'The delivery was punctual, the staff composed, and the red wine beef cheeks and velvet chocolate ganache was exceptionally refined.'),
(N'Velvet Fork Catering', N'elite.velvetforkcatering.20@velsoir-demo.com', N'Julian Ashbourne', 5, 5, N'Refined, generous, and well judged; the red wine beef cheeks and velvet chocolate ganache was wonderfully balanced throughout the evening.');


    INSERT INTO Users
    (FullName, Email, PasswordHash, Phone, RoleId, CreatedAt, IsActive, Address, Latitude, Longitude, MaxDistanceKm)
    SELECT
        r.FullName,
        r.Email,
        '5gbjiw2MGbJM8O44CBgxYup81j/3kS27IrXoAyhrREY=',
        '05009990000',
        @UserRoleId,
        DATEADD(DAY, -ABS(CHECKSUM(NEWID())) % 80, GETDATE()),
        1,
        N'Kızılay, Çankaya, Ankara, Türkiye',
        39.9208000,
        32.8541000,
        200.00
    FROM @Reviews r;

    DECLARE @BrandName NVARCHAR(150);
    DECLARE @Email NVARCHAR(150);
    DECLARE @FullName NVARCHAR(150);
    DECLARE @MenuRating INT;
    DECLARE @CatererRating INT;
    DECLARE @Comment NVARCHAR(1000);

    DECLARE review_cursor CURSOR FOR
    SELECT BrandName, Email, FullName, MenuRating, CatererRating, Comment
    FROM @Reviews
    ORDER BY BrandName, Email;

    OPEN review_cursor;
    FETCH NEXT FROM review_cursor INTO @BrandName, @Email, @FullName, @MenuRating, @CatererRating, @Comment;

    WHILE @@FETCH_STATUS = 0
    BEGIN
        DECLARE @UserId INT;
        DECLARE @CatererProfileId INT;
        DECLARE @MenuItemId INT;
        DECLARE @MenuItemName NVARCHAR(150);
        DECLARE @Guests INT;
        DECLARE @BasePrice DECIMAL(10,2);
        DECLARE @CustomizationTotal DECIMAL(10,2);
        DECLARE @Subtotal DECIMAL(10,2);
        DECLARE @OrderId INT;
        DECLARE @OrderItemId INT;

        SELECT @UserId = UserId
        FROM Users
        WHERE Email = @Email;

        SELECT @CatererProfileId = CatererProfileId
        FROM CatererProfiles
        WHERE BrandName = @BrandName;

        SELECT TOP 1
            @MenuItemId = MenuItemId,
            @MenuItemName = Name,
            @Guests = MinimumOrderQuantity,
            @BasePrice = BasePrice
        FROM MenuItems
        WHERE CatererProfileId = @CatererProfileId
          AND IsAvailable = 1
        ORDER BY MenuItemId;

        SELECT @CustomizationTotal =
            ISNULL(SUM(co.PriceChange * @Guests), 0.00)
        FROM CustomizationGroups cg
        INNER JOIN CustomizationOptions co
            ON cg.CustomizationGroupId = co.CustomizationGroupId
        WHERE cg.MenuItemId = @MenuItemId
          AND co.IsDefault = 1
          AND co.IsAvailable = 1;

        SET @Subtotal = (@BasePrice * @Guests) + @CustomizationTotal;

        INSERT INTO Orders
        (UserId, TotalPrice, OrderStatus, PaymentStatus, PaymentMethod, CardLastFour, CreatedAt)
        VALUES
        (@UserId, @Subtotal, 'Completed', 'Paid', 'Simulated Card', '4242', DATEADD(DAY, -ABS(CHECKSUM(NEWID())) % 80, GETDATE()));

        SET @OrderId = SCOPE_IDENTITY();

        INSERT INTO OrderItems
        (OrderId, MenuItemId, MenuItemName, Quantity, UnitPrice, CustomizationTotal, Subtotal)
        VALUES
        (@OrderId, @MenuItemId, @MenuItemName, @Guests, CASE WHEN @Guests > 0 THEN @Subtotal / @Guests ELSE @BasePrice END, @CustomizationTotal, @Subtotal);

        SET @OrderItemId = SCOPE_IDENTITY();

        INSERT INTO OrderItemCustomizations
        (OrderItemId, CustomizationOptionId, OptionName, PriceChange, Quantity)
        SELECT
            @OrderItemId,
            co.CustomizationOptionId,
            co.OptionName,
            co.PriceChange,
            @Guests
        FROM CustomizationGroups cg
        INNER JOIN CustomizationOptions co
            ON cg.CustomizationGroupId = co.CustomizationGroupId
        WHERE cg.MenuItemId = @MenuItemId
          AND co.IsDefault = 1
          AND co.IsAvailable = 1;

        INSERT INTO Ratings
        (UserId, OrderId, OrderItemId, MenuItemId, CatererProfileId, MenuRating, CatererRating, Comment, CreatedAt)
        VALUES
        (@UserId, @OrderId, @OrderItemId, @MenuItemId, @CatererProfileId, @MenuRating, @CatererRating, @Comment, GETDATE());

        FETCH NEXT FROM review_cursor INTO @BrandName, @Email, @FullName, @MenuRating, @CatererRating, @Comment;
    END;

    CLOSE review_cursor;
    DEALLOCATE review_cursor;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF CURSOR_STATUS('global','review_cursor') >= -1
    BEGIN
        CLOSE review_cursor;
        DEALLOCATE review_cursor;
    END;

    IF @@TRANCOUNT > 0
    BEGIN
        ROLLBACK TRANSACTION;
    END;

    DECLARE @ErrorMessage NVARCHAR(4000) = ERROR_MESSAGE();
    THROW 50103, @ErrorMessage, 1;
END CATCH;
GO
