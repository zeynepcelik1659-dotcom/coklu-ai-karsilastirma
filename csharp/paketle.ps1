# Hocaya / baska bir bilgisayara verilecek C# teslim paketini (zip) olusturur.
#
# Paketin icinde:
#   Uygulama\   -> CokluAI.exe (kurulum gerektirmez, .NET de gerekmez), providers.json ve
#                  .env.example (anahtarsiz pakette) ya da .env (anahtarli pakette)
#   KaynakKod\  -> Visual Studio cozumu (CokluAI.sln), kaynak kodlar ve testler
#   KURULUM.txt -> baska bilgisayarda calistirma adimlari; pakete gore KURULUM_ANAHTARLI.txt
#                  veya KURULUM_ANAHTARSIZ.txt dosyasindan kopyalanir
#
# Pakete GIRMEYENLER: bin, obj, publish, data, logs ve - aksi istenmedikce - .env (API anahtarlari).
# Paketi alan kisinin isine yaramayan paketle.bat, paketle.ps1 ve .gitignore da girmez.
#
# Kullanim:
#   paketle.bat                 anahtarsiz paket (GitHub'a da konabilir)
#   paketle.bat -Anahtarlarla   .env de eklenir (Uygulama\ ve KaynakKod\ icine);
#                               YALNIZCA hocaya ozel teslim icin

param([switch]$Anahtarlarla)

$ErrorActionPreference = 'Stop'
$csharp = $PSScriptRoot
$root = Split-Path $csharp -Parent
$utf8 = New-Object System.Text.UTF8Encoding($false)

# .env dosyasini bul: once csharp klasoru, sonra proje kok klasoru
$envPath = @("$csharp\.env", "$root\.env") | Where-Object { Test-Path $_ } | Select-Object -First 1
if ($Anahtarlarla -and -not $envPath) {
    Write-Host "[HATA] .env dosyasi bulunamadi. Once anahtarlari .env dosyasina yazin." -ForegroundColor Red
    exit 1
}

Write-Host "1/4  Uygulama derleniyor (tek dosyalik exe)..."
$publish = Join-Path $csharp 'publish\app'
if (Test-Path $publish) { Remove-Item $publish -Recurse -Force }
dotnet publish "$csharp\src\CokluAI.App" -c Release -o $publish -nologo -v q
if ($LASTEXITCODE -ne 0) { Write-Host "[HATA] Derleme basarisiz." -ForegroundColor Red; exit 1 }

Write-Host "2/4  Testler calistiriliyor..."
dotnet test "$csharp\tests\CokluAI.Tests" -nologo -v q
if ($LASTEXITCODE -ne 0) { Write-Host "[HATA] Testler basarisiz; paket olusturulmadi." -ForegroundColor Red; exit 1 }

Write-Host "3/4  Paket klasoru hazirlaniyor..."
$stamp = Get-Date -Format 'yyyyMMdd-HHmm'
$suffix = if ($Anahtarlarla) { '_ANAHTARLI' } else { '' }
$name = "CokluAI_CSharp_teslim_$stamp$suffix"
$outDir = Join-Path $root 'teslim'
$stage = Join-Path $outDir $name
$top = Join-Path $stage 'CokluAI'
New-Item -ItemType Directory -Force "$top\Uygulama", "$top\KaynakKod" | Out-Null

# Uygulama: exe ve yanindaki ayar dosyalari
Copy-Item "$publish\CokluAI.exe", "$publish\providers.json" "$top\Uygulama"
if (-not $Anahtarlarla) { Copy-Item "$publish\.env.example" "$top\Uygulama" }

# Kaynak kod: derleme ciktilari ve gizli dosyalar haric
$skipDirs = @('bin', 'obj', 'publish', '.vs', 'data', 'logs', 'TestResults')
$skipFiles = @('.env', '.gitignore', 'paketle.bat', 'paketle.ps1', 'KURULUM_ANAHTARLI.txt', 'KURULUM_ANAHTARSIZ.txt')
Get-ChildItem $csharp -Recurse -File -Force | ForEach-Object {
    $rel = $_.FullName.Substring($csharp.Length + 1)
    $parts = $rel -split '\\'
    if ($parts | Where-Object { $skipDirs -contains $_ }) { return }
    if ($skipFiles -contains $_.Name -or $_.Name -like '*.user' -or $_.Name -like '*.suo') { return }
    $dest = Join-Path "$top\KaynakKod" $rel
    New-Item -ItemType Directory -Force (Split-Path $dest -Parent) | Out-Null
    Copy-Item $_.FullName $dest
}

