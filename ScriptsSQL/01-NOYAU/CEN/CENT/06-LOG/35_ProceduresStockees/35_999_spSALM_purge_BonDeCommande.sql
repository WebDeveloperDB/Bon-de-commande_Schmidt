IF ( OBJECT_ID('dbo.spSALM_purge_BonDeCommande') IS NULL )
	EXEC ('CREATE PROCEDURE dbo.spSALM_purge_BonDeCommande AS SELECT '''' AS vide')
GO  
 
/* ======================================================================================
Solution		: MES-Gestion\BlocageAQuai\ScriptsSQL\01-NOYAU\CEN\CENT\05-LOG\35_ProceduresStockees
Script			: spSALM_purge_BonDeCommande
Description		: Purge des tables TAB_LOG_BonDeCommande_IncomingMessages / TAB_LOG_BonDeCommande_OutgoingMessages / TAB_LOG_BonDeCommande
Input parameter : @NombreJours int
				  @DatePurgeCar varchar(8)
========================================================================================= */

ALTER PROCEDURE dbo.spSALM_purge_BonDeCommande 
    @NombreJours INT,
	@DatePurgeCar NVARCHAR(8)
AS 
BEGIN
	DECLARE @DatePurge DATETIME
	DECLARE @Retour INT

	SET @DatePurge = convert(datetime, @DatePurgeCar)

	IF (ISNULL(@DatePurge,'') != '') 
	BEGIN
		IF( EXISTS (SELECT name FROM sys.tables WHERE name = 'TAB_LOG_BlocageAQuai_IncomingMessages'))
		BEGIN

			BEGIN TRANSACTION
				DELETE FROM dbo.TAB_LOG_BlocageAQuai_IncomingMessages WHERE DateHeure < @DatePurge
				IF @@ERROR <> 0 BEGIN
					SET @Retour = 1
					GOTO ERREUR
				END
			COMMIT TRANSACTION
		END

		IF( EXISTS (SELECT name FROM sys.tables WHERE name = 'TAB_LOG_BlocageAQuai_OutgoingMessages'))
		BEGIN
			BEGIN TRANSACTION
				DELETE FROM dbo.TAB_LOG_BlocageAQuai_OutgoingMessages WHERE DateHeure < @DatePurge
				IF @@ERROR <> 0 BEGIN
					SET @Retour = 2
					GOTO ERREUR
				END
			COMMIT TRANSACTION
		END

		IF( EXISTS (SELECT name FROM sys.tables WHERE name = 'TAB_LOG_BlocageAQuai'))
		BEGIN
			BEGIN TRANSACTION
				DELETE FROM dbo.TAB_LOG_BlocageAQuai WHERE [DateHeure] < @DatePurge
				IF @@ERROR <> 0 BEGIN
					SET @Retour = 3
					GOTO ERREUR
				END
			COMMIT TRANSACTION
		END

		IF( EXISTS (SELECT name FROM sys.tables WHERE name = 'TAB_BAQ_Transfert'))
		BEGIN
			BEGIN TRANSACTION
				DELETE FROM dbo.TAB_BAQ_Transfert WHERE [DateHeure] < @DatePurge
				IF @@ERROR <> 0 BEGIN
					SET @Retour = 4
					GOTO ERREUR
				END
			COMMIT TRANSACTION
		END
	END

	RETURN 0

	ERREUR:
		ROLLBACK TRANSACTION
		RAISERROR (N'Erreur numéro : %d', 16, 1, @Retour); 
		Return @Retour
END 
