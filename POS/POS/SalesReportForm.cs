using System;
using System.Data;
using System.Windows.Forms;
using POS.DataAccess;
using System.Data.SQLite;

namespace POS
{
    public partial class SalesReportForm : Form
    {
        private RestaurantDataAccess dataAccess;
        private ReportType reportType;
        private string databasePath;

        public SalesReportForm(ReportType type)
        {
            InitializeComponent();
            reportType = type;
            databasePath = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Application.ExecutablePath), "RestaurantDB.sqlite");
            dataAccess = new RestaurantDataAccess(databasePath);

            if (reportType == ReportType.Daily)
            {
                this.Text = "Daily Sales Report";
                dtpStartDate.Value = DateTime.Today;
                dtpEndDate.Value = DateTime.Today;
            }
            else
            {
                this.Text = "Monthly Sales Report";
                dtpStartDate.Value = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
                dtpEndDate.Value = dtpStartDate.Value.AddMonths(1).AddDays(-1);
            }

            LoadReportData();
        }

        private void LoadReportData()
        {
            try
            {
                DateTime startDate = dtpStartDate.Value.Date;
                DateTime endDate = dtpEndDate.Value.Date.AddDays(1); // Include the end date

                if (reportType == ReportType.Daily)
                    LoadDailyReport(startDate, endDate);
                else
                    LoadMonthlyReport(startDate, endDate);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading report data: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadDailyReport(DateTime startDate, DateTime endDate)
        {
            // Use direct SQLite connection instead of ExecuteQuery
            using (var connection = new SQLiteConnection($"Data Source={databasePath};Version=3;"))
            {
                connection.Open();
                var command = new SQLiteCommand(@"
                    SELECT 
                        strftime('%Y-%m-%d %H:%M', o.OrderDate) AS OrderTime,
                        t.Name AS TableName,
                        m.Name AS ItemName,
                        oi.Quantity,
                        oi.Price,
                        (oi.Quantity * oi.Price) AS Total
                    FROM Orders o
                    INNER JOIN Tables t ON o.TableId = t.Id
                    INNER JOIN OrderItems oi ON o.Id = oi.OrderId
                    INNER JOIN MenuItems m ON oi.MenuItemId = m.Id
                    WHERE o.OrderDate >= @StartDate AND o.OrderDate < @EndDate
                    ORDER BY o.OrderDate", connection);
                command.Parameters.AddWithValue("@StartDate", startDate);
                command.Parameters.AddWithValue("@EndDate", endDate);

                using (var adapter = new SQLiteDataAdapter(command))
                {
                    var dataTable = new DataTable();
                    adapter.Fill(dataTable);
                    dataGridViewReport.DataSource = dataTable;

                    decimal total = 0;
                    foreach (DataRow row in dataTable.Rows)
                        total += Convert.ToDecimal(row["Total"]);

                    lblTotal.Text = $"Total Sales: {total:C}";
                }
            }
        }

        private void LoadMonthlyReport(DateTime startDate, DateTime endDate)
        {
            // Use direct SQLite connection instead of ExecuteQuery
            using (var connection = new SQLiteConnection($"Data Source={databasePath};Version=3;"))
            {
                connection.Open();
                var command = new SQLiteCommand(@"
                    SELECT 
                        strftime('%Y-%m-%d', o.OrderDate) AS OrderDate,
                        t.Name AS TableName,
                        m.Name AS ItemName,
                        SUM(oi.Quantity) AS Quantity,
                        AVG(oi.Price) AS AvgPrice,
                        SUM(oi.Quantity * oi.Price) AS Total
                    FROM Orders o
                    INNER JOIN Tables t ON o.TableId = t.Id
                    INNER JOIN OrderItems oi ON o.Id = oi.OrderId
                    INNER JOIN MenuItems m ON oi.MenuItemId = m.Id
                    WHERE o.OrderDate >= @StartDate AND o.OrderDate < @EndDate
                    GROUP BY strftime('%Y-%m-%d', o.OrderDate), t.Name, m.Name
                    ORDER BY strftime('%Y-%m-%d', o.OrderDate)", connection);
                command.Parameters.AddWithValue("@StartDate", startDate);
                command.Parameters.AddWithValue("@EndDate", endDate);

                using (var adapter = new SQLiteDataAdapter(command))
                {
                    var dataTable = new DataTable();
                    adapter.Fill(dataTable);
                    dataGridViewReport.DataSource = dataTable;

                    decimal total = 0;
                    foreach (DataRow row in dataTable.Rows)
                        total += Convert.ToDecimal(row["Total"]);

                    lblTotal.Text = $"Total Sales: {total:C}";
                }
            }
        }

        private void btnGenerate_Click(object sender, EventArgs e)
        {
            LoadReportData();
        }

        private void btnExport_Click(object sender, EventArgs e)
        {
            try
            {
                SaveFileDialog saveDialog = new SaveFileDialog
                {
                    Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*",
                    FileName = $"{reportType}Report_{DateTime.Now:yyyyMMdd}.csv"
                };

                if (saveDialog.ShowDialog() == DialogResult.OK)
                {
                    ExportToCSV(saveDialog.FileName);
                    MessageBox.Show("Report exported successfully!", "Export Complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error exporting report: {ex.Message}", "Export Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ExportToCSV(string filePath)
        {
            var dataGridView = dataGridViewReport;
            var delimiter = ",";

            using (System.IO.StreamWriter sw = new System.IO.StreamWriter(filePath))
            {
                // Write headers
                for (int i = 0; i < dataGridView.Columns.Count; i++)
                {
                    sw.Write(dataGridView.Columns[i].HeaderText);
                    if (i < dataGridView.Columns.Count - 1)
                        sw.Write(delimiter);
                }
                sw.WriteLine();

                // Write rows
                foreach (DataGridViewRow row in dataGridView.Rows)
                {
                    if (!row.IsNewRow)
                    {
                        for (int i = 0; i < dataGridView.Columns.Count; i++)
                        {
                            sw.Write($"\"{row.Cells[i].Value}\"");
                            if (i < dataGridView.Columns.Count - 1)
                                sw.Write(delimiter);
                        }
                        sw.WriteLine();
                    }
                }
            }
        }
    }
}