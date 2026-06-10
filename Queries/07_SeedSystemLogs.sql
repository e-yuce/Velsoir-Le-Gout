USE VelsoirLeGoutDB;
GO

INSERT INTO SystemLogs
(EventType, Message, UserId, UserEmail, IpAddress, CreatedAt)
SELECT
    'DatabaseSeeded',
    'Velsoir Le Goût database was created and seeded from scratch.',
    u.UserId,
    u.Email,
    '127.0.0.1',
    GETDATE()
FROM Users u
WHERE u.Email = 'velsoirlegout@gmail.com';
GO

INSERT INTO SystemLogs
(EventType, Message, UserId, UserEmail, IpAddress, CreatedAt)
SELECT TOP 20
    'DemoOrderSeeded',
    CONCAT('Completed demo order #', o.OrderId, ' seeded for rating/comment demonstration.'),
    o.UserId,
    u.Email,
    '127.0.0.1',
    o.CreatedAt
FROM Orders o
INNER JOIN Users u
    ON o.UserId = u.UserId
ORDER BY o.OrderId DESC;
GO
