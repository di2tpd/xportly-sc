using QueryGetter.Models;
using QueryGetter.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using WinForms = System.Windows.Forms;

namespace QueryGetter
{
    public partial class MainWindow : Window, INotifyPropertyChanged
    {
        private ObservableCollection<QueryItem> _queries;
        private ObservableCollection<ConnectionItem> _connections;
        private OracleService _oracleService;
        private ExcelService _excelService;
        private string _outputFolder;
        private string _connectionString;

        // Parameterless constructor required by WPF XAML loader
        public MainWindow() : this(null)
        {
        }

        public MainWindow(string connectionString)
        {
            InitializeComponent();
            
            // Initialize collections first to avoid null reference issues
            _connections = new ObservableCollection<ConnectionItem>();
            _queries = new ObservableCollection<QueryItem>();
            
            LoadSettings();

            _excelService = new ExcelService();
            
            // Initialize output folder to Documents folder
            _outputFolder = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            OutputFolderTextBox.Text = _outputFolder;
            DataContext = this;
            
            // If a connection string is provided (for new window), use it
            if (!string.IsNullOrWhiteSpace(connectionString))
            {
                _connectionString = connectionString;
                ConnectionStringTextBox.Text = connectionString;
                // Find or create a connection item for this string
                if (_connections != null)
                {
                    var existingConn = _connections.FirstOrDefault(c => c.ConnectionString == connectionString);
                    if (existingConn != null)
                    {
                        ConnectionComboBox.SelectedItem = existingConn;
                    }
                }
            }
            
            LoggingService.Instance.LogActivity("Application Started", "Xportly application initialized");
            LoggingService.Instance.LogInfo($"Output folder initialized to: {_outputFolder}");
        }

