-- Seed data for the isolated E2E database (HomeSensorsE2E). Run by run.ps1 right after the app has applied its migrations,
-- so every row is relative to now. Names start with "e2e-seed" so they are obvious, and e2e suites never delete them.
SET NOCOUNT ON;

INSERT INTO dbo.Category ([Name], [Order]) VALUES
  ('e2e-seed Indoor', 1),
  ('e2e-seed Outdoor', 2);

INSERT INTO dbo.TemperatureLocation ([Name], [MinTemperatureLimitCelsius], [MaxTemperatureLimitCelsius], [IsHidden], [Color], [CategoryId]) VALUES
  ('e2e-seed Living Room', 15, 28, 0, '#3366cc', (SELECT Id FROM dbo.Category WHERE [Name] = 'e2e-seed Indoor')),
  ('e2e-seed Garage', NULL, NULL, 0, '#dc3912', (SELECT Id FROM dbo.Category WHERE [Name] = 'e2e-seed Indoor')),
  ('e2e-seed Patio', -20, 40, 0, '#109618', (SELECT Id FROM dbo.Category WHERE [Name] = 'e2e-seed Outdoor')),
  ('e2e-seed Hidden', NULL, NULL, 1, '#990099', NULL);

INSERT INTO dbo.TemperatureDevice ([Name], [MqttTopic], [IsRetired], [ExcludeFromInactiveAlerts], [InactiveLimitMinutes], [TemperatureLocationId]) VALUES
  ('e2e-seed Living Room Sensor', 'e2e-seed/living-room', 0, 0, 20, (SELECT Id FROM dbo.TemperatureLocation WHERE [Name] = 'e2e-seed Living Room')),
  ('e2e-seed Garage Sensor', 'e2e-seed/garage', 0, 0, 20, (SELECT Id FROM dbo.TemperatureLocation WHERE [Name] = 'e2e-seed Garage')),
  ('e2e-seed Patio Sensor', 'e2e-seed/patio', 0, 0, 20, (SELECT Id FROM dbo.TemperatureLocation WHERE [Name] = 'e2e-seed Patio')),
  ('e2e-seed Unassigned Sensor', 'e2e-seed/unassigned', 0, 1, 20, NULL),
  ('e2e-seed Retired Sensor', 'e2e-seed/retired', 1, 1, 20, NULL);

-- A reading every 10 minutes for the last 24 hours for each assigned device.
WITH Ticks AS (
  SELECT TOP (145) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) - 1 AS N
  FROM sys.all_objects
)
INSERT INTO dbo.TemperatureReading ([Time], [DeviceBatteryLevel], [DeviceStatus], [Humidity], [TemperatureCelsius], [IsSummary], [TemperatureDeviceId], [TemperatureLocationId])
SELECT
  DATEADD(MINUTE, -10 * t.N, SYSDATETIMEOFFSET()),
  90,
  0,
  40 + (t.N % 10),
  CASE d.[Name]
    WHEN 'e2e-seed Living Room Sensor' THEN 21 + (t.N % 5) * 0.2
    WHEN 'e2e-seed Garage Sensor' THEN 12 + (t.N % 7) * 0.3
    ELSE 5 + (t.N % 9) * 0.4
  END,
  0,
  d.Id,
  d.TemperatureLocationId
FROM Ticks t
CROSS JOIN dbo.TemperatureDevice d
WHERE d.[Name] IN ('e2e-seed Living Room Sensor', 'e2e-seed Garage Sensor', 'e2e-seed Patio Sensor');

INSERT INTO dbo.WaterLeakDevice ([Name], [MqttTopic], [InactiveLimitMinutes]) VALUES
  ('e2e-seed Water Heater', 'e2e-seed/water-heater', 90),
  ('e2e-seed Washer', 'e2e-seed/washer', 90);

INSERT INTO dbo.EmailRecipient ([Email]) VALUES ('e2e-seed@example.invalid');

INSERT INTO dbo.Camera ([Name], [SnapshotsPath], [IsHidden]) VALUES
  ('e2e-seed Front Door', '__SNAPSHOTS_PATH__', 0);

INSERT INTO dbo.Utility ([Name], [UsageUnit], [Color], [Order], [IsHidden]) VALUES
  ('e2e-seed Electric', 'kWh', '#ffb300', 1, 0),
  ('e2e-seed Water', 'gal', '#1e88e5', 2, 0),
  ('e2e-seed Hidden', 'units', '#8e24aa', 3, 1);

-- Bills for the current and previous year, only for months that have started.
WITH Months AS (
  SELECT TOP (12) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS M FROM sys.all_objects
),
Years AS (
  SELECT YEAR(GETDATE()) AS Y UNION ALL SELECT YEAR(GETDATE()) - 1
)
INSERT INTO dbo.UtilityBill ([UtilityId], [Year], [Month], [Cost], [Usage], [Notes])
SELECT u.Id, y.Y, m.M,
  CASE u.[Name] WHEN 'e2e-seed Electric' THEN 90 + m.M * 3.5 ELSE 40 + m.M * 1.25 END,
  CASE u.[Name] WHEN 'e2e-seed Electric' THEN 700 + m.M * 20 ELSE 3000 + m.M * 50 END,
  NULL
FROM dbo.Utility u
CROSS JOIN Years y
CROSS JOIN Months m
WHERE u.IsHidden = 0
  AND (y.Y < YEAR(GETDATE()) OR m.M <= MONTH(GETDATE()));
