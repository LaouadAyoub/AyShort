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
$tool = $list.result.tools[0]
if ($list.id -ne 2 -or $list.result.tools.Count -ne 1 -or
    $tool.name -ne 'create_short_link' -or
    $tool.inputSchema.properties.url.type -ne 'string' -or
    $tool.inputSchema.required -notcontains 'url' -or
    $tool.annotations.readOnlyHint -ne $false -or
    $tool.annotations.idempotentHint -ne $false) {
    throw 'Expected one non-idempotent write tool named create_short_link with a required URL.'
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
    Write-Host 'PASS: the stopped API produced a tool error.'
    return
}

$link = $call.result.structuredContent
if ($call.id -ne 3 -or $call.result.isError -or !$link.code -or !$link.shortUrl) {
    throw "Expected a created link. Received: $($call | ConvertTo-Json -Depth 10 -Compress)"
}

# Check the redirect without following it to the destination.
$redirect = curl.exe --silent --show-error --max-time 10 --output NUL `
    --write-out '%{http_code} %{redirect_url}' -- $link.shortUrl
if ($LASTEXITCODE -ne 0 -or $redirect -ne "302 $destination") {
    throw "Expected a 302 redirect to $destination. Received: $redirect"
}

$invalid = Send-McpRequest @{
    jsonrpc = '2.0'; id = 4; method = 'tools/call'
    params = @{ name = 'create_short_link'; arguments = @{ url = 'ftp://example.com/' } }
}
if ($invalid.id -ne 4 -or !$invalid.result.isError -or
    $invalid.result.content[0].text -notlike '*absolute HTTP or HTTPS URL*') {
    throw 'Expected a tool error for the unsupported URL scheme.'
}

$link | ConvertTo-Json
Write-Host 'PASS: tool discovery, link creation, redirect, and invalid URL handling.'
