 /* =============================================
Solution :	
Script :	/ScriptsSQL/01-NOYAU/CEN/CENT/06-LOG/10_Table/10_002_TAB_LOG_BonDeCommande_IncomingMessages.sql
 
Description:	
Table contenant les logs entrants de l'application API Bon de commande
============================================= */
 
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[TAB_LOG_BonDeCommande_IncomingMessages]') AND type in (N'U'))
BEGIN
	CREATE TABLE [dbo].TAB_LOG_BonDeCommande_IncomingMessages(
		[EventId] int IDENTITY(1,1) NOT NULL,
		[DateHeure] datetime NOT NULL, 
		[Type] varchar(50) NULL,
		[Source] varchar(255) NULL,
		[Machine] varchar(255) NULL,
		[Utilisateur] varchar(255) NULL,
		[Message] varchar(4000) NULL,
		[RequestHeader] varchar(max),
		[RequestMethod] varchar(500),
		[RequestUri] varchar(500),
		[RequestBody] varchar(max),
		[InnerException] varchar(4000) NULL,
		[StackTrace] varchar(4000) NULL,
		[SessionId] UNIQUEIDENTIFIER NULL,
		CONSTRAINT [IDXC_TAB_LOG_BonDeCommande_IncomingMessages] PRIMARY KEY CLUSTERED 
		(
			[EventId] ASC
		)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, FILLFACTOR = 90) ON [PRIMARY]

	) ON [PRIMARY]

IF Not EXISTS (SELECT * FROM sys.default_constraints WHERE object_id = OBJECT_ID(N'[dbo].[DF_TAB_LOG_BonDeCommande_IncomingMessages_Date]') AND parent_object_id = OBJECT_ID(N'[dbo].[TAB_LOG_BonDeCommande_IncomingMessages]'))
BEGIN
	IF NOT EXISTS (SELECT * FROM dbo.sysobjects WHERE id = OBJECT_ID(N'[DF_TAB_LOG_BonDeCommande_IncomingMessages_Date]') AND type = 'D')
	BEGIN
		ALTER TABLE [dbo].[TAB_LOG_BonDeCommande_IncomingMessages] ADD  CONSTRAINT [DF_TAB_LOG_BonDeCommande_IncomingMessages_Date]  DEFAULT (GETDATE()) FOR [DateHeure]
	END
END

IF Not EXISTS (SELECT * FROM sys.default_constraints WHERE object_id = OBJECT_ID(N'[dbo].[DF_TAB_LOG_BonDeCommande_IncomingMessages_Machine]') AND parent_object_id = OBJECT_ID(N'[dbo].[TAB_LOG_BonDeCommande_IncomingMessages]'))
BEGIN
	IF NOT EXISTS (SELECT * FROM dbo.sysobjects WHERE id = OBJECT_ID(N'[DF_TAB_LOG_BonDeCommande_IncomingMessages_Machine]') AND type = 'D')
	BEGIN
		ALTER TABLE [dbo].[TAB_LOG_BonDeCommande_IncomingMessages] ADD  CONSTRAINT [DF_TAB_LOG_BonDeCommande_IncomingMessages_Machine]  DEFAULT (HOST_NAME()) FOR [Machine]
	END
END

IF Not EXISTS (SELECT * FROM sys.default_constraints WHERE object_id = OBJECT_ID(N'[dbo].[DF_TAB_LOG_BonDeCommande_IncomingMessages_Utilisateur]') AND parent_object_id = OBJECT_ID(N'[dbo].[TAB_LOG_BonDeCommande_IncomingMessages]'))
BEGIN
	IF NOT EXISTS (SELECT * FROM dbo.sysobjects WHERE id = OBJECT_ID(N'[DF_TAB_LOG_BonDeCommande_IncomingMessages_Utilisateur]') AND type = 'D')
	BEGIN
		ALTER TABLE [dbo].[TAB_LOG_BonDeCommande_IncomingMessages] ADD  CONSTRAINT [DF_TAB_LOG_BonDeCommande_IncomingMessages_Utilisateur]  DEFAULT (SUSER_NAME()) FOR [Utilisateur]
	END
END

	PRINT 'Table [TAB_LOG_BonDeCommande_IncomingMessages] créée avec succes'
END 