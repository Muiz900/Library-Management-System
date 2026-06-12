using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using MongoDB.Bson;
using MongoDB.Bson.IO;
using MongoDB.Driver;
using Server.Database;

namespace Server.Helpers
{
    public static class BackupHelper
    {
        private static readonly string BackupDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "App_Data", "backups");

        private static void EnsureBackupDirectory()
        {
            if (!Directory.Exists(BackupDir))
            {
                Directory.CreateDirectory(BackupDir);
            }
        }

        public static async Task<Tuple<string, string, long>> CreateDatabaseBackupAsync(MongoContext db)
        {
            EnsureBackupDirectory();
            
            var iso = DateTime.UtcNow.ToString("yyyy-MM-ddTHH-mm-ss");
            var backupName = $"library-backup-{iso}.json";
            var filePath = Path.Combine(BackupDir, backupName);
            
            var collectionsCursor = await db.Database.ListCollectionNamesAsync();
            var collectionNames = await collectionsCursor.ToListAsync();
            
            var payload = new BsonDocument
            {
                { "createdAt", DateTime.UtcNow.ToString("o") }
            };
            
            var collectionsDoc = new BsonDocument();
            
            foreach (var collName in collectionNames)
            {
                if (collName.StartsWith("system.")) continue;
                
                var collection = db.Database.GetCollection<BsonDocument>(collName);
                var docs = await collection.Find(new BsonDocument()).ToListAsync();
                var array = new BsonArray(docs);
                collectionsDoc.Add(collName, array);
            }
            
            payload.Add("collections", collectionsDoc);
            
            var json = payload.ToJson(new JsonWriterSettings { Indent = true, OutputMode = JsonOutputMode.RelaxedExtendedJson });
            File.WriteAllText(filePath, json);
            
            var fileInfo = new FileInfo(filePath);
            return Tuple.Create(backupName, filePath, fileInfo.Length);
        }

        public static async Task RestoreDatabaseBackupAsync(MongoContext db, string filePath, string mode = "replace")
        {
            if (!File.Exists(filePath))
            {
                throw new FileNotFoundException("Backup file not found.");
            }
            
            var json = File.ReadAllText(filePath);
            var payload = BsonDocument.Parse(json);
            
            if (!payload.Contains("collections"))
            {
                throw new InvalidOperationException("Invalid backup file format.");
            }
            
            var collectionsDoc = payload["collections"].AsBsonDocument;
            var collectionsInBackup = collectionsDoc.Names.ToList();
            
            var existingCollectionsCursor = await db.Database.ListCollectionNamesAsync();
            var existingCollections = await existingCollectionsCursor.ToListAsync();
            
            foreach (var collName in collectionsInBackup)
            {
                var docs = collectionsDoc[collName].AsBsonArray.Cast<BsonDocument>().ToList();
                var collection = db.Database.GetCollection<BsonDocument>(collName);
                
                if (mode == "replace")
                {
                    await collection.DeleteManyAsync(new BsonDocument());
                }
                
                if (docs.Any())
                {
                    if (mode == "replace")
                    {
                        await collection.InsertManyAsync(docs);
                    }
                    else
                    {
                        foreach (var doc in docs)
                        {
                            if (doc.Contains("_id"))
                            {
                                var filter = Builders<BsonDocument>.Filter.Eq("_id", doc["_id"]);
                                await collection.ReplaceOneAsync(filter, doc, new ReplaceOptions { IsUpsert = true });
                            }
                            else
                            {
                                await collection.InsertOneAsync(doc);
                            }
                        }
                    }
                }
            }
            
            if (mode == "replace")
            {
                foreach (var collName in existingCollections)
                {
                    if (collName.StartsWith("system.") || collectionsInBackup.Contains(collName)) continue;
                    var collection = db.Database.GetCollection<BsonDocument>(collName);
                    await collection.DeleteManyAsync(new BsonDocument());
                }
            }
        }

        public static void DeleteBackupSnapshot(string filePath)
        {
            if (!string.IsNullOrEmpty(filePath) && File.Exists(filePath))
            {
                File.Delete(filePath);
            }
        }
    }
}
