using EndometriosisClient.Models;
using EndometriosisClient.Services;
using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Input;

namespace EndometriosisClient
{
    public partial class AdminWindow : Window
    {
        private readonly AppUser _currentUser;
        private readonly DatabaseService _databaseService;

        public bool LogoutRequested { get; private set; }

        public AdminWindow(AppUser currentUser)
        {
            InitializeComponent();

            _currentUser = currentUser;
            _databaseService = new DatabaseService();

            Title = $"Панель администратора — {_currentUser.FullName}";
            Loaded += AdminWindow_Loaded;
        }

        private void AdminWindow_Loaded(object sender, RoutedEventArgs e)
        {
            DoctorFullNameTextBox.Focus();
        }

        private void AddDoctorButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string fullName = DoctorFullNameTextBox.Text.Trim();
                string login = DoctorLoginTextBox.Text.Trim();
                string password = DoctorPasswordBox.Password;

                if (string.IsNullOrWhiteSpace(fullName) ||
                    string.IsNullOrWhiteSpace(login) ||
                    string.IsNullOrWhiteSpace(password))
                {
                    MessageBox.Show("Заполните ФИО, логин и пароль врача.",
                        "Ошибка",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                    return;
                }

                var doctor = _databaseService.AddDoctor(fullName, login, password);

                MessageBox.Show(
                    $"Врач успешно добавлен.\nID: {doctor.Id}",
                    "Добавление врача",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);

                DoctorFullNameTextBox.Clear();
                DoctorLoginTextBox.Clear();
                DoctorPasswordBox.Clear();
                DoctorFullNameTextBox.Focus();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при добавлении врача:\n{ex.Message}",
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private void OpenStudiesButton_Click(object sender, RoutedEventArgs e)
        {
            var studyListWindow = new StudyListWindow(_currentUser);
            studyListWindow.ShowDialog();
        }

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            LogoutRequested = true;
            Close();
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            if (!LogoutRequested)
            {
                MessageBoxResult result = MessageBox.Show(
                    "Завершить работу программы?",
                    "Подтверждение",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (result != MessageBoxResult.Yes)
                {
                    e.Cancel = true;
                    return;
                }
            }

            base.OnClosing(e);
        }

        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed)
                DragMove();
        }

        private void MinimizeButton_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                AddDoctorButton_Click(sender, new RoutedEventArgs());
            }
            else if (e.Key == Key.Escape)
            {
                Close();
            }
        }
    }
}
