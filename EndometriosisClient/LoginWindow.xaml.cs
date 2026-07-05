using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using EndometriosisClient.Models;
using EndometriosisClient.Services;

namespace EndometriosisClient
{
    public partial class LoginWindow : Window
    {
        private readonly AuthService _authService;
        private bool _isUpdatingPassword;

        public AppUser LoggedUser { get; private set; }

        public LoginWindow()
        {
            InitializeComponent();
            _authService = new AuthService();

            LoginTextBox.Focus();
        }

        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            string login = LoginTextBox.Text.Trim();
            string password = GetEnteredPassword();

            if (string.IsNullOrWhiteSpace(login) ||
                string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show(
                    "Введите логин и пароль.",
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                return;
            }

            var user = _authService.Login(login, password);

            if (user == null)
            {
                MessageBox.Show(
                    "Неверный логин или пароль.",
                    "Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                PasswordBox.Clear();
                VisiblePasswordTextBox.Clear();
                PasswordBox.Focus();

                return;
            }

            LoggedUser = user;

            // Закрывает окно авторизации и передаёт управление App.xaml.cs.
            DialogResult = true;
        }

        private void RegisterButton_Click(object sender, RoutedEventArgs e)
        {
            var registrationWindow = new RegistrationWindow
            {
                Owner = this
            };

            bool? result = registrationWindow.ShowDialog();

            if (result == true &&
                registrationWindow.RegisteredUser != null)
            {
                // После регистрации остаёмся в окне авторизации
                // и автоматически подставляем созданный логин.
                LoginTextBox.Text = registrationWindow.RegisteredUser.Login;

                PasswordBox.Clear();
                VisiblePasswordTextBox.Clear();
                PasswordBox.Focus();
            }
        }

        private string GetEnteredPassword()
        {
            return ShowPasswordToggle.IsChecked == true
                ? VisiblePasswordTextBox.Text
                : PasswordBox.Password;
        }

        private void PasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
        {
            PasswordPlaceholder.Visibility = string.IsNullOrEmpty(PasswordBox.Password)
                ? Visibility.Visible
                : Visibility.Collapsed;

            if (_isUpdatingPassword)
                return;

            _isUpdatingPassword = true;
            VisiblePasswordTextBox.Text = PasswordBox.Password;
            _isUpdatingPassword = false;
        }

        private void VisiblePasswordTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_isUpdatingPassword)
                return;

            _isUpdatingPassword = true;
            PasswordBox.Password = VisiblePasswordTextBox.Text;
            _isUpdatingPassword = false;
        }

        private void ShowPasswordToggle_Click(object sender, RoutedEventArgs e)
        {
            if (ShowPasswordToggle.IsChecked == true)
            {
                _isUpdatingPassword = true;
                VisiblePasswordTextBox.Text = PasswordBox.Password;
                _isUpdatingPassword = false;

                PasswordBox.Visibility = Visibility.Collapsed;
                VisiblePasswordTextBox.Visibility = Visibility.Visible;
                PasswordPlaceholder.Visibility = Visibility.Collapsed;

                VisiblePasswordTextBox.Focus();
                VisiblePasswordTextBox.CaretIndex = VisiblePasswordTextBox.Text.Length;
            }
            else
            {
                _isUpdatingPassword = true;
                PasswordBox.Password = VisiblePasswordTextBox.Text;
                _isUpdatingPassword = false;

                VisiblePasswordTextBox.Visibility = Visibility.Collapsed;
                PasswordBox.Visibility = Visibility.Visible;
                PasswordPlaceholder.Visibility = string.IsNullOrEmpty(PasswordBox.Password)
                    ? Visibility.Visible
                    : Visibility.Collapsed;

                PasswordBox.Focus();
            }
        }

        private void DragArea_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
                DragMove();
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
