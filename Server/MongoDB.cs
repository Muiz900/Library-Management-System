using System;
using System.Configuration;
using MongoDB.Bson.Serialization.Conventions;
using MongoDB.Driver;

namespace Server
{
    internal sealed class MongoConnection
    {
        private static readonly Lazy<MongoConnection> InstanceFactory =
            new Lazy<MongoConnection>(() => new MongoConnection());

        private static bool _conventionsRegistered;

        private readonly IMongoDatabase _database;

        private MongoConnection()
        {
            RegisterConventions();
            var connectionString = ConfigurationManager.AppSettings["MongoConnectionString"];
            var databaseName = ConfigurationManager.AppSettings["MongoDatabaseName"];

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                connectionString = "mongodb://localhost:27017";
            }

            if (string.IsNullOrWhiteSpace(databaseName))
            {
                databaseName = "LibraryManagementSystem";
            }

            var client = new MongoClient(connectionString);
            _database = client.GetDatabase(databaseName);
        }

    }
}
