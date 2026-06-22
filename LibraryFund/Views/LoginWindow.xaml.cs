using System;
using System.Data.SQLite;
using System.Windows;

namespace LibraryFund.Views
{
    public partial class LoginWindow : Window
    {
        private string _connectionString = "Data Source=Library.db";

        public LoginWindow()
        {
            InitializeComponent();
            // При загрузке проверяем, есть ли таблица пользователей, если нет — создаём
            CreateUsersTableIfNotExists();
            // Добавляем тестового администратора, если нет пользователей
            AddDefaultAdminIfNeeded();
        }

        private void CreateUsersTableIfNotExists()
        {
            using var connection = new SQLiteConnection(_connectionString);
            connection.Open();

            string createTable = @"
                CREATE TABLE IF NOT EXISTS Users (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Login TEXT UNIQUE NOT NULL,
                    Password TEXT NOT NULL,
                    FullName TEXT,
                    Role TEXT DEFAULT 'user'
                )";

            using var cmd = new SQLiteCommand(createTable, connection);
            cmd.ExecuteNonQuery();
        }

        private void AddDefaultAdminIfNeeded()
        {
            using var connection = new SQLiteConnection(_connectionString);
            connection.Open();

            // Проверяем, есть ли хоть один пользователь
            string checkUsers = "SELECT COUNT(*) FROM Users";
            using var checkCmd = new SQLiteCommand(checkUsers, connection);
            int userCount = Convert.ToInt32(checkCmd.ExecuteScalar());

            if (userCount == 0)
            {
                // Добавляем тестового администратора
                string insertAdmin = @"
                    INSERT INTO Users (Login, Password, FullName, Role)
                    VALUES ('admin', 'admin123', 'Администратор', 'admin')";

                using var insertCmd = new SQLiteCommand(insertAdmin, connection);
                insertCmd.ExecuteNonQuery();

                // Добавляем тестового библиотекаря
                string insertLibrarian = @"
                    INSERT INTO Users (Login, Password, FullName, Role)
                    VALUES ('librarian', 'lib123', 'Библиотекарь', 'librarian')";

                using var insertCmd2 = new SQLiteCommand(insertLibrarian, connection);
                insertCmd2.ExecuteNonQuery();
            }
        }

        private void Login_Click(object sender, RoutedEventArgs e)
        {
            string login = LoginBox.Text.Trim();
            string password = PasswordBox.Password;

            if (string.IsNullOrEmpty(login) || string.IsNullOrEmpty(password))
            {
                ErrorText.Text = "Введите логин и пароль";
                return;
            }

            using var connection = new SQLiteConnection("Data Source=Library.db");
            connection.Open();

            string query = "SELECT Id, FullName, Role FROM Users WHERE Login = @login AND Password = @password";
            using var cmd = new SQLiteCommand(query, connection);
            cmd.Parameters.AddWithValue("@login", login);
            cmd.Parameters.AddWithValue("@password", password);

            using var reader = cmd.ExecuteReader();

            if (reader.Read())
            {
                App.CurrentUser = new UserInfo
                {
                    Id = Convert.ToInt32(reader["Id"]),
                    Login = login,
                    FullName = reader["FullName"].ToString(),
                    Role = reader["Role"].ToString()
                };

                DialogResult = true;
                Close();
            }
            else
            {
                ErrorText.Text = "Неверный логин или пароль";
                PasswordBox.Password = "";
            }
        }

        private void Exit_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }

    // Класс для хранения информации о текущем пользователе
    public class UserInfo
    {
        public int Id { get; set; }
        public string Login { get; set; }
        public string FullName { get; set; }
        public string Role { get; set; }
    }
}