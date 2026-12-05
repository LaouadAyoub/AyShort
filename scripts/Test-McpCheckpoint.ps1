param(
    [string]$Endpoint = 'http://127.0.0.1:5143/mcp',
    [switch]$BackendUnavailable
)

$ErrorActionPreference = 'Stop'
$headers = @{ Accept = 'application/json, text/event-stream' }

function Send-McpRequest($Message) {
    $response = Invoke-WebRequest -Uri $Endpoint -Method Post -Headers $headers `
        -ContentType 'application/json' -Body ($Message | ConvertTo-Json -Depth 10 -Compress) `
        -TimeoutSec 15

    # Streamable HTTP permits either JSON or SSE responses. This checkpoint
    # returns one response message per request; no general SSE client is needed.
    if ($response.Headers['Content-Type'] -like '*text/event-stream*') {
        $data = @($response.Content -split '\r?\n' | Where-Object { $_.StartsWith('data: ') })
        if ($data.Count -ne 1) { throw 'Expected one SSE data message.' }
        return $data[0].Substring(6) | ConvertFrom-Json
    }
    return $response.Content | ConvertFrom-Json
}

$initialize = Send-McpRequest @{
    jsonrpc = '2.0'; id = 1; method = 'initialize'
    params = @{
        protocolVersion = '2025-11-25'; capabilities = @{}
        clientInfo = @{ name = 'AyShort-checkpoint'; version = '0.1.0' }
    }
}
if ($initialize.id -ne 1 -or !$initialize.result.capabilities.tools) {
    throw 'Initialization did not return tool capabilities.'
}
$headers['MCP-Protocol-Version'] = $initialize.result.protocolVersion

$null = Invoke-WebRequest -Uri $Endpoint -Method Post -Headers $headers `
    -ContentType 'application/json' -TimeoutSec 15 `
    -Body '{"jsonrpc":"2.0","method":"notifications/initialized"}'

$list = Send-McpRequest @{ jsonrpc = '2.0'; id = 2; method = 'tools/list'; params = @{} }
$createTool = $list.result.tools | Where-Object name -eq 'create_short_link'
$statsTool = $list.result.tools | Where-Object name -eq 'get_link_stats'
if ($list.id -ne 2 -or !$createTool -or
    $createTool.inputSchema.properties.url.type -ne 'string' -or
    $createTool.inputSchema.required -notcontains 'url' -or
    $createTool.annotations.readOnlyHint -ne $false -or
    $createTool.annotations.idempotentHint -ne $false) {
    throw 'Expected a non-idempotent write tool named create_short_link with a required URL.'
}
if (!$statsTool -or $statsTool.inputSchema.properties.code.type -ne 'string' -or
    $statsTool.inputSchema.required -notcontains 'code' -or
    $statsTool.annotations.readOnlyHint -ne $true -or
    $statsTool.annotations.idempotentHint -ne $true) {
    throw 'Expected a read-only, idempotent get_link_stats tool with a required code.'
}

function Send-StatsRequest([int]$Id, [string]$Code) {
    Send-McpRequest @{
        jsonrpc = '2.0'; id = $Id; method = 'tools/call'
        params = @{ name = 'get_link_stats'; arguments = @{ code = $Code } }
    }
}

$destination = 'https://example.com/'
$call = Send-McpRequest @{
    jsonrpc = '2.0'; id = 3; method = 'tools/call'
    params = @{ name = 'create_short_link'; arguments = @{ url = $destination } }
}

if ($BackendUnavailable) {
    if ($call.id -ne 3 -or !$call.result.isError -or
        $call.result.content[0].text -notlike '*AyShort API could not be reached*') {
        throw 'Expected a tool error because the API is stopped.'
    }
    $unavailable = Send-StatsRequest -Id 4 -Code 'abc123'
    if ($unavailable.id -ne 4 -or !$unavailable.result.isError -or
        $unavailable.result.content[0].text -notlike '*AyShort API could not be reached*') {
        throw 'Expected a statistics tool error because the API is stopped.'
    }
    Write-Host 'PASS: both tools returned errors for the stopped API.'
    return
}

$link = $call.result.structuredContent
if ($call.id -ne 3 -or $call.result.isError -or !$link.code -or !$link.shortUrl) {
    throw "Expected a created link. Received: $($call | ConvertTo-Json -Depth 10 -Compress)"
}

$before = Send-StatsRequest -Id 4 -Code $link.code
$initialStats = $before.result.structuredContent
if ($before.id -ne 4 -or $before.result.isError -or $initialStats.code -cne $link.code -or
    !$initialStats.createdAt -or $initialStats.clicks -ne 0 -or
    !$initialStats.PSObject.Properties['lastAccess'] -or $null -ne $initialStats.lastAccess -or
    !$initialStats.PSObject.Properties['expiration'] -or $null -ne $initialStats.expiration) {
    throw "Expected zero recorded accesses and null last-access and expiration dates. Received: $($before | ConvertTo-Json -Depth 10 -Compress)"
}

# Check the redirect without following it to the destination.
$redirect = curl.exe --silent --show-error --max-time 10 --output NUL `
    --write-out '%{http_code} %{redirect_url}' -- $link.shortUrl
if ($LASTEXITCODE -ne 0 -or $redirect -ne "302 $destination") {
    throw "Expected a 302 redirect to $destination. Received: $redirect"
}

$after = Send-StatsRequest -Id 5 -Code $link.code
$stats = $after.result.structuredContent
if ($after.id -ne 5 -or $after.result.isError -or $stats.code -cne $link.code -or
    $stats.createdAt -ne $initialStats.createdAt -or $stats.clicks -ne 1 -or !$stats.lastAccess) {
    throw 'Expected one recorded access after opening the link once.'
}

$repeated = Send-StatsRequest -Id 6 -Code $link.code
if ($repeated.id -ne 6 -or $repeated.result.isError -or
    $repeated.result.structuredContent.clicks -ne 1 -or
    $repeated.result.structuredContent.lastAccess -ne $stats.lastAccess) {
    throw 'Reading statistics must leave the count and last-access timestamp unchanged.'
}

$invalid = Send-McpRequest @{
    jsonrpc = '2.0'; id = 7; method = 'tools/call'
    params = @{ name = 'create_short_link'; arguments = @{ url = 'ftp://example.com/' } }
}
if ($invalid.id -ne 7 -or !$invalid.result.isError -or
    $invalid.result.content[0].text -notlike '*absolute HTTP or HTTPS URL*') {
    throw 'Expected a tool error for the unsupported URL scheme.'
}

$invalidCode = Send-StatsRequest -Id 8 -Code 'bad.code'
if ($invalidCode.id -ne 8 -or !$invalidCode.result.isError -or
    $invalidCode.result.content[0].text -notlike '*rejected the short code*') {
    throw 'Expected a validation error for an invalid short code.'
}

$unknownCode = 'missing-' + [guid]::NewGuid().ToString('N').Substring(0, 12)
$missing = Send-StatsRequest -Id 9 -Code $unknownCode
if ($missing.id -ne 9 -or !$missing.result.isError -or
    $missing.result.content[0].text -notlike '*No AyShort link was found*') {
    throw 'Expected a tool error for an unknown short code.'
}

@{ link = $link; statsBeforeRedirect = $initialStats; statsAfterRedirect = $stats } | ConvertTo-Json -Depth 4
Write-Host 'PASS: tool discovery, link creation, redirect, read-only statistics, and invalid and unknown input handling.'
