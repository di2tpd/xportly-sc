using System;
using System.Data;
using System.IO;
using OfficeOpenXml;

namespace QueryGetter.Services
{
    public class ExcelService
    {
        public void ExportToExcel(DataTable dataTable, string filePath)
        {
            try
            {
                LoggingService.Instance.LogActivity("Excel Export", $"Exporting to file: {filePath}");
                ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
                
                using var package = new ExcelPackage();
                var worksheet = package.Workbook.Worksheets.Add("Query Results");

                // Write headers
                for (int col = 0; col < dataTable.Columns.Count; col++)
                {
                    worksheet.Cells[1, col + 1].Value = dataTable.Columns[col].ColumnName;
                    worksheet.Cells[1, col + 1].Style.Font.Bold = true;
                }

                // Write data
                for (int row = 0; row < dataTable.Rows.Count; row++)
                {
                    for (int col = 0; col < dataTable.Columns.Count; col++)
                    {
                        worksheet.Cells[row + 2, col + 1].Value = dataTable.Rows[row][col];
                    }
                }

                // Auto-fit columns
                worksheet.Cells[worksheet.Dimension.Address].AutoFitColumns();

                // Save file
                var fileInfo = new FileInfo(filePath);
                package.SaveAs(fileInfo);
                
                LoggingService.Instance.LogInfo($"Excel file exported successfully: {filePath} | Rows: {dataTable.Rows.Count}, Columns: {dataTable.Columns.Count}");
            }
            catch (Exception ex)
            {
                LoggingService.Instance.LogError($"Excel export failed for file: {filePath}", ex);
                throw;
            }
        }
    }
}