# Kurulum talimati en uste: her pakete yalnizca kendi talimati konur
$kurulum = if ($Anahtarlarla) { 'KURULUM_ANAHTARLI.txt' } else { 'KURULUM_ANAHTARSIZ.txt' }
Copy-Item "$csharp\$kurulum" "$top\KURULUM.txt"
$doc = Join-Path (Split-Path $csharp -Parent) "docs\Proje_Dokumantasyonu_CSharp.docx"
if (Test-Path $doc) { Copy-Item $doc "$top\Proje_Dokumantasyonu.docx" }

$kept = @(); $dropped = @()
if ($Anahtarlarla) {
    # Yalnizca uygulamanin kullandigi ve dolu olan ayarlar pakete girer
    $used = [System.Collections.Generic.HashSet[string]]::new([string[]]@('MAX_QUESTION_CHARS', 'SUMMARY_PROVIDERS'))
    $providers = Get-Content "$publish\providers.json" -Raw -Encoding utf8 | ConvertFrom-Json
    foreach ($p in $providers.providers) {
        if ($p.api_key_env) { [void]$used.Add($p.api_key_env) }
        foreach ($m in [regex]::Matches([string]$p.base_url, '\{([A-Z0-9_]+)\}')) { [void]$used.Add($m.Groups[1].Value) }
    }
    $lines = @()
    foreach ($line in [IO.File]::ReadAllLines($envPath, $utf8)) {
        if ($line.TrimStart().StartsWith('#') -or -not $line.Contains('=')) { continue }
        $i = $line.IndexOf('=')
        $key = $line.Substring(0, $i).Trim(); $value = $line.Substring($i + 1).Trim()
        if (-not $value) { continue }
        if ($used.Contains($key)) { $lines += "$key=$value"; $kept += $key } else { $dropped += $key }
    }
    $envText = ($lines -join "`r`n") + "`r`n"
    # Exe kendi klasorundeki .env'i okur. Visual Studio'dan (F5) calistirirken program .env'i
    # bin klasorunun ust klasorlerinde arar; Uygulama klasoru o yolda olmadigi icin ayni dosya
    # CokluAI.sln'nin yanina da konur.
    [IO.File]::WriteAllText("$top\Uygulama\.env", $envText, $utf8)
    [IO.File]::WriteAllText("$top\KaynakKod\.env", $envText, $utf8)
}

Write-Host "4/4  Zip olusturuluyor..."
$zip = Join-Path $outDir "$name.zip"
if (Test-Path $zip) { Remove-Item $zip -Force }
# Compress-Archive (PowerShell 5) yol ayiraci olarak "\" yazar; bazi zip programlari bunu
# yanlis okur. Bu yuzden zip, standart "/" ayiraciyla .NET uzerinden olusturulur.
Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
$archive = [IO.Compression.ZipFile]::Open($zip, 'Create')
try {
    Get-ChildItem $top -Recurse -File -Force | ForEach-Object {
        $entry = 'CokluAI/' + $_.FullName.Substring($top.Length + 1).Replace('\', '/')
        [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $_.FullName, $entry, 'Optimal')
    }
} finally {
    $archive.Dispose()
}
Remove-Item $stage -Recurse -Force

$fileCount = (Get-ChildItem $publish -File).Count
Write-Host ""
Write-Host "Teslim paketi olusturuldu:" -ForegroundColor Green
Write-Host "  $zip  ($([math]::Round((Get-Item $zip).Length / 1MB, 1)) MB)"
if ($Anahtarlarla) {
    Write-Host ""
    Write-Host ("Pakete konan ayarlar : " + ($kept -join ', '))
    if ($dropped) { Write-Host ("Kullanilmadigi icin pakete KONMAYANLAR: " + ($dropped -join ', ')) }
    Write-Host ""
    Write-Host "[DIKKAT] Bu paket API anahtarlarinizi iceriyor. GitHub'a veya herkese acik bir yere" -ForegroundColor Yellow
    Write-Host "yuklemeyin; yalnizca hocaya ozel olarak verin. Degerlendirme bitince anahtarlari yenileyin." -ForegroundColor Yellow
} else {
    Write-Host ""
    Write-Host "Bu pakette API anahtari yok. Karsi tarafta anahtarlar uygulama icinden (sistem kartina"
    Write-Host "tiklayarak) ya da Uygulama klasorundeki .env dosyasina yazilarak eklenir (KURULUM.txt)."
}
