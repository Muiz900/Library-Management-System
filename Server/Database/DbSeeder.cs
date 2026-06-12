using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Threading.Tasks;
using MongoDB.Driver;
using Server.Helpers;
using Server.Models;

namespace Server.Database
{
    /// <summary>
    /// Idempotent database seeder.
    /// Seeds the admin user on every start-up.
    /// Seeds full demo data (users, books, copies, borrows, reservations, subscriptions)
    /// only when the collections are empty so re-runs are safe.
    /// </summary>
    public static class DbSeeder
    {
        // ── admin credentials ─────────────────────────────────────────────
        private static string AdminEmail => ConfigurationManager.AppSettings["DefaultAdminEmail"] ?? "admin123@gmail.com";
        private static string AdminPassword => ConfigurationManager.AppSettings["DefaultAdminPassword"] ?? "admin123";
        private const string AdminName     = "Default Admin";

        // ── public entry points ───────────────────────────────────────────
        public static void SeedAdminUser(MongoContext context)
            => SeedAdminUserAsync(context).GetAwaiter().GetResult();

        public static void SeedDemoData(MongoContext context)
            => SeedDemoDataAsync(context).GetAwaiter().GetResult();

        // ═════════════════════════════════════════════════════════════════
        // Admin seeding (unchanged logic)
        // ═════════════════════════════════════════════════════════════════
        private static async Task SeedAdminUserAsync(MongoContext context)
        {
            try
            {
                var userRepo = new UserRepository(context);

                try { await userRepo.EnsureIndexesAsync(); }
                catch (Exception ex) { Console.WriteLine("Index creation failed: " + ex.Message); }

                var normalizedEmail = ValidationHelper.NormalizeEmail(AdminEmail);
                var existing        = await userRepo.GetUserByEmailAsync(normalizedEmail);
                var now             = DateTime.UtcNow;

                if (existing == null)
                {
                    await userRepo.CreateUserAsync(new User
                    {
                        Name            = AdminName,
                        Email           = normalizedEmail,
                        Password        = PasswordHelper.HashPassword(AdminPassword),
                        Role            = "admin",
                        AccountVerified = true,
                        IsActive        = true,
                        CreatedAt       = now,
                        UpdatedAt       = now
                    });
                    Console.WriteLine("Default admin user seeded successfully.");
                    return;
                }

                // Repair fields only if they are corrupted (e.g. role changed, account deactivated, or password empty)
                // Do NOT reset their password if a valid hashed password already exists in the database.
                bool needsRepair =
                    !string.Equals(existing.Role, "admin", StringComparison.OrdinalIgnoreCase) ||
                    !existing.AccountVerified || !existing.IsActive ||
                    string.IsNullOrWhiteSpace(existing.Password);

                if (!needsRepair) return;

                existing.Email           = normalizedEmail;
                existing.Name            = string.IsNullOrWhiteSpace(existing.Name) ? AdminName : existing.Name;
                existing.Role            = "admin";
                existing.AccountVerified = true;
                existing.IsActive        = true;
                if (string.IsNullOrWhiteSpace(existing.Password))
                {
                    existing.Password    = PasswordHelper.HashPassword(AdminPassword);
                }
                existing.UpdatedAt       = now;
                await userRepo.ReplaceUserAsync(existing);
                Console.WriteLine("Default admin user repaired successfully.");
            }
            catch (Exception ex) { Console.WriteLine("Admin seeder failed: " + ex.Message); }
        }

