using Game.Core;
using Game.Server;
using Microsoft.AspNetCore.Server.Kestrel.Core;

var builder = WebApplication.CreateBuilder(args);
var rabbitOptions = RabbitMqConnectionOptions.FromConfiguration(builder.Configuration);

var eventPublisher = new RabbitGameEventPublisher(rabbitOptions);
try
{
    await eventPublisher.InitializeAsync();
}
catch (GameEventDeliveryException exception)
{
    Console.Error.WriteLine($"[Aviso] {exception.Message} Se reintentará al publicar eventos.");
}

builder.Services.AddSingleton(eventPublisher);
builder.Services.AddSingleton<IGameEventPublisher>(eventPublisher);

var serverAddress = Environment.GetEnvironmentVariable("GAME_SERVER_URL") ?? "http://localhost:5000";

builder.WebHost.UseUrls(serverAddress);

builder.WebHost.ConfigureKestrel(options =>
    options.ConfigureEndpointDefaults(endpoint => endpoint.Protocols = HttpProtocols.Http2));

builder.Services.AddGrpc();
builder.Services.AddSingleton<IDiceRoller, RandomDiceRoller>();
builder.Services.AddSingleton<GameCoordinator>();


await using var app = builder.Build();
app.MapGrpcService<GameGrpcService>();

app.MapGet("/", () => "Servidor de juego gRPC.");
await app.RunAsync();
