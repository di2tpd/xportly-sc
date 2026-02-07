using Oracle.ManagedDataAccess.Client;
using QueryGetter.Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.Text;
using System.Threading.Tasks;

namespace QueryGetter.Services
{
    public class OracleService
    {
        private readonly string _connectionString;

        public OracleService(string connectionString)
        {
            _connectionString = connectionString;
        }
        public async Task<DataTable> ExecuteQueryAsync(string queryText, List<ParameterItem> parameters)
        {
            // Gunakan Task.Run agar tidak memblokir UI Thread
            return await Task.Run(() =>
            {
                try
                {
                    LoggingService.Instance.LogActivity("Oracle Query Execution", $"Executing query with {parameters?.Count ?? 0} parameter(s)");

                    using var connection = new OracleConnection(_connectionString);
                    connection.Open();

                    using var command = new OracleCommand(queryText, connection);
                    command.CommandType = CommandType.Text;
                    command.BindByName = true; // Sangat penting untuk Oracle

                    if (parameters != null)
                    {
                        foreach (var param in parameters)
                        {
                            // 1. Bersihkan nama parameter dari titik dua (:)
                            string paramName = param.Key.StartsWith(":") ? param.Key.Substring(1) : param.Key;

                            // 2. Buat objek OracleParameter secara eksplisit
                            OracleParameter oracleParam = new OracleParameter();
                            oracleParam.ParameterName = paramName;

                            // 3. Konversi value berdasarkan DataType yang dipilih user
                            if (string.IsNullOrWhiteSpace(param.Value))
                            {
                                oracleParam.Value = DBNull.Value;
                            }
                            else
                            {
                                switch (param.DataType)
                                {
                                    case OracleDataType.Number:
                                        if (decimal.TryParse(param.Value, out decimal num))
                                            oracleParam.Value = num;
                                        else
                                            oracleParam.Value = param.Value; // Fallback ke string jika gagal
                                        break;

                                    case OracleDataType.Date:
                                    case OracleDataType.DateTime:
                                        // Ini adalah kunci agar Oracle tidak menganggap tanggal sebagai angka/string
                                        if (DateTime.TryParse(param.Value, out DateTime dt))
                                            oracleParam.Value = dt;
                                        else
                                            throw new Exception($"Format tanggal '{param.Value}' tidak valid pada parameter {paramName}");
                                        break;

                                    default: // String
                                        oracleParam.Value = param.Value;
                                        break;
                                }
                            }

                            command.Parameters.Add(oracleParam);
                        }
                    }

                    using var adapter = new OracleDataAdapter(command);
                    var dataTable = new DataTable();
                    adapter.Fill(dataTable);

                    return dataTable;
                }
                catch (Exception ex)
                {
                    LoggingService.Instance.LogError("Oracle query execution failed", ex);
                    throw; // Re-throw agar ditangkap oleh UI (MessageBox)
                }
            });
        }
        #region old code
        //public async Task<DataTable> ExecuteQueryAsync(string queryText, Dictionary<string, object> parameters)
        //{
        //    return await Task.Run(() =>
        //    {
        //        try
        //        {
        //            LoggingService.Instance.LogActivity("Oracle Query Execution", $"Executing query with {parameters.Count} parameter(s)");

        //            using var connection = new OracleConnection(_connectionString);
        //            connection.Open();
        //            LoggingService.Instance.LogInfo("Oracle connection opened successfully");

        //            using var command = new OracleCommand(queryText, connection);
        //            command.CommandType = CommandType.Text;

        //            command.BindByName = true;

        //            // Add parameters
        //            // Oracle uses :param_name in queries, but parameter name should not include the colon
        //            var paramDetails = new StringBuilder();
        //            foreach (var param in parameters)
        //            {
        //                //var paramName = param.Key.StartsWith(":") ? param.Key.Substring(1) : param.Key;
        //                //var oracleParam = new OracleParameter(paramName, param.Value ?? DBNull.Value);
        //                //command.Parameters.Add(oracleParam);
        //                //paramDetails.Append($"{param.Key}={param.Value}; ");
        //                var paramName = param.Key.StartsWith(":") ? param.Key.Substring(1) : param.Key;

        //                // Pastikan string kosong dianggap NULL jika memang itu tujuannya di database
        //                object paramValue = param.Value;
        //                if (paramValue == null || (paramValue is string s && string.IsNullOrWhiteSpace(s)))
        //                {
        //                    paramValue = DBNull.Value;
        //                }

        //                var oracleParam = new OracleParameter(paramName, paramValue);
        //                command.Parameters.Add(oracleParam);

        //                paramDetails.Append($"{param.Key}={paramValue}; ");
        //            }

        //            if (parameters.Count > 0)
        //            {
        //                LoggingService.Instance.LogInfo($"Query parameters: {paramDetails.ToString().TrimEnd()}");
        //            }

        //            using var adapter = new OracleDataAdapter(command);
        //            var dataTable = new DataTable();
        //            adapter.Fill(dataTable);

        //            LoggingService.Instance.LogInfo($"Query executed successfully. Rows returned: {dataTable.Rows.Count}, Columns: {dataTable.Columns.Count}");

        //            return dataTable;
        //        }
        //        catch (Exception ex)
        //        {
        //            LoggingService.Instance.LogError("Oracle query execution failed", ex);
        //            throw;
        //        }
        //    });
        //}
        #endregion old code
    }
}