        // ═════════════════════════════════════════════════════════════════
        // Full demo data seeding
        // ═════════════════════════════════════════════════════════════════
        private static async Task SeedDemoDataAsync(MongoContext context)
        {
            try
            {
                // Guard: only seed when users collection has only the admin
                long userCount = await context.Users.CountDocumentsAsync(FilterDefinition<User>.Empty);
                if (userCount > 1)
                {
                    Console.WriteLine("Demo data already present – skipping seed.");
                    return;
                }

                Console.WriteLine("Seeding demo data…");

                var now = DateTime.UtcNow;

                // ── 1. Fetch admin for actor snapshots ────────────────────
                var admin = (await context.Users
                    .Find(u => u.Role == "admin")
                    .FirstOrDefaultAsync())
                    ?? throw new InvalidOperationException("Admin user must exist before demo data is seeded.");

                var adminActor = Actor(admin);

                // ── 2. Users ──────────────────────────────────────────────
                var users = BuildUsers(now);
                await context.Users.InsertManyAsync(users);

                var librarians  = users.Where(u => u.Role == "librarian").ToList();
                var assistants  = users.Where(u => u.Role == "librarianassistant").ToList();
                var members     = users.Where(u => u.Role == "user").ToList();
                var suppliers   = users.Where(u => u.Role == "supplier").ToList();

                var librarianActor = Actor(librarians[0]);

                // ── 3. Books + Copies ─────────────────────────────────────
                var (books, allCopies) = BuildBooksAndCopies(now, admin);
                await context.Books.InsertManyAsync(books);
                await context.Copies.InsertManyAsync(allCopies);

                // ── 4. Subscriptions ──────────────────────────────────────
                var subscriptions = BuildSubscriptions(members, librarianActor, now);
                await context.Subscriptions.InsertManyAsync(subscriptions);

                // ── 5. Borrows ────────────────────────────────────────────
                // Pair members with copies that are now UNAVAILABLE
                var borrows = BuildBorrows(members, books, allCopies, librarianActor, now);
                // Mark those copies unavailable
                foreach (var borrow in borrows)
                {
                    await context.Copies.UpdateOneAsync(
                        c => c.Id == borrow.CopyId,
                        Builders<Copy>.Update.Set(c => c.Status, "UNAVAILABLE"));
                }
                await context.BorrowBooks.InsertManyAsync(borrows);

                // ── 6. Reservations ───────────────────────────────────────
                var reservations = BuildReservations(members, books, allCopies, librarianActor, now);
                await context.Reservations.InsertManyAsync(reservations);

                Console.WriteLine("Demo data seeded successfully.");
            }
            catch (Exception ex)
            {
                Console.WriteLine("Demo seeder failed: " + ex.Message + "\n" + ex.StackTrace);
            }
        }

        // ═════════════════════════════════════════════════════════════════
        // Builder helpers
        // ═════════════════════════════════════════════════════════════════

        private static List<User> BuildUsers(DateTime now)
        {
            var defaultPwd = PasswordHelper.HashPassword("Pass@1234");

            User Make(string name, string email, string role) => new User
            {
                Name            = name,
                Email           = ValidationHelper.NormalizeEmail(email),
                Password        = defaultPwd,
                Role            = role,
                AccountVerified = true,
                IsActive        = true,
                CreatedAt       = now.AddDays(-90),
                UpdatedAt       = now
            };

            return new List<User>
            {
                // Librarians (2)
                Make("Sarah Mitchell",   "sarah.mitchell@library.pk",   "librarian"),
                Make("Daniel Reeves",    "daniel.reeves@library.pk",    "librarian"),

                // Librarian Assistants (3)
                Make("Ayesha Farooq",    "ayesha.farooq@library.pk",    "librarianassistant"),
                Make("Omar Zafar",       "omar.zafar@library.pk",       "librarianassistant"),
                Make("Hira Baig",        "hira.baig@library.pk",        "librarianassistant"),

                // Members / regular users (6)
                Make("Ali Hassan",       "ali.hassan@gmail.com",        "user"),
                Make("Fatima Malik",     "fatima.malik@gmail.com",      "user"),
                Make("Bilal Akhtar",     "bilal.akhtar@gmail.com",      "user"),
                Make("Zara Siddiqui",    "zara.siddiqui@gmail.com",     "user"),
                Make("Usman Tariq",      "usman.tariq@gmail.com",       "user"),
                Make("Nadia Hussain",    "nadia.hussain@gmail.com",     "user"),

                // Suppliers (2)
                Make("PageTurner Books Supply",  "orders@pageturner.pk",   "supplier"),
                Make("Kitab Khaana Wholesale",   "supply@kitabkhaana.pk",  "supplier"),
            };
        }