        public string OutputFolder
        {
            get => _outputFolder;
            set
            {
                if (_outputFolder != value)
                {
                    _outputFolder = value;
                    OnPropertyChanged();
                    LoggingService.Instance.LogInfo($"Output folder changed to: {_outputFolder}");
                }
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            SaveSettings();
        }

        private void LoadQueryButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                LoggingService.Instance.LogActivity("Load Query", "User clicked Load Query button");
                
                var openFileDialog = new Microsoft.Win32.OpenFileDialog
                {
                    Filter = "JSON Files (*.json)|*.json|All Files (*.*)|*.*",
                    Title = "Load Query"
                };
                
                if (openFileDialog.ShowDialog() == true)
                {
                    string json = File.ReadAllText(openFileDialog.FileName);
                    var queryItem = JsonSerializer.Deserialize<QueryItem>(json);
                    
                    if (queryItem != null)
                    {
                        _queries.Add(queryItem);
                        LoggingService.Instance.LogInfo($"Query loaded: {queryItem.Name}");
                        MessageBox.Show($"Query '{queryItem.Name}' loaded successfully!", "Success", 
                            MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    else
                    {
                        MessageBox.Show("Invalid query file format.", "Error", 
                            MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            catch (Exception ex)
            {
                LoggingService.Instance.LogError("Error loading query", ex);
                MessageBox.Show($"Error loading query: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void AddQueryButton_Click(object sender, RoutedEventArgs e)
        {
            LoggingService.Instance.LogActivity("Add Query", "User clicked Add New Query button");
            var dialog = new QueryEditorDialog();
            if (dialog.ShowDialog() == true)
            {
                _queries.Add(dialog.QueryItem);
                SaveSettings(); // Auto-save after adding
                LoggingService.Instance.LogInfo($"Query added: {dialog.QueryItem.Name} | Output file: {dialog.QueryItem.OutputFileName}");
            }
            else
            {
                LoggingService.Instance.LogActivity("Add Query Cancelled", "User cancelled query addition");
            }
        }

        private void EditQueryButton_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var queryItem = button?.Tag as QueryItem;
            if (queryItem != null)
            {
                LoggingService.Instance.LogActivity("Edit Query", $"Editing query: {queryItem.Name}");
                var dialog = new QueryEditorDialog(queryItem);
                if (dialog.ShowDialog() == true)
                {
                    var index = _queries.IndexOf(queryItem);
                    _queries[index] = dialog.QueryItem;
                    SaveSettings(); // Auto-save after editing
                    LoggingService.Instance.LogInfo($"Query updated: {dialog.QueryItem.Name}");
                }
                else
                {
                    LoggingService.Instance.LogActivity("Edit Query Cancelled", $"User cancelled editing query: {queryItem.Name}");
                }
            }
        }

        private async void RunQueryButton_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var queryItem = button?.Tag as QueryItem;
            if (queryItem == null) return;

            var connectionString = ConnectionStringTextBox.Text;
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                LoggingService.Instance.LogWarning("Run Query attempted without connection string");
                MessageBox.Show("Please enter or select a connection string.", "Missing Connection", 
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                LoggingService.Instance.LogActivity("Run Query", $"Starting execution of query: {queryItem.Name}");

                // Initialize Oracle service
                _oracleService = new OracleService(connectionString);

                // Disable the button during execution
                button.IsEnabled = false;
                StatusTextBlock.Text = $"Processing query: {queryItem.Name}...";

                // Initialize Status & Progress
                await Application.Current.Dispatcher.InvokeAsync(() => {
                    queryItem.IsRunning = true;
                    queryItem.Status = "Initializing...";
                    queryItem.ProgressValue = 10;
                });

                LoggingService.Instance.LogActivity("Query Execution Started", $"Query: {queryItem.Name}");

                // STEP 1: Execute Query to Oracle
                await Application.Current.Dispatcher.InvokeAsync(() => {
                    queryItem.Status = "Executing SQL...";
                    queryItem.ProgressValue = 20;
                });

                var dataTable = await _oracleService.ExecuteQueryAsync(queryItem.QueryText, queryItem.Parameters);

                await Application.Current.Dispatcher.InvokeAsync(() => queryItem.ProgressValue = 60);

                // STEP 2: Prepare Output Folder
                var outputDirectory = !string.IsNullOrWhiteSpace(OutputFolder) && Directory.Exists(OutputFolder)
                    ? OutputFolder
                    : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);

                if (!Directory.Exists(outputDirectory))
                {
                    Directory.CreateDirectory(outputDirectory);
                }

                var outputPath = Path.Combine(outputDirectory, queryItem.OutputFileName);

                // STEP 3: Export to Excel
                await Application.Current.Dispatcher.InvokeAsync(() => {
                    queryItem.Status = "Exporting to Excel...";
                    queryItem.ProgressValue = 80;
                });

                // Run export on background thread to keep UI responsive
                await Task.Run(() => _excelService.ExportToExcel(dataTable, outputPath));

                // STEP 4: Complete
                await Application.Current.Dispatcher.InvokeAsync(() =>
                {
                    queryItem.ProgressValue = 100;
                    queryItem.Status = $"Success ({dataTable.Rows.Count} rows)";
                    queryItem.IsRunning = false;
                    StatusTextBlock.Text = $"Query '{queryItem.Name}' completed successfully.";
                });

                LoggingService.Instance.LogInfo($"Query '{queryItem.Name}' completed. File: {outputPath}");

                MessageBox.Show($"Query '{queryItem.Name}' executed successfully!\n\nRows: {dataTable.Rows.Count}\nFile: {outputPath}",
                    "Query Completed", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                LoggingService.Instance.LogError($"Error in query '{queryItem.Name}'", ex);
                await Application.Current.Dispatcher.InvokeAsync(() =>
                {
                    queryItem.Status = "Error: " + ex.Message;
                    queryItem.ProgressValue = 0;
                    queryItem.IsRunning = false;
                    StatusTextBlock.Text = $"Error executing query: {queryItem.Name}";
                });
                MessageBox.Show($"Error executing query '{queryItem.Name}':\n\n{ex.Message}", 
                    "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                button.IsEnabled = true;
            }
        }

        private void DeleteQueryButton_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            var queryItem = button?.Tag as QueryItem;
            if (queryItem != null)
            {
                LoggingService.Instance.LogActivity("Delete Query", $"User requested to delete query: {queryItem.Name}");
                var result = MessageBox.Show(
                    $"Are you sure you want to delete query '{queryItem.Name}'?",
                    "Confirm Delete",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);
                
                if (result == MessageBoxResult.Yes)
                {
                    _queries.Remove(queryItem);
                    SaveSettings(); // Auto-save after deleting
                    LoggingService.Instance.LogInfo($"Query deleted: {queryItem.Name}");
                }
                else
                {
                    LoggingService.Instance.LogActivity("Delete Query Cancelled", $"User cancelled deletion of query: {queryItem.Name}");
                }
            }
        }

        private void QueriesDataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Handle selection change if needed
        }

        private void QueriesDataGrid_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
        {
            if (e.EditAction == DataGridEditAction.Commit)
            {
                var queryItem = e.Row.Item as QueryItem;
                if (queryItem != null)
                {
                    var column = e.Column as DataGridTextColumn;
                    if (column != null)
                    {
                        var binding = column.Binding as System.Windows.Data.Binding;
                        if (binding != null && binding.Path.Path == "OutputFileName")
                        {
                            LoggingService.Instance.LogInfo($"Output file name updated for query '{queryItem.Name}': {queryItem.OutputFileName}");
                        }
                        else if (binding != null && binding.Path.Path == "Name")
                        {
                            LoggingService.Instance.LogInfo($"Query name updated: {queryItem.Name}");
                        }
                    }
                }
            }
        }

        private void BrowseFolderButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                LoggingService.Instance.LogActivity("Browse Folder", "User clicked Browse folder button");
                
                // Use Windows Forms FolderBrowserDialog for folder selection
                using (var dialog = new WinForms.FolderBrowserDialog())
                {
                    dialog.Description = "Select folder for Excel output files";
                    dialog.SelectedPath = !string.IsNullOrEmpty(OutputFolder) && Directory.Exists(OutputFolder) 
                        ? OutputFolder 
                        : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
                    
                    if (dialog.ShowDialog() == WinForms.DialogResult.OK)
                    {
                        OutputFolder = dialog.SelectedPath;
                        OutputFolderTextBox.Text = OutputFolder;
                        LoggingService.Instance.LogInfo($"Output folder selected: {OutputFolder}");
                    }
                    else
                    {
                        LoggingService.Instance.LogActivity("Browse Folder Cancelled", "User cancelled folder selection");
                    }
                }
            }
            catch (Exception ex)
            {
                LoggingService.Instance.LogError("Error browsing for folder", ex);
                MessageBox.Show($"Error selecting folder: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ConnectionComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ConnectionComboBox.SelectedItem is ConnectionItem selectedConn)
            {
                ConnectionStringTextBox.Text = selectedConn.ConnectionString;
                _connectionString = selectedConn.ConnectionString;
                SaveSettings(); // Auto-save selection
                LoggingService.Instance.LogInfo($"Connection changed to: {selectedConn.Name}");
            }
        }

        private void ManageConnectionsButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                LoggingService.Instance.LogActivity("Manage Connections", "User opened connection manager");
                
                // Ensure _connections is initialized
                if (_connections == null)
                    _connections = new ObservableCollection<ConnectionItem>();
                
                var dialog = new ConnectionManagerDialog(_connections);
                if (dialog.ShowDialog() == true)
                {
                    // Update connections from dialog
                    _connections.Clear();
                    foreach (var conn in dialog.Connections)
                    {
                        _connections.Add(conn);
                    }
                    
                    // Refresh ComboBox
                    if (ConnectionComboBox != null)
                    {
                        ConnectionComboBox.ItemsSource = null;
                        ConnectionComboBox.ItemsSource = _connections;
                        
                        // Select first connection if available
                        if (_connections.Count > 0)
                        {
                            ConnectionComboBox.SelectedIndex = 0;
                        }
                    }
                    
                    SaveSettings();
                    LoggingService.Instance.LogInfo($"Connections updated. Total: {_connections.Count}");
                    MessageBox.Show("Connections saved successfully!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                LoggingService.Instance.LogError("Error managing connections", ex);
                MessageBox.Show($"Error managing connections: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void NewWindowButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                LoggingService.Instance.LogActivity("New Window", "User requested new window");
                
                // Get connection string from current selection or text box
                string connectionString = null;
                if (ConnectionComboBox.SelectedItem is ConnectionItem selectedConn)
                {
                    connectionString = selectedConn.ConnectionString;
                }
                else if (!string.IsNullOrWhiteSpace(ConnectionStringTextBox.Text))
                {
                    connectionString = ConnectionStringTextBox.Text;
                }
                
                if (string.IsNullOrWhiteSpace(connectionString))
                {
                    MessageBox.Show("Please select or enter a connection string first.", "No Connection", 
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                
                // Open new window with the connection string
                var newWindow = new MainWindow(connectionString);
                newWindow.Show();
                LoggingService.Instance.LogInfo("New window opened with connection string");
            }
            catch (Exception ex)
            {
                LoggingService.Instance.LogError("Error opening new window", ex);
                MessageBox.Show($"Error opening new window: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SaveQueryButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var button = sender as Button;
                var queryItem = button?.Tag as QueryItem;
                if (queryItem != null)
                {
                    LoggingService.Instance.LogActivity("Save Query", $"Saving query: {queryItem.Name}");
                    
                    // Use SaveFileDialog to save query to a file
                    var saveFileDialog = new Microsoft.Win32.SaveFileDialog
                    {
                        Filter = "JSON Files (*.json)|*.json|All Files (*.*)|*.*",
                        FileName = $"{queryItem.Name}.json",
                        Title = "Save Query"
                    };
                    
                    if (saveFileDialog.ShowDialog() == true)
                    {
                        // Serialize query item to JSON
                        var options = new JsonSerializerOptions
                        {
                            WriteIndented = true
                        };
                        string json = JsonSerializer.Serialize(queryItem, options);
                        File.WriteAllText(saveFileDialog.FileName, json);
                        
                        LoggingService.Instance.LogInfo($"Query saved to: {saveFileDialog.FileName}");
                        MessageBox.Show($"Query '{queryItem.Name}' saved successfully!", "Success", 
                            MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
            }
            catch (Exception ex)
            {
                LoggingService.Instance.LogError("Error saving query", ex);
                MessageBox.Show($"Error saving query: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void TestConnectionButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                TestConnectionButton.IsEnabled = false;
                var connectionString = ConnectionStringTextBox.Text;
                if (string.IsNullOrWhiteSpace(connectionString))
                {
                    MessageBox.Show("Please enter or select a connection string.", "No Connection", 
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                
                LoggingService.Instance.LogActivity("Test Connection", "User initiated connection test");
                _oracleService = new OracleService(connectionString);

                // Actually test the connection by executing a simple query
                await _oracleService.ExecuteQueryAsync("SELECT 1 FROM DUAL", new List<ParameterItem>());
                LoggingService.Instance.LogInfo("Connection test successful");
                MessageBox.Show("Connection test successful!", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                LoggingService.Instance.LogError("Connection test failed", ex);
                MessageBox.Show($"Connection test failed: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                TestConnectionButton.IsEnabled = true;
            }
        }
        private async void RunAllButton_Click(object sender, RoutedEventArgs e)
        {
            // 1. Validasi Awal
            if (_queries.Count == 0)
            {
                LoggingService.Instance.LogWarning("Run All Queries attempted with no queries");
                MessageBox.Show("Please add at least one query to execute.", "No Queries", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var connectionString = ConnectionStringTextBox.Text;
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                LoggingService.Instance.LogWarning("Run All Queries attempted without connection string");
                MessageBox.Show("Please enter or select a connection string.", "Missing Connection", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                LoggingService.Instance.LogActivity("Run All Queries", $"Starting execution of {_queries.Count} query/queries");

                // Pastikan service database siap
                _oracleService = new OracleService(connectionString);

                RunAllButton.IsEnabled = false;
                StatusTextBlock.Text = "Processing queries...";

                // 2. Persiapkan Task untuk setiap query
                var tasks = _queries.Select(async query =>
                {
                    try
                    {
                        // Inisialisasi Status & Progress
                        await Application.Current.Dispatcher.InvokeAsync(() => {
                            query.IsRunning = true;
                            query.Status = "Initializing...";
                            query.ProgressValue = 10;
                        });

                        LoggingService.Instance.LogActivity("Query Execution Started", $"Query: {query.Name}");

                        // STEP 1: Eksekusi Query ke Oracle
                        await Application.Current.Dispatcher.InvokeAsync(() => {
                            query.Status = "Executing SQL...";
                            query.ProgressValue = 20;
                        });

                        var dataTable = await _oracleService.ExecuteQueryAsync(query.QueryText, query.Parameters);

                        await Application.Current.Dispatcher.InvokeAsync(() => query.ProgressValue = 60);

                        // STEP 2: Persiapan Folder Output
                        var outputDirectory = !string.IsNullOrWhiteSpace(OutputFolder) && Directory.Exists(OutputFolder)
                            ? OutputFolder
                            : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);

                        if (!Directory.Exists(outputDirectory))
                        {
                            Directory.CreateDirectory(outputDirectory);
                        }

                        var outputPath = Path.Combine(outputDirectory, query.OutputFileName);

                        // STEP 3: Export ke Excel
                        await Application.Current.Dispatcher.InvokeAsync(() => {
                            query.Status = "Exporting to Excel...";
                            query.ProgressValue = 80;
                        });

                        // Menjalankan export di thread terpisah agar UI tetap responsif
                        await Task.Run(() => _excelService.ExportToExcel(dataTable, outputPath));

                        // STEP 4: Selesai
                        await Application.Current.Dispatcher.InvokeAsync(() =>
                        {
                            query.ProgressValue = 100;
                            query.Status = $"Success ({dataTable.Rows.Count} rows)";
                            query.IsRunning = false;
                        });

                        LoggingService.Instance.LogInfo($"Query '{query.Name}' completed. File: {outputPath}");
                    }
                    catch (Exception ex)
                    {
                        LoggingService.Instance.LogError($"Error in query '{query.Name}'", ex);
                        await Application.Current.Dispatcher.InvokeAsync(() =>
                        {
                            query.Status = "Error: " + ex.Message;
                            query.ProgressValue = 0;
                            query.IsRunning = false;
                        });
                    }
                });

                // 3. Tunggu semua task selesai (Parallel execution)
                await Task.WhenAll(tasks);

                StatusTextBlock.Text = "All tasks finished.";
                LoggingService.Instance.LogActivity("Run All Queries Completed", "Batch execution finished");

                MessageBox.Show("All queries have been processed. Please check the status in the list.",
                                "Execution Finished", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                LoggingService.Instance.LogError("Global error in Run All Queries", ex);
                MessageBox.Show($"An unexpected error occurred: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                RunAllButton.IsEnabled = true;
            }
        }

        private void SaveSettings()
        {
            try
            {
                // Save Connections
                string connectionsJson = JsonSerializer.Serialize(_connections.ToList());
                Properties.Settings.Default.SavedConnectionsJson = connectionsJson;
                
                // Save selected connection name
                if (ConnectionComboBox.SelectedItem is ConnectionItem selectedConn)
                {
                    Properties.Settings.Default.SelectedConnectionName = selectedConn.Name;
                }
                
                // Keep old connection string for backward compatibility
                Properties.Settings.Default.SavedConnectionString = ConnectionStringTextBox.Text;

                // Save Queries (Serialize list to JSON string)
                string json = JsonSerializer.Serialize(_queries.ToList());
                Properties.Settings.Default.SavedQueriesJson = json;

                Properties.Settings.Default.Save(); // Tulis ke disk permanent
                LoggingService.Instance.LogInfo("Settings and queries saved successfully");
            }
            catch (Exception ex)
            {
                LoggingService.Instance.LogError("Failed to save settings", ex);
            }
        }

        private void SaveStateButton_Click(object sender, RoutedEventArgs e)
        {
            SaveSettings();
            MessageBox.Show("All queries and connection settings saved!", "Saved", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        private void LoadSettings()
        {
            try
            {
                // Ensure collections are initialized
                if (_connections == null)
                    _connections = new ObservableCollection<ConnectionItem>();
                if (_queries == null)
                    _queries = new ObservableCollection<QueryItem>();

                // Load connections
                string connectionsJson = Properties.Settings.Default.SavedConnectionsJson;
                if (!string.IsNullOrWhiteSpace(connectionsJson))
                {
                    try
                    {
                        var connectionsList = JsonSerializer.Deserialize<List<ConnectionItem>>(connectionsJson);
                        if (connectionsList != null)
                        {
                            _connections.Clear();
                            foreach (var conn in connectionsList)
                            {
                                _connections.Add(conn);
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        LoggingService.Instance.LogError("Error deserializing connections", ex);
                        _connections.Clear();
                    }
                }
                
                // Migrate old single connection string if exists and no connections loaded
                if (_connections.Count == 0 && !string.IsNullOrWhiteSpace(Properties.Settings.Default.SavedConnectionString))
                {
                    _connections.Add(new ConnectionItem
                    {
                        Name = "Default Connection",
                        ConnectionString = Properties.Settings.Default.SavedConnectionString
                    });
                }
                
                // Set ComboBox items source
                if (ConnectionComboBox != null)
                {
                    ConnectionComboBox.ItemsSource = _connections;
                    
                    // Select the saved connection
                    string selectedConnectionName = Properties.Settings.Default.SelectedConnectionName;
                    if (!string.IsNullOrWhiteSpace(selectedConnectionName))
                    {
                        var selectedConn = _connections.FirstOrDefault(c => c.Name == selectedConnectionName);
                        if (selectedConn != null)
                        {
                            ConnectionComboBox.SelectedItem = selectedConn;
                            if (ConnectionStringTextBox != null)
                                ConnectionStringTextBox.Text = selectedConn.ConnectionString;
                        }
                    }
                    else if (_connections.Count > 0)
                    {
                        ConnectionComboBox.SelectedIndex = 0;
                        if (ConnectionStringTextBox != null)
                            ConnectionStringTextBox.Text = _connections[0].ConnectionString;
                    }
                    else if (ConnectionStringTextBox != null)
                    {
                        ConnectionStringTextBox.Text = "Data Source=localhost:1521/XE;User Id=your_user;Password=your_password;";
                    }
                }

                // Load queries
                string json = Properties.Settings.Default.SavedQueriesJson;
                if (!string.IsNullOrWhiteSpace(json))
                {
                    try
                    {
                        var queriesList = JsonSerializer.Deserialize<List<QueryItem>>(json);
                        if (queriesList != null)
                        {
                            _queries.Clear();
                            foreach (var query in queriesList)
                            {
                                _queries.Add(query);
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        LoggingService.Instance.LogError("Error deserializing queries", ex);
                        _queries.Clear();
                    }
                }
            }
            catch (Exception ex)
            {
                if (_queries == null)
                    _queries = new ObservableCollection<QueryItem>();
                if (_connections == null)
                    _connections = new ObservableCollection<ConnectionItem>();
                LoggingService.Instance.LogError("Load failed", ex);
            }
            
            if (QueriesDataGrid != null)
                QueriesDataGrid.ItemsSource = _queries;
        }
        //private void LoadSettings()
        //{
        //    try
        //    {
        //        // Load Connection String
        //        ConnectionStringTextBox.Text = Properties.Settings.Default.SavedConnectionString;

        //        // Load Queries
        //        string json = Properties.Settings.Default.SavedQueriesJson;
        //        if (!string.IsNullOrWhiteSpace(json))
        //        {
        //            var deserializedQueries = JsonSerializer.Deserialize<List<QueryItem>>(json);
        //            _queries = new ObservableCollection<QueryItem>(deserializedQueries);
        //        }
        //        else
        //        {
        //            _queries = new ObservableCollection<QueryItem>();
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        _queries = new ObservableCollection<QueryItem>();
        //        LoggingService.Instance.LogError("Failed to load saved settings", ex);
        //    }

        //    QueriesDataGrid.ItemsSource = _queries;
        //}

        #region old code
        //private async void RunAllButton_Click(object sender, RoutedEventArgs e)
        //{
        //    if (_queries.Count == 0)
        //    {
        //        LoggingService.Instance.LogWarning("Run All Queries attempted with no queries");
        //        MessageBox.Show("Please add at least one query to execute.", "No Queries", MessageBoxButton.OK, MessageBoxImage.Warning);
        //        return;
        //    }

        //    if (string.IsNullOrWhiteSpace(ConnectionStringTextBox.Text))
        //    {
        //        LoggingService.Instance.LogWarning("Run All Queries attempted without connection string");
        //        MessageBox.Show("Please enter a connection string.", "Missing Connection", MessageBoxButton.OK, MessageBoxImage.Warning);
        //        return;
        //    }

        //    try
        //    {
        //        LoggingService.Instance.LogActivity("Run All Queries", $"Starting execution of {_queries.Count} query/queries");
        //        _oracleService = new OracleService(ConnectionStringTextBox.Text);
        //        RunAllButton.IsEnabled = false;
        //        StatusTextBlock.Text = "Running queries...";

        //        // Reset all query statuses
        //        foreach (var query in _queries)
        //        {
        //            query.IsRunning = true;
        //            query.Status = "Running...";
        //        }

        //        // Run all queries in parallel
        //        var tasks = _queries.Select(async query =>
        //        {
        //            try
        //            {
        //                LoggingService.Instance.LogActivity("Query Execution Started", $"Query: {query.Name}");
        //                await Application.Current.Dispatcher.InvokeAsync(() => query.Status = "Executing...");
        //                var dataTable = await _oracleService.ExecuteQueryAsync(query.QueryText, query.Parameters);

        //                LoggingService.Instance.LogInfo($"Query '{query.Name}' executed successfully. Rows returned: {dataTable.Rows.Count}");
        //                await Application.Current.Dispatcher.InvokeAsync(() => query.Status = "Exporting...");

        //                // Use selected output folder or default to Documents
        //                var outputDirectory = !string.IsNullOrWhiteSpace(OutputFolder) && Directory.Exists(OutputFolder)
        //                    ? OutputFolder
        //                    : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);

        //                // Ensure directory exists
        //                if (!Directory.Exists(outputDirectory))
        //                {
        //                    Directory.CreateDirectory(outputDirectory);
        //                    LoggingService.Instance.LogInfo($"Created output directory: {outputDirectory}");
        //                }

        //                var outputPath = Path.Combine(outputDirectory, query.OutputFileName);

        //                // Export on background thread
        //                await Task.Run(() => _excelService.ExportToExcel(dataTable, outputPath));

        //                LoggingService.Instance.LogInfo($"Query '{query.Name}' exported to Excel: {outputPath}");
        //                await Application.Current.Dispatcher.InvokeAsync(() =>
        //                {
        //                    query.Status = $"Completed ({dataTable.Rows.Count} rows)";
        //                    query.IsRunning = false;
        //                });
        //            }
        //            catch (Exception ex)
        //            {
        //                LoggingService.Instance.LogError($"Error executing query '{query.Name}'", ex);
        //                await Application.Current.Dispatcher.InvokeAsync(() =>
        //                {
        //                    query.Status = $"Error: {ex.Message}";
        //                    query.IsRunning = false;
        //                });
        //            }
        //        });

        //        await Task.WhenAll(tasks);

        //        LoggingService.Instance.LogActivity("Run All Queries Completed", $"All {_queries.Count} query/queries completed");
        //        StatusTextBlock.Text = "All queries completed!";

        //        var outputDirectory = !string.IsNullOrWhiteSpace(OutputFolder) && Directory.Exists(OutputFolder)
        //            ? OutputFolder
        //            : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);

        //        MessageBox.Show($"All queries have been executed. Check the output folder for the Excel files.\n\nOutput folder: {outputDirectory}", 
        //                      "Complete", MessageBoxButton.OK, MessageBoxImage.Information);
        //    }
        //    catch (Exception ex)
        //    {
        //        LoggingService.Instance.LogError("Error in Run All Queries", ex);
        //        MessageBox.Show($"Error running queries: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        //        StatusTextBlock.Text = "Error occurred";
        //    }
        //    finally
        //    {
        //        RunAllButton.IsEnabled = true;
        //    }
        //}
        #endregion old code
    }
}

