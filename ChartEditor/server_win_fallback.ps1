$ErrorActionPreference = "Stop"
$RootDir = Split-Path -Parent $MyInvocation.MyCommand.Definition
$ProjectDir = Split-Path -Parent $RootDir
$ChartsDir = Join-Path $ProjectDir "Assets\Resources\Charts"
$AudioDir = Join-Path $ProjectDir "Assets\Resources\Audio"
$SfxDir = Join-Path $ProjectDir "Assets\Resources\SFX"
$SongsFile = Join-Path $ChartsDir "songs.json"

New-Item -ItemType Directory -Force -Path $ChartsDir | Out-Null
New-Item -ItemType Directory -Force -Path $AudioDir | Out-Null

$Listener = New-Object System.Net.Sockets.TcpListener([System.Net.IPAddress]::Loopback, 8765)
$Listener.Start()
Write-Host "DoubleMouse Chart Editor running at http://127.0.0.1:8765 (PowerShell built-in server)"

function Send-HttpResponse($Stream, [int]$Status, [string]$StatusText, [string]$ContentType, [byte[]]$Body, [hashtable]$ExtraHeaders = @{}) {
    $HeaderBuilder = New-Object System.Text.StringBuilder
    [void]$HeaderBuilder.Append("HTTP/1.1 $Status $StatusText`r`n")
    [void]$HeaderBuilder.Append("Content-Type: $ContentType`r`n")
    [void]$HeaderBuilder.Append("Content-Length: $($Body.Length)`r`n")
    [void]$HeaderBuilder.Append("Cache-Control: no-store`r`n")
    [void]$HeaderBuilder.Append("Connection: close`r`n")
    foreach ($k in $ExtraHeaders.Keys) {
        [void]$HeaderBuilder.Append("${k}: $($ExtraHeaders[$k])`r`n")
    }
    [void]$HeaderBuilder.Append("`r`n")
    $HeaderBytes = [System.Text.Encoding]::ASCII.GetBytes($HeaderBuilder.ToString())
    $Stream.Write($HeaderBytes, 0, $HeaderBytes.Length)
    if ($Body.Length -gt 0) {
        $Stream.Write($Body, 0, $Body.Length)
    }
}

