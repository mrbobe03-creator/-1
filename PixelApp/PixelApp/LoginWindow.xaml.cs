using System;
using System.Data.SqlClient;
using System.Windows;

namespace PixelApp
{
    public partial class LoginWindow : Window
    {
        public LoginWindow() { InitializeComponent(); }

        private void Login_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                using (SqlConnection con = Db.GetConnection())
                using (SqlCommand cmd = new SqlCommand(
                    @"SELECT u.UserID, u.FullName, r.RoleName
                      FROM Users u INNER JOIN Roles r ON u.RoleID=r.RoleID
                      WHERE u.Login=@login AND u.Password=@password", con))
                {
                    cmd.Parameters.AddWithValue("@login", LoginBox.Text.Trim());
                    cmd.Parameters.AddWithValue("@password", PasswordBox.Password);
                    con.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            UserInfo user = new UserInfo {
                                UserID = Convert.ToInt32(reader["UserID"]),
                                FullName = reader["FullName"].ToString(),
                                RoleName = reader["RoleName"].ToString()
                            };
                            OpenMain(user);
                        }
                        else MessageText.Text = "Неверный логин или пароль.";
                    }
                }
            }
            catch (Exception ex) { MessageBox.Show("Ошибка подключения к базе данных:\n" + ex.Message); }
        }

        private void Guest_Click(object sender, RoutedEventArgs e)
        {
            OpenMain(new UserInfo { UserID = 0, FullName = "Гость", RoleName = "Гость", IsGuest = true });
        }

        private void OpenMain(UserInfo user)
        {
            MainWindow window = new MainWindow(user);
            window.Show();
            Close();
        }
    }
}