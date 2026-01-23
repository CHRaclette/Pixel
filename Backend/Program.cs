using Backend.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHttpClient();
builder.Services.AddControllers();
builder.Services.AddOpenApi();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowReact",
        policy => policy.WithOrigins(
                        "http://localhost:5173",
                        "http://localhost:5122",
                        "https://localhost:7234")
                        .AllowAnyHeader()
                        .AllowAnyMethod());
});

builder.Services.Configure<HostOptions>(options =>
{
    options.ShutdownTimeout = TimeSpan.FromSeconds(30);
});

builder.Services.AddSingleton<BoardStateService>();
builder.Services.AddSingleton<IBoardStateService>(
    services => services.GetRequiredService<BoardStateService>());
builder.Services.AddHostedService<BoardStateService>(
    services => services.GetRequiredService<BoardStateService>());

var app = builder.Build();

app.UseCors("AllowReact");

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();
