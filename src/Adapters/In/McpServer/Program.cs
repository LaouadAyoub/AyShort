using AyShort.McpServer;
using AyShort.McpServer.Tools;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHttpClient<AyShortApiClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["AyShortApi:BaseUrl"]!, UriKind.Absolute);
    client.Timeout = TimeSpan.FromSeconds(builder.Configuration.GetValue<int>("AyShortApi:TimeoutSeconds"));
})
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });

builder.Services.AddMcpServer()
    .WithHttpTransport()
    .WithTools<LinkTools>();

var app = builder.Build();

app.MapMcp("/mcp");

app.Run();
