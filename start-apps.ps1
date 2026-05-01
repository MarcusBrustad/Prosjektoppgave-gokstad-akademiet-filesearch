$root = $PSScriptRoot

Write-Host "Building solution..." -ForegroundColor Cyan
dotnet build "$root/src/FileSearch.Core" --configuration Debug
dotnet build "$root/src/FileSearch.Api" --configuration Debug
dotnet build "$root/src/FileSearch.Worker" --configuration Debug
dotnet build "$root/src/FileSearch.Web" --configuration Debug

Start-Process pwsh -ArgumentList "-NoExit", "-Command", "& { `$Host.UI.RawUI.WindowTitle = 'FileSearch | API'; cd '$root'; dotnet run --project src/FileSearch.Api --launch-profile http --no-build }"
Start-Process pwsh -ArgumentList "-NoExit", "-Command", "& { `$Host.UI.RawUI.WindowTitle = 'FileSearch | Worker'; cd '$root'; dotnet run --project src/FileSearch.Worker --no-build }"
Start-Process pwsh -ArgumentList "-NoExit", "-Command", "& { `$Host.UI.RawUI.WindowTitle = 'FileSearch | Web'; cd '$root'; dotnet run --project src/FileSearch.Web --launch-profile http --no-build }"