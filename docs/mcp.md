# AyShort MCP local guide

The local Streamable HTTP host exposes two tools:

| Tool | Input | Result |
| --- | --- | --- |
| `create_short_link` | An absolute HTTP or HTTPS destination URL | Creates a link and returns its `code` and `shortUrl`. |
| `get_link_stats` | An AyShort short code | Returns `code`, `createdAt`, `clicks`, `lastAccess`, and `expiration`. |

Statistics lookups are read-only. `clicks` counts recorded accesses, including
repeat visits and automated requests. A stats lookup does not open the link or
increment its count. A new link has zero accesses and a null `lastAccess`.

Consult the [AyShort MCP specification](https://app.notion.com/p/42274d05d2f181478692f565197ecb9f)
when scoping a new tool or revisiting hosting and access decisions. Use this
guide and the current code for implemented behavior and local verification.

## Phase 0 findings

- `AyShort.sln` targets .NET 10. `Core` contains domain rules, use cases and
  ports; `src/Adapters/In/WebApi` maps HTTP requests to those use cases.
  Outbound adapters provide PostgreSQL, Redis, in-memory cache, codes and time.
  React consumes the REST API. Existing backend tests use xUnit.
- The API requires PostgreSQL and applies migrations at startup. Redis is
  optional when `Redis:Connection` is empty; the checked-in configuration enables it.
  Connection-string placeholders must be overridden for local execution.
- There is no authentication/authorization middleware on the current endpoints.
  Keep the MCP demo local. Remote writes/analytics require a separate security review.
- CI restores, builds and tests with .NET 10 and a dedicated PostgreSQL test
  database. Adding the project to the solution includes it in the existing build.

| REST endpoint | Request | Success response |
| --- | --- | --- |
| `POST /links` | `{url, alias?, expiration?}` | 201 `{code, shortUrl}`, Location `/links/{code}` |
| `GET /{code}` | Route code | 302 redirect to original URL; records access |
| `GET /links/{code}/stats` | Route code | 200 `{createdAt, clicks, lastAccess, expiration}` |

Creation DTOs are in `Core/Application/DTOs/CreateShortUrlDtos.cs`; stats DTOs
are in `GetStatsDtos.cs`. Stats does **not** include the code or original URL.
Domain URL validation accepts absolute HTTP(S), at most 2048 characters.
Codes match `[a-zA-Z0-9_-]{3,20}`. Errors use ProblemDetails: validation 400,
conflict 409, missing 404, expired 410, unexpected 500.

The official `ModelContextProtocol.AspNetCore` package is pinned to **2.4.0**.
NuGet lists a native .NET 10 target; restore and compilation confirmed compatibility.
No framework upgrade was needed. Sources:
[official SDK](https://github.com/modelcontextprotocol/csharp-sdk),
[package frameworks](https://www.nuget.org/packages/ModelContextProtocol.AspNetCore/2.4.0#supportedframeworks-body-tab),
[HTTP transport guidance](https://github.com/modelcontextprotocol/csharp-sdk/blob/main/docs/concepts/transports/transports.md).

## Structure and decisions

```text
src/Adapters/In/McpServer/
  AyShort.McpServer.csproj
  AyShortApiClient.cs
  Program.cs
  appsettings.json
  Properties/launchSettings.json
  Tools/LinkTools.cs
scripts/Test-McpCheckpoint.ps1
```

The separate ASP.NET Core process fits the inbound-adapter layout. It has no
Core/database reference. `AddMcpServer().WithHttpTransport()` registers SDK
lifecycle and dispatch. `WithTools<LinkTools>()` registers the explicit
tool class; `MapMcp("/mcp")` maps the transport endpoint. Attributes describe
the tool and let the SDK generate its JSON schema. Annotations are client hints,
not authorization.

The SDK's default stateless HTTP mode is sufficient for request/response tools.
There is no session ID to persist in this checkpoint. The host binds to
`127.0.0.1:5143`, with loopback host names allowed. Do not override this to a
public binding for the demo.

`LinkTools` checks the URL scheme and calls `AyShortApiClient`. The client
posts the URL as data to the configured API. The API owns code generation,
validation, and persistence. The client maps the HTTP 201 response to the
tool's structured result and passes the tool's cancellation token through to
HTTP. The client makes one POST per call and disables redirect following. If
the API times out or the connection breaks, the tool reports that creation
could not be confirmed because the API may already have saved the link.

For `get_link_stats`, the client sends `GET /links/{code}/stats`. The API
validates the code and reads its stored statistics. The tool adds the requested
code to the result and reports useful tool errors for invalid or unknown codes,
timeouts, and unavailable API connections.

`AyShortApi__BaseUrl` defaults to `http://localhost:5142`.
`AyShortApi__TimeoutSeconds` defaults to `5`. Set these environment variables
before starting the MCP host if your local API settings differ.

## Run and reproduce

Start PostgreSQL, Redis and the REST API using the [local setup in the README](../README.md#run-locally).
Start the MCP host in a second terminal:

```powershell
dotnet run --project src/Adapters/In/McpServer/AyShort.McpServer.csproj
```

In a third terminal, run the smoke test with PowerShell 7 on Windows:

```powershell
./scripts/Test-McpCheckpoint.ps1
```

The script discovers both tools and creates a disposable link to
`https://example.com/`. It reads the initial stats, checks the HTTP 302 response
without following it, then verifies that the count is one and stays one on
another lookup. It also checks invalid input and an unknown code. To verify the
unavailable API errors, stop the REST API, leave MCP running, and run:

```powershell
./scripts/Test-McpCheckpoint.ps1 -BackendUnavailable
```

For interactive review, run `npx @modelcontextprotocol/inspector`, open its
printed UI URL, select **Streamable HTTP**, and connect to
`http://127.0.0.1:5143/mcp`. List tools and call `create_short_link` with
`{"url":"https://example.com/"}`, then call `get_link_stats` with the returned
code, for example `{"code":"f3D8AVr"}`.

## Message flow

1. Client sends `initialize` with protocol version and client capabilities.
2. SDK returns the negotiated version and server capabilities; client sends
   `notifications/initialized` and uses the negotiated `MCP-Protocol-Version` header.
3. `tools/list` returns tool metadata and input JSON schema.
4. `tools/call` names `create_short_link` and sends the destination URL. The SDK
   invokes the C# method, which calls `POST /links` on the REST API. The SDK then
   returns the created link with the same request ID.
5. A `get_link_stats` call sends the code. The C# method calls
   `GET /links/{code}/stats` and returns the statistics as structured content.

Example call and shortened response:

```json
{"jsonrpc":"2.0","id":3,"method":"tools/call","params":{"name":"create_short_link","arguments":{"url":"https://example.com/"}}}
{"jsonrpc":"2.0","id":3,"result":{"structuredContent":{"code":"f3D8AVr","shortUrl":"http://localhost:5142/f3D8AVr"}}}
```

HTTP carries the message; JSON-RPC identifies the operation and correlates the
response; MCP supplies initialization, discovery and tool-call semantics.
Streamable HTTP can carry its response in an SSE message.

## Link creation verification

- `dotnet build AyShort.sln -c Release`: passed, zero warnings/errors.
- `dotnet test tests/Unit/UnitTests.csproj -c Release --no-build --no-restore`:
  14 passed.
- With `TEST_DB_CONNECTION` pointing to the Docker `ayshort_test` database on
  port 5433, the Release integration suite passed all 20 tests.
- The protocol smoke test created a real short link, verified the redirect,
  and checked that an unsupported scheme and a stopped API return tool errors.
- [MCP Inspector CLI](https://github.com/modelcontextprotocol/inspector/blob/main/clients/cli/README.md)
  also discovered the tool and returned a real code and short URL.

## Link statistics verification

- The Release solution build passed with zero warnings and errors.
- The Streamable HTTP smoke check discovered both tools and recorded the count
  changing from zero to one after a redirect. A repeat lookup preserved the count
  and last-access timestamp.
- Invalid and unknown codes returned tool errors. With the REST API stopped,
  both tools returned errors and the MCP host remained reachable.
