using System;
using System.ServiceModel;
using Server.Contracts;
using Server.DTOs;
using MongoDB.Driver;
using MongoDB.Bson;
using System.Threading.Tasks;

namespace TestRunner
{
    class Program
    {
        static void Main(string[] args)
        {
            Console.WriteLine("Starting Tests...");
            RunTests().Wait();
        }

        static async Task RunTests()
        {
            var binding = new BasicHttpBinding();
            var authEndpoint = new EndpointAddress("http://localhost:53251/Service%20Files/AuthService.svc");
            var userEndpoint = new EndpointAddress("http://localhost:53251/Service%20Files/UserService.svc");

            var authFactory = new ChannelFactory<IAuthService>(binding, authEndpoint);
            var userFactory = new ChannelFactory<IUserService>(binding, userEndpoint);

            var authClient = authFactory.CreateChannel();
            var userClient = userFactory.CreateChannel();

            var mongoClient = new MongoClient("mongodb://localhost:27017");
            var db = mongoClient.GetDatabase("LibraryDB");
            var users = db.GetCollection<BsonDocument>("users");

            // Clean up DB before test
            await users.DeleteManyAsync(Builders<BsonDocument>.Filter.Empty);

            Console.WriteLine("--- AuthService Tests ---");

            try {
                var req = new RegisterRequest {
                    Name = "Test User",
                    Email = "test@example.com",
                    Password = "TestPassword123!"
                };
                var res = await authClient.RegisterAsync(req);
                Console.WriteLine($"Register: Success={res.Success}, Message={res.Message}");
                var userCount = await users.CountDocumentsAsync(Builders<BsonDocument>.Filter.Eq("email", "test@example.com"));
                Console.WriteLine($"MongoDB User Count: {userCount}");
            } catch (Exception ex) {
                Console.WriteLine($"Register Error: {ex.Message}");
            }

            try {
                var loginReq = new LoginRequest {
                    Email = "test@example.com",
                    Password = "TestPassword123!"
                };
                var loginRes = await authClient.LoginAsync(loginReq);
                Console.WriteLine($"Login: Success={loginRes.Success}, Message={loginRes.Message}, Token={!string.IsNullOrEmpty(loginRes.Token)}");
            } catch (Exception ex) {
                Console.WriteLine($"Login Error: {ex.Message}");
            }

            Console.WriteLine("--- UserService Tests ---");
            try {
                var getRes = await userClient.GetAllUsersAsync();
                Console.WriteLine($"GetAllUsers: Success={getRes.Success}, Count={getRes.Users?.Count}");
            } catch (Exception ex) {
                Console.WriteLine($"GetAllUsers Error: {ex.Message}");
            }

            ((IClientChannel)authClient).Close();
            ((IClientChannel)userClient).Close();
        }
    }
}
