using System;
using System.Collections.ObjectModel;
using System.Data.SQLite;
using System.IO;
using LibraryFund.Models;

namespace LibraryFund.Services
{
    public class DatabaseHelper
    {
        private readonly string _connectionString;

        public DatabaseHelper(string databasePath = "Library.db")
        {
            _connectionString = $"Data Source={databasePath}";
            InitializeDatabase();
        }

        private void InitializeDatabase()
        {
            using var connection = new SQLiteConnection(_connectionString);
            connection.Open();

            string createBooksTable = @"
                CREATE TABLE IF NOT EXISTS Books (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Title TEXT NOT NULL,
                    Author TEXT NOT NULL,
                    ISBN TEXT UNIQUE,
                    Year INTEGER,
                    Genre TEXT,
                    TotalCopies INTEGER NOT NULL,
                    AvailableCopies INTEGER NOT NULL
                )";

            string createReadersTable = @"
                CREATE TABLE IF NOT EXISTS Readers (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    FullName TEXT NOT NULL,
                    LibraryCardNumber TEXT UNIQUE NOT NULL,
                    Phone TEXT,
                    RegistrationDate TEXT NOT NULL
                )";

            string createLoansTable = @"
                CREATE TABLE IF NOT EXISTS Loans (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    BookId INTEGER NOT NULL,
                    ReaderId INTEGER NOT NULL,
                    IssueDate TEXT NOT NULL,
                    DueDate TEXT NOT NULL,
                    ReturnDate TEXT,
                    FOREIGN KEY(BookId) REFERENCES Books(Id),
                    FOREIGN KEY(ReaderId) REFERENCES Readers(Id)
                )";

            using (var cmd = new SQLiteCommand(createBooksTable, connection))
                cmd.ExecuteNonQuery();

            using (var cmd = new SQLiteCommand(createReadersTable, connection))
                cmd.ExecuteNonQuery();

            using (var cmd = new SQLiteCommand(createLoansTable, connection))
                cmd.ExecuteNonQuery();
        }

        // КНИГИ

        public ObservableCollection<Book> GetAllBooks()
        {
            var books = new ObservableCollection<Book>();
            using var connection = new SQLiteConnection(_connectionString);
            connection.Open();

            string query = "SELECT * FROM Books ORDER BY Title";
            using var cmd = new SQLiteCommand(query, connection);
            using var reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                books.Add(new Book
                {
                    Id = Convert.ToInt32(reader["Id"]),
                    Title = reader["Title"].ToString(),
                    Author = reader["Author"].ToString(),
                    ISBN = reader["ISBN"]?.ToString(),
                    Year = reader["Year"] != DBNull.Value ? Convert.ToInt32(reader["Year"]) : 0,
                    Genre = reader["Genre"]?.ToString(),
                    TotalCopies = Convert.ToInt32(reader["TotalCopies"]),
                    AvailableCopies = Convert.ToInt32(reader["AvailableCopies"])
                });
            }
            return books;
        }

