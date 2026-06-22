using System;
using System.Linq;
using System.Windows;
using LibraryFund.Models;
using LibraryFund.Services;

namespace LibraryFund
{
    public partial class AddReaderWindow : Window
    {
        private DatabaseHelper _db;
        public Reader NewReader { get; private set; }

        public AddReaderWindow(DatabaseHelper db)
        {
            InitializeComponent();
            _db = db;
            NewReader = new Reader();
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            // Проверка ФИО
            if (string.IsNullOrWhiteSpace(FullNameBox.Text))
            {
                MessageBox.Show("Введите ФИО читателя", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                FullNameBox.Focus();
                return;
            }

            // Проверка номера читательского билета
            if (string.IsNullOrWhiteSpace(CardNumberBox.Text))
            {
                MessageBox.Show("Введите номер читательского билета", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                CardNumberBox.Focus();
                return;
            }

            // Проверка, существует ли уже такой номер
            var existingReaders = _db.GetAllReaders();
            if (existingReaders.Any(r => r.LibraryCardNumber == CardNumberBox.Text.Trim()))
            {
                MessageBox.Show("Читатель с таким номером читательского билета уже существует!\nВведите другой номер.",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                CardNumberBox.Focus();
                CardNumberBox.SelectAll();
                return;
            }

            // Проверка телефона
            string phone = PhoneBox.Text.Trim();
            if (!string.IsNullOrWhiteSpace(phone) && phone.Length < 10 && phone.Length > 12)
            {
                var result = MessageBox.Show("Телефон введён в нестандартном формате. Продолжить?",
                    "Предупреждение", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (result == MessageBoxResult.No)
                {
                    PhoneBox.Focus();
                    return;
                }
            }

            // Заполняем данные
            NewReader.FullName = FullNameBox.Text.Trim();
            NewReader.LibraryCardNumber = CardNumberBox.Text.Trim();
            NewReader.Phone = phone;
            NewReader.RegistrationDate = DateTime.Now;

            // Сохраняем в БД
            _db.AddReader(NewReader);

            MessageBox.Show($"Читатель \"{NewReader.FullName}\" успешно добавлен\nНомер читательского билета: {NewReader.LibraryCardNumber}",
                "Успех", MessageBoxButton.OK, MessageBoxImage.Information);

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