# Anonymous Workshop fixtures for the mixed-colony suite. No subscriptions or game profile changes.
[CmdletBinding()]
param(
    [ValidateSet('3421959154','3845638184','3846640934','3846126389','3651799915','3622694946','3657580708','3469863391','3480089301',
        '3758115669','2020041005','2893157989','3742031864','3763119008','2816826107','3292351432','2988200143','1837246563','2326430787','2108324996','839005762','2988801276','1578693166','3256974620','3473140562','3568994651','2925432336','2920751126','1541721856','2026992161','2751849453')]
    [string[]] $Items = @('3568994651','2925432336','2920751126','1541721856','2751849453'),
    [switch] $Experimental,
    [switch] $Offline
)
$ErrorActionPreference = 'Stop'
$homeDir = Join-Path $PSScriptRoot 'Profile/CreatureLab/SteamCMD'
$library = Join-Path $homeDir 'isolated'
$content = Join-Path $library 'steamapps/workshop/content/294100'
$exe = Join-Path $homeDir 'steamcmd.exe'
if ($Experimental) { $Items += '2026992161' }
$Items = @($Items | Select-Object -Unique)

if (!$Offline) {
    if (!(Test-Path -LiteralPath $exe)) {
        New-Item -ItemType Directory -Path $homeDir -Force | Out-Null
        $zip = Join-Path $homeDir 'installer.zip'
        Invoke-WebRequest 'https://steamcdn-a.akamaihd.net/client/installer/steamcmd.zip' -OutFile $zip
        Expand-Archive -LiteralPath $zip -DestinationPath $homeDir
    }
    $signature = Get-AuthenticodeSignature -FilePath $exe
    if ($signature.Status -ne 'Valid' -or $signature.SignerCertificate.Subject -notmatch '^CN=Valve( Corp\.?)?,') {
        throw 'Expected a signed Valve SteamCMD installation.'
    }
    $arguments = @('+force_install_dir',$library,'+login','anonymous')
    foreach ($id in $Items) { $arguments += '+workshop_download_item','294100',$id }
    $arguments += '+quit'
    Push-Location -LiteralPath $homeDir
    try {
        # The bootstrapper can exit with code 1 even after the updated client
        # finishes successfully. Check each request instead of trusting an old cache.
        $downloaded = @{}
        & $exe @arguments | ForEach-Object {
            if ($_ -match 'Success\. Downloaded item (\d+) to ') { $downloaded[$Matches[1]] = $true }
            Write-Host $_
        }
        $missing = @($Items | Where-Object { !$downloaded[$_] })
        if ($missing.Count) { throw "SteamCMD could not confirm $($missing -join ', '). Check $homeDir/logs/workshop_log.txt" }
    } finally { Pop-Location }
}

foreach ($id in $Items) {
    $dir = Join-Path $content $id
    $about = Join-Path $dir 'About/About.xml'
    if (!(Test-Path -LiteralPath $about)) { throw "Missing metadata for $id in $dir" }
    $mod = ([xml](Get-Content -LiteralPath $about -Raw -Encoding UTF8)).ModMetaData
    [pscustomobject]@{
        Item = $id
        Package = $mod.packageId
        Advertises17 = $mod.supportedVersions.li -contains '1.7'
        Path = $dir
    }
}
