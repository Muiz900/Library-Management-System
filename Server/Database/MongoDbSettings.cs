using System.Configuration;

namespace Server.Database
{
    /// <summary>
    /// Provides configuration settings for MongoDB connections.
    /// Reads from the application configuration file (Web.config/App.config).
    /// </summary>
    public static class MongoDbSettings
    {
        /// <summary>
        /// Gets the MongoDB connection string.
        /// Defaults to localhost if not specified in configuration.
        /// </summary>
        public static string ConnectionString
        {
            get
            {
                var connectionString = ConfigurationManager.AppSettings["MongoDbConnectionString"];
                return string.IsNullOrWhiteSpace(connectionString) ? "mongodb://localhost:27017" : connectionString;
            }
        }

        /// <summary>
        /// Gets the target database name.
        /// Defaults to MernLibraryDb if not specified in configuration.
        /// </summary>
        public static string DatabaseName
        {
            get
            {
                var databaseName = ConfigurationManager.AppSettings["MongoDbDatabaseName"];
                return string.IsNullOrWhiteSpace(databaseName) ? "MernLibraryDb" : databaseName;
            }
        }
    }
}
