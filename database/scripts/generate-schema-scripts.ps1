<#
  Regenerates the SQL scripts in database\scripts\schema from the EF Core migrations.
  Run after every "dotnet ef migrations add <Name>":
      powershell -ExecutionPolicy Bypass -File database\scripts\generate-schema-scripts.ps1
  Writes one idempotent script per migration (safe to run twice) plus all.sql with every migration.
#>
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..')
$out = Join-Path $PSScriptRoot 'schema'
New-Item -ItemType Directory -Force $out | Out-Null
Push-Location $root
try {
    dotnet tool restore | Out-Null
    dotnet build src/EventMngt.Api -v q -nologo | Out-Null
    $ef = @('ef', '--no-build', '-p', 'src/EventMngt.Infrastructure', '-s', 'src/EventMngt.Api')
    $migrations = Get-ChildItem src/EventMngt.Infrastructure/Persistence/Migrations -Filter '*_*.cs' |
        Where-Object { $_.Name -notlike '*.Designer.cs' } | Sort-Object Name | ForEach-Object { $_.BaseName }
    $previous = '0'
    $n = 1
    foreach ($m in $migrations) {
        $name = ($m -split '_', 2)[1]
        $file = Join-Path $out ('{0:D3}_{1}.sql' -f $n, $name)
        dotnet @ef migrations script $previous $m --idempotent -o $file | Out-Null
        Write-Host "wrote $file"
        $previous = $m
        $n++
    }
    dotnet @ef migrations script --idempotent -o (Join-Path $out 'all.sql') | Out-Null
    Write-Host "wrote $(Join-Path $out 'all.sql')"
} finally { Pop-Location }
