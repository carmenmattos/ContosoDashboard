using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ContosoDashboard.Data.Migrations;

public partial class DocumentManagement : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            """
            IF OBJECT_ID(N'dbo.Documents', N'U') IS NULL
            BEGIN
                CREATE TABLE dbo.Documents
                (
                    DocumentId int IDENTITY(1,1) NOT NULL,
                    Title nvarchar(255) NOT NULL,
                    Description nvarchar(2000) NULL,
                    Category nvarchar(max) NOT NULL,
                    UploaderId int NOT NULL,
                    UploadDateUtc datetime2 NOT NULL,
                    SizeBytes bigint NOT NULL,
                    OriginalFileName nvarchar(255) NOT NULL,
                    ContentType nvarchar(255) NOT NULL,
                    StorageKey nvarchar(255) NOT NULL,
                    ProjectId int NULL,
                    TaskId int NULL,
                    MalwareStatus int NOT NULL,
                    IsAvailable bit NOT NULL,
                    CONSTRAINT PK_Documents PRIMARY KEY (DocumentId),
                    CONSTRAINT FK_Documents_Projects_ProjectId FOREIGN KEY (ProjectId) REFERENCES dbo.Projects(ProjectId),
                    CONSTRAINT FK_Documents_Tasks_TaskId FOREIGN KEY (TaskId) REFERENCES dbo.Tasks(TaskId),
                    CONSTRAINT FK_Documents_Users_UploaderId FOREIGN KEY (UploaderId) REFERENCES dbo.Users(UserId) ON DELETE NO ACTION
                );
            END;

            IF OBJECT_ID(N'dbo.DocumentTags', N'U') IS NULL
            BEGIN
                CREATE TABLE dbo.DocumentTags
                (
                    DocumentTagId int IDENTITY(1,1) NOT NULL,
                    DocumentId int NOT NULL,
                    Name nvarchar(50) NOT NULL,
                    CONSTRAINT PK_DocumentTags PRIMARY KEY (DocumentTagId),
                    CONSTRAINT FK_DocumentTags_Documents_DocumentId FOREIGN KEY (DocumentId) REFERENCES dbo.Documents(DocumentId) ON DELETE CASCADE
                );
            END;

            IF OBJECT_ID(N'dbo.DocumentAccessGrants', N'U') IS NULL
            BEGIN
                CREATE TABLE dbo.DocumentAccessGrants
                (
                    DocumentAccessGrantId int IDENTITY(1,1) NOT NULL,
                    DocumentId int NOT NULL,
                    UserId int NULL,
                    ProjectId int NULL,
                    GrantedByUserId int NOT NULL,
                    GrantedAtUtc datetime2 NOT NULL,
                    CONSTRAINT PK_DocumentAccessGrants PRIMARY KEY (DocumentAccessGrantId),
                    CONSTRAINT FK_DocumentAccessGrants_Documents_DocumentId FOREIGN KEY (DocumentId) REFERENCES dbo.Documents(DocumentId) ON DELETE CASCADE,
                    CONSTRAINT FK_DocumentAccessGrants_Projects_ProjectId FOREIGN KEY (ProjectId) REFERENCES dbo.Projects(ProjectId),
                    CONSTRAINT FK_DocumentAccessGrants_Users_GrantedByUserId FOREIGN KEY (GrantedByUserId) REFERENCES dbo.Users(UserId) ON DELETE CASCADE,
                    CONSTRAINT FK_DocumentAccessGrants_Users_UserId FOREIGN KEY (UserId) REFERENCES dbo.Users(UserId)
                );
            END;

            IF OBJECT_ID(N'dbo.DocumentActivities', N'U') IS NULL
            BEGIN
                CREATE TABLE dbo.DocumentActivities
                (
                    DocumentActivityId int IDENTITY(1,1) NOT NULL,
                    DocumentId int NULL,
                    Action int NOT NULL,
                    ActorUserId int NOT NULL,
                    OccurredAtUtc datetime2 NOT NULL,
                    ProjectId int NULL,
                    TaskId int NULL,
                    Outcome int NOT NULL,
                    CONSTRAINT PK_DocumentActivities PRIMARY KEY (DocumentActivityId),
                    CONSTRAINT FK_DocumentActivities_Documents_DocumentId FOREIGN KEY (DocumentId) REFERENCES dbo.Documents(DocumentId) ON DELETE SET NULL,
                    CONSTRAINT FK_DocumentActivities_Users_ActorUserId FOREIGN KEY (ActorUserId) REFERENCES dbo.Users(UserId) ON DELETE CASCADE
                );
            END;

            IF COL_LENGTH(N'dbo.Notifications', N'DocumentId') IS NULL
                ALTER TABLE dbo.Notifications ADD DocumentId int NULL;

            IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Notifications_Documents_DocumentId')
                ALTER TABLE dbo.Notifications
                    ADD CONSTRAINT FK_Notifications_Documents_DocumentId
                    FOREIGN KEY (DocumentId) REFERENCES dbo.Documents(DocumentId)
                    ON DELETE SET NULL;

            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Documents') AND name = N'IX_Documents_UploaderId')
                CREATE INDEX IX_Documents_UploaderId ON dbo.Documents(UploaderId);
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Documents') AND name = N'IX_Documents_ProjectId')
                CREATE INDEX IX_Documents_ProjectId ON dbo.Documents(ProjectId);
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Documents') AND name = N'IX_Documents_TaskId')
                CREATE INDEX IX_Documents_TaskId ON dbo.Documents(TaskId);
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Documents') AND name = N'IX_Documents_UploadDateUtc')
                CREATE INDEX IX_Documents_UploadDateUtc ON dbo.Documents(UploadDateUtc);
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.DocumentTags') AND name = N'IX_DocumentTags_DocumentId_Name')
                CREATE UNIQUE INDEX IX_DocumentTags_DocumentId_Name ON dbo.DocumentTags(DocumentId, Name);
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.DocumentAccessGrants') AND name = N'IX_DocumentAccessGrants_DocumentId_UserId_ProjectId')
                CREATE UNIQUE INDEX IX_DocumentAccessGrants_DocumentId_UserId_ProjectId
                    ON dbo.DocumentAccessGrants(DocumentId, UserId, ProjectId)
                    WHERE UserId IS NOT NULL AND ProjectId IS NOT NULL;
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.DocumentAccessGrants') AND name = N'IX_DocumentAccessGrants_UserId')
                CREATE INDEX IX_DocumentAccessGrants_UserId ON dbo.DocumentAccessGrants(UserId);
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.DocumentAccessGrants') AND name = N'IX_DocumentAccessGrants_ProjectId')
                CREATE INDEX IX_DocumentAccessGrants_ProjectId ON dbo.DocumentAccessGrants(ProjectId);
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.DocumentAccessGrants') AND name = N'IX_DocumentAccessGrants_GrantedByUserId')
                CREATE INDEX IX_DocumentAccessGrants_GrantedByUserId ON dbo.DocumentAccessGrants(GrantedByUserId);
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.DocumentActivities') AND name = N'IX_DocumentActivities_DocumentId')
                CREATE INDEX IX_DocumentActivities_DocumentId ON dbo.DocumentActivities(DocumentId);
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.DocumentActivities') AND name = N'IX_DocumentActivities_ActorUserId')
                CREATE INDEX IX_DocumentActivities_ActorUserId ON dbo.DocumentActivities(ActorUserId);
            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Notifications') AND name = N'IX_Notifications_DocumentId')
                CREATE INDEX IX_Notifications_DocumentId ON dbo.Notifications(DocumentId);
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            """
            IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Notifications_Documents_DocumentId')
                ALTER TABLE dbo.Notifications DROP CONSTRAINT FK_Notifications_Documents_DocumentId;
            IF EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Notifications') AND name = N'IX_Notifications_DocumentId')
                DROP INDEX IX_Notifications_DocumentId ON dbo.Notifications;
            IF COL_LENGTH(N'dbo.Notifications', N'DocumentId') IS NOT NULL
                ALTER TABLE dbo.Notifications DROP COLUMN DocumentId;

            IF OBJECT_ID(N'dbo.DocumentAccessGrants', N'U') IS NOT NULL DROP TABLE dbo.DocumentAccessGrants;
            IF OBJECT_ID(N'dbo.DocumentActivities', N'U') IS NOT NULL DROP TABLE dbo.DocumentActivities;
            IF OBJECT_ID(N'dbo.DocumentTags', N'U') IS NOT NULL DROP TABLE dbo.DocumentTags;
            IF OBJECT_ID(N'dbo.Documents', N'U') IS NOT NULL DROP TABLE dbo.Documents;
            """);
    }
}
