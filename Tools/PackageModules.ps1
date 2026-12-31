# Make local installation archives from an explicit allowlist. No Workshop IDs,
# dev assemblies, optional providers, source files or local saves are included.
param([string]$Destination=(Join-Path $PSScriptRoot '../Tests/Profile/Modules/Packages'))
$ErrorActionPreference='Stop'
$root=Split-Path $PSScriptRoot
& "$root/Build.ps1"
& "$root/Tests/Localization.ps1"
& "$root/Tests/Modules.ps1"
New-Item -ItemType Directory -Path $Destination -Force | Out-Null
$module='RimRealms'
$paths=@('About/About.xml','About/Preview.png','Defs','Textures','Languages','Bestiary',
    'Assemblies/RimDND.dll','Patches','LoadFolders.xml','Biotech','WithoutBiotech','Sounds')
$files=@{}
foreach($path in $paths){
    foreach($item in Get-ChildItem -LiteralPath "$root/$path" -Recurse -File){
        if($item.Extension -notin '.xml','.png','.dds','.dll','.txt' -and !($path -eq 'Sounds' -and $item.Extension -eq '.ogg')){throw "Unexpected file $item"}
        $relative=[IO.Path]::GetRelativePath($root,$item.FullName).Replace('\','/')
        if($item.Extension -eq '.dll' -and $relative -ne 'Assemblies/RimDND.dll'){throw "Unexpected DLL $relative"}
        $files[$relative]=$item.FullName
    }
}
foreach($name in 'LICENSE','NOTICE.md'){$files[$name]=Join-Path $root $name}
function Write-VerifiedPackage($module,$files){
    $zip=Join-Path $Destination ($module+'-1.7.zip')
    $temp=Join-Path $Destination ([guid]::NewGuid().ToString()+'.zip')
    $a=[IO.Compression.ZipFile]::Open($temp,'Create')
    try{
        foreach($key in $files.Keys|Sort-Object){
            [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($a,$files[$key],"$module/$key",'Optimal')|Out-Null
        }
    }finally{$a.Dispose()}
    $a=[IO.Compression.ZipFile]::OpenRead($temp)
    try{
        if($a.Entries.Count -ne $files.Count){throw "Incorrect file count for $module"}
        foreach($key in $files.Keys){
            $entry=$a.GetEntry("$module/$key")
            $stream=$entry.Open()
            try{
                $hash=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($stream))
                if($hash -ne (Get-FileHash -LiteralPath $files[$key]).Hash){throw "Mismatch in $key"}
            }finally{$stream.Dispose()}
        }
    }finally{$a.Dispose()}
    Move-Item -LiteralPath $temp -Destination $zip -Force
    "Verified $module ($($files.Count) files) at $zip"
}

Write-VerifiedPackage $module $files
# The old Workshop IDs retain only migration notices and their original previews.
foreach($bridge in 'RimRealmsAncestors','RimRealmsBestiary'){
    $entries=@{}
    foreach($path in 'About/About.xml','About/Preview.png','Languages/English/Keyed/Migration.xml','Languages/ChineseSimplified/Keyed/Migration.xml'){
        $entries[$path]=(Resolve-Path -LiteralPath "$root/Addons/$bridge/$path").Path
    }
    foreach($name in 'LICENSE','NOTICE.md'){$entries[$name]=Join-Path $root $name}
    Write-VerifiedPackage $bridge $entries
}
