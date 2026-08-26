[CmdletBinding()]
param(
    [string]$Configuration = 'Release',
    [string]$Runtime = 'win-x64',
    [string]$Version
)

$ErrorActionPreference = 'Stop'

$repositoryRoot = Split-Path -Parent $PSScriptRoot
$projectPath = Join-Path $repositoryRoot 'Ekrayvo.csproj'
$installerScript = Join-Path $repositoryRoot 'installer\Ekrayvo.iss'
$artifactsDirectory = Join-Path $repositoryRoot 'artifacts'
$publishDirectory = Join-Path $artifactsDirectory 'publish'
$installerDirectory = Join-Path $artifactsDirectory 'installer'

if ([string]::IsNullOrWhiteSpace($Version)) {
    [xml]$project = Get-Content -LiteralPath $projectPath
    $Version = [string]$project.Project.PropertyGroup.Version
}

if ([string]::IsNullOrWhiteSpace($Version)) {
    throw 'Не удалось определить версию приложения из Ekrayvo.csproj.'
}

$resolvedRoot = [System.IO.Path]::GetFullPath($repositoryRoot).TrimEnd('\') + '\'
foreach ($directory in @($publishDirectory, $installerDirectory)) {
    $resolvedDirectory = [System.IO.Path]::GetFullPath($directory)
    if (-not $resolvedDirectory.StartsWith($resolvedRoot, [System.StringComparison]::OrdinalIgnoreCase)) {
        throw "Небезопасный путь к каталогу сборки: $resolvedDirectory"
    }

    if (Test-Path -LiteralPath $resolvedDirectory) {
        Remove-Item -LiteralPath $resolvedDirectory -Recurse -Force
    }
    New-Item -ItemType Directory -Path $resolvedDirectory -Force | Out-Null
}

$isccCandidates = @(
    (Join-Path $env:LOCALAPPDATA 'Programs\Inno Setup 6\ISCC.exe'),
    (Join-Path $env:LOCALAPPDATA 'Programs\Inno Setup 7\ISCC.exe'),
    (Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 6\ISCC.exe'),
    (Join-Path $env:ProgramFiles 'Inno Setup 6\ISCC.exe'),
    (Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 7\ISCC.exe'),
    (Join-Path $env:ProgramFiles 'Inno Setup 7\ISCC.exe')
) | Where-Object { -not [string]::IsNullOrWhiteSpace($_) }

$isccPath = $isccCandidates | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
if (-not $isccPath) {
    $isccCommand = Get-Command ISCC.exe -ErrorAction SilentlyContinue
    if ($isccCommand) {
        $isccPath = $isccCommand.Source
    }
}

if (-not $isccPath) {
    throw 'Inno Setup не найден. Установите Inno Setup 6.7 или новее: https://jrsoftware.org/isdl.php'
}

Write-Host "Восстановление пакетов..."
& dotnet restore $projectPath --locked-mode -r $Runtime
if ($LASTEXITCODE -ne 0) { throw 'dotnet restore завершился с ошибкой.' }

Write-Host "Публикация самодостаточной сборки $Runtime..."
& dotnet publish $projectPath `
    -c $Configuration `
    -r $Runtime `
    --self-contained true `
    --no-restore `
    -o $publishDirectory `
    /p:PublishSingleFile=false `
    /p:PublishTrimmed=false `
    /p:DebugType=None `
    /p:DebugSymbols=false
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish завершился с ошибкой.' }

$publishedExecutable = Join-Path $publishDirectory 'Ekrayvo.exe'
if (-not (Test-Path -LiteralPath $publishedExecutable)) {
    throw "Не найден опубликованный файл: $publishedExecutable"
}

Write-Host "Сборка установщика Ekrayvo $Version..."
& $isccPath `
    "/DMyAppVersion=$Version" `
    "/DSourceDir=$publishDirectory" `
    "/DOutputDir=$installerDirectory" `
    $installerScript
if ($LASTEXITCODE -ne 0) { throw 'Компилятор Inno Setup завершился с ошибкой.' }

$setupPath = Join-Path $installerDirectory "Ekrayvo-Setup-$Version.exe"
if (-not (Test-Path -LiteralPath $setupPath)) {
    throw "Не найден готовый установщик: $setupPath"
}

$setupFile = Get-Item -LiteralPath $setupPath
$setupHash = Get-FileHash -LiteralPath $setupPath -Algorithm SHA256

Write-Host ''
Write-Host "Готово: $($setupFile.FullName)"
Write-Host ("Размер: {0:N1} МБ" -f ($setupFile.Length / 1MB))
Write-Host "SHA-256: $($setupHash.Hash)"
