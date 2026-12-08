using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Extensions.DependencyInjection;
using MottoLaundry.Services;

namespace MottoLaundry.Views.LogIn
{
    public class LoginSucceededEventArgs : EventArgs
    {
        public int AccountID { get; }
        public string Username { get; }
        public int DepartmentID { get; }

        public LoginSucceededEventArgs(
            int accountID,
            string username,
            int departmentID)
        {
            AccountID = accountID;
            Username = username;
            DepartmentID = departmentID;
        }
    }

    public partial class LogInView : UserControl
    {
        private readonly AuthenticationService _authenticationService;

        private bool _isLoggingIn = false;

        public event EventHandler<LoginSucceededEventArgs>?
            LoginSucceeded;

        public LogInView()
        {
            InitializeComponent();

            _authenticationService =
                App.Services.GetRequiredService<AuthenticationService>();
        }

        private async void LoginButton_Click(
            object sender,
            RoutedEventArgs e)
        {
            if (_isLoggingIn)
                return;

            string username = UsernameTextBox.Text.Trim();
            string password = PasswordInput.Password;

            if (string.IsNullOrWhiteSpace(username))
            {
                MessageBox.Show(
                    "Please enter your username.",
                    "Login",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                UsernameTextBox.Focus();
                return;
            }

            if (string.IsNullOrEmpty(password))
            {
                MessageBox.Show(
                    "Please enter your password.",
                    "Login",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);

                PasswordInput.Focus();
                return;
            }

            _isLoggingIn = true;
            LoginButton.IsEnabled = false;
            LoginButton.Content = "Logging in...";

            try
            {
                AccountLoginResult? account =
                    await _authenticationService.AuthenticateAsync(
                        username,
                        password);

                if (account == null)
                {
                    MessageBox.Show(
                        "Invalid username or password.",
                        "Login Failed",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);

                    PasswordInput.Clear();
                    PasswordInput.Focus();

                    return;
                }

                // Notify MainWindow that login succeeded
                LoginSucceeded?.Invoke(
                    this,
                    new LoginSucceededEventArgs(
                        account.AccountID,
                        account.Username,
                        account.DepartmentID));
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Unable to log in.\n\n" +
                    "Please check the database connection.\n\n" +
                    ex.Message,
                    "Login Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            finally
            {
                _isLoggingIn = false;
                LoginButton.IsEnabled = true;
                LoginButton.Content = "Log In";
            }
        }

        private void LoginInput_KeyDown(
            object sender,
            KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                e.Handled = true;

                LoginButton_Click(
                    LoginButton,
                    new RoutedEventArgs());
            }
        }
    }
}