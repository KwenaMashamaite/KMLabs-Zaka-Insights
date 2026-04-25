using KMLabs.ZakaInsights.Application.Extensions;
using KMLabs.ZakaInsights.StatementsImporter.Extensions;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// Add services
builder.Services.AddDataAccess(builder.Configuration);
builder.Services.AddStatementImporter();
builder.Services.AddApplication(builder.Configuration);

builder.Services.AddControllers();

// OpenAPI (you already have this)
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

await app.Services.ApplyMigrationsAsync();

//if (app.Environment.IsDevelopment())
{
        app.UseSwagger();
        app.UseSwaggerUI();
}

//app.UseHttpsRedirection();
//app.UseAuthorization();

app.MapControllers();

app.Run();