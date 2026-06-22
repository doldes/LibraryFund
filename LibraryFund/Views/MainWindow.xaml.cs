using LibraryFund.Models;
using LibraryFund.Services;
using LibraryFund.Views;
using Microsoft.Win32;
using OfficeOpenXml;
using System;
using System.Collections.ObjectModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;

namespace LibraryFund
{
    public partial class MainWindow : Window
    {
        private DatabaseHelper _db;
        private ObservableCollection<Book> _books;
        private ObservableCollection<Reader> _readers;
        private ObservableCollection<LoanInfo> _loans;

        public MainWindow()
        {
            // Авторизация
            var loginWindow = new LoginWindow();
            if (loginWindow.ShowDialog() != true)
            {
                Application.Current.Shutdown();
                return;
            }

            InitializeComponent();

            if (App.CurrentUser != null)
            {
                UserInfoText.Text = $"👤 {App.CurrentUser.FullName} ({App.CurrentUser.Role})";
            }

            _db = new DatabaseHelper();
            LoadAllData();
        }

        private void LoadAllData()
        {
            LoadBooks();
            LoadReaders();
            LoadLoans();
        }

        private void LoadBooks()
        {
            _books = _db.GetAllBooks();
            BooksGrid.ItemsSource = _books;
            UpdateStatus();
        }

        private void LoadReaders()
        {
            _readers = _db.GetAllReaders();
            ReadersGrid.ItemsSource = _readers;
            UpdateStatus();
        }

        private void LoadLoans()
        {
            _loans = _db.GetActiveLoans();
            LoansGrid.ItemsSource = _loans;
            UpdateStatus();
        }

        private void UpdateStatus()
        {
            if (_books == null || _books.Count == 0)
            {
                StatusText.Text = "📚 Нет данных";
                return;
            }

            int totalCopies = _books.Sum(b => b.TotalCopies);           // Всего экземпляров всех книг
            int availableCopies = _books.Sum(b => b.AvailableCopies);   // Доступно экземпляров
            int loanedCopies = totalCopies - availableCopies;           // На руках

            int totalReaders = _readers?.Count ?? 0;
            int overdueLoans = _loans?.Count(l => l.IsOverdue) ?? 0;

            StatusText.Text = $"📚 Всего экземпляров: {totalCopies} | 📖 На руках: {loanedCopies} | ✅ Доступно: {availableCopies} | 👥 Читателей: {totalReaders} | ⚠️ Просрочено: {overdueLoans}";
        }

        // КНИГИ
        private void AddBook_Click(object sender, RoutedEventArgs e)
        {
            var addWindow = new AddBookWindow();
            if (addWindow.ShowDialog() == true)
            {
                _db.AddBook(addWindow.NewBook);
                LoadBooks();
            }
        }

