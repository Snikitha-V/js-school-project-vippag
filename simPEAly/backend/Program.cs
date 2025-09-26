using backend.Hubs;
using backend.Services;
using Microsoft.AspNetCore.SignalR;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSignalR();
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddSingleton<TagSimulationService>();
builder.Services.AddSingleton<AlarmEngine>();
builder.Services.AddSingleton<HistoryStore>();
builder.Services.AddHostedService<SimulationHostedService>();
builder.Services.AddSingleton<MtpDocumentationService>();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();

// Serve static files from ui/dist copied into backend/wwwroot
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapControllers();
app.MapHub<TagsHub>("/hubs/tags");

app.Run();