        public void AddBook(Book book)
        {
            using var connection = new SQLiteConnection(_connectionString);
            connection.Open();

            string query = @"
                INSERT INTO Books (Title, Author, ISBN, Year, Genre, TotalCopies, AvailableCopies)
                VALUES (@title, @author, @isbn, @year, @genre, @totalCopies, @availableCopies)";

            using var cmd = new SQLiteCommand(query, connection);
            cmd.Parameters.AddWithValue("@title", book.Title);
            cmd.Parameters.AddWithValue("@author", book.Author);
            cmd.Parameters.AddWithValue("@isbn", book.ISBN ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@year", book.Year == 0 ? DBNull.Value : book.Year);
            cmd.Parameters.AddWithValue("@genre", book.Genre ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@totalCopies", book.TotalCopies);
            cmd.Parameters.AddWithValue("@availableCopies", book.AvailableCopies);

            cmd.ExecuteNonQuery();
        }

        public void UpdateBook(Book book)
        {
            using var connection = new SQLiteConnection(_connectionString);
            connection.Open();

            string query = @"
                UPDATE Books 
                SET Title = @title, Author = @author, ISBN = @isbn, 
                    Year = @year, Genre = @genre, TotalCopies = @totalCopies, 
                    AvailableCopies = @availableCopies
                WHERE Id = @id";

            using var cmd = new SQLiteCommand(query, connection);
            cmd.Parameters.AddWithValue("@id", book.Id);
            cmd.Parameters.AddWithValue("@title", book.Title);
            cmd.Parameters.AddWithValue("@author", book.Author);
            cmd.Parameters.AddWithValue("@isbn", book.ISBN ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@year", book.Year == 0 ? DBNull.Value : book.Year);
            cmd.Parameters.AddWithValue("@genre", book.Genre ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@totalCopies", book.TotalCopies);
            cmd.Parameters.AddWithValue("@availableCopies", book.AvailableCopies);

            cmd.ExecuteNonQuery();
        }

        public void DeleteBook(int bookId)
        {
            using var connection = new SQLiteConnection(_connectionString);
            connection.Open();

            // Удаляет связанные выдачи
            using (var cmd = new SQLiteCommand("DELETE FROM Loans WHERE BookId = @id", connection))
            {
                cmd.Parameters.AddWithValue("@id", bookId);
                cmd.ExecuteNonQuery();
            }

            // Удаляет книгу
            using (var cmd = new SQLiteCommand("DELETE FROM Books WHERE Id = @id", connection))
            {
                cmd.Parameters.AddWithValue("@id", bookId);
                cmd.ExecuteNonQuery();
            }
        }

        public ObservableCollection<Book> SearchBooks(string searchText)
        {
            var books = new ObservableCollection<Book>();
            using var connection = new SQLiteConnection(_connectionString);
            connection.Open();

            string query = @"
                SELECT * FROM Books 
                WHERE Title LIKE @search OR Author LIKE @search OR Genre LIKE @search
                ORDER BY Title";

            using var cmd = new SQLiteCommand(query, connection);
            cmd.Parameters.AddWithValue("@search", $"%{searchText}%");
            using var reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                books.Add(new Book
                {
                    Id = Convert.ToInt32(reader["Id"]),
                    Title = reader["Title"].ToString(),
                    Author = reader["Author"].ToString(),
                    ISBN = reader["ISBN"]?.ToString(),
                    Year = reader["Year"] != DBNull.Value ? Convert.ToInt32(reader["Year"]) : 0,
                    Genre = reader["Genre"]?.ToString(),
                    TotalCopies = Convert.ToInt32(reader["TotalCopies"]),
                    AvailableCopies = Convert.ToInt32(reader["AvailableCopies"])
                });
            }
            return books;
        }

        // ЧИТАТЕЛИ

        public ObservableCollection<Reader> GetAllReaders()
        {
            var readers = new ObservableCollection<Reader>();
            using var connection = new SQLiteConnection(_connectionString);
            connection.Open();

            string query = "SELECT * FROM Readers ORDER BY FullName";
            using var cmd = new SQLiteCommand(query, connection);
            using var reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                readers.Add(new Reader
                {
                    Id = Convert.ToInt32(reader["Id"]),
                    FullName = reader["FullName"].ToString(),
                    LibraryCardNumber = reader["LibraryCardNumber"].ToString(),
                    Phone = reader["Phone"]?.ToString(),
                    RegistrationDate = DateTime.Parse(reader["RegistrationDate"].ToString())
                });
            }
            return readers;
        }

        public void AddReader(Reader reader)
        {
            using var connection = new SQLiteConnection(_connectionString);
            connection.Open();

            string query = @"
                INSERT INTO Readers (FullName, LibraryCardNumber, Phone, RegistrationDate)
                VALUES (@fullName, @cardNumber, @phone, @regDate)";

            using var cmd = new SQLiteCommand(query, connection);
            cmd.Parameters.AddWithValue("@fullName", reader.FullName);
            cmd.Parameters.AddWithValue("@cardNumber", reader.LibraryCardNumber);
            cmd.Parameters.AddWithValue("@phone", reader.Phone ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@regDate", DateTime.Now.ToString("yyyy-MM-dd"));

            cmd.ExecuteNonQuery();
        }

        public bool HasActiveLoans(int readerId)
        {
            using var connection = new SQLiteConnection(_connectionString);
            connection.Open();

            string query = "SELECT COUNT(*) FROM Loans WHERE ReaderId = @readerId AND ReturnDate IS NULL";
            using var cmd = new SQLiteCommand(query, connection);
            cmd.Parameters.AddWithValue("@readerId", readerId);
            int count = Convert.ToInt32(cmd.ExecuteScalar());

            return count > 0;
        }

        public void DeleteReader(int readerId)
        {
            using var connection = new SQLiteConnection(_connectionString);
            connection.Open();

            // Сначала удаляем всю историю читателя
            using var cmd1 = new SQLiteCommand("DELETE FROM Loans WHERE ReaderId = @id", connection);
            cmd1.Parameters.AddWithValue("@id", readerId);
            cmd1.ExecuteNonQuery();

            // Потом удаляем читателя
            using var cmd2 = new SQLiteCommand("DELETE FROM Readers WHERE Id = @id", connection);
            cmd2.Parameters.AddWithValue("@id", readerId);
            cmd2.ExecuteNonQuery();
        }

        // ВЫДАЧА КНИГ

        public bool IssueBook(int bookId, int readerId, int daysToReturn = 14)
        {
            using var connection = new SQLiteConnection(_connectionString);
            connection.Open();

            // Проверка доступности книги
            using var checkCmd = new SQLiteCommand("SELECT AvailableCopies FROM Books WHERE Id = @id", connection);
            checkCmd.Parameters.AddWithValue("@id", bookId);
            var available = Convert.ToInt32(checkCmd.ExecuteScalar());

            if (available <= 0) return false;

            // Уменьшение количества доступных книг
            using (var cmd = new SQLiteCommand("UPDATE Books SET AvailableCopies = AvailableCopies - 1 WHERE Id = @id", connection))
            {
                cmd.Parameters.AddWithValue("@id", bookId);
                cmd.ExecuteNonQuery();
            }

            // Создание записи о выдаче
            string insertLoan = @"
                INSERT INTO Loans (BookId, ReaderId, IssueDate, DueDate)
                VALUES (@bookId, @readerId, @issueDate, @dueDate)";

            using var loanCmd = new SQLiteCommand(insertLoan, connection);
            loanCmd.Parameters.AddWithValue("@bookId", bookId);
            loanCmd.Parameters.AddWithValue("@readerId", readerId);
            loanCmd.Parameters.AddWithValue("@issueDate", DateTime.Now.ToString("yyyy-MM-dd"));
            loanCmd.Parameters.AddWithValue("@dueDate", DateTime.Now.AddDays(daysToReturn).ToString("yyyy-MM-dd"));
            loanCmd.ExecuteNonQuery();

            return true;
        }

        public bool ReturnBook(int loanId)
        {
            using var connection = new SQLiteConnection(_connectionString);
            connection.Open();

            // Получение BookId
            using var getCmd = new SQLiteCommand("SELECT BookId FROM Loans WHERE Id = @id AND ReturnDate IS NULL", connection);
            getCmd.Parameters.AddWithValue("@id", loanId);
            var bookId = getCmd.ExecuteScalar();

            if (bookId == null) return false;

            // Обновляем выдачу
            using (var cmd = new SQLiteCommand("UPDATE Loans SET ReturnDate = @date WHERE Id = @id", connection))
            {
                cmd.Parameters.AddWithValue("@date", DateTime.Now.ToString("yyyy-MM-dd"));
                cmd.Parameters.AddWithValue("@id", loanId);
                cmd.ExecuteNonQuery();
            }

            // Увеличиваем количество доступных книг
            using (var cmd = new SQLiteCommand("UPDATE Books SET AvailableCopies = AvailableCopies + 1 WHERE Id = @id", connection))
            {
                cmd.Parameters.AddWithValue("@id", Convert.ToInt32(bookId));
                cmd.ExecuteNonQuery();
            }

            return true;
        }

        public ObservableCollection<LoanInfo> GetActiveLoans()
        {
            var loans = new ObservableCollection<LoanInfo>();
            using var connection = new SQLiteConnection(_connectionString);
            connection.Open();

            string query = @"
                SELECT l.Id, b.Title, r.FullName, l.IssueDate, l.DueDate
                FROM Loans l
                JOIN Books b ON l.BookId = b.Id
                JOIN Readers r ON l.ReaderId = r.Id
                WHERE l.ReturnDate IS NULL
                ORDER BY l.DueDate";

            using var cmd = new SQLiteCommand(query, connection);
            using var reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                var dueDate = DateTime.Parse(reader["DueDate"].ToString());
                loans.Add(new LoanInfo
                {
                    LoanId = Convert.ToInt32(reader["Id"]),
                    BookTitle = reader["Title"].ToString(),
                    ReaderName = reader["FullName"].ToString(),
                    IssueDate = DateTime.Parse(reader["IssueDate"].ToString()),
                    DueDate = dueDate,
                    IsOverdue = DateTime.Now > dueDate
                });
            }
            return loans;
        }

        // ОТЧЁТЫ

        // 1. Список всех книг
        public ObservableCollection<BookReportItem> GetBookReport()
        {
            var report = new ObservableCollection<BookReportItem>();
            using var connection = new SQLiteConnection(_connectionString);
            connection.Open();

            string query = @"
        SELECT b.Id, b.Title, b.Author, b.Year, b.Genre, b.ISBN,
               b.TotalCopies, b.AvailableCopies,
               (b.TotalCopies - b.AvailableCopies) as LoanedCopies
        FROM Books b
        ORDER BY b.Title";

            using var cmd = new SQLiteCommand(query, connection);
            using var reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                report.Add(new BookReportItem
                {
                    Id = Convert.ToInt32(reader["Id"]),
                    Title = reader["Title"].ToString(),
                    Author = reader["Author"].ToString(),
                    Year = Convert.ToInt32(reader["Year"]),
                    Genre = reader["Genre"].ToString(),
                    ISBN = reader["ISBN"]?.ToString(),
                    TotalCopies = Convert.ToInt32(reader["TotalCopies"]),
                    AvailableCopies = Convert.ToInt32(reader["AvailableCopies"]),
                    LoanedCopies = Convert.ToInt32(reader["LoanedCopies"])
                });
            }
            return report;
        }

        // 2. Список всех читателей
        public ObservableCollection<ReaderReportItem> GetReaderReport()
        {
            var report = new ObservableCollection<ReaderReportItem>();
            using var connection = new SQLiteConnection(_connectionString);
            connection.Open();

            string query = @"
        SELECT r.Id, r.FullName, r.LibraryCardNumber, r.Phone, r.RegistrationDate,
               COUNT(l.Id) as TotalLoans,
               SUM(CASE WHEN l.ReturnDate IS NULL THEN 1 ELSE 0 END) as ActiveLoans
        FROM Readers r
        LEFT JOIN Loans l ON r.Id = l.ReaderId
        GROUP BY r.Id
        ORDER BY r.FullName";

            using var cmd = new SQLiteCommand(query, connection);
            using var reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                report.Add(new ReaderReportItem
                {
                    Id = Convert.ToInt32(reader["Id"]),
                    FullName = reader["FullName"].ToString(),
                    LibraryCardNumber = reader["LibraryCardNumber"].ToString(),
                    Phone = reader["Phone"]?.ToString(),
                    RegistrationDate = DateTime.Parse(reader["RegistrationDate"].ToString()),
                    TotalLoans = Convert.ToInt32(reader["TotalLoans"]),
                    ActiveLoans = Convert.ToInt32(reader["ActiveLoans"])
                });
            }
            return report;
        }

