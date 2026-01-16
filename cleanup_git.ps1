# Script de nettoyage Git - Version améliorée
Write-Host "🧹 Nettoyage complet du repository Git..." -ForegroundColor Cyan

# 1. Reset de tous les fichiers staged
Write-Host "`n1️⃣ Reset du staging area..." -ForegroundColor Yellow
git reset

# 2. Nettoyer les fichiers bin/obj/.vs du cache Git
Write-Host "`n2️⃣ Suppression des artifacts de build du cache Git..." -ForegroundColor Yellow
Write-Host "   (Ceci peut prendre quelques secondes...)" -ForegroundColor Gray

# Utiliser git rm avec --cached pour retirer du tracking sans supprimer
$foldersToRemove = @("bin", "obj", ".vs")
foreach ($folder in $foldersToRemove) {
    if (Test-Path $folder) {
        git rm -r --cached $folder --ignore-unmatch 2>$null | Out-Null
        Write-Host "   ✓ Cache nettoyé pour: $folder" -ForegroundColor Green
    }
}

# 3. Vérifier/Mettre à jour le .gitignore
Write-Host "`n3️⃣ Vérification du .gitignore..." -ForegroundColor Yellow
$gitignoreContent = Get-Content .gitignore -Raw -ErrorAction SilentlyContinue

$requiredIgnores = @("bin/", "obj/", ".vs/", "*.user")
$missingIgnores = @()

foreach ($ignore in $requiredIgnores) {
    if ($gitignoreContent -notmatch [regex]::Escape($ignore)) {
        $missingIgnores += $ignore
    }
}

if ($missingIgnores.Count -gt 0) {
    Write-Host "   ⚠️  Ajout d'entrées manquantes au .gitignore" -ForegroundColor Yellow
    Add-Content .gitignore "`n# Build artifacts"
    foreach ($ignore in $missingIgnores) {
        Add-Content .gitignore $ignore
        Write-Host "   + $ignore" -ForegroundColor Cyan
    }
}

# 4. Supprimer les scripts temporaires
Write-Host "`n4️⃣ Suppression des fichiers temporaires..." -ForegroundColor Yellow
$tempFiles = @(
    "add_breadcrumbs.ps1",
    "add_setpageinfos.ps1", 
    "update_program.ps1",
    "test_compile.cs",
    "build_output.txt",
    "temp_program.txt"
)

foreach ($file in $tempFiles) {
    if (Test-Path $file) {
        Remove-Item $file -Force
        Write-Host "   ✓ Supprimé: $file" -ForegroundColor Green
    }
}

# 5. Ajouter UNIQUEMENT les fichiers pertinents
Write-Host "`n5️⃣ Ajout des fichiers modifiés au staging..." -ForegroundColor Yellow

$filesToAdd = @(
    "BonDeCommande.Web/Pages/Admin/AdminDashboard.razor",
    "BonDeCommande.Web/Pages/Admin/AdminDashboard.razor.cs",
    "BonDeCommande.Web/Pages/Admin/AdminArticles.razor",
    "BonDeCommande.Web/Pages/Admin/AdminArticles.razor.cs",
    "BonDeCommande.Web/Pages/Admin/AdminPosts.razor",
    "BonDeCommande.Web/Pages/Admin/AdminPosts.razor.cs",
    "BonDeCommande.Web/Pages/Admin/AdminRights.razor",
    "BonDeCommande.Web/Pages/Admin/AdminRights.razor.cs",
    "BonDeCommande.Web/Pages/Admin/AdminUsers.razor",
    "BonDeCommande.Web/Pages/Admin/AdminUsers.razor.cs",
    "BonDeCommande.Web/Layout/MesFilledSimpleLayout.razor.cs",
    "BonDeCommande.Web/Program.cs"
)

foreach ($file in $filesToAdd) {
    if (Test-Path $file) {
        git add $file
        Write-Host "   ✓ Ajouté: $file" -ForegroundColor Green
    }
}

# Ajouter le .gitignore s'il a été modifié
git add .gitignore 2>$null

Write-Host "`n✅ Nettoyage terminé!" -ForegroundColor Green
Write-Host "`n📊 Résumé:" -ForegroundColor Cyan

$staged = git diff --name-only --cached
Write-Host "   Fichiers staged: $($staged.Count)" -ForegroundColor White
$staged | ForEach-Object { Write-Host "   - $_" -ForegroundColor Gray }

Write-Host "`n💡 Pour commiter:" -ForegroundColor Cyan
Write-Host "   git commit -m `"feat: Ajout navigation breadcrumb pour pages admin`"" -ForegroundColor White
Write-Host "`n💡 Pour vérifier qu'il n'y a plus de fichiers modifiés:" -ForegroundColor Cyan  
Write-Host "   git status" -ForegroundColor White
