using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MongoDB.Driver;
using Server.Contracts;
using Server.Database;
using Server.DTOs;
using Server.Helpers;
using Server.Models;

namespace Server.Services
{
    public class BookService : IBookService
    {
        private readonly MongoContext _db = new MongoContext();

        private static readonly string[] StaffRoles = { "admin", "librarian", "librarianassistant" };

        private static bool IsStaffRole(string role)
        {
            return StaffRoles.Contains((role ?? string.Empty).Trim().ToLowerInvariant());
        }

        private static bool IsBookManagerRole(string role)
        {
            return string.Equals((role ?? string.Empty).Trim(), "librarian", StringComparison.OrdinalIgnoreCase);
        }

        private static bool CanManageCopiesRole(string role)
        {
            var normalizedRole = (role ?? string.Empty).Trim();
            return string.Equals(normalizedRole, "librarian", StringComparison.OrdinalIgnoreCase)
                || string.Equals(normalizedRole, "librarianassistant", StringComparison.OrdinalIgnoreCase);
        }

        private static string NormalizeLocationValue(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? "NOT_ASSIGNED" : value.Trim();
        }

        private static string NormalizeEditableLocationValue(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim();
        }

        private async Task<string> GenerateUniqueIsbnAsync()
        {
            var random = new Random();

            for (int attempt = 0; attempt < 12; attempt++)
            {
                var candidate = string.Concat(Enumerable.Range(0, 13).Select(_ => random.Next(0, 10).ToString()));
                var exists = await _db.Books.Find(b => b.Isbn == candidate).AnyAsync();
                if (!exists)
                {
                    return candidate;
                }
            }

            return Guid.NewGuid().ToString("N").Substring(0, 13).ToUpperInvariant();
        }

        private async Task<string> GenerateUniqueCopyCodeAsync()
        {
            for (int attempt = 0; attempt < 12; attempt++)
            {
                var candidate = "CPY-" + Guid.NewGuid().ToString("N").Substring(0, 8).ToUpperInvariant();
                var exists = await _db.Copies.Find(c => c.CopyCode == candidate).AnyAsync();
                if (!exists)
                {
                    return candidate;
                }
            }

            return "CPY-" + Guid.NewGuid().ToString("N").Substring(0, 8).ToUpperInvariant();
        }

        private async Task<List<Copy>> CreateCopiesAsync(string bookId, int count, int conditionLevel, string section, string shelfNo)
        {
            var copies = new List<Copy>();
            var normalizedSection = NormalizeLocationValue(section);
            var normalizedShelfNo = NormalizeLocationValue(shelfNo);

            for (int index = 0; index < count; index++)
            {
                copies.Add(new Copy
                {
                    BookId = bookId,
                    CopyCode = await GenerateUniqueCopyCodeAsync(),
                    Status = "AVAILABLE",
                    ConditionLevel = conditionLevel,
                    Section = normalizedSection,
                    ShelfNo = normalizedShelfNo,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                });
            }

            if (copies.Count > 0)
            {
                await _db.Copies.InsertManyAsync(copies);
            }

            return copies;
        }

        public async Task<GetAllBooksResponse> GetAllBooksAsync()
        {
            try
            {
                var userId = AuthValidator.ValidateAndGetUserId();
                var user = await _db.Users.Find(u => u.Id == userId).FirstOrDefaultAsync();
                if (user == null)
                {
                    return new GetAllBooksResponse { Success = false, Message = "Authentication required." };
                }

                var isStaff = IsStaffRole(user.Role);
                var books = await _db.Books.Find(_ => true).SortBy(b => b.Title).ThenBy(b => b.Author).ToListAsync();
                var copies = await _db.Copies.Find(_ => true).ToListAsync();
                var reservations = await _db.Reservations.Find(r => r.Status == "PENDING" || r.Status == "RESERVED").ToListAsync();

                foreach (var book in books)
                {
                    var bookCopies = copies
                        .Where(c => c.BookId == book.Id)
                        .OrderBy(c => c.CopyCode)
                        .ToList();

                    book.TotalCopies = bookCopies.Count;
                    book.AvailableCopies = bookCopies.Count(c => c.Status == "AVAILABLE");
                    book.UnavailableCopies = bookCopies.Count(c => c.Status == "UNAVAILABLE");
                    book.ActiveReservations = reservations.Count(r => r.BookId == book.Id);
                    book.Copies = isStaff ? bookCopies : new List<Copy>();

                    if (book.AvailableCopies > 0)
                    {
                        book.DisplayStatus = "AVAILABLE";
                    }
                    else if (isStaff && book.ActiveReservations > 0)
                    {
                        book.DisplayStatus = "RESERVED";
                    }
                    else
                    {
                        book.DisplayStatus = "UNAVAILABLE";
                    }
                }

                return new GetAllBooksResponse { Success = true, Books = books };
            }
            catch (Exception ex)
            {
                return new GetAllBooksResponse { Success = false, Message = ex.Message };
            }
        }

