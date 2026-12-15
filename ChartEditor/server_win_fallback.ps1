param([int]$Port = 8765)

$ErrorActionPreference = "Stop"

$RootDir = Split-Path -Parent $MyInvocation.MyCommand.Definition
$ProjectDir = Split-Path -Parent $RootDir
$ChartsDir = Join-Path $ProjectDir "Assets\Resources\Charts"
$AudioDir = Join-Path $ProjectDir "Assets\Resources\Audio"
$SfxDir = Join-Path $ProjectDir "Assets\Resources\SFX"
$SongsFile = Join-Path $ChartsDir "songs.json"

New-Item -ItemType Directory -Force -Path $ChartsDir | Out-Null
New-Item -ItemType Directory -Force -Path $AudioDir | Out-Null

$RequestHandlerScript = {
    param(
        [System.Net.Sockets.TcpClient]$Client,
        [string]$RootDir,
        [string]$ChartsDir,
        [string]$AudioDir,
        [string]$SfxDir,
        [string]$SongsFile,
        [object]$WriteLock,
        [int]$Port
    )

    $DifficultyDefaults = @{
        "Stardust" = 1.20
        "Comet"    = 1.05
        "Meteor"   = 0.90
        "Nova"     = 0.76
    }

    function Send-HttpHeaders {
        param(
            [System.IO.Stream]$Stream,
            [int]$Status,
            [string]$StatusText,
            [string]$ContentType,
            [long]$ContentLength,
            [hashtable]$ExtraHeaders = @{}
        )
        $sb = New-Object System.Text.StringBuilder
        [void]$sb.Append("HTTP/1.1 $Status $StatusText`r`n")
        if ($ContentType) {
            [void]$sb.Append("Content-Type: $ContentType`r`n")
        }
        [void]$sb.Append("Content-Length: $ContentLength`r`n")
        [void]$sb.Append("Cache-Control: no-store`r`n")
        [void]$sb.Append("Connection: close`r`n")
        foreach ($k in $ExtraHeaders.Keys) {
            [void]$sb.Append("${k}: $($ExtraHeaders[$k])`r`n")
        }
        [void]$sb.Append("`r`n")
        $headerBytes = [System.Text.Encoding]::ASCII.GetBytes($sb.ToString())
        $Stream.Write($headerBytes, 0, $headerBytes.Length)
    }

    function Send-HttpResponse {
        param(
            [System.IO.Stream]$Stream,
            [int]$Status,
            [string]$StatusText,
            [string]$ContentType,
            [byte[]]$Body,
            [hashtable]$ExtraHeaders = @{},
            [bool]$HeadOnly = $false
        )
        $len = if ($null -ne $Body) { [long]$Body.Length } else { 0L }
        Send-HttpHeaders -Stream $Stream -Status $Status -StatusText $StatusText -ContentType $ContentType -ContentLength $len -ExtraHeaders $ExtraHeaders
        if (-not $HeadOnly -and $len -gt 0) {
            $Stream.Write($Body, 0, $Body.Length)
        }
    }

    function Send-JsonResponse {
        param(
            [System.IO.Stream]$Stream,
            [object]$Obj,
            [int]$Status = 200,
            [string]$StatusText = "OK",
            [bool]$HeadOnly = $false
        )
        $json = ($Obj | ConvertTo-Json -Depth 20) + "`n"
        $bytes = [System.Text.Encoding]::UTF8.GetBytes($json)
        Send-HttpResponse -Stream $Stream -Status $Status -StatusText $StatusText -ContentType "application/json; charset=utf-8" -Body $bytes -HeadOnly $HeadOnly
    }

    function Get-SongsRegistry {
        if (Test-Path -LiteralPath $SongsFile) {
            try {
                $raw = [System.IO.File]::ReadAllText($SongsFile, [System.Text.Encoding]::UTF8)
                $data = $raw | ConvertFrom-Json
                if ($null -ne $data -and $null -ne $data.songs -and @($data.songs).Count -gt 0) {
                    return [ordered]@{ songs = @($data.songs) }
                }
            } catch {
                # Fall through to default registry
            }
        }
        return [ordered]@{
            songs = @(
                [pscustomobject]@{
                    id           = "pikaMusic"
                    title        = "pikaMusic"
                    audioFile    = "pikaMusic.wav"
                    bpm          = 136.0
                    beatOffset   = 0.0
                    duration     = 105.509
                    jacketColorA = "#5AB2FF"
                    jacketColorB = "#1CF200"
                }
            )
        }
    }

    function Get-AudioFileNames {
        if (-not (Test-Path -LiteralPath $AudioDir)) {
            return @()
        }
        $names = Get-ChildItem -LiteralPath $AudioDir -File -ErrorAction SilentlyContinue |
            Where-Object { $_.Extension -match "^\.(ogg|mp3|wav)$" } |
            Sort-Object Name |
            ForEach-Object { $_.Name }
        return @($names)
    }

    function Get-MimeType {
        param([string]$FilePath)
        $ext = [System.IO.Path]::GetExtension($FilePath).ToLowerInvariant()
        switch ($ext) {
            ".html" { return "text/html; charset=utf-8" }
            ".htm"  { return "text/html; charset=utf-8" }
            ".js"   { return "application/javascript; charset=utf-8" }
            ".css"  { return "text/css; charset=utf-8" }
            ".json" { return "application/json; charset=utf-8" }
            ".png"  { return "image/png" }
            ".jpg"  { return "image/jpeg" }
            ".jpeg" { return "image/jpeg" }
            ".svg"  { return "image/svg+xml" }
            ".ico"  { return "image/x-icon" }
            ".txt"  { return "text/plain; charset=utf-8" }
            ".ogg"  { return "audio/ogg" }
            ".mp3"  { return "audio/mpeg" }
            ".wav"  { return "audio/wav" }
            default { return "application/octet-stream" }
        }
    }

    function Send-AudioRangeFile {
        param(
            [System.IO.Stream]$Stream,
            [string]$FilePath,
            [hashtable]$Headers,
            [bool]$HeadOnly = $false
        )
        if (-not (Test-Path -LiteralPath $FilePath -PathType Leaf)) {
            $errBytes = [System.Text.Encoding]::UTF8.GetBytes("Not Found")
            Send-HttpResponse -Stream $Stream -Status 404 -StatusText "Not Found" -ContentType "text/plain; charset=utf-8" -Body $errBytes -HeadOnly $HeadOnly
            return
        }

        $fileInfo = Get-Item -LiteralPath $FilePath
        $total = [long]$fileInfo.Length
        $mime = Get-MimeType $FilePath
        $start = 0L
        $end = [Math]::Max(0L, $total - 1L)
        $code = 200
        $codeText = "OK"
        $extra = @{ "Accept-Ranges" = "bytes" }

        if ($Headers.ContainsKey("range") -and $total -gt 0 -and $Headers["range"] -match "bytes=(\d*)-(\d*)") {
            $hasStart = -not [string]::IsNullOrEmpty($Matches[1])
            $hasEnd = -not [string]::IsNullOrEmpty($Matches[2])
            if ($hasStart -or $hasEnd) {
                $reqStart = 0L
                $reqEnd = $total - 1L
                if (-not $hasStart -and $hasEnd) {
                    $suffixLen = [long]$Matches[2]
                    $reqStart = [Math]::Max(0L, $total - $suffixLen)
                } else {
                    if ($hasStart) { $reqStart = [long]$Matches[1] }
                    if ($hasEnd) { $reqEnd = [Math]::Min([long]$Matches[2], $total - 1L) }
                }
                if ($reqStart -ge 0 -and $reqStart -le $reqEnd -and $reqEnd -lt $total) {
                    $start = $reqStart
                    $end = $reqEnd
                    $code = 206
                    $codeText = "Partial Content"
                    $extra["Content-Range"] = "bytes $start-$end/$total"
                }
            }
        }

        $chunkLen = if ($total -gt 0) { $end - $start + 1L } else { 0L }
        Send-HttpHeaders -Stream $Stream -Status $code -StatusText $codeText -ContentType $mime -ContentLength $chunkLen -ExtraHeaders $extra

        if ($HeadOnly -or $chunkLen -le 0) {
            return
        }

        $fs = [System.IO.File]::Open($FilePath, [System.IO.FileMode]::Open, [System.IO.FileAccess]::Read, [System.IO.FileShare]::ReadWrite)
        try {
            if ($start -gt 0) {
                [void]$fs.Seek($start, [System.IO.SeekOrigin]::Begin)
            }
            $buf = New-Object byte[] 65536
            $remaining = $chunkLen
            while ($remaining -gt 0) {
                $toRead = [int][Math]::Min([long]$buf.Length, $remaining)
                $read = $fs.Read($buf, 0, $toRead)
                if ($read -le 0) { break }
                $Stream.Write($buf, 0, $read)
                $remaining -= $read
            }
        } finally {
            $fs.Dispose()
        }
    }

    try {
        $Client.ReceiveTimeout = 3000
        $Client.SendTimeout = 10000
        $Stream = $Client.GetStream()
        $Buffer = New-Object byte[] 65536
        $Mem = New-Object System.IO.MemoryStream
        $HeaderEnd = -1

        while ($true) {
            $Read = $Stream.Read($Buffer, 0, $Buffer.Length)
            if ($Read -le 0) { break }
            $Mem.Write($Buffer, 0, $Read)
            if ($Mem.Length -gt 65536) {
                $err = [System.Text.Encoding]::UTF8.GetBytes("Request Header Fields Too Large")
                Send-HttpResponse -Stream $Stream -Status 431 -StatusText "Request Header Fields Too Large" -ContentType "text/plain; charset=utf-8" -Body $err
                return
            }
            $Arr = $Mem.ToArray()
            $Ascii = [System.Text.Encoding]::ASCII.GetString($Arr)
            $Idx = $Ascii.IndexOf("`r`n`r`n")
            if ($Idx -ge 0) {
                $HeaderEnd = $Idx + 4
                break
            }
        }
        if ($HeaderEnd -lt 0) { return }

        $AllBytes = $Mem.ToArray()
        $HeaderStr = [System.Text.Encoding]::ASCII.GetString($AllBytes, 0, $HeaderEnd - 4)
        $Lines = $HeaderStr -split "`r`n"
        if ($Lines.Length -eq 0) { return }

        $ReqParts = $Lines[0] -split " "
        if ($ReqParts.Length -lt 2) { return }
        $Method = $ReqParts[0].ToUpperInvariant()
        $RawTarget = $ReqParts[1]
        $HeadOnly = ($Method -eq "HEAD")

        $Headers = @{}
        for ($i = 1; $i -lt $Lines.Length; $i++) {
            $Colon = $Lines[$i].IndexOf(":")
            if ($Colon -gt 0) {
                $Headers[$Lines[$i].Substring(0, $Colon).Trim().ToLowerInvariant()] = $Lines[$i].Substring($Colon + 1).Trim()
            }
        }

        $ContentLen = 0L
        if ($Headers.ContainsKey("content-length")) {
            [void][long]::TryParse($Headers["content-length"], [ref]$ContentLen)
        }
        $BodyStream = New-Object System.IO.MemoryStream
        $BodyAlready = [long]($AllBytes.Length - $HeaderEnd)
        if ($BodyAlready -gt 0 -and $ContentLen -gt 0) {
            $BodyStream.Write($AllBytes, $HeaderEnd, [int][Math]::Min($BodyAlready, $ContentLen))
        }
        while ($BodyStream.Length -lt $ContentLen) {
            $toRead = [int][Math]::Min([long]$Buffer.Length, $ContentLen - $BodyStream.Length)
            $R = $Stream.Read($Buffer, 0, $toRead)
            if ($R -le 0) { break }
            $BodyStream.Write($Buffer, 0, $R)
        }
        $ReqBody = $BodyStream.ToArray()

        try {
            $Uri = [System.Uri]("http://127.0.0.1:${Port}" + $RawTarget)
        } catch {
            $err = [System.Text.Encoding]::UTF8.GetBytes("Bad Request")
            Send-HttpResponse -Stream $Stream -Status 400 -StatusText "Bad Request" -ContentType "text/plain; charset=utf-8" -Body $err
            return
        }
        $CleanPath = [System.Uri]::UnescapeDataString($Uri.AbsolutePath)

        if (($Method -eq "GET" -or $HeadOnly) -and $CleanPath -eq "/api/ping") {
            Send-JsonResponse -Stream $Stream -Obj ([ordered]@{ ok = $true; server = "DoubleMouseChartEditor" }) -HeadOnly $HeadOnly
            return
        }

        if (($Method -eq "GET" -or $HeadOnly) -and $CleanPath -eq "/favicon.ico") {
            Send-HttpHeaders -Stream $Stream -Status 204 -StatusText "No Content" -ContentType "image/x-icon" -ContentLength 0
            return
        }

        if (($Method -eq "GET" -or $HeadOnly) -and ($CleanPath -eq "/" -or $CleanPath -eq "/index.html")) {
            $indexPath = Join-Path $RootDir "index.html"
            if (Test-Path -LiteralPath $indexPath -PathType Leaf) {
                $htmlBytes = [System.IO.File]::ReadAllBytes($indexPath)
                Send-HttpResponse -Stream $Stream -Status 200 -StatusText "OK" -ContentType "text/html; charset=utf-8" -Body $htmlBytes -HeadOnly $HeadOnly
            } else {
                $err = [System.Text.Encoding]::UTF8.GetBytes("index.html not found")
                Send-HttpResponse -Stream $Stream -Status 404 -StatusText "Not Found" -ContentType "text/plain; charset=utf-8" -Body $err -HeadOnly $HeadOnly
            }
            return
        }

        if (($Method -eq "GET" -or $HeadOnly) -and $CleanPath -eq "/api/songs") {
            $reg = Get-SongsRegistry
            $audioList = Get-AudioFileNames
            $out = [ordered]@{
                songs               = @($reg.songs)
                availableAudioFiles = @($audioList)
            }
            Send-JsonResponse -Stream $Stream -Obj $out -HeadOnly $HeadOnly
            return
        }

        if ($Method -eq "POST" -and $CleanPath -eq "/api/songs") {
            try {
                $parsed = [System.Text.Encoding]::UTF8.GetString($ReqBody) | ConvertFrom-Json
                if ($null -eq $parsed -or $null -eq $parsed.songs -or @($parsed.songs).Count -eq 0) {
                    throw "songs list must not be empty"
                }
            } catch {
                $err = [System.Text.Encoding]::UTF8.GetBytes("Invalid songs payload: $($_.Exception.Message)")
                Send-HttpResponse -Stream $Stream -Status 400 -StatusText "Bad Request" -ContentType "text/plain; charset=utf-8" -Body $err
                return
            }

            $saveObj = [ordered]@{ songs = @($parsed.songs) }
            $utf8NoBom = New-Object System.Text.UTF8Encoding($false)
            [System.Threading.Monitor]::Enter($WriteLock)
            try {
                New-Item -ItemType Directory -Force -Path $ChartsDir | Out-Null
                [System.IO.File]::WriteAllText($SongsFile, ($saveObj | ConvertTo-Json -Depth 20) + "`n", $utf8NoBom)
            } finally {
                [System.Threading.Monitor]::Exit($WriteLock)
            }

            $audioList = Get-AudioFileNames
            $resp = [ordered]@{
                ok                  = $true
                songs               = @($parsed.songs)
                availableAudioFiles = @($audioList)
            }
            Send-JsonResponse -Stream $Stream -Obj $resp
            return
        }

        if ($Method -eq "POST" -and $CleanPath -eq "/api/upload-audio") {
            $query = $Uri.Query.TrimStart("?")
            $fileName = ""
            foreach ($pair in ($query -split "&")) {
                $kv = $pair -split "=", 2
                if ($kv[0] -eq "filename" -and $kv.Length -gt 1) {
                    $fileName = [System.Uri]::UnescapeDataString($kv[1])
                }
            }
            $baseName = if ([string]::IsNullOrWhiteSpace($fileName)) { "" } else { [System.IO.Path]::GetFileName($fileName) }
            $safeName = [System.Text.RegularExpressions.Regex]::Replace($baseName, "[^A-Za-z0-9._\-]", "_")
            $ext = [System.IO.Path]::GetExtension($safeName).ToLowerInvariant()
            if ([string]::IsNullOrEmpty($safeName) -or $ext -notin @(".ogg", ".mp3", ".wav")) {
                $err = [System.Text.Encoding]::UTF8.GetBytes("Unsupported audio filename (use .ogg, .mp3, or .wav)")
                Send-HttpResponse -Stream $Stream -Status 400 -StatusText "Bad Request" -ContentType "text/plain; charset=utf-8" -Body $err
                return
            }

            [System.Threading.Monitor]::Enter($WriteLock)
            try {
                New-Item -ItemType Directory -Force -Path $AudioDir | Out-Null
                [System.IO.File]::WriteAllBytes((Join-Path $AudioDir $safeName), $ReqBody)
            } finally {
                [System.Threading.Monitor]::Exit($WriteLock)
            }

            $audioList = Get-AudioFileNames
            $resp = [ordered]@{
                ok                  = $true
                audioFile           = $safeName
                availableAudioFiles = @($audioList)
            }
            Send-JsonResponse -Stream $Stream -Obj $resp
            return
        }

        if ($CleanPath -match "^/api/chart/([A-Za-z0-9_\-]+)/([A-Za-z0-9_\-]+)$") {
            $songId = $Matches[1]
            $diffKey = $Matches[2]
            $chartPath = Join-Path $ChartsDir "${songId}_${diffKey}.json"

            if ($Method -eq "GET" -or $HeadOnly) {
                if (Test-Path -LiteralPath $chartPath -PathType Leaf) {
                    $bytes = [System.IO.File]::ReadAllBytes($chartPath)
                    Send-HttpResponse -Stream $Stream -Status 200 -StatusText "OK" -ContentType "application/json; charset=utf-8" -Body $bytes -HeadOnly $HeadOnly
                } else {
                    $reg = Get-SongsRegistry
                    $meta = $null
                    foreach ($s in @($reg.songs)) {
                        if ($s.id -eq $songId) { $meta = $s; break }
                    }
                    $approach = if ($DifficultyDefaults.ContainsKey($diffKey)) { $DifficultyDefaults[$diffKey] } else { 1.0 }
                    $bpm = if ($null -ne $meta -and $null -ne $meta.bpm) { [double]$meta.bpm } else { 136.0 }
                    $beatOffset = if ($null -ne $meta -and $null -ne $meta.beatOffset) { [double]$meta.beatOffset } else { 0.0 }
                    $empty = [ordered]@{
                        songId       = $songId
                        difficulty   = $diffKey
                        approachTime = $approach
                        bpm          = $bpm
                        beatOffset   = $beatOffset
                        notes        = @()
                    }
                    Send-JsonResponse -Stream $Stream -Obj $empty -HeadOnly $HeadOnly
                }
                return
            }

            if ($Method -eq "POST") {
                try {
                    $rawText = [System.Text.Encoding]::UTF8.GetString($ReqBody)
                    [void]($rawText | ConvertFrom-Json)
                } catch {
                    $err = [System.Text.Encoding]::UTF8.GetBytes("Invalid JSON: $($_.Exception.Message)")
                    Send-HttpResponse -Stream $Stream -Status 400 -StatusText "Bad Request" -ContentType "text/plain; charset=utf-8" -Body $err
                    return
                }

                $utf8NoBom = New-Object System.Text.UTF8Encoding($false)
                [System.Threading.Monitor]::Enter($WriteLock)
                try {
                    New-Item -ItemType Directory -Force -Path $ChartsDir | Out-Null
                    [System.IO.File]::WriteAllText($chartPath, $rawText.TrimEnd() + "`n", $utf8NoBom)
                } finally {
                    [System.Threading.Monitor]::Exit($WriteLock)
                }

                Send-JsonResponse -Stream $Stream -Obj ([ordered]@{ ok = $true; path = $chartPath })
                return
            }
        }

        if (($Method -eq "GET" -or $HeadOnly) -and ($CleanPath.StartsWith("/audio/") -or $CleanPath.StartsWith("/sfx/"))) {
            $isSfx = $CleanPath.StartsWith("/sfx/")
            $rel = $CleanPath.Substring($(if ($isSfx) { 5 } else { 7 }))
            $name = [System.IO.Path]::GetFileName($rel)
            if ([string]::IsNullOrEmpty($name)) {
                $err = [System.Text.Encoding]::UTF8.GetBytes("Not Found")
                Send-HttpResponse -Stream $Stream -Status 404 -StatusText "Not Found" -ContentType "text/plain; charset=utf-8" -Body $err -HeadOnly $HeadOnly
                return
            }
            $audioPath = Join-Path $(if ($isSfx) { $SfxDir } else { $AudioDir }) $name
            Send-AudioRangeFile -Stream $Stream -FilePath $audioPath -Headers $Headers -HeadOnly $HeadOnly
            return
        }

        if ($Method -eq "GET" -or $HeadOnly) {
            $relStatic = $CleanPath.TrimStart("/").Replace("/", "\")
            if (-not [string]::IsNullOrEmpty($relStatic)) {
                $rootFull = [System.IO.Path]::GetFullPath($RootDir).TrimEnd("\") + "\"
                $candidateFull = [System.IO.Path]::GetFullPath((Join-Path $RootDir $relStatic))
                if ($candidateFull.StartsWith($rootFull, [System.StringComparison]::OrdinalIgnoreCase) -and (Test-Path -LiteralPath $candidateFull -PathType Leaf)) {
                    $bytes = [System.IO.File]::ReadAllBytes($candidateFull)
                    $mime = Get-MimeType $candidateFull
                    Send-HttpResponse -Stream $Stream -Status 200 -StatusText "OK" -ContentType $mime -Body $bytes -HeadOnly $HeadOnly
                    return
                }
            }
        }

        $notFound = [System.Text.Encoding]::UTF8.GetBytes("Not Found")
        Send-HttpResponse -Stream $Stream -Status 404 -StatusText "Not Found" -ContentType "text/plain; charset=utf-8" -Body $notFound -HeadOnly $HeadOnly
    } catch {
        # Ignore client disconnect / socket timeout
    } finally {
        try { $Client.Close() } catch {}
    }
}

$WriteLock = New-Object object
$Pool = [RunspaceFactory]::CreateRunspacePool(1, 8)
$Pool.Open()
$ActiveTasks = New-Object System.Collections.ArrayList

$Listener = New-Object System.Net.Sockets.TcpListener([System.Net.IPAddress]::Loopback, $Port)
try {
    $Listener.Start()
} catch {
    Write-Error "Failed to start Chart Editor server on http://127.0.0.1:${Port} : $($_.Exception.Message)"
    $Pool.Close()
    $Pool.Dispose()
    exit 1
}

Write-Host "DoubleMouse Chart Editor running at http://127.0.0.1:$Port (PowerShell built-in server)"
Write-Host "Charts directory: $ChartsDir"
Write-Host "Audio directory : $AudioDir"
Write-Host "Press Ctrl+C to stop."

try {
    while ($true) {
        for ($i = $ActiveTasks.Count - 1; $i -ge 0; $i--) {
            $t = $ActiveTasks[$i]
            if ($t.Handle.IsCompleted) {
                try { [void]$t.Ps.EndInvoke($t.Handle) } catch {}
                $t.Ps.Dispose()
                $ActiveTasks.RemoveAt($i)
            }
        }

        if (-not $Listener.Pending()) {
            Start-Sleep -Milliseconds 20
            continue
        }

        $Client = $Listener.AcceptTcpClient()
        $ps = [PowerShell]::Create()
        $ps.RunspacePool = $Pool
        [void]$ps.AddScript($RequestHandlerScript)
        [void]$ps.AddArgument($Client)
        [void]$ps.AddArgument($RootDir)
        [void]$ps.AddArgument($ChartsDir)
        [void]$ps.AddArgument($AudioDir)
        [void]$ps.AddArgument($SfxDir)
        [void]$ps.AddArgument($SongsFile)
        [void]$ps.AddArgument($WriteLock)
        [void]$ps.AddArgument($Port)
        $handle = $ps.BeginInvoke()
        [void]$ActiveTasks.Add([pscustomobject]@{ Ps = $ps; Handle = $handle })
    }
} finally {
    try { $Listener.Stop() } catch {}
    foreach ($t in $ActiveTasks) {
        try { [void]$t.Ps.Stop() } catch {}
        try { $t.Ps.Dispose() } catch {}
    }
    try { $Pool.Close() } catch {}
    try { $Pool.Dispose() } catch {}
}
