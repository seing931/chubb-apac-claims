CREATE DATABASE ChubbApacClaimsDb;
GO

USE ChubbApacClaimsDb;
GO

-- 1. Claims Table
CREATE TABLE dbo.Claims (
    Id                   NVARCHAR(32)   NOT NULL PRIMARY KEY, -- e.g., CLM-MY-90411
    PolicyNumber         NVARCHAR(40)   NOT NULL,
    ClaimantName         NVARCHAR(120)  NOT NULL,
    Market               CHAR(2)        NOT NULL CHECK (Market IN ('SG','HK','MY','TH','AU','JP')),
    Line                 NVARCHAR(20)   NOT NULL CHECK (Line IN ('MOTOR','PROPERTY')),
    Status               NVARCHAR(30)   NOT NULL CHECK (Status IN ('SUBMITTED','TRIAGE','RFI_PENDING','UNDER_ASSESSMENT','SETTLED','REJECTED')),
    IncidentDate         DATE           NOT NULL,
    Location             NVARCHAR(250)  NOT NULL,
    Description          NVARCHAR(1000) NOT NULL,
    EstimatedAmountLocal DECIMAL(18,2)  NOT NULL,
    FraudScore           INT            NOT NULL DEFAULT 15,
    AssigneeId           NVARCHAR(40)   NULL,
    SlaDueAt             DATETIMEOFFSET NOT NULL,
    CreatedAt            DATETIMEOFFSET NOT NULL DEFAULT SYSUTCDATETIME(),
    UpdatedAt            DATETIMEOFFSET NOT NULL DEFAULT SYSUTCDATETIME()
);

-- 2. RFI Requests Table
CREATE TABLE dbo.ClaimRfis (
    RfiId       NVARCHAR(32)   NOT NULL PRIMARY KEY,
    ClaimId     NVARCHAR(32)   NOT NULL FOREIGN KEY REFERENCES dbo.Claims(Id) ON DELETE CASCADE,
    Prompt      NVARCHAR(500)  NOT NULL,
    Response    NVARCHAR(1000) NULL,
    IsOpen      BIT            NOT NULL DEFAULT 1,
    RequestedAt DATETIMEOFFSET NOT NULL DEFAULT SYSUTCDATETIME(),
    FulfilledAt DATETIMEOFFSET NULL
);

-- 3. Domain / Kafka Event Outbox Table
CREATE TABLE dbo.KafkaEvents (
    EventId      NVARCHAR(32)   NOT NULL PRIMARY KEY,
    Topic        NVARCHAR(60)   NOT NULL,
    PartitionKey NVARCHAR(32)   NOT NULL,
    Market       CHAR(2)        NOT NULL,
    PayloadJson  NVARCHAR(MAX)  NOT NULL,
    OccurredAt   DATETIMEOFFSET NOT NULL DEFAULT SYSUTCDATETIME()
);

CREATE INDEX IX_Claims_Market_Status ON dbo.Claims(Market, Status);
CREATE INDEX IX_KafkaEvents_OccurredAt ON dbo.KafkaEvents(OccurredAt DESC);
GO

-- Seed Initial APAC Claims
INSERT INTO dbo.Claims
(Id, PolicyNumber, ClaimantName, Market, Line, Status, IncidentDate, Location, Description, EstimatedAmountLocal, FraudScore, AssigneeId, SlaDueAt)
VALUES
('CLM-MY-90411', 'POL-MY-1001', 'Aiman Hakim', 'MY', 'MOTOR', 'RFI_PENDING', '2026-11-27',
 'Damansara-Puchong Expressway (LDP), Selangor',
 'Rear-end collision during heavy monsoon rain; bumper and tail-light assembly damaged.',
 8400.00, 14, 'ADJ-MY-102', DATEADD(HOUR, 18, SYSUTCDATETIME())),

('CLM-SG-77102', 'POL-SG-2044', 'Tan Wei Ming', 'SG', 'PROPERTY', 'UNDER_ASSESSMENT', '2026-11-26',
 'Jurong East Industrial Park, Singapore',
 'Burst ceiling riser pipe caused water ingress across false ceiling and server rack.',
 42500.00, 19, 'ADJ-SG-204', DATEADD(HOUR, 6, SYSUTCDATETIME())),

('CLM-AU-33890', 'POL-AU-8821', 'Liam O''Connor', 'AU', 'PROPERTY', 'TRIAGE', '2026-11-28',
 'Parramatta, NSW',
 'Severe hailstorm cracked solar panels and tiled roof section.',
 19800.00, 22, NULL, DATEADD(HOUR, 12, SYSUTCDATETIME()));

INSERT INTO dbo.ClaimRfis (RfiId, ClaimId, Prompt, IsOpen)
VALUES
('RFI-90411-1', 'CLM-MY-90411', 'Please upload a clear photo of the police report receipt and dashcam clip around impact.', 1);
GO