        public async Task<BookActionResponse> CreateBookAsync(CreateBookRequest request)
        {
            try
            {
                var userId = AuthValidator.ValidateAndGetUserId();
                var user = await _db.Users.Find(u => u.Id == userId).FirstOrDefaultAsync();

                if (user == null || !IsBookManagerRole(user.Role))
                {
                    return new BookActionResponse { Success = false, Message = "Unauthorized access." };
                }

                if (string.IsNullOrWhiteSpace(request.Title) || string.IsNullOrWhiteSpace(request.Author))
                {
                    return new BookActionResponse { Success = false, Message = "Title and Author are required." };
                }

                if (request.Price < 0)
                {
                    return new BookActionResponse { Success = false, Message = "Price must be a valid non-negative number." };
                }

                int initialCopies = request.InitialCopies <= 0 ? 1 : request.InitialCopies;
                if (initialCopies < 1)
                {
                    return new BookActionResponse { Success = false, Message = "Initial copies must be a whole number greater than 0." };
                }

                var normalizedTitle = request.Title.Trim();
                var normalizedAuthor = request.Author.Trim();
                var duplicate = await _db.Books.Find(b => b.Title == normalizedTitle && b.Author == normalizedAuthor).FirstOrDefaultAsync();
                if (duplicate != null)
                {
                    return new BookActionResponse { Success = false, Message = "This title and author already exists. Add copies instead." };
                }

                if ((!string.IsNullOrWhiteSpace(request.Section) && string.IsNullOrWhiteSpace(request.ShelfNo)) ||
                    (string.IsNullOrWhiteSpace(request.Section) && !string.IsNullOrWhiteSpace(request.ShelfNo)))
                {
                    return new BookActionResponse { Success = false, Message = "Enter both section and shelf number, or leave both empty." };
                }

                var resolvedIsbn = string.IsNullOrWhiteSpace(request.Isbn)
                    ? await GenerateUniqueIsbnAsync()
                    : request.Isbn.Trim();

                var duplicateIsbn = await _db.Books.Find(b => b.Isbn == resolvedIsbn).FirstOrDefaultAsync();
                if (duplicateIsbn != null)
                {
                    return new BookActionResponse { Success = false, Message = "ISBN already exists." };
                }

                var newBook = new Book
                {
                    Title = normalizedTitle,
                    Author = normalizedAuthor,
                    Isbn = resolvedIsbn,
                    Price = request.Price,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow,
                    CreatedBy = new BookActor { Id = user.Id, Name = user.Name, Role = user.Role },
                    UpdatedBy = new BookActor { Id = user.Id, Name = user.Name, Role = user.Role }
                };

                await _db.Books.InsertOneAsync(newBook);
                var createdCopies = await CreateCopiesAsync(newBook.Id, initialCopies, 4, request.Section, request.ShelfNo);

                newBook.TotalCopies = createdCopies.Count;
                newBook.AvailableCopies = createdCopies.Count;
                newBook.UnavailableCopies = 0;
                newBook.ActiveReservations = 0;
                newBook.DisplayStatus = createdCopies.Count > 0 ? "AVAILABLE" : "UNAVAILABLE";
                newBook.Copies = createdCopies;

                await ActivityLogger.LogAsync(_db, "CREATE_BOOK", "book", "Book", newBook.Id, user);

                return new BookActionResponse { Success = true, Message = "Book created successfully.", Book = newBook };
            }
            catch (Exception ex)
            {
                return new BookActionResponse { Success = false, Message = ex.Message };
            }
        }

