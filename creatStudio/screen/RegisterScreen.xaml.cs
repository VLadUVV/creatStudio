using creatStudio.service;
using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace creatStudio.screen
{
    public partial class RegisterScreen : UserControl
    {
        public RegisterScreen() => InitializeComponent();

        private void RegisterClick(object sender, RoutedEventArgs e)
        {
            using (var conn = DatabaseService.GetConnection())
            {
                conn.Open();
                // Всегда регистрируем как Client
                var cmd = new SqliteCommand("INSERT INTO Users (Username, PasswordHash, Role) VALUES (@u, @p, 'Client')", conn);
                cmd.Parameters.AddWithValue("@u", RegLogin.Text);
                cmd.Parameters.AddWithValue("@p", AuthService.HashPassword(RegPass.Password));
                cmd.ExecuteNonQuery();
            }
            MessageBox.Show("Успешно!");
            BackClick(null, null);
        }

        private void BackClick(object sender, RoutedEventArgs e) => Window.GetWindow(this).Content = new LoginScreen();
    }
}
