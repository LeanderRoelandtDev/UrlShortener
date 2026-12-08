using UrlShortener.Api.Exceptions;
using UrlShortener.Api.Installers;
using UrlShortener.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

if (builder.Environment.IsEnvironment("Testing"))
{
    builder.InstallTestingSetup();
}


builder.InstallRestApi()
       .InstallSwagger()
       .InstallProjectDependencies()
       .InstallAuth()
       .InstallRateLimiting();


builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ExceptionHandler>();


var app = builder.Build();

app.UseExceptionHandler();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwagger();
    app.UseSwaggerUI();
}


if (!app.Environment.IsEnvironment("Testing"))
{
    await app.Services.ApplyMigrationsAsync();
}

app.UseCors("UrlShortenerCorsPolicy");

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.UseRateLimiter();

app.MapControllers();

app.Run();

public partial class Program { }