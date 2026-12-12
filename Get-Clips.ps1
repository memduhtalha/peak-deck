# Downloads the .lkd animations from github.com/youxufkhan/carozerra into .\clips
# For private use only: these are original car stereo animations. They are not part of this
# project and must not be redistributed.
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
$target = Join-Path $PSScriptRoot 'clips'
New-Item -ItemType Directory -Force $target | Out-Null

$list = Invoke-RestMethod 'https://api.github.com/repos/youxufkhan/carozerra/contents/assets/clips' -Headers @{ 'User-Agent' = 'clip-download' }
$files = @($list | Where-Object { $_.name -match '^[A-Za-z0-9_\-]+\.lkd$' })
$done = 0; $bad = 0
foreach ($file in $files) {
    $path = Join-Path $target $file.name
    if (-not (Test-Path $path)) {
        $url = 'https://raw.githubusercontent.com/youxufkhan/carozerra/main/assets/clips/' + $file.name
        Invoke-WebRequest $url -OutFile $path -UseBasicParsing
    }
    $head = New-Object byte[] 4
    $stream = [IO.File]::OpenRead($path); $stream.Read($head, 0, 4) | Out-Null; $stream.Close()
    if ([Text.Encoding]::ASCII.GetString($head) -eq 'zLKD') { $done++ } else { Remove-Item $path; $bad++ }
}
"$done of $($files.Count) clips ready, $bad rejected."
