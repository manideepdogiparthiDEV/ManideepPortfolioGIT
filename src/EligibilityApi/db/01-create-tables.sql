/* EligibilityApi — SQL Server schema (portfolio sample)
   The runnable sample uses EF Core InMemory; this is the equivalent
   SQL Server design used with UseSqlServer(...) in production. */

IF OBJECT_ID(N'dbo.EligibilityCase', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.EligibilityCase
    (
        Id             INT IDENTITY(1,1) NOT NULL
            CONSTRAINT PK_EligibilityCase PRIMARY KEY,
        CaseNumber     NVARCHAR(20)  NOT NULL,
        ApplicantName  NVARCHAR(100) NOT NULL,
        ProgramCode    NVARCHAR(20)  NOT NULL,   -- SNAP, Medicaid, TANF, CHIP
        HouseholdSize  INT           NOT NULL
            CONSTRAINT CK_EligibilityCase_HouseholdSize CHECK (HouseholdSize BETWEEN 1 AND 20),
        MonthlyIncome  DECIMAL(12,2) NOT NULL
            CONSTRAINT CK_EligibilityCase_MonthlyIncome CHECK (MonthlyIncome >= 0),
        Status         NVARCHAR(20)  NOT NULL
            CONSTRAINT DF_EligibilityCase_Status DEFAULT (N'Pending')
            CONSTRAINT CK_EligibilityCase_Status
                CHECK (Status IN (N'Pending', N'Approved', N'Denied', N'UnderReview')),
        SubmittedOnUtc DATETIME2(0)  NOT NULL
            CONSTRAINT DF_EligibilityCase_SubmittedOnUtc DEFAULT (SYSUTCDATETIME()),
        DecidedOnUtc   DATETIME2(0)  NULL
    );

    CREATE UNIQUE INDEX UX_EligibilityCase_CaseNumber
        ON dbo.EligibilityCase (CaseNumber);

    -- Supports the API list filters (status / program) and SSRS summary report.
    CREATE INDEX IX_EligibilityCase_Status_Program
        ON dbo.EligibilityCase (Status, ProgramCode)
        INCLUDE (CaseNumber, HouseholdSize, MonthlyIncome, SubmittedOnUtc);
END;
GO
