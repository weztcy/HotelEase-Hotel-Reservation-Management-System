$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
if (-not (Test-Path -LiteralPath '.env')) {
  function New-Secret { $bytes = New-Object byte[] 24; [System.Security.Cryptography.RandomNumberGenerator]::Fill($bytes); return [Convert]::ToHexString($bytes).ToLowerInvariant() }
  $content = Get-Content -LiteralPath '.env.example' -Raw
  $content = $content.Replace('MYSQL_PASSWORD=generate-with-setup', ('MYSQL_PASSWORD=' + (New-Secret)))
  $content = $content.Replace('MYSQL_ROOT_PASSWORD=generate-with-setup', ('MYSQL_ROOT_PASSWORD=' + (New-Secret)))
  $content = $content.Replace('SEED_PASSWORD=generate-with-setup', ('SEED_PASSWORD=HotelEase!' + (New-Secret).Substring(0, 16)))
  [System.IO.File]::WriteAllText((Join-Path $PSScriptRoot '.env'), $content)
  Write-Host 'Konfigurasi lokal dibuat. Password akun demo tersedia pada SEED_PASSWORD di .env.'
}
docker compose up -d --build
if ($LASTEXITCODE -ne 0) { throw 'Docker Compose gagal. Periksa log di atas.' }
Write-Host 'HotelEase: http://localhost:4270 | Email lokal: http://localhost:8270'
