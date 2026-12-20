param([string]$Upstream)
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $out = New-Item -Force -ItemType Directory -Path dist
    $csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
    & $csc /nologo /codepage:65001 /target:winexe /platform:x64 /optimize+ /r:System.Web.Extensions.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /win32icon:TipsyWisp.ico /out:dist\TipsyWisp.exe TipsyWisp.cs
    if ($LASTEXITCODE) { throw 'Launcher compilation failed' }
    if ($Upstream) {
        $project = Join-Path $Upstream 'src\FxePet'
        if (!(Test-Path "$project\FxePet.csproj")) { throw 'Pass the upstream v1.6.1 source root.' }
        $work = New-Item -ItemType Directory -Path (Join-Path 'build' ([guid]::NewGuid().ToString('N'))) -Force
        Get-ChildItem -LiteralPath $project -Exclude bin,obj | Copy-Item -Destination $work.FullName -Recurse
        Copy-Item .\PetColor\Core\*.cs "$work\Core" -Force
        Copy-Item .\PetColor\UI\*.cs "$work\UI" -Force
        dotnet publish "$work\FxePet.csproj" -c Release --self-contained false -o "$out\PetColor"
        if ($LASTEXITCODE) { throw 'Pet compilation failed' }
        Copy-Item "$Upstream\LICENSE" "$out\PetColor\LICENSE" -Force
    }
    Write-Host "Built $out\TipsyWisp.exe"
} finally { Pop-Location }
