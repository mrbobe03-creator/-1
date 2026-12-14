using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows;

namespace PixelApp
{
    public partial class ProductEditWindow : Window
    {
        private readonly int? _productId;
        public ProductEditWindow(DataRowView row)
        {
            InitializeComponent();
            using (SqlConnection con = Db.GetConnection())
            using (SqlDataAdapter da = new SqlDataAdapter("SELECT CategoryID, CategoryName FROM Categories ORDER BY CategoryName", con))
            {
                DataTable categories = new DataTable();
                da.Fill(categories);
                CategoryBox.ItemsSource = categories.DefaultView;
            }

            if (row != null)
            {
                _productId = Convert.ToInt32(row["ProductID"]);
                HeaderText.Text = "Изменить товар";
                ArticleBox.Text = row["Article"].ToString();
                NameBox.Text = row["ProductName"].ToString();
                CategoryBox.SelectedValue = Convert.ToInt32(row["CategoryID"]);
                PriceBox.Text = row["Price"].ToString();
                StockBox.Text = row["StockQuantity"].ToString();
                DiscountBox.Text = row["DiscountPercent"].ToString();
                DescriptionBox.Text = row["Description"].ToString();
                PhotoBox.Text = row["PhotoPath"].ToString() == "picture.png" ? "" : row["PhotoPath"].ToString();
                ArticleBox.IsReadOnly = true;
            }
            else if (CategoryBox.Items.Count > 0) CategoryBox.SelectedIndex = 0;
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            decimal price, discount;
            int stock;
            if (string.IsNullOrWhiteSpace(ArticleBox.Text) || string.IsNullOrWhiteSpace(NameBox.Text) ||
                CategoryBox.SelectedValue == null ||
                !decimal.TryParse(PriceBox.Text, out price) || price < 0 ||
                !int.TryParse(StockBox.Text, out stock) || stock < 0 ||
                !decimal.TryParse(DiscountBox.Text, out discount) || discount < 0 || discount > 100)
            {
                MessageBox.Show("Заполни артикул, название, категорию, цену, остаток и скидку правильно.");
                return;
            }

            try
            {
                using (SqlConnection con = Db.GetConnection())
                {
                    con.Open();
                    if (_productId.HasValue)
                    {
                        using (SqlCommand cmd = new SqlCommand(@"UPDATE Products SET ProductName=@name, CategoryID=@cat,
                            Price=@price, StockQuantity=@stock, DiscountPercent=@discount, Description=@description, PhotoPath=@photo
                            WHERE ProductID=@id", con))
                        {
                            AddParameters(cmd, price, stock, discount);
                            cmd.Parameters.AddWithValue("@id", _productId.Value);
                            cmd.ExecuteNonQuery();
                        }
                    }
                    else
                    {
                        int manufacturerId = Convert.ToInt32(new SqlCommand("SELECT TOP 1 ManufacturerID FROM Manufacturers", con).ExecuteScalar());
                        int supplierId = Convert.ToInt32(new SqlCommand("SELECT TOP 1 SupplierID FROM Suppliers", con).ExecuteScalar());
                        int unitId = Convert.ToInt32(new SqlCommand("SELECT TOP 1 UnitID FROM Units", con).ExecuteScalar());
                        using (SqlCommand cmd = new SqlCommand(@"INSERT INTO Products
                            (Article, ProductName, CategoryID, Description, ManufacturerID, SupplierID, Price, UnitID, StockQuantity, DiscountPercent, PhotoPath)
                            VALUES (@article,@name,@cat,@description,@manufacturer,@supplier,@price,@unit,@stock,@discount,@photo)", con))
                        {
                            AddParameters(cmd, price, stock, discount);
                            cmd.Parameters.AddWithValue("@article", ArticleBox.Text.Trim());
                            cmd.Parameters.AddWithValue("@manufacturer", manufacturerId);
                            cmd.Parameters.AddWithValue("@supplier", supplierId);
                            cmd.Parameters.AddWithValue("@unit", unitId);
                            cmd.ExecuteNonQuery();
                        }
                    }
                }
                DialogResult = true;
                Close();
            }
            catch (Exception ex) { MessageBox.Show("Ошибка сохранения:\n" + ex.Message); }
        }

        private void AddParameters(SqlCommand cmd, decimal price, int stock, decimal discount)
        {
            cmd.Parameters.AddWithValue("@name", NameBox.Text.Trim());
            cmd.Parameters.AddWithValue("@cat", CategoryBox.SelectedValue);
            cmd.Parameters.AddWithValue("@price", price);
            cmd.Parameters.AddWithValue("@stock", stock);
            cmd.Parameters.AddWithValue("@discount", discount);
            cmd.Parameters.AddWithValue("@description", DescriptionBox.Text.Trim());
            cmd.Parameters.AddWithValue("@photo", string.IsNullOrWhiteSpace(PhotoBox.Text) ? (object)DBNull.Value : PhotoBox.Text.Trim());
        }
    }
}