try {
    while ($true) {
        $Client = $Listener.AcceptTcpClient()
        try {
            $Stream = $Client.GetStream()
            $Buffer = New-Object byte[] 65536
            $Mem = New-Object System.IO.MemoryStream
            $HeaderEnd = -1
            while ($true) {
                $Read = $Stream.Read($Buffer, 0, $Buffer.Length)
                if ($Read -le 0) { break }
                $Mem.Write($Buffer, 0, $Read)
                $Arr = $Mem.ToArray()
                $Ascii = [System.Text.Encoding]::ASCII.GetString($Arr)
                $Idx = $Ascii.IndexOf("`r`n`r`n")
                if ($Idx -ge 0) {
                    $HeaderEnd = $Idx + 4
                    break
                }
            }
            if ($HeaderEnd -lt 0) { continue }

            $AllBytes = $Mem.ToArray()
            $HeaderStr = [System.Text.Encoding]::ASCII.GetString($AllBytes, 0, $HeaderEnd - 4)
            $Lines = $HeaderStr -split "`r`n"
            $ReqParts = $Lines[0] -split " "
            $Method = $ReqParts[0]
            $RawTarget = $ReqParts[1]

            $Headers = @{}
            for ($i = 1; $i -lt $Lines.Length; $i++) {
                $Colon = $Lines[$i].IndexOf(":")
                if ($Colon -gt 0) {
                    $Headers[$Lines[$i].Substring(0, $Colon).Trim().ToLower()] = $Lines[$i].Substring($Colon + 1).Trim()
                }
            }

            $ContentLen = 0
            if ($Headers.ContainsKey("content-length")) { $ContentLen = [int]$Headers["content-length"] }
            $BodyAlready = $AllBytes.Length - $HeaderEnd
            $BodyStream = New-Object System.IO.MemoryStream
            if ($BodyAlready -gt 0) {
                $BodyStream.Write($AllBytes, $HeaderEnd, [Math]::Min($BodyAlready, $ContentLen))
            }
            while ($BodyStream.Length -lt $ContentLen) {
                $R = $Stream.Read($Buffer, 0, [Math]::Min($Buffer.Length, $ContentLen - [int]$BodyStream.Length))
                if ($R -le 0) { break }
                $BodyStream.Write($Buffer, 0, $R)
            }
            $ReqBody = $BodyStream.ToArray()

            $Uri = [System.Uri]("http://127.0.0.1:8765" + $RawTarget)
            $CleanPath = [System.Uri]::UnescapeDataString($Uri.AbsolutePath)

            if ($Method -eq "GET" -and ($CleanPath -eq "/" -or $CleanPath -eq "/index.html")) {
                $HtmlBytes = [System.IO.File]::ReadAllBytes((Join-Path $RootDir "index.html"))
                Send-HttpResponse $Stream 200 "OK" "text/html; charset=utf-8" $HtmlBytes
            }
            elseif ($Method -eq "GET" -and $CleanPath -eq "/api/songs") {
                $AudioList = @(Get-ChildItem -Path $AudioDir -File | Where-Object { $_.Extension -match "^\.(ogg|mp3|wav)$" } | ForEach-Object { $_.Name })
                if (Test-Path $SongsFile) {
                    $Obj = Get-Content $SongsFile -Raw -Encoding UTF8 | ConvertFrom-Json
                } else {
                    $Obj = [pscustomobject]@{ songs = @([pscustomobject]@{ id="pikaMusic"; title="pikaMusic"; audioFile="pikaMusic.wav"; bpm=136.0; beatOffset=0.0; duration=105.509; jacketColorA="#5AB2FF"; jacketColorB="#1CF200" }) }
                }
                $Out = [ordered]@{ songs = $Obj.songs; availableAudioFiles = $AudioList }
                $JsonBytes = [System.Text.Encoding]::UTF8.GetBytes(($Out | ConvertTo-Json -Depth 10))
                Send-HttpResponse $Stream 200 "OK" "application/json; charset=utf-8" $JsonBytes
            }
            elseif ($Method -eq "POST" -and $CleanPath -eq "/api/songs") {
                $Parsed = [System.Text.Encoding]::UTF8.GetString($ReqBody) | ConvertFrom-Json
                $SaveObj = [ordered]@{ songs = $Parsed.songs }
                [System.IO.File]::WriteAllText($SongsFile, ($SaveObj | ConvertTo-Json -Depth 10) + "`n", (New-Object System.Text.UTF8Encoding($false)))
                $AudioList = @(Get-ChildItem -Path $AudioDir -File | Where-Object { $_.Extension -match "^\.(ogg|mp3|wav)$" } | ForEach-Object { $_.Name })
                $RespBytes = [System.Text.Encoding]::UTF8.GetBytes((([ordered]@{ ok = $true; songs = $Parsed.songs; availableAudioFiles = $AudioList }) | ConvertTo-Json -Depth 10))
                Send-HttpResponse $Stream 200 "OK" "application/json; charset=utf-8" $RespBytes
            }
            elseif ($Method -eq "POST" -and $CleanPath -eq "/api/upload-audio") {
                $Query = $Uri.Query.TrimStart("?")
                $FileName = ""
                foreach ($pair in ($Query -split "&")) {
                    $kv = $pair -split "=", 2
                    if ($kv[0] -eq "filename" -and $kv.Length -gt 1) { $FileName = [System.Uri]::UnescapeDataString($kv[1]) }
                }
                $SafeName = [System.Text.RegularExpressions.Regex]::Replace([System.IO.Path]::GetFileName($FileName), "[^A-Za-z0-9._\-]", "_")
                [System.IO.File]::WriteAllBytes((Join-Path $AudioDir $SafeName), $ReqBody)
                $AudioList = @(Get-ChildItem -Path $AudioDir -File | Where-Object { $_.Extension -match "^\.(ogg|mp3|wav)$" } | ForEach-Object { $_.Name })
                $RespBytes = [System.Text.Encoding]::UTF8.GetBytes((([ordered]@{ ok = $true; audioFile = $SafeName; availableAudioFiles = $AudioList }) | ConvertTo-Json -Depth 6))
                Send-HttpResponse $Stream 200 "OK" "application/json; charset=utf-8" $RespBytes
            }
            elseif ($CleanPath -match "^/api/chart/([A-Za-z0-9_\-]+)/([A-Za-z0-9_\-]+)$") {
                $SongId = $Matches[1]
                $DiffKey = $Matches[2]
                $ChartPath = Join-Path $ChartsDir "${SongId}_${DiffKey}.json"
                if ($Method -eq "GET") {
                    if (Test-Path $ChartPath) {
                        $Bytes = [System.IO.File]::ReadAllBytes($ChartPath)
                    } else {
                        $Empty = [ordered]@{ songId=$SongId; difficulty=$DiffKey; approachTime=1.0; bpm=152.0; beatOffset=0.3197; notes=@() }
                        $Bytes = [System.Text.Encoding]::UTF8.GetBytes(($Empty | ConvertTo-Json -Depth 10))
                    }
                    Send-HttpResponse $Stream 200 "OK" "application/json; charset=utf-8" $Bytes
                } elseif ($Method -eq "POST") {
                    $RawText = [System.Text.Encoding]::UTF8.GetString($ReqBody)
                    [System.IO.File]::WriteAllText($ChartPath, $RawText + "`n", (New-Object System.Text.UTF8Encoding($false)))
                    $Resp = [System.Text.Encoding]::UTF8.GetBytes('{"ok":true}')
                    Send-HttpResponse $Stream 200 "OK" "application/json; charset=utf-8" $Resp
                }
            }
            elseif ($Method -eq "GET" -and ($CleanPath.StartsWith("/audio/") -or $CleanPath.StartsWith("/sfx/"))) {
                $IsSfx = $CleanPath.StartsWith("/sfx/")
                $Name = [System.IO.Path]::GetFileName($CleanPath.Substring($(if ($IsSfx) { 5 } else { 7 })))
                $AudioPath = Join-Path $(if ($IsSfx) { $SfxDir } else { $AudioDir }) $Name
                if (-not (Test-Path $AudioPath)) {
                    Send-HttpResponse $Stream 404 "Not Found" "text/plain" ([System.Text.Encoding]::UTF8.GetBytes("Not Found"))
                } else {
                    $AllAudio = [System.IO.File]::ReadAllBytes($AudioPath)
                    $Total = $AllAudio.Length
                    $Ext = [System.IO.Path]::GetExtension($Name).ToLower()
                    $Mime = if ($Ext -eq ".mp3") { "audio/mpeg" } elseif ($Ext -eq ".wav") { "audio/wav" } else { "audio/ogg" }
                    $Start = 0
                    $End = [Math]::Max(0, $Total - 1)
                    $Code = 200
                    $CodeText = "OK"
                    $Extra = @{ "Accept-Ranges" = "bytes" }
                    if ($Headers.ContainsKey("range") -and $Total -gt 0 -and $Headers["range"] -match "bytes=(\d*)-(\d*)") {
                        if ($Matches[1]) { $Start = [int]$Matches[1] }
                        if ($Matches[2]) { $End = [Math]::Min([int]$Matches[2], $Total - 1) }
                        if ($Start -le $End -and $End -lt $Total) {
                            $Code = 206
                            $CodeText = "Partial Content"
                            $Extra["Content-Range"] = "bytes $Start-$End/$Total"
                        }
                    }
                    $Len = if ($Total -gt 0) { $End - $Start + 1 } else { 0 }
                    $Slice = New-Object byte[] $Len
                    if ($Len -gt 0) { [System.Array]::Copy($AllAudio, $Start, $Slice, 0, $Len) }
                    Send-HttpResponse $Stream $Code $CodeText $Mime $Slice $Extra
                }
            }
            else {
                Send-HttpResponse $Stream 404 "Not Found" "text/plain" ([System.Text.Encoding]::UTF8.GetBytes("Not Found"))
            }
        } catch {
            # Ignore client disconnect
        } finally {
            $Client.Close()
        }
    }
} finally {
    $Listener.Stop()
}
