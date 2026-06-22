using System;
using System.Windows;
using LibraryFund.Models;
using LibraryFund.Services;

namespace LibraryFund.Views
{
    public partial class EditReaderWindow : Window
    {
        private DatabaseHelper _db;
        private Reader _originalReader;
        public Reader EditedReader { get; private set; }

        public EditReaderWindow(DatabaseHelper db, Reader reader)
        {
            InitializeComponent();
            _db = db;
            _originalReader = reader;
            EditedReader = new Reader
            {
                Id = reader.Id,
                FullName = reader.FullName,
                LibraryCardNumber = reader.LibraryCardNumber,
                Phone = reader.Phone,
                RegistrationDate = reader.RegistrationDate
            };
            LoadData();
        }

        private void LoadData()
        {
            FullNameBox.Text = EditedReader.FullName;
            CardNumberBox.Text = EditedReader.LibraryCardNumber;
            PhoneBox.Text = EditedReader.Phone;
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(FullNameBox.Text))
            {
                MessageBox.Show("Введите ФИО читателя", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            EditedReader.FullName = FullNameBox.Text.Trim();
            EditedReader.Phone = PhoneBox.Text.Trim();

            _db.UpdateReader(EditedReader);

            MessageBox.Show($"Данные читателя \"{EditedReader.FullName}\" обновлены",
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