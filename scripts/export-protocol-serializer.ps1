# Refresh Yggdrasil/Runtime/Protocol/Generated from the System.Text.Json source generator.
# The generator project lives outside the Unity package. Unity compiles the committed
# copy and must not load System.Text.Json.SourceGeneration.dll.
# Pass -Check to fail when the committed copy has drifted.
param([switch]$Check)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
$project = Join-Path $root "scripts/protocol-generator/Yggdrasil.Protocol.Generator.csproj"
$dest = Join-Path $root "Yggdrasil/Runtime/Protocol/Generated"
$out = Join-Path ([System.IO.Path]::GetTempPath()) ("stj-gen-" + [guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Path $out | Out-Null
try {
    dotnet build $project -t:Rebuild `
        -p:EmitCompilerGeneratedFiles=true `
        -p:CompilerGeneratedFilesOutputPath=$out `
        --nologo -v q
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

    $src = Get-ChildItem -Path $out -Recurse -Directory -Filter "System.Text.Json.SourceGeneration.JsonSourceGenerator" | Select-Object -First 1
    if (-not $src) { throw "The System.Text.Json source generator did not emit any files." }

    function Normalize([string]$path) {
        $text = [System.IO.File]::ReadAllText($path)
        if ($text.Length -gt 0 -and [int][char]$text[0] -eq 0xFEFF) { $text = $text.Substring(1) }
        $text = $text.Replace("`r`n", "`n").Replace("`r", "`n")
        if (-not $text.EndsWith("`n")) { $text += "`n" }
        return $text
    }

    if ($Check) {
        $status = 0
        foreach ($file in Get-ChildItem "$($src.FullName)/*.g.cs") {
            $committed = Join-Path $dest $file.Name
            if (-not (Test-Path $committed) -or (Normalize $file.FullName) -ne (Normalize $committed)) {
                Write-Error "drift: $($file.Name)"
                $status = 1
            }
        }
        if ($status -ne 0) { exit $status }
        exit 0
    }

    New-Item -ItemType Directory -Path $dest -Force | Out-Null
    Get-ChildItem "$dest/*.g.cs" -ErrorAction SilentlyContinue | Remove-Item
    foreach ($file in Get-ChildItem "$($src.FullName)/*.g.cs") {
        $text = Normalize $file.FullName
        [System.IO.File]::WriteAllText((Join-Path $dest $file.Name), $text)
    }
    Write-Host "Wrote generated serializer sources to $dest"
}
finally {
    Remove-Item -Recurse -Force $out -ErrorAction SilentlyContinue
}
