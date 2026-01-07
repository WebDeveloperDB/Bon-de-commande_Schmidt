@echo off
echo "|---------|"
echo "|Procédure|"
echo "|---------|"
echo "Ce script doit etre lancer depuis une invite de commande ouverte dans son repertoire"
echo "Une fenetre va s'ouvrir si elle se ferme toute seule c'est qu'il y a un probleme avec msdeploy"
echo "Dans ce cas verifier que le site est bien arrete dans IIS et relancez le script"
echo "Dans le cas contraire fermez la fenetre en tapant exit"
echo "Si tout est OK continuez"
pause
@echo on
start /wait .\MES.WebTemplate.deploy.cmd /y
copy .\..\..\appsettings.variables.json .\..\Site\wwwroot\
