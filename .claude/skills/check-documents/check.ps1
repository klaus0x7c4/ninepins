# Writes every document of NinePins with invented data to build/samples/, renders the pages as PNG and
# checks the PDFs with veraPDF. Windows only (renderer of Windows, Windows PowerShell 5.1).
param([switch]$SkipVeraPdf)
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path "$PSScriptRoot\..\..\..").Path
$samples = "$root\build\samples"
$vera = "$root\build\tools\verapdf"

# 1. PDFs
if (Test-Path $samples) { Remove-Item "$samples\*.pdf", "$samples\*.png" }
Push-Location $root
try { dotnet test NinePins.slnx --filter-class NinePins.Tests.Desktop.SampleDocuments --explicit only }
finally { Pop-Location }
if ($LASTEXITCODE) { throw 'Writing the samples failed.' }
$pdfs = @(Get-ChildItem "$samples\*.pdf")
if (!$pdfs) { throw "No PDF in $samples." }

# 2. PNGs
Add-Type -AssemblyName System.Runtime.WindowsRuntime
$null = [Windows.Storage.StorageFile, Windows.Storage, ContentType = WindowsRuntime]
$null = [Windows.Data.Pdf.PdfDocument, Windows.Data.Pdf, ContentType = WindowsRuntime]
$null = [Windows.Storage.Streams.InMemoryRandomAccessStream, Windows.Storage.Streams, ContentType = WindowsRuntime]
$asTask = [System.WindowsRuntimeSystemExtensions].GetMethods() | Where-Object { $_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 }
$asResult = $asTask | Where-Object { $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1' } | Select-Object -First 1
$asAction = $asTask | Where-Object { !$_.IsGenericMethod } | Select-Object -First 1
function Wait-Result($operation, $type) { $asResult.MakeGenericMethod($type).Invoke($null, @($operation)).GetAwaiter().GetResult() }
foreach ($pdf in $pdfs) {
    $file = Wait-Result ([Windows.Storage.StorageFile]::GetFileFromPathAsync($pdf.FullName)) ([Windows.Storage.StorageFile])
    $document = Wait-Result ([Windows.Data.Pdf.PdfDocument]::LoadFromFileAsync($file)) ([Windows.Data.Pdf.PdfDocument])
    for ($i = 0; $i -lt $document.PageCount; $i++) {
        $options = New-Object Windows.Data.Pdf.PdfPageRenderOptions
        $options.DestinationWidth = 1000
        $stream = New-Object Windows.Storage.Streams.InMemoryRandomAccessStream
        $null = $asAction.Invoke($null, @($document.GetPage($i).RenderToStreamAsync($stream, $options))).GetAwaiter().GetResult()
        $png = [IO.File]::Create("$samples\$($pdf.BaseName)-$($i + 1).png")
        [System.IO.WindowsRuntimeStreamExtensions]::AsStreamForRead($stream).CopyTo($png)
        $png.Close()
    }
}
"$($pdfs.Count) PDFs, $(@(Get-ChildItem "$samples\*.png").Count) PNGs in $samples"
if ($SkipVeraPdf) { return }

# 3. veraPDF (needs Java), installed once into build/tools/
if (!(Get-ChildItem "$vera\bin\cli-*.jar" -ErrorAction SilentlyContinue)) {
    $setup = "$root\build\tools\verapdf-setup"
    $null = New-Item -ItemType Directory -Force $setup
    $ProgressPreference = 'SilentlyContinue'
    Invoke-WebRequest -UseBasicParsing https://software.verapdf.org/releases/verapdf-installer.zip -OutFile "$setup\setup.zip"
    Expand-Archive "$setup\setup.zip" $setup -Force
    Set-Content "$setup\auto.xml" @"
<?xml version="1.0" encoding="UTF-8" standalone="no"?>
<AutomatedInstallation langpack="eng">
<com.izforge.izpack.panels.htmlhello.HTMLHelloPanel id="welcome"/>
<com.izforge.izpack.panels.target.TargetPanel id="install_dir"><installpath>$vera</installpath></com.izforge.izpack.panels.target.TargetPanel>
<com.izforge.izpack.panels.packs.PacksPanel id="sdk_pack_select"><pack index="0" name="veraPDF GUI" selected="true"/><pack index="1" name="veraPDF Batch files" selected="true"/></com.izforge.izpack.panels.packs.PacksPanel>
<com.izforge.izpack.panels.install.InstallPanel id="install"/>
<com.izforge.izpack.panels.finish.FinishPanel id="finish"/>
</AutomatedInstallation>
"@
    java -jar (Get-ChildItem "$setup\*\verapdf-izpack-installer-*.jar").FullName "$setup\auto.xml"
    if ($LASTEXITCODE) { throw 'The installation of veraPDF failed.' }
}
$cli = (Get-ChildItem "$vera\bin\cli-*.jar").FullName
java -cp $cli org.verapdf.apps.GreenfieldCliWrapper -f 2u --format text $pdfs.FullName
if ($LASTEXITCODE) { throw 'Not every PDF is valid PDF/A-2u.' }
