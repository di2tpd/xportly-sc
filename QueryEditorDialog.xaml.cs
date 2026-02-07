using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using Microsoft.Win32;
using QueryGetter.Models;
using QueryGetter.Services;

namespace QueryGetter
{
    public partial class QueryEditorDialog : Window
    {
        public QueryItem QueryItem { get; private set; }
        private ObservableCollection<ParameterItem> _parameters;

        public QueryEditorDialog(QueryItem existingQuery = null)
        {
            InitializeComponent();

            if (existingQuery != null)
            {
                LoggingService.Instance.LogActivity("Query Editor Opened", $"Editing existing query: {existingQuery.Name}");

                // Deep Copy agar jika user klik "Cancel", data asli tidak berubah
                QueryItem = new QueryItem
                {
                    Name = existingQuery.Name,
                    QueryText = existingQuery.QueryText,
                    OutputFileName = existingQuery.OutputFileName,
                    // Copy list parameter dengan tipe datanya
                    Parameters = existingQuery.Parameters.Select(p => new ParameterItem
                    {
                        Key = p.Key,
                        Value = p.Value,
                        DataType = p.DataType
                    }).ToList()
                };
            }
            else
            {
                LoggingService.Instance.LogActivity("Query Editor Opened", "Creating new query");
                QueryItem = new QueryItem
                {
                    Name = "New Query",
                    QueryText = "SELECT * FROM your_table WHERE column = :param1",
                    OutputFileName = "QueryResults.xlsx",
                    Parameters = new List<ParameterItem>()
                };
            }

            // Inisialisasi koleksi parameter untuk DataGrid
            _parameters = new ObservableCollection<ParameterItem>(QueryItem.Parameters);
            ParametersDataGrid.ItemsSource = _parameters;

            DataContext = this;

            // Auto-detect parameters dari teks query awal
            DetectAndAddParameters(QueryItem.QueryText);
        }

        private void LoadSqlFileButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var openFileDialog = new OpenFileDialog
                {
                    Filter = "SQL Files (*.sql)|*.sql|All Files (*.*)|*.*",
                    Title = "Select SQL File"
                };

