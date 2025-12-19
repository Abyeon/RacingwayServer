using RacingwayCore;
using RacingwayServer.Storage;

var builder = WebApplication.CreateBuilder(args);
LocalDatabase? Storage;

try
{
    string path = Directory.GetCurrentDirectory();
    Storage = new LocalDatabase(Path.Combine(path, "data.db"));
    Console.WriteLine("Initialized Database!!");
}
catch (Exception e)
{
    Console.Error.WriteLine("Failed to initialize database!!");
    Console.Error.WriteLine(e);
    return;
}


// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

// Define Puzzle routes
var puzzles = app.MapGroup("/puzzles");

puzzles.MapGet("/", () =>
{
    var routeCollection = Storage.GetRouteCollection();
    return routeCollection.Count();
}).WithName("GetPuzzles");

puzzles.MapGet("GetPuzzlesByAddress", (uint world, uint territoryId, uint mapId, sbyte? ward, sbyte? plot, short? room) =>
{
    Address address = new(world, territoryId, mapId, ward, plot, room);
    
    var routeCollection = Storage.GetRouteCollection();
    var routes = routeCollection.Query().Where(x => x.Address == address).ToList();
    
    return routes;
}).WithName("GetPuzzlesByAddress");

puzzles.MapGet("GetPuzzleById/{id:int}", (int id) =>
{
    Console.WriteLine("Puzzle ID: " + id);
    return id;
}).WithName("GetPuzzleById");

app.Run();