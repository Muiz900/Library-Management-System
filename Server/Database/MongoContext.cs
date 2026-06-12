using MongoDB.Driver;
using Server.Models;
using System;

namespace Server.Database
{
    /// <summary>
    /// Provides a thread-safe, reusable context for interacting with the MongoDB database and its collections.
    /// Uses a lazy-loaded static MongoClient as per enterprise best practices for connection pooling.
    /// </summary>
    public class MongoContext
    {
        // A single, thread-safe instance of MongoClient is maintained for the application lifecycle
        // to manage connection pooling efficiently.
        private static readonly Lazy<MongoClient> _lazyClient = new Lazy<MongoClient>(() => new MongoClient(MongoDbSettings.ConnectionString));
        
        private static MongoClient Client => _lazyClient.Value;
        private readonly IMongoDatabase _database;
        public IMongoDatabase Database => _database;

        /// <summary>
        /// Initializes a new instance of the MongoContext using default configuration settings.
        /// </summary>
        public MongoContext()
        {
            _database = Client.GetDatabase(MongoDbSettings.DatabaseName);
        }

        /// <summary>
        /// Initializes a new instance of the MongoContext using custom connection details.
        /// </summary>
        /// <param name="connectionString">The custom MongoDB connection string.</param>
        /// <param name="databaseName">The custom database name.</param>
        public MongoContext(string connectionString, string databaseName)
        {
            var customClient = new MongoClient(connectionString);
            _database = customClient.GetDatabase(databaseName);
        }

        public IMongoCollection<Book> Books => _database.GetCollection<Book>("books");
        public IMongoCollection<User> Users => _database.GetCollection<User>("users");
        public IMongoCollection<BorrowBook> BorrowBooks => _database.GetCollection<BorrowBook>("borrow_books");
        public IMongoCollection<Fine> Fines => _database.GetCollection<Fine>("fines");
        public IMongoCollection<Reservation> Reservations => _database.GetCollection<Reservation>("reservations");
        public IMongoCollection<Subscription> Subscriptions => _database.GetCollection<Subscription>("subscriptions");
        public IMongoCollection<Order> Orders => _database.GetCollection<Order>("orders");
        public IMongoCollection<ActivityLog> ActivityLogs => _database.GetCollection<ActivityLog>("activity_logs");
        public IMongoCollection<Backup> Backups => _database.GetCollection<Backup>("backups");
        public IMongoCollection<Copy> Copies => _database.GetCollection<Copy>("copies");
        public IMongoCollection<DamageRecord> DamageRecords => _database.GetCollection<DamageRecord>("damage_records");
    }
}