        // ── books ─────────────────────────────────────────────────────────
        private static (List<Book> books, List<Copy> copies) BuildBooksAndCopies(
            DateTime now, User admin)
        {
            var bookDefs = new[]
            {
                // (title, author, isbn, price, section, copyCount)
                ("Clean Code",                          "Robert C. Martin",      "978-0132350884", 850.00,  "Computer Science", 3),
                ("The Pragmatic Programmer",            "David Thomas",          "978-0135957059", 920.00,  "Computer Science", 3),
                ("Design Patterns",                     "Gang of Four",          "978-0201633610", 1100.00, "Computer Science", 2),
                ("Atomic Habits",                       "James Clear",           "978-0735211292", 650.00,  "Self-Help",        4),
                ("Sapiens",                             "Yuval Noah Harari",     "978-0062316097", 780.00,  "History",          3),
                ("The Lean Startup",                    "Eric Ries",             "978-0307887894", 700.00,  "Business",         2),
                ("Introduction to Algorithms",          "Cormen et al.",         "978-0262033848", 1350.00, "Computer Science", 2),
                ("1984",                                "George Orwell",         "978-0451524935", 450.00,  "Fiction",          4),
                ("To Kill a Mockingbird",               "Harper Lee",            "978-0061935466", 480.00,  "Fiction",          3),
                ("The Alchemist",                       "Paulo Coelho",          "978-0062315007", 420.00,  "Fiction",          5),
                ("Thinking, Fast and Slow",             "Daniel Kahneman",       "978-0374533557", 820.00,  "Psychology",       2),
                ("Educated",                            "Tara Westover",         "978-0399590504", 670.00,  "Memoir",           2),
                ("Pakistan: A Hard Country",            "Anatol Lieven",         "978-1610390231", 890.00,  "Politics",         2),
                ("The 7 Habits of Highly Eff. People", "Stephen R. Covey",      "978-0743269513", 720.00,  "Self-Help",        3),
                ("Rumi's Poetry Collection",            "Jalal ad-Din Rumi",     "978-0060937126", 530.00,  "Poetry",           2),
            };

            var books   = new List<Book>();
            var copies  = new List<Copy>();
            int copySeq = 1;

            foreach (var (title, author, isbn, price, section, copyCount) in bookDefs)
            {
                var bookActor = BookActorFrom(admin);
                var book = new Book
                {
                    Id        = MongoDB.Bson.ObjectId.GenerateNewId().ToString(),
                    Title     = title,
                    Author    = author,
                    Isbn      = isbn,
                    Price     = price,
                    CreatedBy = bookActor,
                    UpdatedBy = bookActor,
                    CreatedAt = now.AddDays(-80),
                    UpdatedAt = now.AddDays(-80)
                };
                books.Add(book);

                for (int i = 1; i <= copyCount; i++)
                {
                    copies.Add(new Copy
                    {
                        BookId       = book.Id,
                        CopyCode     = $"CP-{copySeq:D4}",
                        Status       = "AVAILABLE",
                        ConditionLevel = 4,
                        Section      = section,
                        ShelfNo      = $"S{(copySeq % 20) + 1:D2}",
                        CreatedAt    = now.AddDays(-80),
                        UpdatedAt    = now.AddDays(-80)
                    });
                    copySeq++;
                }
            }

            return (books, copies);
        }

        // ── subscriptions ─────────────────────────────────────────────────
        private static List<Subscription> BuildSubscriptions(
            List<User> members, ActorSnapshot staff, DateTime now)
        {
            // Plans: none, normal, standard, premium
            var plans = new[]
            {
                ("normal",   2, 3,  300.00),
                ("standard", 4, 6,  600.00),
                ("premium",  8, 10, 1000.00),
                ("normal",   2, 3,  300.00),
                ("premium",  8, 10, 1000.00),
                ("standard", 4, 6,  600.00),
            };

            var subs = new List<Subscription>();
            for (int i = 0; i < members.Count && i < plans.Length; i++)
            {
                var (type, borrowLimit, resLimit, price) = plans[i];
                var start = now.AddDays(-30);
                subs.Add(new Subscription
                {
                    UserId                = members[i].Id,
                    Type                  = type,
                    Status                = "active",
                    MaxBorrowLimit        = borrowLimit,
                    MaxReservationLimit   = resLimit,
                    PlanPrice             = price,
                    StartDate             = start,
                    EndDate               = start.AddMonths(1),
                    UpdatedByStaffId      = staff.Id,
                    UpdatedByStaffName    = staff.Name,
                    UpdatedByRole         = staff.Role,
                    CreatedAt             = start,
                    UpdatedAt             = start
                });
            }
            return subs;
        }

