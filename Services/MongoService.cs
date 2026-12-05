using MongoDB.Driver;

namespace GroupProject325.Services;

public class MongoService
{
	public IMongoDatabase Database { get; }

	public MongoService(IConfiguration configuration)
	{
		var uri = Environment.GetEnvironmentVariable("MONGODB_URI");
		var dbName = Environment.GetEnvironmentVariable("MONGODB_DATABASE");

		var client = new MongoClient(uri);

		Database = client.GetDatabase(dbName);
	}
}