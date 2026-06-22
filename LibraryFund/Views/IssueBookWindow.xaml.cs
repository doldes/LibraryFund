using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using LibraryFund.Models;
using LibraryFund.Services;

namespace LibraryFund
{
    public partial class IssueBookWindow : Window
    {
        private DatabaseHelper _db;
        private List<Book> _availableBooks;
        private List<Reader> _readers;

        public IssueBookWindow(DatabaseHelper db)
        {
            InitializeComponent();
            _db = db;
            LoadData();
        }

        private void LoadData()
        {
            // Загружаем только доступные книги (есть хотя бы 1 экземпляр)
            _availableBooks = _db.GetAllBooks().Where(b => b.AvailableCopies > 0).ToList();
            BookCombo.ItemsSource = _availableBooks;

            if (_availableBooks.Count == 0)
            {
                InfoText.Text = "⚠️ Нет доступных для выдачи книг!";
            }

            // Загружаем читателей
            _readers = _db.GetAllReaders().ToList();
            ReaderCombo.ItemsSource = _readers;

            if (_readers.Count == 0)
            {
                InfoText.Text = "⚠️ Нет зарегистрированных читателей!";
            }
        }

        private void Issue_Click(object sender, RoutedEventArgs e)
        {
            // Проверка выбрана ли книга
            if (BookCombo.SelectedItem == null)
            {
                MessageBox.Show("Выберите книгу для выдачи", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                BookCombo.Focus();
                return;
            }

            // Проверка выбран ли читатель
            if (ReaderCombo.SelectedItem == null)
            {
                MessageBox.Show("Выберите читателя", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                ReaderCombo.Focus();
                return;
            }

            // Проверка срока выдачи
            if (!int.TryParse(DaysBox.Text, out int days))
            {
                MessageBox.Show("Введите корректный срок выдачи (число дней)", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                DaysBox.Focus();
                DaysBox.SelectAll();
                return;
            }

            if (days < 1)
            {
                MessageBox.Show("Срок выдачи должен быть не менее 1 дня", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                DaysBox.Focus();
                DaysBox.SelectAll();
                return;
            }

            if (days > 60)
            {
                MessageBox.Show("Срок выдачи не может превышать 60 дней", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                DaysBox.Focus();
                DaysBox.SelectAll();
                return;
            }

            Book selectedBook = (Book)BookCombo.SelectedItem;
            Reader selectedReader = (Reader)ReaderCombo.SelectedItem;

            // Проверка: не выдана ли уже эта книга этому читателю
            var activeLoans = _db.GetActiveLoans();
            bool alreadyLoaned = activeLoans.Any(l => l.BookTitle == selectedBook.Title && l.ReaderName == selectedReader.FullName);

            if (alreadyLoaned)
            {
                MessageBox.Show($"Книга \"{selectedBook.Title}\" уже выдана читателю {selectedReader.FullName}\n" +
                               $"Сначала примите возврат.",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Проверка доступности книги
            if (selectedBook.AvailableCopies <= 0)
            {
                MessageBox.Show($"Книга \"{selectedBook.Title}\" временно недоступна.\nВсе экземпляры выданы.",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Выдаём книгу
            bool success = _db.IssueBook(selectedBook.Id, selectedReader.Id, days);

            if (success)
            {
                MessageBox.Show($"Книга \"{selectedBook.Title}\" выдана {selectedReader.FullName}\n" +
                               $"Срок возврата: {DateTime.Now.AddDays(days):dd.MM.yyyy}",
                    "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                DialogResult = true;
                Close();
            }
            else
            {
                MessageBox.Show("Ошибка: книга недоступна для выдачи", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}