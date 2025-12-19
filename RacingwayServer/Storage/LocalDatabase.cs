using LiteDB;
using MessagePack;
using RacingwayCore;
using Route = RacingwayCore.Route;

namespace RacingwayServer.Storage;

public class LocalDatabase : IDisposable
{
    private string dbPath;
    private LiteDatabase db;

    public LocalDatabase(string path)
    {
        dbPath = path;
        db = new LiteDatabase($"filename={path};upgrade=true");
        
        // Register Address serialization using MessagePack- LiteDB serializer doesnt like uints or sbytes.
        BsonMapper.Global.RegisterType(serialize: address => new BsonValue(MessagePackSerializer.Serialize(address)), 
                                       deserialize: bson => MessagePackSerializer.Deserialize<Address>(bson.AsBinary));
        
        // Initiate Collections
        var routeCollection = GetRouteCollection();
        routeCollection.EnsureIndex(x => x.Address);
        routeCollection.EnsureIndex(x => x.Name);
        
        var recordCollection = GetRecordCollection();
        recordCollection.EnsureIndex(x => x.Time);
        recordCollection.EnsureIndex(x => x.Created);
        recordCollection.EnsureIndex(x => x.Name);
    }
    
    public void Dispose()
    {
        db.Dispose();
        GC.SuppressFinalize(this);
    }

    public string FileSize
    {
        get
        {
            try
            {
                var info = new FileInfo(dbPath);
                string[] suffixes = { "B", "KB", "MB", "GB", "TB" };

                int i = 0;
                decimal dValue = info.Length;
                while (Math.Round(dValue / 1024) >= 1)
                {
                    dValue /= 1024;
                    i++;
                }

                return $"{dValue:n1} {suffixes[i]}";
            }
            catch
            {
                return "Error";
            }
        }
    }

    private RouteInfo[] _routeCache = [];

    internal ILiteCollection<RouteInfo> GetRouteCollection()
    {
        var collection = db.GetCollection<RouteInfo>("routes");
        _routeCache = collection.Query().ToArray(); // Update the cache every time the collection is acquired.
        
        return collection;
    }

    internal ILiteCollection<RecordInfo> GetRecordCollection()
    {
        return db.GetCollection<RecordInfo>("records");
    }

    internal bool SaveRoute(byte[] packed)
    {
        try
        {
            var route = MessagePackSerializer.Deserialize<Route>(packed);
            return SaveRoute(route);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex.ToString());
            return false;
        }
    }

    private bool SaveRoute(Route route)
    {
        try
        {
            var routeCollection = GetRouteCollection();
            
            var lz4Options = MessagePackSerializerOptions.Standard.WithCompression(MessagePackCompression.Lz4Block);
            byte[] packed = MessagePackSerializer.Serialize(route, lz4Options);
            var toSave = new RouteInfo(route.Name, route.Author, route.Description, route.Address, packed)
            {
                Id = route.Id
            };
            
            // Update entry or insert a new one
            routeCollection.Upsert(route.Id, toSave);
            _routeCache = routeCollection.Query().ToArray();
            return true;
        }
        catch (Exception e)
        {
            Console.Error.WriteLine(e);
            return false;
        }
    }

    internal void DeleteRoute(ObjectId? id)
    {
        var routeCollection = GetRouteCollection();
        routeCollection.Delete(id);
    }
}
