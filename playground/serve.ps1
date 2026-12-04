#Requires -Version 7
<#
.SYNOPSIS
    Tiny no-cache static file server for the BetterUIX design playground.

.DESCRIPTION
    Serves the REPOSITORY ROOT (the parent of this folder) on http://localhost:<Port>/ so the
    playground can reach the shipped fonts under ../BetterUIX/assets. "/" redirects to /playground/.
    Every response is sent with no-cache headers, so edits show up on a plain reload.
    Stop with Ctrl+C.

.EXAMPLE
    pwsh -File playground/serve.ps1
    pwsh -File playground/serve.ps1 -Port 5200 -Open
#>
param(
    [int]$Port = 5174,
    [switch]$Open
)

$ErrorActionPreference = 'Stop'

$root = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$rootWithSep = $root.TrimEnd([System.IO.Path]::DirectorySeparatorChar) + [System.IO.Path]::DirectorySeparatorChar

$mime = @{
    '.html'  = 'text/html; charset=utf-8'
    '.htm'   = 'text/html; charset=utf-8'
    '.css'   = 'text/css; charset=utf-8'
    '.js'    = 'text/javascript; charset=utf-8'
    '.mjs'   = 'text/javascript; charset=utf-8'
    '.json'  = 'application/json; charset=utf-8'
    '.map'   = 'application/json; charset=utf-8'
    '.svg'   = 'image/svg+xml'
    '.png'   = 'image/png'
    '.jpg'   = 'image/jpeg'
    '.jpeg'  = 'image/jpeg'
    '.gif'   = 'image/gif'
    '.webp'  = 'image/webp'
    '.ico'   = 'image/x-icon'
    '.ttf'   = 'font/ttf'
    '.otf'   = 'font/otf'
    '.woff'  = 'font/woff'
    '.woff2' = 'font/woff2'
    '.txt'   = 'text/plain; charset=utf-8'
    '.md'    = 'text/markdown; charset=utf-8'
    '.fsh'   = 'text/plain; charset=utf-8'
    '.vsh'   = 'text/plain; charset=utf-8'
}

function Send-Response {
    param(
        [System.Net.HttpListenerResponse]$Response,
        [int]$Status,
        [byte[]]$Body,
        [string]$ContentType = 'text/plain; charset=utf-8',
        [bool]$HeadOnly = $false
    )
    $Response.StatusCode = $Status
    $Response.ContentType = $ContentType
    $Response.Headers['Cache-Control'] = 'no-store, no-cache, must-revalidate, max-age=0'
    $Response.Headers['Pragma'] = 'no-cache'
    $Response.Headers['Expires'] = '0'
    $Response.Headers['X-Content-Type-Options'] = 'nosniff'
    $Response.ContentLength64 = $Body.Length
    if (-not $HeadOnly -and $Body.Length -gt 0) {
        $Response.OutputStream.Write($Body, 0, $Body.Length)
    }
    $Response.OutputStream.Close()
}

function Send-Text {
    param([System.Net.HttpListenerResponse]$Response, [int]$Status, [string]$Text)
    Send-Response -Response $Response -Status $Status -Body ([System.Text.Encoding]::UTF8.GetBytes($Text))
}

$listener = [System.Net.HttpListener]::new()
$prefix = "http://localhost:$Port/"
$listener.Prefixes.Add($prefix)
try {
    $listener.Start()
}
catch {
    Write-Error "Could not listen on $prefix ($($_.Exception.Message)). Is the port already in use?"
    exit 1
}

Write-Host "BetterUIX playground: ${prefix}playground/  (serving $root, no-cache). Ctrl+C to stop."
if ($Open) {
    Start-Process "${prefix}playground/"
}

try {
    while ($listener.IsListening) {
        # Poll so Ctrl+C can interrupt between requests (GetContext() would block uninterruptibly).
        $pending = $listener.GetContextAsync()
        while (-not $pending.AsyncWaitHandle.WaitOne(250)) { }
        $context = $pending.GetAwaiter().GetResult()
        $request = $context.Request
        $response = $context.Response
        try {
            $method = $request.HttpMethod
            if ($method -ne 'GET' -and $method -ne 'HEAD') {
                Send-Text $response 405 'Method not allowed'
                continue
            }
            $headOnly = $method -eq 'HEAD'

            $relative = [System.Uri]::UnescapeDataString($request.Url.AbsolutePath).TrimStart('/')
            if ($relative -eq '') {
                $response.Redirect("${prefix}playground/")
                Send-Response -Response $response -Status 302 -Body ([byte[]]@()) -HeadOnly $headOnly
                continue
            }

            $full = [System.IO.Path]::GetFullPath((Join-Path $root $relative))
            if (-not ($full + [System.IO.Path]::DirectorySeparatorChar).StartsWith($rootWithSep, [System.StringComparison]::OrdinalIgnoreCase)) {
                Send-Text $response 403 'Forbidden'
                continue
            }

            if (Test-Path -LiteralPath $full -PathType Container) {
                if (-not $request.Url.AbsolutePath.EndsWith('/')) {
                    $response.Redirect($request.Url.AbsolutePath + '/')
                    Send-Response -Response $response -Status 301 -Body ([byte[]]@()) -HeadOnly $headOnly
                    continue
                }
                $full = Join-Path $full 'index.html'
            }

            if (-not (Test-Path -LiteralPath $full -PathType Leaf)) {
                Send-Text $response 404 "Not found: /$relative"
                Write-Host "404 /$relative"
                continue
            }

            $ext = [System.IO.Path]::GetExtension($full).ToLowerInvariant()
            $type = $mime[$ext]
            if (-not $type) { $type = 'application/octet-stream' }
            $bytes = [System.IO.File]::ReadAllBytes($full)
            Send-Response -Response $response -Status 200 -Body $bytes -ContentType $type -HeadOnly $headOnly
        }
        catch {
            Write-Warning "Request failed: $($_.Exception.Message)"
            try { Send-Text $response 500 'Internal server error' } catch { }
        }
    }
}
finally {
    $listener.Stop()
    $listener.Close()
    Write-Host 'Playground server stopped.'
}
