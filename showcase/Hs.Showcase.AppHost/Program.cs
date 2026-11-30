var builder = DistributedApplication.CreateBuilder(args);

var api = builder.AddDotnetProject("showcase-api", "..\\Hs.Showcase.Api\\Hs.Showcase.Api.csproj")
    .WithHttpHealthCheck("/health");

var web = builder.AddViteApp("showcase-web", "..\\web")
    .WithReference(api)
    .WaitFor(api)
    .WithExternalHttpEndpoints();

if (builder.Configuration["ASPIRE_DASHBOARD_OTLP_HTTP_ENDPOINT_URL"] is { Length: > 0 } otlpHttpEndpoint)
{
    web.WithEnvironment("ASPIRE_DASHBOARD_OTLP_HTTP_ENDPOINT_URL", otlpHttpEndpoint)
        .WithEnvironment("VITE_OTEL_TRACING_ENABLED", "true");
}

builder.Build().Run();
