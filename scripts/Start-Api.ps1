$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot

Push-Location $repoRoot
try {
    docker compose up -d --wait postgres redis
    if ($LASTEXITCODE -ne 0) {
        throw 'Could not start PostgreSQL and Redis. See the Docker output above.'
    }

    $connectionString = 'Host=127.0.0.1;Port=5434;Database=ays;User Id=ays;Password=ays'
    dotnet run --project src/Adapters/In/WebApi/WebApi.csproj --launch-profile http -- `
        "--ConnectionStrings:Default=$connectionString" `
        '--Shortener:BaseUrl=http://localhost:5142' `
        '--Redis:Connection=localhost:6379'
    if ($LASTEXITCODE -ne 0) {
        throw "AyShort API exited with code $LASTEXITCODE."
    }
}
finally {
    Pop-Location
}
