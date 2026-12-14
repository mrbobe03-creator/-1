using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows;

namespace PixelApp
{
    public partial class UsersWindow : Window
    {
        public UsersWindow()
        {
            InitializeComponent();
            try
            {
                using (SqlConnection con = Db.GetConnection())
                using (SqlCommand cmd = new SqlCommand(@"SELECT u.UserID, u.FullName, u.Login, r.RoleName
                    FROM Users u INNER JOIN Roles r ON u.RoleID=r.RoleID ORDER BY u.FullName", con))
                {
                    DataTable table = new DataTable();
                    new SqlDataAdapter(cmd).Fill(table);
                    UsersGrid.ItemsSource = table.DefaultView;
                }
            }
            catch (Exception ex) { MessageBox.Show("Ошибка загрузки пользователей:\n" + ex.Message); }
        }
    }
}