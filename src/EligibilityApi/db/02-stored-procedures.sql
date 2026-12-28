/* EligibilityApi — stored procedures (portfolio sample)
   Parameterized throughout (no dynamic SQL) to prevent SQL injection. */

CREATE OR ALTER PROCEDURE dbo.usp_GetCasesByStatus
    @Status      NVARCHAR(20) = NULL,
    @ProgramCode NVARCHAR(20) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT Id, CaseNumber, ApplicantName, ProgramCode, HouseholdSize,
           MonthlyIncome, Status, SubmittedOnUtc, DecidedOnUtc
    FROM dbo.EligibilityCase
    WHERE (@Status IS NULL OR Status = @Status)
      AND (@ProgramCode IS NULL OR ProgramCode = @ProgramCode)
    ORDER BY SubmittedOnUtc DESC;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_CreateCase
    @ApplicantName  NVARCHAR(100),
    @ProgramCode    NVARCHAR(20),
    @HouseholdSize  INT,
    @MonthlyIncome  DECIMAL(12,2),
    @NewId          INT OUTPUT,
    @NewCaseNumber  NVARCHAR(20) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRANSACTION;

    INSERT INTO dbo.EligibilityCase
        (CaseNumber, ApplicantName, ProgramCode, HouseholdSize, MonthlyIncome)
    VALUES
        (N'PENDING', @ApplicantName, @ProgramCode, @HouseholdSize, @MonthlyIncome);

    SET @NewId = CAST(SCOPE_IDENTITY() AS INT);
    SET @NewCaseNumber = N'CASE-' + CAST(1000 + @NewId AS NVARCHAR(10));

    UPDATE dbo.EligibilityCase
    SET CaseNumber = @NewCaseNumber
    WHERE Id = @NewId;

    COMMIT TRANSACTION;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_UpdateCaseStatus
    @Id     INT,
    @Status NVARCHAR(20)
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.EligibilityCase
    SET Status = @Status,
        DecidedOnUtc = CASE
            WHEN @Status IN (N'Approved', N'Denied') THEN SYSUTCDATETIME()
            ELSE NULL
        END
    WHERE Id = @Id;

    RETURN @@ROWCOUNT;  -- 0 = case not found
END;
GO

/* Case-summary aggregate used by the SSRS report sketch
   (see EtlReportingPipeline/docs/ssis-ssrs-notes.md). */
CREATE OR ALTER PROCEDURE dbo.usp_CaseSummaryByProgram
    @FromDate DATE = NULL,
    @ToDate   DATE = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT ProgramCode,
           Status,
           COUNT(*) AS CaseCount,
           AVG(MonthlyIncome) AS AvgMonthlyIncome,
           AVG(CAST(HouseholdSize AS DECIMAL(5,2))) AS AvgHouseholdSize
    FROM dbo.EligibilityCase
    WHERE (@FromDate IS NULL OR SubmittedOnUtc >= @FromDate)
      AND (@ToDate IS NULL OR SubmittedOnUtc < DATEADD(DAY, 1, @ToDate))
    GROUP BY ProgramCode, Status
    ORDER BY ProgramCode, Status;
END;
GO
