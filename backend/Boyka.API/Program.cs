using Boyka.API.Extensions;
using Boyka.API.Hubs;
using Boyka.API.Middleware;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddBoykaServices(builder.Configuration);
builder.Services.AddControllers();
builder.Services.AddSignalR();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddCors(options =>
{
    var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
        ?? [];

    options.AddPolicy("BoykaCors", policy =>
    {
        policy.WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseCors("BoykaCors");
app.UseMiddleware<EaApiKeyMiddleware>();
// The Android emulator reaches the development host through
// http://10.0.2.2:5047. Redirecting that request to the local HTTPS listener
// makes it fail certificate validation. MT5 continues to use the HTTPS
// listener directly; production keeps HTTPS redirection enabled.
if (!app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}
app.UseAuthorization();
app.MapControllers();
app.MapHub<SignalsHub>("/hubs/signals");

app.Run();
