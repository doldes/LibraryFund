using System;
using System.Windows;
using LibraryFund.Models;

namespace LibraryFund
{
    public partial class EditBookWindow : Window
    {
        public Book EditedBook { get; private set; }
        private Book _originalBook;

        public EditBookWindow(Book book)
        {
            InitializeComponent();
            _originalBook = book;
            EditedBook = new Book
            {
                Id = book.Id,
                Title = book.Title,
                Author = book.Author,
                ISBN = book.ISBN,
                Year = book.Year,
                Genre = book.Genre,
                TotalCopies = book.TotalCopies,
                AvailableCopies = book.AvailableCopies
            };
            LoadData();
        }

        private void LoadData()
        {
            TitleBox.Text = EditedBook.Title;
            AuthorBox.Text = EditedBook.Author;
            YearBox.Text = EditedBook.Year > 0 ? EditedBook.Year.ToString() : "";
            GenreBox.Text = EditedBook.Genre;
            ISBNBox.Text = EditedBook.ISBN;
            TotalCopiesBox.Text = EditedBook.TotalCopies.ToString();
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            // Проверка названия
            if (string.IsNullOrWhiteSpace(TitleBox.Text))
            {
                MessageBox.Show("Введите название книги", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                TitleBox.Focus();
                return;
            }

            // Проверка автора
            if (string.IsNullOrWhiteSpace(AuthorBox.Text))
            {
                MessageBox.Show("Введите автора книги", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                AuthorBox.Focus();
                return;
            }

            // Проверка года
            int year = 0;
            if (!string.IsNullOrWhiteSpace(YearBox.Text))
            {
                if (!int.TryParse(YearBox.Text, out year) || year < 0 || year > DateTime.Now.Year)
                {
                    MessageBox.Show($"Введите корректный год (от 0 до {DateTime.Now.Year})", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    YearBox.Focus();
                    return;
                }
            }

            // Проверка количества экземпляров
            if (!int.TryParse(TotalCopiesBox.Text, out int totalCopies) || totalCopies <= 0)
            {
                MessageBox.Show("Введите корректное количество экземпляров (больше 0)", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                TotalCopiesBox.Focus();
                return;
            }

            // Проверка: нельзя уменьшить количество больше, чем выдано
            int difference = totalCopies - _originalBook.TotalCopies;
            int newAvailable = _originalBook.AvailableCopies + difference;

            if (newAvailable < 0)
            {
                int loanedOut = _originalBook.TotalCopies - _originalBook.AvailableCopies;
                MessageBox.Show($"Нельзя уменьшить количество экземпляров до {totalCopies}, " +
                               $"так как сейчас выдано {loanedOut} книг.\n" +
                               $"Сначала примите возврат книг.",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                TotalCopiesBox.Focus();
                return;
            }

            // Заполняем книгу
            EditedBook.Title = TitleBox.Text.Trim();
            EditedBook.Author = AuthorBox.Text.Trim();
            EditedBook.Year = year;
            EditedBook.Genre = GenreBox.Text.Trim();
            EditedBook.ISBN = ISBNBox.Text.Trim();
            EditedBook.TotalCopies = totalCopies;
            EditedBook.AvailableCopies = newAvailable;

            DialogResult = true;
            Close();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}