# Xportly

A Windows desktop application built with .NET Core 5.0 and WPF that allows you to execute multiple Oracle PL/SQL queries simultaneously and export the results to Excel files.

## Features

### Core Features
- **Multiple Query Execution**: Run multiple Oracle PL/SQL queries in parallel or execute individual queries
- **Individual Query Execution**: Run queries one at a time with dedicated Run button for each query
- **Parameter Support**: Configure and modify parameters for each query with type selection (String, Number, Date, DateTime)
- **Excel Export**: Automatically export query results to Excel files with formatted output
- **Modern GUI**: User-friendly Windows desktop interface with progress tracking
- **Real-time Status**: Monitor query execution status and progress in real-time
- **Comprehensive Logging**: All activities and errors are logged to date-based log files

### Connection Management
- **Multiple Connection Strings**: Save and manage multiple database connections
- **Connection Manager**: Easy-to-use interface to add, edit, and delete saved connections
- **Quick Connection Switching**: Switch between saved connections using a dropdown menu
- **Connection Persistence**: All connections are automatically saved and restored on application restart
- **Multi-Window Support**: Open multiple windows, each with a different database connection

### Query Management
- **Save Queries to Files**: Export individual queries as JSON files for backup and sharing
- **Load Queries from Files**: Import previously saved queries from JSON files
- **Query Persistence**: All queries are automatically saved and restored on application restart
- **SQL File Loading**: Load SQL queries directly from `.sql` files
- **Auto Parameter Detection**: Automatically detects parameters from query text

### User Experience
- **Application Icon**: Professional branding with custom application icon
- **Auto-Save**: Settings and queries are automatically saved when changed
- **Progress Indicators**: Visual progress bars and status updates for each query
- **Error Handling**: Comprehensive error messages with detailed logging

## System Requirements (For End Users)

### Minimum Requirements
- **Operating System**: Windows 10 (64-bit) or later / Windows Server 2016 or later
- **.NET Runtime**: .NET 5.0 Desktop Runtime (x64) or later
  - Download from: https://dotnet.microsoft.com/download/dotnet/5.0
  - Select "Desktop Runtime" for Windows x64
- **RAM**: 512 MB minimum (1 GB recommended)
- **Disk Space**: 100 MB free space
- **Display**: 1920 x 1080 resolution recommended (minimum 1280 x 720)
- **Network**: Access to Oracle database server (if using remote database)

### Additional Requirements
- **Oracle Database**: Access to an Oracle database instance (local or remote)
- **Oracle Client**: Oracle Managed Data Access libraries are included with the application (no separate installation needed)

## Installation for End Users

### Step 1: Install .NET 5.0 Desktop Runtime
1. Download the .NET 5.0 Desktop Runtime (x64) from:
   - https://dotnet.microsoft.com/download/dotnet/5.0
   - Look for "Desktop Runtime 5.0.x" under the "Run desktop apps" section
2. Run the installer and follow the installation wizard
3. Restart your computer if prompted

### Step 2: Install Xportly
1. Extract the Xportly application files to a folder (e.g., `C:\Program Files\Xportly`)
2. Run `Xportly.exe` from the extracted folder
3. The application will create a `Logs` folder in the same directory for log files

### Step 3: Verify Installation
- Launch the application
- You should see the main window with database connection options
- Check the `Logs` folder to confirm logging is working

## Building the Executable for Distribution

### For Developers: Creating the Distribution Package

#### Option 1: Framework-Dependent Deployment (Requires .NET Runtime)
```bash
# Build Release version
dotnet build -c Release

# Publish for distribution
dotnet publish -c Release -r win-x64 --self-contained false
```
The executable will be in: `bin\Release\net5.0-windows\win-x64\publish\`

**Note**: Users must install .NET 5.0 Desktop Runtime separately.

#### Option 2: Self-Contained Deployment (No Runtime Required)
```bash
# Build self-contained executable (larger file size, but no runtime needed)
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```
The executable will be in: `bin\Release\net5.0-windows\win-x64\publish\`

**Note**: This creates a larger executable (~70-100 MB) but includes everything needed to run.

### Distribution Package Contents
When distributing the application, include:
- `Xportly.exe` (or the entire `publish` folder contents)
- `README.md` (this file)
- Optional: Installation instructions document

### Quick Build Commands
```bash
# Framework-dependent (smaller, requires runtime)
dotnet publish -c Release -r win-x64

# Self-contained (larger, no runtime needed)
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

### Using Build Scripts (Windows)
For convenience, two batch scripts are provided:
- **build-release.bat**: Creates framework-dependent deployment (requires .NET Runtime)
- **build-standalone.bat**: Creates self-contained executable (no runtime needed)

Simply double-click the desired script to build the application.

## Development Setup (For Developers)

1. Clone or download this repository
2. Install .NET 5.0 SDK or later
3. Open the project in Visual Studio 2019 or later (or use .NET CLI)
4. Restore NuGet packages:
   ```
   dotnet restore
   ```
5. Build the project:
   ```
   dotnet build
   ```
6. Run the application:
   ```
   dotnet run
   ```

## Usage

### 1. Configure Database Connection

#### Managing Multiple Connections
- Click "Manage..." button next to the Connection dropdown to open the Connection Manager
- In the Connection Manager:
  - **Add New Connection**: Click on an empty row in the DataGrid and enter:
    - **Name**: A descriptive name for the connection (e.g., "Production DB", "Test Server")
    - **Connection String**: Your Oracle database connection string
  - **Edit Connection**: Click on any cell to modify the connection name or string
  - **Delete Connection**: Select a row and press Delete key, or use the delete button