        public async Task<BookActionResponse> UpdateBookAsync(UpdateBookRequest request)
        {
            try
            {
                var userId = AuthValidator.ValidateAndGetUserId();
                var user = await _db.Users.Find(u => u.Id == userId).FirstOrDefaultAsync();

                if (user == null || !IsBookManagerRole(user.Role))
                {
                    return new BookActionResponse { Success = false, Message = "Unauthorized access." };
                }

                var book = await _db.Books.Find(b => b.Id == request.Id).FirstOrDefaultAsync();
                if (book == null)
                {
                    return new BookActionResponse { Success = false, Message = "Book not found." };
                }

                if (string.IsNullOrWhiteSpace(request.Title) || string.IsNullOrWhiteSpace(request.Author))
                {
                    return new BookActionResponse { Success = false, Message = "Title and Author are required." };
                }

                if (request.Price < 0)
                {
                    return new BookActionResponse { Success = false, Message = "Price must be a valid non-negative number." };
                }

                var normalizedTitle = request.Title.Trim();
                var normalizedAuthor = request.Author.Trim();
                var normalizedIsbn = string.IsNullOrWhiteSpace(request.Isbn) ? string.Empty : request.Isbn.Trim();

                var duplicate = await _db.Books.Find(b => b.Id != request.Id && b.Title == normalizedTitle && b.Author == normalizedAuthor).FirstOrDefaultAsync();
                if (duplicate != null)
                {
                    return new BookActionResponse { Success = false, Message = "This title and author already exists." };
                }

                if (!string.IsNullOrEmpty(normalizedIsbn))
                {
                    var duplicateIsbn = await _db.Books.Find(b => b.Id != request.Id && b.Isbn == normalizedIsbn).FirstOrDefaultAsync();
                    if (duplicateIsbn != null)
                    {
                        return new BookActionResponse { Success = false, Message = "ISBN already exists." };
                    }
                }

                var update = Builders<Book>.Update
                    .Set(b => b.Title, normalizedTitle)
                    .Set(b => b.Author, normalizedAuthor)
                    .Set(b => b.Isbn, normalizedIsbn)
                    .Set(b => b.Price, request.Price)
                    .Set(b => b.UpdatedAt, DateTime.UtcNow)
                    .Set(b => b.UpdatedBy, new BookActor { Id = user.Id, Name = user.Name, Role = user.Role });

                await _db.Books.UpdateOneAsync(b => b.Id == request.Id, update);
                book.Title = normalizedTitle;
                book.Author = normalizedAuthor;
                book.Isbn = normalizedIsbn;
                book.Price = request.Price;
                book.UpdatedAt = DateTime.UtcNow;
                book.UpdatedBy = new BookActor { Id = user.Id, Name = user.Name, Role = user.Role };

                await ActivityLogger.LogAsync(_db, "UPDATE_BOOK", "book", "Book", book.Id, user);

                return new BookActionResponse { Success = true, Message = "Book updated successfully.", Book = book };
            }
            catch (Exception ex)
            {
                return new BookActionResponse { Success = false, Message = ex.Message };
            }
        }

        public async Task<BaseResponse> DeleteBookAsync(string id)
        {
            try
            {
                var userId = AuthValidator.ValidateAndGetUserId();
                var user = await _db.Users.Find(u => u.Id == userId).FirstOrDefaultAsync();

                if (user == null || !IsBookManagerRole(user.Role))
                {
                    return new BaseResponse { Success = false, Message = "Unauthorized access." };
                }

                var book = await _db.Books.Find(b => b.Id == id).FirstOrDefaultAsync();
                if (book == null)
                {
                    return new BaseResponse { Success = false, Message = "Book not found." };
                }

                var hasActiveBorrow = await _db.BorrowBooks.Find(b => b.BookId == id && b.Status == "ACTIVE").AnyAsync();
                if (hasActiveBorrow)
                {
                    return new BaseResponse { Success = false, Message = "Book cannot be deleted while copies are currently borrowed." };
                }

                await _db.Copies.DeleteManyAsync(c => c.BookId == id);

                var result = await _db.Books.DeleteOneAsync(b => b.Id == id);
                if (result.DeletedCount == 0)
                {
                    return new BaseResponse { Success = false, Message = "Book not found." };
                }

                await ActivityLogger.LogAsync(_db, "DELETE_BOOK", "book", "Book", id, user);

                return new BaseResponse { Success = true, Message = "Book and its copies removed successfully." };
            }
            catch (Exception ex)
            {
                return new BaseResponse { Success = false, Message = ex.Message };
            }
        }