        // 3. Топ популярных книг (по количеству выдач)
        public ObservableCollection<PopularBookItem> GetPopularBooksReport(int topCount = 10)
        {
            var report = new ObservableCollection<PopularBookItem>();
            using var connection = new SQLiteConnection(_connectionString);
            connection.Open();

            string query = @"
        SELECT b.Id, b.Title, b.Author, COUNT(l.Id) as LoanCount
        FROM Books b
        JOIN Loans l ON b.Id = l.BookId
        GROUP BY b.Id
        ORDER BY LoanCount DESC
        LIMIT @top";

            using var cmd = new SQLiteCommand(query, connection);
            cmd.Parameters.AddWithValue("@top", topCount);
            using var reader = cmd.ExecuteReader();

            int rank = 1;
            while (reader.Read())
            {
                report.Add(new PopularBookItem
                {
                    Rank = rank++,
                    Title = reader["Title"].ToString(),
                    Author = reader["Author"].ToString(),
                    LoanCount = Convert.ToInt32(reader["LoanCount"])
                });
            }
            return report;
        }

        // 4. Активность читателей (сколько книг больше всего взяли)
        public ObservableCollection<ReaderActivityItem> GetReaderActivityReport()
        {
            var report = new ObservableCollection<ReaderActivityItem>();
            using var connection = new SQLiteConnection(_connectionString);
            connection.Open();

            string query = @"
        SELECT r.Id, r.FullName, r.LibraryCardNumber,
               COUNT(l.Id) as TotalLoans,
               SUM(CASE WHEN l.ReturnDate IS NULL THEN 1 ELSE 0 END) as ActiveLoans,
               MAX(l.IssueDate) as LastLoanDate
        FROM Readers r
        LEFT JOIN Loans l ON r.Id = l.ReaderId
        GROUP BY r.Id
        HAVING TotalLoans > 0
        ORDER BY TotalLoans DESC";

            using var cmd = new SQLiteCommand(query, connection);
            using var reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                report.Add(new ReaderActivityItem
                {
                    Id = Convert.ToInt32(reader["Id"]),
                    FullName = reader["FullName"].ToString(),
                    LibraryCardNumber = reader["LibraryCardNumber"].ToString(),
                    TotalLoans = Convert.ToInt32(reader["TotalLoans"]),
                    ActiveLoans = Convert.ToInt32(reader["ActiveLoans"]),
                    LastLoanDate = reader["LastLoanDate"] != DBNull.Value ? DateTime.Parse(reader["LastLoanDate"].ToString()) : (DateTime?)null
                });
            }
            return report;
        }

        // Просроченные выдачи
        public ObservableCollection<LoanInfo> GetOverdueLoans()
        {
            var overdueLoans = new ObservableCollection<LoanInfo>();
            using var connection = new SQLiteConnection(_connectionString);
            connection.Open();

            string query = @"
        SELECT l.Id, b.Title, r.FullName, l.IssueDate, l.DueDate
        FROM Loans l
        JOIN Books b ON l.BookId = b.Id
        JOIN Readers r ON l.ReaderId = r.Id
        WHERE l.ReturnDate IS NULL AND date('now') > l.DueDate
        ORDER BY l.DueDate";

            using var cmd = new SQLiteCommand(query, connection);
            using var reader = cmd.ExecuteReader();

            while (reader.Read())
            {
                var dueDate = DateTime.Parse(reader["DueDate"].ToString());
                overdueLoans.Add(new LoanInfo
                {
                    LoanId = Convert.ToInt32(reader["Id"]),
                    BookTitle = reader["Title"].ToString(),
                    ReaderName = reader["FullName"].ToString(),
                    IssueDate = DateTime.Parse(reader["IssueDate"].ToString()),
                    DueDate = dueDate,
                    IsOverdue = true,
                    DaysOverdue = (DateTime.Now - dueDate).Days
                });
            }
            return overdueLoans;
        }

        public void UpdateReader(Reader reader)
        {
            using var connection = new SQLiteConnection(_connectionString);
            connection.Open();

            string query = @"
        UPDATE Readers 
        SET FullName = @fullName, Phone = @phone
        WHERE Id = @id";

            using var cmd = new SQLiteCommand(query, connection);
            cmd.Parameters.AddWithValue("@id", reader.Id);
            cmd.Parameters.AddWithValue("@fullName", reader.FullName);
            cmd.Parameters.AddWithValue("@phone", reader.Phone ?? (object)DBNull.Value);

            cmd.ExecuteNonQuery();
        }

        // ТЕСТОВЫЕ ДАННЫЕ

        public void AddMassTestData()
        {
            using var connection = new SQLiteConnection(_connectionString);
            connection.Open();

            // Проверяем, пустая ли база
            var checkBooks = "SELECT COUNT(*) FROM Books";
            using var checkCmd = new SQLiteCommand(checkBooks, connection);
            int bookCount = Convert.ToInt32(checkCmd.ExecuteScalar());

            if (bookCount > 0)
            {
                // Если данные уже есть, спрашиваем
                return;
            }

            // ДОБАВЛЯЕМ 50 КНИГ
            var books = new List<(string Title, string Author, int Year, string Genre, int Copies, string ISBN)>();

            books.Add(("Война и мир", "Лев Толстой", 1869, "Роман-эпопея", 5, "978-5-17-100001-1"));
            books.Add(("Анна Каренина", "Лев Толстой", 1877, "Роман", 4, "978-5-17-100002-2"));
            books.Add(("Преступление и наказание", "Фёдор Достоевский", 1866, "Роман", 6, "978-5-17-100003-3"));
            books.Add(("Идиот", "Фёдор Достоевский", 1869, "Роман", 3, "978-5-17-100004-4"));
            books.Add(("Братья Карамазовы", "Фёдор Достоевский", 1880, "Роман", 4, "978-5-17-100005-5"));
            books.Add(("Мастер и Маргарита", "Михаил Булгаков", 1967, "Роман", 7, "978-5-17-100006-6"));
            books.Add(("Собачье сердце", "Михаил Булгаков", 1925, "Повесть", 3, "978-5-17-100007-7"));
            books.Add(("Роковые яйца", "Михаил Булгаков", 1925, "Повесть", 2, "978-5-17-100008-8"));
            books.Add(("Евгений Онегин", "Александр Пушкин", 1833, "Роман в стихах", 5, "978-5-17-100009-9"));
            books.Add(("Капитанская дочка", "Александр Пушкин", 1836, "Повесть", 4, "978-5-17-100010-5"));
            books.Add(("Мёртвые души", "Николай Гоголь", 1842, "Поэма", 4, "978-5-17-100011-2"));
            books.Add(("Ревизор", "Николай Гоголь", 1836, "Комедия", 5, "978-5-17-100012-0"));
            books.Add(("Отцы и дети", "Иван Тургенев", 1862, "Роман", 3, "978-5-17-100013-8"));
            books.Add(("Обломов", "Иван Гончаров", 1859, "Роман", 3, "978-5-17-100014-6"));
            books.Add(("Человек в футляре", "Антон Чехов", 1898, "Рассказ", 4, "978-5-17-100015-4"));
            books.Add(("Вишнёвый сад", "Антон Чехов", 1904, "Пьеса", 3, "978-5-17-100016-2"));
            books.Add(("Тихий Дон", "Михаил Шолохов", 1940, "Роман-эпопея", 4, "978-5-17-100017-0"));
            books.Add(("Поднятая целина", "Михаил Шолохов", 1960, "Роман", 2, "978-5-17-100018-8"));
            books.Add(("Как закалялась сталь", "Николай Островский", 1932, "Роман", 3, "978-5-17-100019-6"));
            books.Add(("Двенадцать стульев", "Илья Ильф, Евгений Петров", 1928, "Роман", 5, "978-5-17-100020-2"));
            books.Add(("1984", "Джордж Оруэлл", 1949, "Антиутопия", 8, "978-5-17-100021-0"));
            books.Add(("Скотный двор", "Джордж Оруэлл", 1945, "Притча", 4, "978-5-17-100022-8"));
            books.Add(("Гарри Поттер и философский камень", "Джоан Роулинг", 1997, "Фэнтези", 10, "978-5-17-100023-6"));
            books.Add(("Гарри Поттер и Тайная комната", "Джоан Роулинг", 1998, "Фэнтези", 8, "978-5-17-100024-4"));
            books.Add(("Гарри Поттер и узник Азкабана", "Джоан Роулинг", 1999, "Фэнтези", 7, "978-5-17-100025-2"));
            books.Add(("Властелин колец: Братство кольца", "Джон Толкин", 1954, "Фэнтези", 6, "978-5-17-100026-0"));
            books.Add(("Властелин колец: Две крепости", "Джон Толкин", 1954, "Фэнтези", 5, "978-5-17-100027-8"));
            books.Add(("Властелин колец: Возвращение короля", "Джон Толкин", 1955, "Фэнтези", 5, "978-5-17-100028-6"));
            books.Add(("Хоббит", "Джон Толкин", 1937, "Фэнтези", 6, "978-5-17-100029-4"));
            books.Add(("Гордость и предубеждение", "Джейн Остин", 1813, "Роман", 4, "978-5-17-100030-0"));
            books.Add(("Джейн Эйр", "Шарлотта Бронте", 1847, "Роман", 3, "978-5-17-100031-8"));
            books.Add(("Унесённые ветром", "Маргарет Митчелл", 1936, "Роман", 5, "978-5-17-100032-6"));
            books.Add(("Три товарища", "Эрих Мария Ремарк", 1936, "Роман", 4, "978-5-17-100033-4"));
            books.Add(("На Западном фронте без перемен", "Эрих Мария Ремарк", 1929, "Роман", 3, "978-5-17-100034-2"));
            books.Add(("Старик и море", "Эрнест Хемингуэй", 1952, "Повесть", 4, "978-5-17-100035-0"));
            books.Add(("По ком звонит колокол", "Эрнест Хемингуэй", 1940, "Роман", 2, "978-5-17-100036-8"));
            books.Add(("Великий Гэтсби", "Фрэнсис Скотт Фицджеральд", 1925, "Роман", 5, "978-5-17-100037-6"));
            books.Add(("Над пропастью во ржи", "Джером Сэлинджер", 1951, "Роман", 4, "978-5-17-100038-4"));
            books.Add(("Убить пересмешника", "Харпер Ли", 1960, "Роман", 3, "978-5-17-100039-2"));
            books.Add(("Цветы для Элджернона", "Дэниел Киз", 1966, "Роман", 4, "978-5-17-100040-8"));
            books.Add(("Десять негритят", "Агата Кристи", 1939, "Детектив", 5, "978-5-17-100041-6"));
            books.Add(("Убийство в Восточном экспрессе", "Агата Кристи", 1934, "Детектив", 4, "978-5-17-100042-4"));
            books.Add(("Шерлок Холмс", "Артур Конан Дойл", 1892, "Детектив", 6, "978-5-17-100043-2"));
            books.Add(("Дюна", "Фрэнк Герберт", 1965, "Фантастика", 5, "978-5-17-100044-0"));
            books.Add(("Автостопом по галактике", "Дуглас Адамс", 1979, "Фантастика", 4, "978-5-17-100045-8"));
            books.Add(("451 градус по Фаренгейту", "Рэй Брэдбери", 1953, "Антиутопия", 4, "978-5-17-100046-6"));
            books.Add(("Марсианские хроники", "Рэй Брэдбери", 1950, "Фантастика", 3, "978-5-17-100047-4"));
            books.Add(("Солярис", "Станислав Лем", 1961, "Фантастика", 3, "978-5-17-100048-2"));
            books.Add(("Пикник на обочине", "Аркадий и Борис Стругацкие", 1972, "Фантастика", 4, "978-5-17-100049-0"));
            books.Add(("Трудно быть богом", "Аркадий и Борис Стругацкие", 1964, "Фантастика", 3, "978-5-17-100050-6"));

            // Вставляем книги
            foreach (var book in books)
            {
                string insertBook = @"
                INSERT INTO Books (Title, Author, ISBN, Year, Genre, TotalCopies, AvailableCopies)
                VALUES (@title, @author, @isbn, @year, @genre, @total, @total)";

                using var cmd = new SQLiteCommand(insertBook, connection);
                cmd.Parameters.AddWithValue("@title", book.Title);
                cmd.Parameters.AddWithValue("@author", book.Author);
                cmd.Parameters.AddWithValue("@isbn", book.ISBN);
                cmd.Parameters.AddWithValue("@year", book.Year);
                cmd.Parameters.AddWithValue("@genre", book.Genre);
                cmd.Parameters.AddWithValue("@total", book.Copies);
                cmd.ExecuteNonQuery();
            }

            // ДОБАВЛЯЕМ 20 ЧИТАТЕЛЕЙ
            var readers = new List<(string Name, string Phone)>
            {
                ("Иванов Иван Иванович", "+79123456701"),
                ("Петрова Мария Сергеевна", "+79123456702"),
                ("Сидоров Алексей Владимирович", "+79123456703"),
                ("Кузнецова Екатерина Андреевна", "+79123456704"),
                ("Смирнов Дмитрий Николаевич", "+79123456705"),
                ("Васильева Ольга Петровна", "+79123456706"),
                ("Попов Павел Викторович", "+79123456707"),
                ("Новикова Анна Игоревна", "+79123456708"),
                ("Морозов Сергей Александрович", "+79123456709"),
                ("Волкова Татьяна Владимировна", "+79123456710"),
                ("Зайцев Константин Денисович", "+79123456711"),
                ("Соколова Наталья Евгеньевна", "+79123456712"),
                ("Лебедев Артём Михайлович", "+79123456713"),
                ("Козлова Елена Викторовна", "+79123456714"),
                ("Новиков Илья Алексеевич", "+79123456715"),
                ("Медведева Светлана Борисовна", "+79123456716"),
                ("Титов Алексей Сергеевич", "+79123456717"),
                ("Белова Юлия Андреевна", "+79123456718"),
                ("Григорьев Владимир Олегович", "+79123456719"),
                ("Андреева Екатерина Дмитриевна", "+79123456720")
            };

            int cardNumber = 1;
            foreach (var reader in readers)
            {
                string insertReader = @"
                INSERT INTO Readers (FullName, LibraryCardNumber, Phone, RegistrationDate)
                VALUES (@name, @card, @phone, @date)";

                using var cmd = new SQLiteCommand(insertReader, connection);
                cmd.Parameters.AddWithValue("@name", reader.Name);
                cmd.Parameters.AddWithValue("@card", $"ЧБ-{cardNumber:D4}");
                cmd.Parameters.AddWithValue("@phone", reader.Phone);
                cmd.Parameters.AddWithValue("@date", DateTime.Now.AddDays(-new Random().Next(1, 365)).ToString("yyyy-MM-dd"));
                cmd.ExecuteNonQuery();
                cardNumber++;
            }

            // ДОБАВЛЯЕМ ВЫДАЧИ
            // Получаем списки ID книг и читателей
            var bookIds = new List<int>();
            var getBooks = "SELECT Id FROM Books";
            using var booksCmd = new SQLiteCommand(getBooks, connection);
            using var readerBooks = booksCmd.ExecuteReader();
            while (readerBooks.Read())
                bookIds.Add(readerBooks.GetInt32(0));

            var readerIds = new List<int>();
            var getReaders = "SELECT Id FROM Readers";
            using var readersCmd = new SQLiteCommand(getReaders, connection);
            using var readerReaders = readersCmd.ExecuteReader();
            while (readerReaders.Read())
                readerIds.Add(readerReaders.GetInt32(0));

            var random = new Random();

            // 10 обычных выдач (не просроченных)
            for (int i = 0; i < 10; i++)
            {
                int bookId = bookIds[random.Next(bookIds.Count)];
                int readerId = readerIds[random.Next(readerIds.Count)];
                int days = random.Next(7, 31);

                string insertLoan = @"
                INSERT INTO Loans (BookId, ReaderId, IssueDate, DueDate)
                VALUES (@bookId, @readerId, @issueDate, @dueDate)";

                using var cmd = new SQLiteCommand(insertLoan, connection);
                cmd.Parameters.AddWithValue("@bookId", bookId);
                cmd.Parameters.AddWithValue("@readerId", readerId);
                cmd.Parameters.AddWithValue("@issueDate", DateTime.Now.AddDays(-days).ToString("yyyy-MM-dd"));
                cmd.Parameters.AddWithValue("@dueDate", DateTime.Now.AddDays(days - days).ToString("yyyy-MM-dd"));
                cmd.ExecuteNonQuery();

                // Уменьшаем доступное количество книг
                string updateBook = "UPDATE Books SET AvailableCopies = AvailableCopies - 1 WHERE Id = @id";
                using var updateCmd = new SQLiteCommand(updateBook, connection);
                updateCmd.Parameters.AddWithValue("@id", bookId);
                updateCmd.ExecuteNonQuery();
            }

            // 5 просроченных выдач
            for (int i = 0; i < 5; i++)
            {
                int bookId = bookIds[random.Next(bookIds.Count)];
                int readerId = readerIds[random.Next(readerIds.Count)];
                int overdueDays = random.Next(15, 60); // Просрочка от 15 до 60 дней

                string insertLoan = @"
                INSERT INTO Loans (BookId, ReaderId, IssueDate, DueDate)
                VALUES (@bookId, @readerId, @issueDate, @dueDate)";

                using var cmd = new SQLiteCommand(insertLoan, connection);
                cmd.Parameters.AddWithValue("@bookId", bookId);
                cmd.Parameters.AddWithValue("@readerId", readerId);
                cmd.Parameters.AddWithValue("@issueDate", DateTime.Now.AddDays(-overdueDays - 14).ToString("yyyy-MM-dd"));
                cmd.Parameters.AddWithValue("@dueDate", DateTime.Now.AddDays(-overdueDays).ToString("yyyy-MM-dd"));
                cmd.ExecuteNonQuery();

                // Уменьшаем доступное количество книг
                string updateBook = "UPDATE Books SET AvailableCopies = AvailableCopies - 1 WHERE Id = @id";
                using var updateCmd = new SQLiteCommand(updateBook, connection);
                updateCmd.Parameters.AddWithValue("@id", bookId);
                updateCmd.ExecuteNonQuery();
            }
        }
    }

    // Класс для отображения информации о выдаче
    public class LoanInfo
    {
        public int LoanId { get; set; }
        public string BookTitle { get; set; }
        public string ReaderName { get; set; }
        public DateTime IssueDate { get; set; }
        public DateTime DueDate { get; set; }
        public bool IsOverdue { get; set; }
        public int DaysOverdue { get; set; }
    }

    // КЛАССЫ ДЛЯ ОТЧЁТОВ
    public class BookReportItem
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string Author { get; set; }
        public int Year { get; set; }
        public string Genre { get; set; }
        public string ISBN { get; set; }
        public int TotalCopies { get; set; }
        public int AvailableCopies { get; set; }
        public int LoanedCopies { get; set; }
    }

    public class ReaderReportItem
    {
        public int Id { get; set; }
        public string FullName { get; set; }
        public string LibraryCardNumber { get; set; }
        public string Phone { get; set; }
        public DateTime RegistrationDate { get; set; }
        public int TotalLoans { get; set; }
        public int ActiveLoans { get; set; }
    }

    public class PopularBookItem
    {
        public int Rank { get; set; }
        public string Title { get; set; }
        public string Author { get; set; }
        public int LoanCount { get; set; }
    }

    public class ReaderActivityItem
    {
        public int Id { get; set; }
        public string FullName { get; set; }
        public string LibraryCardNumber { get; set; }
        public int TotalLoans { get; set; }
        public int ActiveLoans { get; set; }
        public DateTime? LastLoanDate { get; set; }
    }
}