- Click "OK" to save all connections
- Connections are automatically saved and will be available the next time you start the application

#### Using Connections
- Select a connection from the dropdown menu to switch between saved connections
- The connection string will automatically populate in the read-only text box below
- Click "Test Connection" to verify the selected connection works
- Click "New Window" to open a new application window with the current connection string

#### Connection String Format
Enter your Oracle database connection string in the format:
```
Data Source=hostname:port/service_name;User Id=username;Password=password;
```

### 2. Add Queries

- Click "Add New Query" to create a new query
- Enter:
  - **Query Name**: A descriptive name for the query
  - **PL/SQL Query**: Your Oracle PL/SQL query (use `:parameter_name` for parameters)
    - Click "Load SQL File..." to load a query from a `.sql` file
  - **Output Excel File Name**: Name for the output Excel file (e.g., `Query1_Results.xlsx`)
  - **Parameters**: Parameters are automatically detected from your query
    - **Parameter Name**: The name without the colon (e.g., `dept_id` for `:dept_id`)
    - **Type**: Select the data type (String, Number, Date, DateTime)
    - **Value**: Enter the parameter value
    - For Date/DateTime: Use format `YYYY-MM-DD` or `YYYY-MM-DD HH:MM:SS`

### 3. Manage Queries

#### Edit Queries
- Click "Edit" button next to a query to modify:
  - Query name, SQL text, output file name, and parameters

#### Save Queries to Files
- Click "Save" button next to a query to export it as a JSON file
- Choose a location and filename
- Saved queries can be shared with others or used as backups

#### Load Queries from Files
- Click "Load Query" button in the Query Management section
- Select a previously saved query JSON file
- The query will be added to your query list

#### Delete Queries
- Click "Delete" button next to a query to remove it
- Confirm the deletion when prompted

### 4. Configure Output Folder (Optional)

- By default, Excel files are saved to your Documents folder
- Click "Browse..." next to the Output Folder field to select a different location
- You can also type the folder path directly
- The output folder setting is saved automatically

### 5. Execute Queries

#### Run Individual Queries
- Click the "Run" button (blue button) next to any query in the list
- The query will execute independently
- Monitor progress with the progress bar and status updates
- A success message will show the number of rows returned and file location

#### Run All Queries
- Click "Run All Queries" to execute all queries simultaneously
- All queries run in parallel for optimal performance
- Monitor the status of each query in real-time with progress bars
- Results will be saved to the configured output folder (or Documents folder by default)
- Each query's results are saved to a separate Excel file

### 6. Multi-Window Support

- Click "New Window" button to open a new application instance
- Each window can use a different database connection
- Useful for:
  - Comparing results from different databases
  - Running queries on multiple environments simultaneously
  - Organizing queries by database or project

## Example Query

```sql
SELECT * FROM employees 
WHERE department_id = :dept_id 
AND hire_date >= :start_date
```

**Parameters:**
- `dept_id`: 10
- `start_date`: 2020-01-01

## Output

### Excel Files
Excel files are saved to the configured output folder (default: `%USERPROFILE%\Documents\`)

Each file contains:
- Column headers from the query result
- All data rows
- Auto-fitted columns for readability
- Formatted with bold headers

### Log Files
All application activities and errors are automatically logged to files in the `Logs` folder (created in the application directory).

Log file naming format: `log_file_ddmmyyyy.txt` (e.g., `log_file_25122024.txt`)

Each log file contains:
- Timestamp for each log entry
- Log level (INFO, WARNING, ERROR, ACTIVITY)
- Detailed activity information
- Complete error messages with stack traces
- Query execution details
- Database connection information
- Excel export operations

Log files are created automatically and separated by date, making it easy to track issues and maintain the application.

## Technologies Used

- **.NET Core 5.0**: Framework
- **WPF**: User interface
- **Oracle.ManagedDataAccess.Core**: Oracle database connectivity
- **EPPlus**: Excel file generation

## License

This project is provided as-is for use in your projects.

## Troubleshooting

### Application Won't Start
- **Error**: "The application requires .NET Desktop Runtime"
  - **Solution**: Install .NET 5.0 Desktop Runtime from https://dotnet.microsoft.com/download/dotnet/5.0

### Database Connection Issues
- Verify your connection string format: `Data Source=hostname:port/service_name;User Id=username;Password=password;`
- Check network connectivity to the Oracle database server
- Verify database credentials are correct
- Check firewall settings if connecting to a remote database

### Excel Files Not Created
- Check the output folder path is valid and writable
- Verify you have write permissions to the output folder
- Check the log files in the `Logs` folder for error details

### Performance Issues
- Large query results may take time to export to Excel
- Multiple simultaneous queries will use more system resources
- Check log files for detailed execution information

## Notes

- **Performance**: Queries run in parallel for optimal performance when using "Run All Queries"
- **Error Handling**: The application handles errors gracefully and displays status for each query
- **Parameter Types**: Parameter values are converted to appropriate types automatically based on the selected data type
- **Network Access**: Make sure your Oracle database is accessible from your network
- **Logging**: Log files are automatically created in the `Logs` folder for troubleshooting
- **Auto-Detection**: The application automatically detects parameters from query text
- **Auto-Save**: All settings, connections, and queries are automatically saved when changed
- **Settings Persistence**: Your connections and queries are restored when you restart the application
- **Query Sharing**: Use the Save/Load Query feature to share queries with team members
- **Multi-Environment**: Use multiple windows to work with different database environments simultaneously

