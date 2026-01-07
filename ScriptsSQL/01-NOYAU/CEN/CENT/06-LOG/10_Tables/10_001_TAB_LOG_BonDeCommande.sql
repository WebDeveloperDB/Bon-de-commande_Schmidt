 /* =============================================
Solution :	
Script :	/ScriptsSQL/01-NOYAU/CEN/CENT/06-LOG/10_Tables/10_001_TAB_LOG_BonDeCommande.sql
 
Description:	
Table contenant les logs interne de l'application API BonDeCommande
============================================= */ 

IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[TAB_LOG_BonDeCommande]') AND type in (N'U'))
BEGIN
	CREATE TABLE [dbo].TAB_LOG_BonDeCommande(
		[EventId] int IDENTITY(1,1) NOT NULL,
		[DateHeure] datetime NOT NULL, 
		[Type] varchar(50) NULL,
		[Source] varchar(255) NULL,
		[Machine] varchar(255) NULL,
		[Utilisateur] varchar(255) NULL,
		[Message] varchar(4000) NULL,
		[InnerException] varchar(4000) NULL,
		[StackTrace] varchar(4000) NULL,
		[SessionId] UNIQUEIDENTIFIER NULL,
		CONSTRAINT [IDXC_TAB_LOG_BonDeCommande] PRIMARY KEY CLUSTERED 
		(
			[EventId] ASC
		)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, FILLFACTOR = 90) ON [PRIMARY]

	) ON [PRIMARY]

IF Not EXISTS (SELECT * FROM sys.default_constraints WHERE object_id = OBJECT_ID(N'[dbo].[DF_TAB_LOG_BonDeCommande_Date]') AND parent_object_id = OBJECT_ID(N'[dbo].[TAB_LOG_BonDeCommande]'))
BEGIN
	IF NOT EXISTS (SELECT * FROM dbo.sysobjects WHERE id = OBJECT_ID(N'[DF_TAB_LOG_BonDeCommande_DateHeure]') AND type = 'D')
	BEGIN
		ALTER TABLE [dbo].[TAB_LOG_BonDeCommande] ADD  CONSTRAINT [DF_TAB_LOG_BonDeCommande_DateHeure]  DEFAULT (GETDATE()) FOR [DateHeure]
	END
END

	PRINT 'Table [TAB_LOG_BonDeCommande] créée avec succes'
END 