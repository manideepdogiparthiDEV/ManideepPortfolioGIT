/* EtlReportingPipeline — SQL Server load step (portfolio sample)
   Idempotent upsert of the transformed extract into dbo.EligibilityCase.
   In SSIS this is the OLE DB Destination into a staging table followed by
   this MERGE in an Execute SQL Task (see docs/ssis-ssrs-notes.md). */

CREATE TABLE #StagingCase
(
    CaseNumber     NVARCHAR(20)  NOT NULL,
    ApplicantName  NVARCHAR(100) NOT NULL,
    ProgramCode    NVARCHAR(20)  NOT NULL,
    HouseholdSize  INT           NOT NULL,
    MonthlyIncome  DECIMAL(12,2) NOT NULL,
    Status         NVARCHAR(20)  NOT NULL,
    SubmittedDate  DATE          NOT NULL
);

/* Rows below stand in for the transformed extract loaded by the pipeline. */
INSERT INTO #StagingCase
    (CaseNumber, ApplicantName, ProgramCode, HouseholdSize, MonthlyIncome, Status, SubmittedDate)
VALUES
    (N'CASE-2001', N'Sample Applicant A', N'SNAP',     4, 2100.00, N'Approved',    '2026-11-02'),
    (N'CASE-2005', N'Sample Applicant E', N'SNAP',     1,  975.00, N'Approved',    '2026-11-09'),
    (N'CASE-2003', N'Sample Applicant C', N'CHIP',     5, 3900.00, N'UnderReview', '2026-11-05');

MERGE INTO dbo.EligibilityCase AS target
USING #StagingCase AS source
    ON target.CaseNumber = source.CaseNumber
WHEN MATCHED AND (
        target.Status <> source.Status
        OR target.MonthlyIncome <> source.MonthlyIncome
        OR target.HouseholdSize <> source.HouseholdSize)
    THEN UPDATE SET
        target.ApplicantName  = source.ApplicantName,
        target.ProgramCode    = source.ProgramCode,
        target.HouseholdSize  = source.HouseholdSize,
        target.MonthlyIncome  = source.MonthlyIncome,
        target.Status         = source.Status,
        target.DecidedOnUtc   = CASE
            WHEN source.Status IN (N'Approved', N'Denied') THEN SYSUTCDATETIME()
            ELSE target.DecidedOnUtc
        END
WHEN NOT MATCHED BY TARGET
    THEN INSERT (CaseNumber, ApplicantName, ProgramCode, HouseholdSize,
                 MonthlyIncome, Status, SubmittedOnUtc)
         VALUES (source.CaseNumber, source.ApplicantName, source.ProgramCode,
                 source.HouseholdSize, source.MonthlyIncome, source.Status,
                 CAST(source.SubmittedDate AS DATETIME2(0)))
OUTPUT $action, inserted.CaseNumber, inserted.Status;

DROP TABLE #StagingCase;
GO