                if (openFileDialog.ShowDialog() == true)
                {
                    var sqlContent = File.ReadAllText(openFileDialog.FileName);
                    QueryTextBox.Text = sqlContent;
                    DetectAndAddParameters(sqlContent);

                    if (string.IsNullOrWhiteSpace(OutputFileNameTextBox.Text) || OutputFileNameTextBox.Text == "QueryResults.xlsx")
                    {
                        var fileName = Path.GetFileNameWithoutExtension(openFileDialog.FileName);
                        OutputFileNameTextBox.Text = $"{fileName}_Results.xlsx";
                    }
                }
            }
            catch (Exception ex)
            {
                LoggingService.Instance.LogError("Error loading SQL file", ex);
                MessageBox.Show($"Error: {ex.Message}");
            }
        }

        private void QueryTextBox_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            DetectAndAddParameters(QueryTextBox.Text);
        }

        private void DetectAndAddParameters(string queryText)
        {
            if (string.IsNullOrWhiteSpace(queryText)) return;

            try
            {
                // Bersihkan komentar agar tidak mendeteksi parameter "palsu"
                string cleanQuery = Regex.Replace(queryText, @"/\*.*?\*/", string.Empty, RegexOptions.Singleline);
                cleanQuery = Regex.Replace(cleanQuery, @"--.*", string.Empty);

                var parameterPattern = @":([a-zA-Z_][a-zA-Z0-9_]*)";
                var matches = Regex.Matches(cleanQuery, parameterPattern);

                var detectedKeys = new HashSet<string>();
                foreach (Match match in matches)
                {
                    detectedKeys.Add(match.Groups[1].Value);
                }

                // 1. Tambah yang baru (Default ke String)
                foreach (var key in detectedKeys)
                {
                    if (!_parameters.Any(p => p.Key == key))
                    {
                        _parameters.Add(new ParameterItem
                        {
                            Key = key,
                            Value = string.Empty,
                            DataType = OracleDataType.String // Default tipe data
                        });
                    }
                }

                // 2. Hapus yang sudah tidak ada di query
                var toRemove = _parameters.Where(p => !detectedKeys.Contains(p.Key)).ToList();
                foreach (var p in toRemove) _parameters.Remove(p);
            }
            catch (Exception ex) { /* Silent fail for regex */ }
        }

        private void OkButton_Click(object sender, RoutedEventArgs e)
        {
            // Validasi Sederhana
            if (string.IsNullOrWhiteSpace(QueryNameTextBox.Text))
            {
                MessageBox.Show("Please enter a query name.");
                return;
            }

            // Simpan perubahan kembali ke model QueryItem
            QueryItem.Name = QueryNameTextBox.Text;
            QueryItem.QueryText = QueryTextBox.Text;
            QueryItem.OutputFileName = OutputFileNameTextBox.Text;

            // Simpan list parameter (termasuk DataType yang dipilih user di UI)
            QueryItem.Parameters = _parameters.ToList();

            LoggingService.Instance.LogInfo($"Query '{QueryItem.Name}' updated with {_parameters.Count} parameters.");

            DialogResult = true;
            Close();
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
#region old code
//using System;
//using System.Collections.Generic;
//using System.Collections.ObjectModel;
//using System.IO;
//using System.Linq;
//using System.Text;
//using System.Text.RegularExpressions;
//using System.Windows;
//using Microsoft.Win32;
//using QueryGetter.Models;
//using QueryGetter.Services;

//namespace QueryGetter
//{
//    public partial class QueryEditorDialog : Window
//    {
//        public QueryItem QueryItem { get; private set; }
//        private ObservableCollection<ParameterItem> _parameters;

//        public QueryEditorDialog(QueryItem existingQuery = null)
//        {
//            InitializeComponent();

//            if (existingQuery != null)
//            {
//                LoggingService.Instance.LogActivity("Query Editor Opened", $"Editing existing query: {existingQuery.Name}");
//                QueryItem = new QueryItem
//                {
//                    Name = existingQuery.Name,
//                    QueryText = existingQuery.QueryText,
//                    OutputFileName = existingQuery.OutputFileName,
//                    Parameters = new Dictionary<string, object>(existingQuery.Parameters)
//                };
//            }
//            else
//            {
//                LoggingService.Instance.LogActivity("Query Editor Opened", "Creating new query");
//                QueryItem = new QueryItem
//                {
//                    Name = "New Query",
//                    QueryText = "SELECT * FROM your_table WHERE column = :param1",
//                    OutputFileName = "QueryResults.xlsx",
//                    //Parameters = new Dictionary<string, object>()
//                    Parameters = new List<ParameterItem>()
//                };
//            }

//            DataContext = this;
//            LoadParameters();

//            // Auto-detect parameters from initial query text
//            DetectAndAddParameters(QueryItem.QueryText);
//        }

//        private void LoadParameters()
//        {
//            _parameters = new ObservableCollection<ParameterItem>(
//                QueryItem.Parameters.Select(p => 
//                    new ParameterItem 
//                    { 
//                        Key = p.Key.StartsWith(":") ? p.Key.Substring(1) : p.Key, 
//                        Value = p.Value?.ToString() ?? string.Empty 
//                    }));
//            ParametersDataGrid.ItemsSource = _parameters;
//        }

//        private void LoadSqlFileButton_Click(object sender, RoutedEventArgs e)
//        {
//            try
//            {
//                LoggingService.Instance.LogActivity("Load SQL File", "User clicked Load SQL File button");

//                var openFileDialog = new OpenFileDialog
//                {
//                    Filter = "SQL Files (*.sql)|*.sql|All Files (*.*)|*.*",
//                    Title = "Select SQL File to Load"
//                };

//                if (openFileDialog.ShowDialog() == true)
//                {
//                    var filePath = openFileDialog.FileName;
//                    LoggingService.Instance.LogInfo($"Loading SQL file: {filePath}");

//                    var sqlContent = File.ReadAllText(filePath);
//                    QueryTextBox.Text = sqlContent;
//                    QueryItem.QueryText = sqlContent;

//                    // Auto-detect parameters from loaded SQL
//                    DetectAndAddParameters(sqlContent);

//                    // Suggest file name based on SQL file name
//                    if (string.IsNullOrWhiteSpace(OutputFileNameTextBox.Text) || 
//                        OutputFileNameTextBox.Text == "QueryResults.xlsx")
//                    {
//                        var fileName = Path.GetFileNameWithoutExtension(filePath);
//                        OutputFileNameTextBox.Text = $"{fileName}_Results.xlsx";
//                    }

//                    LoggingService.Instance.LogInfo($"SQL file loaded successfully. Parameters detected: {_parameters.Count}");
//                }
//                else
//                {
//                    LoggingService.Instance.LogActivity("Load SQL File Cancelled", "User cancelled file selection");
//                }
//            }
//            catch (Exception ex)
//            {
//                LoggingService.Instance.LogError("Error loading SQL file", ex);
//                MessageBox.Show($"Error loading SQL file: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
//            }
//        }

//        private void QueryTextBox_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
//        {
//            // Auto-detect parameters when query text changes
//            var queryText = QueryTextBox.Text;
//            if (!string.IsNullOrWhiteSpace(queryText))
//            {
//                DetectAndAddParameters(queryText);
//            }
//        }

//        private void DetectAndAddParameters(string queryText)
//        {
//            if (string.IsNullOrWhiteSpace(queryText))
//                return;

//            try
//            {
//                // Pattern to match Oracle parameters: :parameter_name
//                // Matches : followed by letters, numbers, or underscores
//                var parameterPattern = @":([a-zA-Z_][a-zA-Z0-9_]*)";
//                var matches = Regex.Matches(queryText, parameterPattern);

//                if (matches.Count > 0)
//                {
//                    var detectedParams = new HashSet<string>();
//                    foreach (Match match in matches)
//                    {
//                        if (match.Groups.Count > 1)
//                        {
//                            var paramName = match.Groups[1].Value; // Get parameter name without colon
//                            detectedParams.Add(paramName);
//                        }
//                    }

//                    // Add new parameters that don't exist yet
//                    var existingParamNames = new HashSet<string>(_parameters.Select(p => p.Key));

//                    foreach (var paramName in detectedParams)
//                    {
//                        if (!existingParamNames.Contains(paramName))
//                        {
//                            _parameters.Add(new ParameterItem 
//                            { 
//                                Key = paramName, 
//                                Value = string.Empty 
//                            });
//                            LoggingService.Instance.LogInfo($"Auto-detected parameter: {paramName}");
//                        }
//                    }

//                    // Remove parameters that are no longer in the query
//                    var paramsToRemove = _parameters
//                        .Where(p => !string.IsNullOrWhiteSpace(p.Key) && !detectedParams.Contains(p.Key))
//                        .ToList();

//                    foreach (var param in paramsToRemove)
//                    {
//                        _parameters.Remove(param);
//                        LoggingService.Instance.LogInfo($"Removed parameter no longer in query: {param.Key}");
//                    }
//                }
//            }
//            catch (Exception ex)
//            {
//                LoggingService.Instance.LogError("Error detecting parameters from query", ex);
//            }
//        }

//        private void OkButton_Click(object sender, RoutedEventArgs e)
//        {
//            // Validate inputs
//            if (string.IsNullOrWhiteSpace(QueryNameTextBox.Text))
//            {
//                LoggingService.Instance.LogWarning("Query validation failed: Query name is empty");
//                MessageBox.Show("Please enter a query name.", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
//                return;
//            }

//            if (string.IsNullOrWhiteSpace(QueryTextBox.Text))
//            {
//                LoggingService.Instance.LogWarning("Query validation failed: Query text is empty");
//                MessageBox.Show("Please enter a query.", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
//                return;
//            }

//            if (string.IsNullOrWhiteSpace(OutputFileNameTextBox.Text))
//            {
//                LoggingService.Instance.LogWarning("Query validation failed: Output file name is empty");
//                MessageBox.Show("Please enter an output file name.", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Warning);
//                return;
//            }

//            // Update query item
//            QueryItem.Name = QueryNameTextBox.Text;
//            QueryItem.QueryText = QueryTextBox.Text;
//            QueryItem.OutputFileName = OutputFileNameTextBox.Text;

//            // Update parameters
//            // Ensure parameter names start with : for Oracle
//            QueryItem.Parameters.Clear();
//            var paramDetails = new StringBuilder();
//            foreach (var item in _parameters)
//            {
//                if (!string.IsNullOrWhiteSpace(item.Key))
//                {
//                    //var paramName = item.Key.StartsWith(":") ? item.Key : ":" + item.Key;
//                    //QueryItem.Parameters[paramName] = item.Value;
//                    //paramDetails.Append($"{paramName}={item.Value}; ");
//                    string cleanKey = item.Key.StartsWith(":") ? item.Key.Substring(1) : item.Key;
//                    QueryItem.Parameters[cleanKey] = item.Value;
//                }
//            }

//            var paramInfo = paramDetails.Length > 0 ? paramDetails.ToString().TrimEnd() : "No parameters";
//            LoggingService.Instance.LogInfo($"Query saved: {QueryItem.Name} | Output: {QueryItem.OutputFileName} | Parameters: {paramInfo}");

//            DialogResult = true;
//            Close();
//        }

//        private void CancelButton_Click(object sender, RoutedEventArgs e)
//        {
//            LoggingService.Instance.LogActivity("Query Editor Cancelled", "User cancelled query editor");
//            DialogResult = false;
//            Close();
//        }
//    }
//}
#endregion old code