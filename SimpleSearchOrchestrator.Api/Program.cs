using SimpleSearchOrchestrator.Api.Middleware;
using SimpleSearchOrchestrator.Application;
using SimpleSearchOrchestrator.Application.Configuration;
using SimpleSearchOrchestrator.Infrastructure;
using SimpleSearchOrchestrator.SearchEngineClient;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddApplication();
builder.Services.AddInfrastructure();
builder.Services.AddSearchEngineClient();
builder.Services.Configure<OrchestratorOptions>(builder.Configuration.GetSection(OrchestratorOptions.SectionName));

var app = builder.Build();

app.UseMiddleware<CorrelationIdMiddleware>();
app.MapControllers();

app.Run();
