[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string]$FilePath,
    [Parameter(Mandatory = $true)][string]$LogPath,
    [int]$Port = 8777,
    [int]$DelayMilliseconds = 0
)

$ErrorActionPreference = 'Stop'
$listener = [System.Net.HttpListener]::new()
$listener.Prefixes.Add("http://127.0.0.1:$Port/")
$listener.Start()
Write-Host "RANGE_SERVER_READY http://127.0.0.1:$Port/"

try {
    while ($listener.IsListening) {
        $context = $listener.GetContext()
        $request = $context.Request
        $response = $context.Response
        try {
            $path = $request.Url.AbsolutePath
            if ($path -eq '/health') {
                $bytes = [Text.Encoding]::UTF8.GetBytes('ok')
                $response.StatusCode = 200
                $response.ContentLength64 = $bytes.Length
                if ($request.HttpMethod -ne 'HEAD') { $response.OutputStream.Write($bytes, 0, $bytes.Length) }
                continue
            }
            if ($path -ne '/file.bin') {
                $response.StatusCode = 404
                continue
            }

            $file = Get-Item -LiteralPath $FilePath
            $length = [long]$file.Length
            $response.Headers['Accept-Ranges'] = 'bytes'
            $response.Headers['Cache-Control'] = 'no-store'
            $response.ContentType = 'application/octet-stream'

            if ($request.HttpMethod -eq 'HEAD') {
                $response.StatusCode = 200
                $response.ContentLength64 = $length
                Add-Content -LiteralPath $LogPath -Value "HEAD length=$length"
                continue
            }

            $range = $request.Headers['Range']
            $start = [long]0
            $end = $length - 1
            if (-not [string]::IsNullOrWhiteSpace($range)) {
                if ($range -notmatch '^bytes=(\d+)-(\d*)$') {
                    $response.StatusCode = 416
                    $response.Headers['Content-Range'] = "bytes */$length"
                    continue
                }
                $start = [long]$Matches[1]
                if ($Matches[2]) { $end = [long]$Matches[2] }
                if ($start -ge $length -or $end -lt $start) {
                    $response.StatusCode = 416
                    $response.Headers['Content-Range'] = "bytes */$length"
                    continue
                }
                $end = [Math]::Min($end, $length - 1)
                $response.StatusCode = 206
                $response.Headers['Content-Range'] = "bytes $start-$end/$length"
                Add-Content -LiteralPath $LogPath -Value "RANGE $start-$end/$length"
            }
            else {
                $response.StatusCode = 200
                Add-Content -LiteralPath $LogPath -Value "FULL 0-$end/$length"
            }

            $count = $end - $start + 1
            $response.ContentLength64 = $count
            $stream = [System.IO.File]::OpenRead($FilePath)
            try {
                [void]$stream.Seek($start, [System.IO.SeekOrigin]::Begin)
                $buffer = [byte[]]::new(65536)
                $remaining = $count
                while ($remaining -gt 0) {
                    $read = $stream.Read($buffer, 0, [int][Math]::Min($buffer.Length, $remaining))
                    if ($read -le 0) { throw 'Unexpected end of source file.' }
                    $response.OutputStream.Write($buffer, 0, $read)
                    if ($DelayMilliseconds -gt 0) { Start-Sleep -Milliseconds $DelayMilliseconds }
                    $remaining -= $read
                }
            }
            finally {
                $stream.Dispose()
            }
        }
        catch {
            Add-Content -LiteralPath $LogPath -Value "SERVER_ERROR $($_.Exception.Message)"
            $response.StatusCode = 500
        }
        finally {
            $response.Close()
        }
    }
}
finally {
    $listener.Stop()
    $listener.Close()
}