        public async Task<BookActionResponse> AddBookCopiesAsync(AddBookCopiesRequest request)
        {
            try
            {
                var userId = AuthValidator.ValidateAndGetUserId();
                var user = await _db.Users.Find(u => u.Id == userId).FirstOrDefaultAsync();

                if (user == null || !CanManageCopiesRole(user.Role))
                {
                    return new BookActionResponse { Success = false, Message = "Unauthorized access." };
                }

                var book = await _db.Books.Find(b => b.Id == request.BookId).FirstOrDefaultAsync();
                if (book == null)
                {
                    return new BookActionResponse { Success = false, Message = "Book not found." };
                }

                if (request.Count < 1)
                {
                    return new BookActionResponse { Success = false, Message = "Count must be a whole number greater than 0." };
                }

                int conditionLevel = request.ConditionLevel <= 0 ? 4 : request.ConditionLevel;
                if (conditionLevel < 1 || conditionLevel > 4)
                {
                    return new BookActionResponse { Success = false, Message = "Condition level must be between 1 and 4." };
                }

                if ((!string.IsNullOrWhiteSpace(request.Section) && string.IsNullOrWhiteSpace(request.ShelfNo)) ||
                    (string.IsNullOrWhiteSpace(request.Section) && !string.IsNullOrWhiteSpace(request.ShelfNo)))
                {
                    return new BookActionResponse { Success = false, Message = "Enter both section and shelf number, or leave both empty." };
                }

                var createdCopies = await CreateCopiesAsync(book.Id, request.Count, conditionLevel, request.Section, request.ShelfNo);
                book.Copies = createdCopies;

                await ActivityLogger.LogAsync(_db, "ADD_BOOK_COPIES", "book", "Book", book.Id, user);

                return new BookActionResponse { Success = true, Message = "Book copies added successfully.", Book = book };
            }
            catch (Exception ex)
            {
                return new BookActionResponse { Success = false, Message = ex.Message };
            }
        }

        public async Task<CopyActionResponse> UpdateCopyConditionAsync(UpdateCopyConditionRequest request)
        {
            try
            {
                var userId = AuthValidator.ValidateAndGetUserId();
                var user = await _db.Users.Find(u => u.Id == userId).FirstOrDefaultAsync();

                if (user == null || !CanManageCopiesRole(user.Role))
                {
                    return new CopyActionResponse { Success = false, Message = "Unauthorized access." };
                }

                if (request == null || string.IsNullOrWhiteSpace(request.CopyId))
                {
                    return new CopyActionResponse { Success = false, Message = "Copy ID is required." };
                }

                var copy = await _db.Copies.Find(c => c.Id == request.CopyId).FirstOrDefaultAsync();
                if (copy == null)
                {
                    return new CopyActionResponse { Success = false, Message = "Copy not found." };
                }

                if (request.ConditionLevel < 1 || request.ConditionLevel > 4)
                {
                    return new CopyActionResponse { Success = false, Message = "Condition level must be between 1 and 4." };
                }

                var normalizedStatus = (request.Status ?? string.Empty).Trim().ToUpperInvariant();
                if (normalizedStatus != "AVAILABLE" && normalizedStatus != "UNAVAILABLE" && normalizedStatus != "LOST")
                {
                    return new CopyActionResponse { Success = false, Message = "Status must be AVAILABLE, UNAVAILABLE, or LOST." };
                }

                var updatedAt = DateTime.UtcNow;
                var update = Builders<Copy>.Update
                    .Set(c => c.ConditionLevel, request.ConditionLevel)
                    .Set(c => c.Status, normalizedStatus)
                    .Set(c => c.UpdatedAt, updatedAt);

                await _db.Copies.UpdateOneAsync(c => c.Id == request.CopyId, update);

                copy.ConditionLevel = request.ConditionLevel;
                copy.Status = normalizedStatus;
                copy.UpdatedAt = updatedAt;

                await ActivityLogger.LogAsync(_db, "UPDATE_COPY_CONDITION", "book", "Copy", copy.Id, user);

                return new CopyActionResponse
                {
                    Success = true,
                    Message = "Copy condition updated successfully.",
                    Copy = copy
                };
            }
            catch (Exception ex)
            {
                return new CopyActionResponse { Success = false, Message = ex.Message };
            }
        }

