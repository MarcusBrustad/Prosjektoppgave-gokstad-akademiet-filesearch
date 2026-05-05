$root = $PSScriptRoot

Write-Host "Building Worker..." -ForegroundColor Cyan
dotnet build "$root/src/FileSearch.Worker" --configuration Debug

Start-Process pwsh -ArgumentList "-NoExit", "-Command", "& { `$Host.UI.RawUI.WindowTitle = 'FileSearch | Worker'; cd '$root'; dotnet run --project src/FileSearch.Worker --no-build --environment Development }"
