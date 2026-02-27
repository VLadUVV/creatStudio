using System;
using System.Windows;
using System.Windows.Controls;
using creatStudio.service;
using Microsoft.Data.Sqlite;

namespace creatStudio.screen
{
    public partial class LoginScreen : UserControl
    {
        public LoginScreen() => InitializeComponent();

        private void LoginClick(object sender, RoutedEventArgs e)
        {
            // 1. Проверка на пустые поля
            if (string.IsNullOrEmpty(LoginBox.Text) || string.IsNullOrEmpty(PassBox.Password))
            {
                MessageBox.Show("Введите логин и пароль");
                return;
            }

            try
            {
                using (var conn = DatabaseService.GetConnection())
                {
                    conn.Open();
                    var cmd = new SqliteCommand("SELECT PasswordHash, Role FROM Users WHERE Username = @user", conn);
                    cmd.Parameters.AddWithValue("@user", LoginBox.Text);

                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            string dbHash = reader.GetString(0);
                            string role = reader.GetString(1);

                            // 2. Проверка пароля
                            if (AuthService.VerifyPassword(PassBox.Password, dbHash))
                            {
                                // 3. ПЕРЕХОД (Самое важное место)
                                var parentWindow = Window.GetWindow(this) as MainWindow;
                                if (parentWindow != null)
                                {
                                    // Очищаем содержимое главного окна и ставим MainScreen
                                    parentWindow.Content = new MainScreen(LoginBox.Text, role);
                                }
                                else
                                {
                                    // Запасной вариант, если первое не сработало
                                    ((MainWindow)Application.Current.MainWindow).Content = new MainScreen(LoginBox.Text, role);
                                }
                            }
                            else MessageBox.Show("Неверный пароль");
                        }
                        else MessageBox.Show("Пользователь не найден");
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при входе: " + ex.Message);
            }
        }

        // Кнопка перехода на регистрацию
        private void GoToRegisterClick(object sender, RoutedEventArgs e)
        {
            var parentWindow = Window.GetWindow(this) as MainWindow;
            if (parentWindow != null)
            {
                parentWindow.Content = new RegisterScreen();
            }
        }
    }
}