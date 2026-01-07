 /* =============================================
Solution :	
Script :	/ScriptsSQL/01-NOYAU/CEN/CENT/06-LOG/10_Table/10_003_TAB_LOG_BonDeCommande_OutgoingMessages.sql

Description:	
Table contenant les logs sortant de l'application API Bon de commande
============================================= */

IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[TAB_LOG_BonDeCommande_OutgoingMessages]') AND type in (N'U'))
BEGIN
	CREATE TABLE [dbo].TAB_LOG_BonDeCommande_OutgoingMessages(
		[EventId] int IDENTITY(1,1) NOT NULL,
		[DateHeure] datetime NOT NULL, 
		[Type] varchar(50) NULL,
		[Source] varchar(255) NULL,
		[Machine] varchar(255) NULL,
		[Utilisateur] varchar(255) NULL,
		[Message] varchar(4000) NULL,
		[ResponseStatus] int,
		[ResponseMethod] varchar(500),
		[ResponseUri] varchar(500),
		[ResponseBody] varchar(max),
		[InnerException] varchar(4000) NULL,
		[StackTrace] varchar(4000) NULL,
		[SessionId] UNIQUEIDENTIFIER NULL,
		CONSTRAINT [IDXC_TAB_LOG_BonDeCommande_OutgoingMessages] PRIMARY KEY CLUSTERED 
		(
			[EventId] ASC
		)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, FILLFACTOR = 90) ON [PRIMARY]

	) ON [PRIMARY]
	 
IF Not EXISTS (SELECT * FROM sys.default_constraints WHERE object_id = OBJECT_ID(N'[dbo].[TAB_LOG_BonDeCommande_OutgoingMessages_Date]') AND parent_object_id = OBJECT_ID(N'[dbo].[TAB_LOG_BonDeCommande_OutgoingMessages]'))
BEGIN
	IF NOT EXISTS (SELECT * FROM dbo.sysobjects WHERE id = OBJECT_ID(N'[TAB_LOG_BonDeCommande_OutgoingMessages_Date]') AND type = 'D')
	BEGIN
		ALTER TABLE [dbo].[TAB_LOG_BonDeCommande_OutgoingMessages] ADD  CONSTRAINT [TAB_LOG_BonDeCommande_OutgoingMessages_Date]  DEFAULT (GETDATE()) FOR [DateHeure]
	END
END

IF Not EXISTS (SELECT * FROM sys.default_constraints WHERE object_id = OBJECT_ID(N'[dbo].[TAB_LOG_BonDeCommande_OutgoingMessages_Machine]') AND parent_object_id = OBJECT_ID(N'[dbo].[TAB_LOG_BonDeCommande_OutgoingMessages]'))
BEGIN
	IF NOT EXISTS (SELECT * FROM dbo.sysobjects WHERE id = OBJECT_ID(N'[TAB_LOG_BonDeCommande_OutgoingMessages_Machine]') AND type = 'D')
	BEGIN
		ALTER TABLE [dbo].[TAB_LOG_BonDeCommande_OutgoingMessages] ADD  CONSTRAINT [TAB_LOG_BonDeCommande_OutgoingMessages_Machine]  DEFAULT (HOST_NAME()) FOR [Machine]
	END
END

IF Not EXISTS (SELECT * FROM sys.default_constraints WHERE object_id = OBJECT_ID(N'[dbo].[TAB_LOG_BonDeCommande_OutgoingMessages_Utilisateur]') AND parent_object_id = OBJECT_ID(N'[dbo].[TAB_LOG_BonDeCommande_OutgoingMessages]'))
BEGIN
	IF NOT EXISTS (SELECT * FROM dbo.sysobjects WHERE id = OBJECT_ID(N'[TAB_LOG_BonDeCommande_OutgoingMessages_Utilisateur]') AND type = 'D')
	BEGIN
		ALTER TABLE [dbo].[TAB_LOG_BonDeCommande_OutgoingMessages] ADD  CONSTRAINT [TAB_LOG_BonDeCommande_OutgoingMessages_Utilisateur]  DEFAULT (SUSER_NAME()) FOR [Utilisateur]
	END
END


	PRINT 'Table [TAB_LOG_BonDeCommande_OutgoingMessages] créée avec succes'
END 