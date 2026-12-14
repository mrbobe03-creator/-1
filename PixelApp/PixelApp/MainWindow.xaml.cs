using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows;

namespace PixelApp
{
    public partial class MainWindow : Window
    {
        private readonly UserInfo _user;
        public MainWindow(UserInfo user)
        {
            InitializeComponent();
            _user = user;
            UserText.Text = "Пользователь: " + user.FullName + " | Роль: " + user.RoleName;
            bool canManage = user.RoleName == "Менеджер" || user.RoleName == "Администратор";
            AddButton.Visibility = canManage ? Visibility.Visible : Visibility.Collapsed;
            EditButton.Visibility = canManage ? Visibility.Visible : Visibility.Collapsed;
            DeleteButton.Visibility = user.RoleName == "Администратор" ? Visibility.Visible : Visibility.Collapsed;
            UsersButton.Visibility = user.RoleName == "Администратор" ? Visibility.Visible : Visibility.Collapsed;
            LoadProducts("");
        }

        private void LoadProducts(string search)
        {
            try
            {
                using (SqlConnection con = Db.GetConnection())
                using (SqlCommand cmd = new SqlCommand(@"
                    SELECT p.ProductID, p.Article, p.ProductName, c.CategoryName,
                           m.ManufacturerName, p.Price, p.DiscountPercent, p.StockQuantity,
                           ISNULL(NULLIF(p.PhotoPath,''),'picture.png') AS PhotoPath,
                           p.Description, p.CategoryID, p.ManufacturerID, p.SupplierID, p.UnitID,
                           p.Price * (100-p.DiscountPercent)/100.0 AS FinalPrice
                    FROM Products p
                    INNER JOIN Categories c ON p.CategoryID=c.CategoryID
                    INNER JOIN Manufacturers m ON p.ManufacturerID=m.ManufacturerID
                    WHERE p.Article LIKE @s OR p.ProductName LIKE @s OR c.CategoryName LIKE @s
                    ORDER BY p.ProductName", con))
                {
                    cmd.Parameters.AddWithValue("@s", "%" + search + "%");
                    DataTable table = new DataTable();
                    new SqlDataAdapter(cmd).Fill(table);
                    ProductsGrid.ItemsSource = table.DefaultView;
                    CountText.Text = "Найдено товаров: " + table.Rows.Count;
                }
            }
            catch (Exception ex) { MessageBox.Show("Не удалось загрузить товары:\n" + ex.Message); }
        }

        private DataRowView SelectedProduct() { return ProductsGrid.SelectedItem as DataRowView; }

        private void Search_Click(object sender, RoutedEventArgs e) { LoadProducts(SearchBox.Text.Trim()); }
        private void Reset_Click(object sender, RoutedEventArgs e) { SearchBox.Clear(); LoadProducts(""); }

        private void Add_Click(object sender, RoutedEventArgs e)
        {
            ProductEditWindow w = new ProductEditWindow(null);
            if (w.ShowDialog() == true) LoadProducts(SearchBox.Text.Trim());
        }

        private void Edit_Click(object sender, RoutedEventArgs e)
        {
            DataRowView row = SelectedProduct();
            if (row == null) { MessageBox.Show("Выберите товар."); return; }
            ProductEditWindow w = new ProductEditWindow(row);
            if (w.ShowDialog() == true) LoadProducts(SearchBox.Text.Trim());
        }

        private void Delete_Click(object sender, RoutedEventArgs e)
        {
            DataRowView row = SelectedProduct();
            if (row == null) { MessageBox.Show("Выберите товар."); return; }
            if (MessageBox.Show("Удалить выбранный товар?", "Подтверждение", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
            try
            {
                using (SqlConnection con = Db.GetConnection())
                using (SqlCommand cmd = new SqlCommand("DELETE FROM Products WHERE ProductID=@id", con))
                {
                    cmd.Parameters.AddWithValue("@id", row["ProductID"]);
                    con.Open(); cmd.ExecuteNonQuery();
                }
                LoadProducts(SearchBox.Text.Trim());
            }
            catch (Exception ex) { MessageBox.Show("Не удалось удалить товар. Возможно, он уже есть в заказах.\n" + ex.Message); }
        }

        private void Users_Click(object sender, RoutedEventArgs e) { new UsersWindow().ShowDialog(); }
        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            new LoginWindow().Show();
            Close();
        }
    }
}