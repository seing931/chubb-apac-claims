using ChubbApacClaims.Data;
using ChubbApacClaims.Hubs;
using ChubbApacClaims.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddSignalR();
builder.Services.AddOpenApi();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<IClaimsRepository, SqlClaimsRepository>();
builder.Services.AddScoped<IEventBroadcaster, SignalREventBroadcaster>();
builder.Services.AddScoped<ClaimsWorkflowService>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AngularClient", policy =>
        policy.WithOrigins("http://localhost:4200")
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials());
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "Chubb APAC Claims API v1");
    });
}

app.UseCors("AngularClient");
app.MapControllers();
app.MapHub<ClaimsEventsHub>("/hubs/claims-events");

app.Run();