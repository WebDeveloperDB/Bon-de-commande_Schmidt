IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
CREATE TABLE [Roles] (
    [Id] int NOT NULL IDENTITY,
    [Name] nvarchar(50) NOT NULL,
    [Description] nvarchar(200) NULL,
    [IsActive] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_Roles] PRIMARY KEY ([Id])
);

CREATE TABLE [Sites] (
    [Id] int NOT NULL IDENTITY,
    [Name] nvarchar(100) NOT NULL,
    [Code] nvarchar(20) NOT NULL,
    [Location] nvarchar(200) NULL,
    [IsActive] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NULL,
    CONSTRAINT [PK_Sites] PRIMARY KEY ([Id])
);

CREATE TABLE [dbo].[TAB_MES_COMMANDES_INFOS] (
    [PK_NumCommande] int NOT NULL,
    [PK_Agence] nvarchar(450) NOT NULL,
    [TypeCommande] nvarchar(max) NULL,
    [Flux] nvarchar(max) NULL,
    [Agence] nvarchar(max) NULL,
    [NumCommande] nvarchar(max) NULL,
    [ID_AS400] nvarchar(max) NULL,
    [ID_EstEnProd] nvarchar(max) NULL,
    [EtatCoherence] int NULL,
    [RangPDL] nvarchar(max) NULL,
    [LivraisonContenantPDL] nvarchar(max) NULL,
    [NumCommandeClient] nvarchar(max) NULL,
    [CodeProjet] nvarchar(max) NULL,
    [CodeConsommateur] nvarchar(max) NULL,
    [RegroupementConsommateur] nvarchar(max) NULL,
    CONSTRAINT [PK_TAB_MES_COMMANDES_INFOS] PRIMARY KEY ([PK_NumCommande], [PK_Agence])
);

CREATE TABLE [WorkPosts] (
    [Id] int NOT NULL IDENTITY,
    [Name] nvarchar(100) NOT NULL,
    [SiteId] int NOT NULL,
    [Type] nvarchar(50) NULL,
    [IsActive] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NULL,
    CONSTRAINT [PK_WorkPosts] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_WorkPosts_Sites_SiteId] FOREIGN KEY ([SiteId]) REFERENCES [Sites] ([Id]) ON DELETE NO ACTION
);

CREATE TABLE [Articles] (
    [Id] int NOT NULL IDENTITY,
    [Reference] nvarchar(50) NOT NULL,
    [Designation] nvarchar(200) NOT NULL,
    [Unit] nvarchar(50) NOT NULL,
    [StartDate] datetime2 NOT NULL,
    [EndDate] datetime2 NOT NULL,
    [IsArchived] bit NOT NULL,
    [PreparationPostId] int NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NULL,
    CONSTRAINT [PK_Articles] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Articles_WorkPosts_PreparationPostId] FOREIGN KEY ([PreparationPostId]) REFERENCES [WorkPosts] ([Id]) ON DELETE SET NULL
);

CREATE TABLE [Users] (
    [Id] int NOT NULL IDENTITY,
    [Name] nvarchar(100) NOT NULL,
    [Email] nvarchar(150) NOT NULL,
    [RoleId] int NOT NULL,
    [WorkPostId] int NULL,
    [SiteId] int NULL,
    [IsActive] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NULL,
    CONSTRAINT [PK_Users] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Users_Roles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [Roles] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Users_Sites_SiteId] FOREIGN KEY ([SiteId]) REFERENCES [Sites] ([Id]),
    CONSTRAINT [FK_Users_WorkPosts_WorkPostId] FOREIGN KEY ([WorkPostId]) REFERENCES [WorkPosts] ([Id]) ON DELETE SET NULL
);

CREATE TABLE [ArticleWorkPostAuthorizations] (
    [Id] int NOT NULL IDENTITY,
    [ArticleId] int NOT NULL,
    [WorkPostId] int NOT NULL,
    [IsAuthorized] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_ArticleWorkPostAuthorizations] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_ArticleWorkPostAuthorizations_Articles_ArticleId] FOREIGN KEY ([ArticleId]) REFERENCES [Articles] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_ArticleWorkPostAuthorizations_WorkPosts_WorkPostId] FOREIGN KEY ([WorkPostId]) REFERENCES [WorkPosts] ([Id]) ON DELETE CASCADE
);

CREATE TABLE [Orders] (
    [Id] int NOT NULL IDENTITY,
    [OrderNumber] nvarchar(50) NOT NULL,
    [CreatedDate] datetime2 NOT NULL,
    [UserId] int NOT NULL,
    [WorkPostId] int NOT NULL,
    [PreparationPostId] int NULL,
    [Status] nvarchar(50) NOT NULL,
    [Comments] nvarchar(500) NULL,
    [UpdatedAt] datetime2 NULL,
    CONSTRAINT [PK_Orders] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Orders_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Orders_WorkPosts_PreparationPostId] FOREIGN KEY ([PreparationPostId]) REFERENCES [WorkPosts] ([Id]) ON DELETE SET NULL,
    CONSTRAINT [FK_Orders_WorkPosts_WorkPostId] FOREIGN KEY ([WorkPostId]) REFERENCES [WorkPosts] ([Id]) ON DELETE NO ACTION
);

CREATE TABLE [OrderLines] (
    [Id] int NOT NULL IDENTITY,
    [OrderId] int NOT NULL,
    [ArticleId] int NOT NULL,
    [Quantity] decimal(18,2) NOT NULL,
    [Unit] nvarchar(50) NOT NULL,
    [OrderedQty] decimal(18,2) NULL,
    [DeliveredQty] decimal(18,2) NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_OrderLines] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_OrderLines_Articles_ArticleId] FOREIGN KEY ([ArticleId]) REFERENCES [Articles] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_OrderLines_Orders_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [Orders] ([Id]) ON DELETE CASCADE
);

CREATE INDEX [IX_Articles_PreparationPostId] ON [Articles] ([PreparationPostId]);

CREATE INDEX [IX_ArticleWorkPostAuthorizations_ArticleId] ON [ArticleWorkPostAuthorizations] ([ArticleId]);

CREATE INDEX [IX_ArticleWorkPostAuthorizations_WorkPostId] ON [ArticleWorkPostAuthorizations] ([WorkPostId]);

CREATE INDEX [IX_OrderLines_ArticleId] ON [OrderLines] ([ArticleId]);

CREATE INDEX [IX_OrderLines_OrderId] ON [OrderLines] ([OrderId]);

CREATE INDEX [IX_Orders_PreparationPostId] ON [Orders] ([PreparationPostId]);

CREATE INDEX [IX_Orders_UserId] ON [Orders] ([UserId]);

CREATE INDEX [IX_Orders_WorkPostId] ON [Orders] ([WorkPostId]);

CREATE INDEX [IX_Users_RoleId] ON [Users] ([RoleId]);

CREATE INDEX [IX_Users_SiteId] ON [Users] ([SiteId]);

CREATE INDEX [IX_Users_WorkPostId] ON [Users] ([WorkPostId]);

CREATE INDEX [IX_WorkPosts_SiteId] ON [WorkPosts] ([SiteId]);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20260113104302_InitialCreate', N'9.0.1');

COMMIT;
GO

