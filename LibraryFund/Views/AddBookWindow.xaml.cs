using System;
using System.Windows;
using LibraryFund.Models;

namespace LibraryFund
{
    public partial class AddBookWindow : Window
    {
        public Book NewBook { get; private set; }

        public AddBookWindow()
        {
            InitializeComponent();
            NewBook = new Book();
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

            // Проверка на слишком большое число
            if (totalCopies > 999)
            {
                MessageBox.Show("Количество экземпляров не может превышать 999", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                TotalCopiesBox.Focus();
                return;
            }

            // Заполняем книгу
            NewBook.Title = TitleBox.Text.Trim();
            NewBook.Author = AuthorBox.Text.Trim();
            NewBook.Year = year;
            NewBook.Genre = GenreBox.Text.Trim();
            NewBook.ISBN = ISBNBox.Text.Trim();
            NewBook.TotalCopies = totalCopies;
            NewBook.AvailableCopies = totalCopies;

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