        private void EditBook_Click(object sender, RoutedEventArgs e)
        {
            if (BooksGrid.SelectedItem is Book selectedBook)
            {
                var editWindow = new EditBookWindow(selectedBook);
                if (editWindow.ShowDialog() == true)
                {
                    _db.UpdateBook(editWindow.EditedBook);
                    LoadBooks();
                }
            }
            else
            {
                MessageBox.Show("Выберите книгу для редактирования", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void DeleteBook_Click(object sender, RoutedEventArgs e)
        {
            if (BooksGrid.SelectedItem is Book selectedBook)
            {
                if (MessageBox.Show($"Удалить книгу \"{selectedBook.Title}\"?", "Подтверждение",
                    MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                {
                    _db.DeleteBook(selectedBook.Id);
                    LoadBooks();
                }
            }
            else
            {
                MessageBox.Show("Выберите книгу для удаления", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void IssueBook_Click(object sender, RoutedEventArgs e)
        {
            var issueWindow = new IssueBookWindow(_db);
            if (issueWindow.ShowDialog() == true)
            {
                LoadBooks();
                LoadLoans();
            }
        }

        private void Refresh_Click(object sender, RoutedEventArgs e)
        {
            LoadBooks();
            SearchBox.Text = "";
        }

        // ЧИТАТЕЛИ
        private void AddReader_Click(object sender, RoutedEventArgs e)
        {
            var addReaderWindow = new AddReaderWindow(_db);
            if (addReaderWindow.ShowDialog() == true)
            {
                LoadReaders();
                UpdateStatus();
            }
        }

        private void DeleteReader_Click(object sender, RoutedEventArgs e)
        {
            if (ReadersGrid.SelectedItem is Reader selectedReader)
            {
                // Проверяем, есть ли у читателя книги на руках
                if (_db.HasActiveLoans(selectedReader.Id))
                {
                    MessageBox.Show($"Нельзя удалить читателя \"{selectedReader.FullName}\", так как у него есть невозвращённые книги.\nСначала примите возврат книг.",
                        "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (MessageBox.Show($"Удалить читателя \"{selectedReader.FullName}\"?\nВся история его выдач будет удалена.",
                    "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                {
                    _db.DeleteReader(selectedReader.Id);
                    LoadReaders();
                    UpdateStatus();
                    MessageBox.Show("Читатель удалён", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            else
            {
                MessageBox.Show("Выберите читателя для удаления", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        // ВЫДАЧИ
        private void ReturnBook_Click(object sender, RoutedEventArgs e)
        {
            if (LoansGrid.SelectedItem is LoanInfo selectedLoan)
            {
                if (MessageBox.Show($"Вернуть книгу \"{selectedLoan.BookTitle}\" от {selectedLoan.ReaderName}?",
                    "Подтверждение", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
                {
                    _db.ReturnBook(selectedLoan.LoanId);
                    LoadBooks();
                    LoadLoans();
                    MessageBox.Show("Книга успешно возвращена", "Успех",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            else
            {
                MessageBox.Show("Выберите выдачу для возврата книги", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void RefreshLoans_Click(object sender, RoutedEventArgs e)
        {
            LoadLoans();
        }

        private void EditReader_Click(object sender, RoutedEventArgs e)
        {
            if (ReadersGrid.SelectedItem is Reader selectedReader)
            {
                var editWindow = new Views.EditReaderWindow(_db, selectedReader);
                if (editWindow.ShowDialog() == true)
                {
                    LoadReaders();
                    UpdateStatus();
                }
            }
            else
            {
                MessageBox.Show("Выберите читателя для редактирования", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void LoadMassTestData_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show("Будут добавлены:\n- 50 книг\n- 20 читателей\n- 15 выдач (5 просроченных)\n\nПродолжить?",
                "Массовая загрузка тестовых данных", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                _db.AddMassTestData();

                // Перезагружаем все данные
                LoadBooks();
                LoadReaders();
                LoadLoans();

                // Обновляем статистику
                UpdateStatus();

                MessageBox.Show("Тестовые данные успешно загружены!", "Готово", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        // ОТЧЁТЫ 

        private void ReportBooks_Click(object sender, RoutedEventArgs e)
        {
            var data = _db.GetBookReport();
            ReportPreviewGrid.ItemsSource = data;

            ReportPreviewGrid.Columns.Clear();
            ReportPreviewGrid.Columns.Add(new DataGridTextColumn { Header = "Название", Binding = new System.Windows.Data.Binding("Title"), Width = new DataGridLength(2, DataGridLengthUnitType.Star) });
            ReportPreviewGrid.Columns.Add(new DataGridTextColumn { Header = "Автор", Binding = new System.Windows.Data.Binding("Author"), Width = 150 });
            ReportPreviewGrid.Columns.Add(new DataGridTextColumn { Header = "Год", Binding = new System.Windows.Data.Binding("Year"), Width = 60 });
            ReportPreviewGrid.Columns.Add(new DataGridTextColumn { Header = "Жанр", Binding = new System.Windows.Data.Binding("Genre"), Width = 100 });
            ReportPreviewGrid.Columns.Add(new DataGridTextColumn { Header = "Всего", Binding = new System.Windows.Data.Binding("TotalCopies"), Width = 60 });
            ReportPreviewGrid.Columns.Add(new DataGridTextColumn { Header = "Доступно", Binding = new System.Windows.Data.Binding("AvailableCopies"), Width = 70 });
            ReportPreviewGrid.Columns.Add(new DataGridTextColumn { Header = "На руках", Binding = new System.Windows.Data.Binding("LoanedCopies"), Width = 70 });
        }

        private void ReportReaders_Click(object sender, RoutedEventArgs e)
        {
            var data = _db.GetReaderReport();
            ReportPreviewGrid.ItemsSource = data;

            ReportPreviewGrid.Columns.Clear();
            ReportPreviewGrid.Columns.Add(new DataGridTextColumn { Header = "ФИО", Binding = new System.Windows.Data.Binding("FullName"), Width = new DataGridLength(2, DataGridLengthUnitType.Star) });
            ReportPreviewGrid.Columns.Add(new DataGridTextColumn { Header = "№ билета", Binding = new System.Windows.Data.Binding("LibraryCardNumber"), Width = 100 });
            ReportPreviewGrid.Columns.Add(new DataGridTextColumn { Header = "Телефон", Binding = new System.Windows.Data.Binding("Phone"), Width = 110 });
            ReportPreviewGrid.Columns.Add(new DataGridTextColumn { Header = "Всего выдач", Binding = new System.Windows.Data.Binding("TotalLoans"), Width = 80 });
            ReportPreviewGrid.Columns.Add(new DataGridTextColumn { Header = "Активных", Binding = new System.Windows.Data.Binding("ActiveLoans"), Width = 70 });
        }

        private void ReportActiveLoans_Click(object sender, RoutedEventArgs e)
        {
            var data = _db.GetActiveLoans();
            ReportPreviewGrid.ItemsSource = data;

            ReportPreviewGrid.Columns.Clear();
            ReportPreviewGrid.Columns.Add(new DataGridTextColumn { Header = "Читатель", Binding = new System.Windows.Data.Binding("ReaderName"), Width = 150 });
            ReportPreviewGrid.Columns.Add(new DataGridTextColumn { Header = "Книга", Binding = new System.Windows.Data.Binding("BookTitle"), Width = new DataGridLength(2, DataGridLengthUnitType.Star) });

            var issueDateColumn = new DataGridTextColumn { Header = "Дата выдачи", Width = 100 };
            issueDateColumn.Binding = new System.Windows.Data.Binding("IssueDate") { StringFormat = "dd.MM.yyyy" };
            ReportPreviewGrid.Columns.Add(issueDateColumn);

            var dueDateColumn = new DataGridTextColumn { Header = "Срок возврата", Width = 100 };
            dueDateColumn.Binding = new System.Windows.Data.Binding("DueDate") { StringFormat = "dd.MM.yyyy" };
            ReportPreviewGrid.Columns.Add(dueDateColumn);
        }

        private void ReportOverdue_Click(object sender, RoutedEventArgs e)
        {
            var data = _db.GetOverdueLoans();
            ReportPreviewGrid.ItemsSource = data;

            ReportPreviewGrid.Columns.Clear();
            ReportPreviewGrid.Columns.Add(new DataGridTextColumn { Header = "Читатель", Binding = new System.Windows.Data.Binding("ReaderName"), Width = 150 });
            ReportPreviewGrid.Columns.Add(new DataGridTextColumn { Header = "Книга", Binding = new System.Windows.Data.Binding("BookTitle"), Width = new DataGridLength(2, DataGridLengthUnitType.Star) });

            var dueDateColumn = new DataGridTextColumn { Header = "Срок возврата", Width = 100 };
            dueDateColumn.Binding = new System.Windows.Data.Binding("DueDate") { StringFormat = "dd.MM.yyyy" };
            ReportPreviewGrid.Columns.Add(dueDateColumn);

            ReportPreviewGrid.Columns.Add(new DataGridTextColumn { Header = "Просрочено дней", Binding = new System.Windows.Data.Binding("DaysOverdue"), Width = 100 });
        }

        private void ReportPopularBooks_Click(object sender, RoutedEventArgs e)
        {
            var data = _db.GetPopularBooksReport(15);
            ReportPreviewGrid.ItemsSource = data;

            ReportPreviewGrid.Columns.Clear();
            ReportPreviewGrid.Columns.Add(new DataGridTextColumn { Header = "№", Binding = new System.Windows.Data.Binding("Rank"), Width = 40 });
            ReportPreviewGrid.Columns.Add(new DataGridTextColumn { Header = "Название", Binding = new System.Windows.Data.Binding("Title"), Width = new DataGridLength(2, DataGridLengthUnitType.Star) });
            ReportPreviewGrid.Columns.Add(new DataGridTextColumn { Header = "Автор", Binding = new System.Windows.Data.Binding("Author"), Width = 150 });
            ReportPreviewGrid.Columns.Add(new DataGridTextColumn { Header = "Кол-во выдач", Binding = new System.Windows.Data.Binding("LoanCount"), Width = 90 });
        }

        private void ReportReaderActivity_Click(object sender, RoutedEventArgs e)
        {
            var data = _db.GetReaderActivityReport();
            ReportPreviewGrid.ItemsSource = data;

            ReportPreviewGrid.Columns.Clear();
            ReportPreviewGrid.Columns.Add(new DataGridTextColumn { Header = "Читатель", Binding = new System.Windows.Data.Binding("FullName"), Width = 150 });
            ReportPreviewGrid.Columns.Add(new DataGridTextColumn { Header = "№ билета", Binding = new System.Windows.Data.Binding("LibraryCardNumber"), Width = 100 });
            ReportPreviewGrid.Columns.Add(new DataGridTextColumn { Header = "Всего выдач", Binding = new System.Windows.Data.Binding("TotalLoans"), Width = 80 });
            ReportPreviewGrid.Columns.Add(new DataGridTextColumn { Header = "Активных", Binding = new System.Windows.Data.Binding("ActiveLoans"), Width = 70 });

            var lastLoanColumn = new DataGridTextColumn { Header = "Последняя выдача", Width = 110 };
            lastLoanColumn.Binding = new System.Windows.Data.Binding("LastLoanDate") { StringFormat = "dd.MM.yyyy" };
            ReportPreviewGrid.Columns.Add(lastLoanColumn);
        }

        // ЭКСПОРТ В EXCEL
        private void ExportReportToExcel_Click(object sender, RoutedEventArgs e)
        {
            if (ReportPreviewGrid.ItemsSource == null || ReportPreviewGrid.Items.Count == 0)
            {
                MessageBox.Show("Нет данных для экспорта. Сначала выберите отчёт.", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            ExcelPackage.License.SetNonCommercialPersonal("Вахнин Денис");

            var saveDialog = new SaveFileDialog
            {
                Filter = "Excel файлы|*.xlsx",
                FileName = $"Отчёт_{DateTime.Now:yyyy-MM-dd_HH-mm}.xlsx"
            };

            if (saveDialog.ShowDialog() == true)
            {
                using (var package = new ExcelPackage())
                {
                    var worksheet = package.Workbook.Worksheets.Add("Отчёт");

                    // Заголовки
                    for (int i = 0; i < ReportPreviewGrid.Columns.Count; i++)
                    {
                        worksheet.Cells[1, i + 1].Value = ReportPreviewGrid.Columns[i].Header;
                        worksheet.Cells[1, i + 1].Style.Font.Bold = true;
                    }

                    // Данные
                    var items = ReportPreviewGrid.ItemsSource as System.Collections.IEnumerable;
                    if (items != null)
                    {
                        int row = 2;
                        foreach (var item in items)
                        {
                            for (int i = 0; i < ReportPreviewGrid.Columns.Count; i++)
                            {
                                var column = ReportPreviewGrid.Columns[i] as DataGridTextColumn;
                                if (column?.Binding is System.Windows.Data.Binding binding)
                                {
                                    var prop = item.GetType().GetProperty(binding.Path.Path);
                                    if (prop != null)
                                    {
                                        var value = prop.GetValue(item);

                                        if (value is DateTime dateTime)
                                        {
                                            worksheet.Cells[row, i + 1].Value = dateTime.ToString("dd.MM.yyyy");
                                        }
                                        else
                                        {
                                            worksheet.Cells[row, i + 1].Value = value?.ToString();
                                        }
                                    }
                                }
                            }
                            row++;
                        }
                    }

                    worksheet.Cells.AutoFitColumns();
                    package.SaveAs(new FileInfo(saveDialog.FileName));
                }

                MessageBox.Show("Отчёт сохранён!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        // ПОИСК КНИГ

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            string searchText = SearchBox.Text.Trim();
            PerformSearch(searchText);
        }

        private void ClearSearch_Click(object sender, RoutedEventArgs e)
        {
            SearchBox.Text = "";
            PerformSearch("");
        }

        private void PerformSearch(string searchText)
        {
            if (string.IsNullOrWhiteSpace(searchText))
            {
                // Если поиск пустой — показываем все книги
                BooksGrid.ItemsSource = _books;
                UpdateStatus();
                return;
            }

            // Поиск
            string lowerSearch = searchText.ToLower();

            var filteredBooks = _books.Where(book =>
                book.Title.ToLower().Contains(lowerSearch) ||
                book.Author.ToLower().Contains(lowerSearch) ||
                book.Genre.ToLower().Contains(lowerSearch) ||
                (book.ISBN != null && book.ISBN.ToLower().Contains(lowerSearch)) ||
                book.Year.ToString().Contains(lowerSearch)
            ).ToList();

            BooksGrid.ItemsSource = filteredBooks;

        }
        // ПОИСК ЧИТАТЕЛЕЙ

        private void ReaderSearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            string searchText = ReaderSearchBox.Text.Trim();
            PerformReaderSearch(searchText);
        }

        private void ClearReaderSearch_Click(object sender, RoutedEventArgs e)
        {
            ReaderSearchBox.Text = "";
            PerformReaderSearch("");
        }

        private void PerformReaderSearch(string searchText)
        {
            if (string.IsNullOrWhiteSpace(searchText))
            {
                // Если поиск пустой — показываем всех читателей
                ReadersGrid.ItemsSource = _readers;
                UpdateStatus();
                return;
            }

            // Поиск без учёта регистра
            string lowerSearch = searchText.ToLower();

            var filteredReaders = _readers.Where(reader =>
                reader.FullName.ToLower().Contains(lowerSearch) ||
                reader.LibraryCardNumber.ToLower().Contains(lowerSearch) ||
                (reader.Phone != null && reader.Phone.ToLower().Contains(lowerSearch))
            ).ToList();

            ReadersGrid.ItemsSource = filteredReaders;
        }
        private void RefreshReaders_Click(object sender, RoutedEventArgs e)
        {
            LoadReaders();
            ReaderSearchBox.Text = "";
            UpdateStatus();
        }
    }
}