        // ── borrows ───────────────────────────────────────────────────────
        private static List<BorrowBook> BuildBorrows(
            List<User> members, List<Book> books, List<Copy> allCopies,
            ActorSnapshot staff, DateTime now)
        {
            // We borrow the 1st available copy of the first 5 books for the first 5 members
            var borrows = new List<BorrowBook>();
            var usedCopyIds = new HashSet<string>();

            int count = Math.Min(members.Count, 5);
            for (int i = 0; i < count; i++)
            {
                var member = members[i];
                var book   = books[i];
                var copy   = allCopies
                    .FirstOrDefault(c => c.BookId == book.Id && !usedCopyIds.Contains(c.Id));
                if (copy == null) continue;

                usedCopyIds.Add(copy.Id);

                bool isOverdue = (i % 3 == 2); // every 3rd borrow is overdue
                var borrowDate = now.AddDays(isOverdue ? -20 : -5);
                var dueDate    = borrowDate.AddDays(14);

                borrows.Add(new BorrowBook
                {
                    UserId   = member.Id,
                    UserSnapshot = new UserSnapshot { Id = member.Id, Name = member.Name, Email = member.Email },
                    BookId   = book.Id,
                    BookSnapshot = new BookSnapshot
                    {
                        Id     = book.Id,
                        Title  = book.Title,
                        Author = book.Author,
                        Isbn   = book.Isbn,
                        Price  = book.Price
                    },
                    CopyId   = copy.Id,
                    CopySnapshot = new CopySnapshot { Id = copy.Id, CopyCode = copy.CopyCode },
                    BorrowDate       = borrowDate,
                    DueDate          = dueDate,
                    Status           = "ACTIVE",
                    ConditionAtBorrow = 4,
                    IssuedBy         = staff,
                    CreatedAt        = borrowDate,
                    UpdatedAt        = borrowDate
                });
            }
            return borrows;
        }

        // ── reservations ──────────────────────────────────────────────────
        private static List<Reservation> BuildReservations(
            List<User> members, List<Book> books, List<Copy> allCopies,
            ActorSnapshot staff, DateTime now)
        {
            // Reserve books 8-12 for members 0-4 (books that are still available)
            var reservations = new List<Reservation>();
            var usedCopyIds  = new HashSet<string>();

            var reserveBooks = books.Skip(7).Take(5).ToList();
            int count = Math.Min(members.Count, reserveBooks.Count);

            string[] statuses = { "PENDING", "RESERVED", "PENDING", "RESERVED", "PENDING" };

            for (int i = 0; i < count; i++)
            {
                var member = members[i];
                var book   = reserveBooks[i];
                var copy   = allCopies
                    .FirstOrDefault(c => c.BookId == book.Id && !usedCopyIds.Contains(c.Id));
                if (copy == null) continue;

                usedCopyIds.Add(copy.Id);
                var status      = statuses[i % statuses.Length];
                var requestedAt = now.AddDays(-(4 - i));

                reservations.Add(new Reservation
                {
                    UserId   = member.Id,
                    UserSnapshot = new UserSnapshot { Id = member.Id, Name = member.Name, Email = member.Email },
                    BookId   = book.Id,
                    BookSnapshot = new BookSnapshot
                    {
                        Id     = book.Id,
                        Title  = book.Title,
                        Author = book.Author,
                        Isbn   = book.Isbn,
                        Price  = book.Price
                    },
                    CopyId              = status == "RESERVED" ? copy.Id : null,
                    Status              = status,
                    RequestedAt         = requestedAt,
                    PendingExpiresAt    = status == "PENDING"  ? requestedAt.AddDays(3)  : (DateTime?)null,
                    ReservedAt          = status == "RESERVED" ? requestedAt.AddDays(1)  : (DateTime?)null,
                    ReservedUntil       = status == "RESERVED" ? requestedAt.AddDays(5)  : (DateTime?)null,
                    ManagedBy           = staff,
                    CreatedAt           = requestedAt,
                    UpdatedAt           = requestedAt
                });
            }
            return reservations;
        }

        // ── snapshot factories ────────────────────────────────────────────
        private static ActorSnapshot Actor(User u) => new ActorSnapshot
        {
            Id    = u.Id,
            Name  = u.Name,
            Role  = u.Role,
            Email = u.Email
        };

        private static BookActor BookActorFrom(User u) => new BookActor
        {
            Id   = u.Id,
            Name = u.Name,
            Role = u.Role
        };
    }
}