        public async Task<CopyActionResponse> UpdateCopyLocationAsync(UpdateCopyLocationRequest request)
        {
            try
            {
                var userId = AuthValidator.ValidateAndGetUserId();
                var user = await _db.Users.Find(u => u.Id == userId).FirstOrDefaultAsync();

                if (user == null || !CanManageCopiesRole(user.Role))
                {
                    return new CopyActionResponse { Success = false, Message = "Unauthorized access." };
                }

                if (request == null || string.IsNullOrWhiteSpace(request.CopyId))
                {
                    return new CopyActionResponse { Success = false, Message = "Copy ID is required." };
                }

                var section = NormalizeEditableLocationValue(request.Section);
                var shelfNo = NormalizeEditableLocationValue(request.ShelfNo);
                if (string.IsNullOrWhiteSpace(section) || string.IsNullOrWhiteSpace(shelfNo))
                {
                    return new CopyActionResponse { Success = false, Message = "Both section and shelfNo are required." };
                }

                var copy = await _db.Copies.Find(c => c.Id == request.CopyId).FirstOrDefaultAsync();
                if (copy == null)
                {
                    return new CopyActionResponse { Success = false, Message = "Copy not found." };
                }

                var updatedAt = DateTime.UtcNow;
                var update = Builders<Copy>.Update
                    .Set(c => c.Section, section)
                    .Set(c => c.ShelfNo, shelfNo)
                    .Set(c => c.UpdatedAt, updatedAt);

                await _db.Copies.UpdateOneAsync(c => c.Id == request.CopyId, update);

                copy.Section = section;
                copy.ShelfNo = shelfNo;
                copy.UpdatedAt = updatedAt;

                await ActivityLogger.LogAsync(_db, "UPDATE_COPY_LOCATION", "book", "Copy", copy.Id, user);

                return new CopyActionResponse
                {
                    Success = true,
                    Message = "Copy location updated successfully.",
                    Copy = copy
                };
            }
            catch (Exception ex)
            {
                return new CopyActionResponse { Success = false, Message = ex.Message };
            }
        }

        public async Task<CopyDeleteResponse> DeleteBookCopyAsync(string copyId)
        {
            try
            {
                var userId = AuthValidator.ValidateAndGetUserId();
                var user = await _db.Users.Find(u => u.Id == userId).FirstOrDefaultAsync();

                if (user == null || !CanManageCopiesRole(user.Role))
                {
                    return new CopyDeleteResponse { Success = false, Message = "Unauthorized access." };
                }

                if (string.IsNullOrWhiteSpace(copyId))
                {
                    return new CopyDeleteResponse { Success = false, Message = "Copy ID is required." };
                }

                var copy = await _db.Copies.Find(c => c.Id == copyId).FirstOrDefaultAsync();
                if (copy == null)
                {
                    return new CopyDeleteResponse { Success = false, Message = "Copy not found." };
                }

                if (string.Equals(copy.Status, "UNAVAILABLE", StringComparison.OrdinalIgnoreCase))
                {
                    return new CopyDeleteResponse { Success = false, Message = "Borrowed copy cannot be deleted." };
                }

                var book = await _db.Books.Find(b => b.Id == copy.BookId).FirstOrDefaultAsync();

                var deleteResult = await _db.Copies.DeleteOneAsync(c => c.Id == copyId);
                if (deleteResult.DeletedCount == 0)
                {
                    return new CopyDeleteResponse { Success = false, Message = "Copy not found." };
                }

                var remainingCount = await _db.Copies.CountDocumentsAsync(c => c.BookId == copy.BookId);
                if (remainingCount == 0 && book != null)
                {
                    await _db.Books.DeleteOneAsync(b => b.Id == book.Id);
                    await ActivityLogger.LogAsync(_db, "DELETE_COPY_AND_BOOK", "book", "Copy", copyId, user);
                    return new CopyDeleteResponse
                    {
                        Success = true,
                        BookDeleted = true,
                        Message = "Copy deleted. Book removed automatically because no copies remain."
                    };
                }

                await ActivityLogger.LogAsync(_db, "DELETE_COPY", "book", "Copy", copyId, user);

                return new CopyDeleteResponse
                {
                    Success = true,
                    BookDeleted = false,
                    Message = "Copy deleted successfully."
                };
            }
            catch (Exception ex)
            {
                return new CopyDeleteResponse { Success = false, Message = ex.Message };
            }
        }
    }
}
