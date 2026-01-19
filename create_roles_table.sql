-- Create Roles table
CREATE TABLE [dbo].[Roles](
    [Id] INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [Name] NVARCHAR(50) NOT NULL,
    [Description] NVARCHAR(255) NULL,
    [CreatedAt] DATETIME2 NOT NULL DEFAULT GETDATE(),
    [UpdatedAt] DATETIME2 NULL
);

-- Insert default roles
INSERT INTO [dbo].[Roles] ([Name], [Description], [CreatedAt])
VALUES 
    ('Admin', 'Administrator role with full access', GETDATE()),
    ('User', 'Standard user role', GETDATE()),
    ('Manager', 'Manager role with extended permissions', GETDATE());

GO
