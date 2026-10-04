using ClosedXML.Excel;

namespace PM_Allocator.Utilities
{
    /// <summary>
    /// Service for reading and transforming Excel files.
    /// </summary>
    public static class ExcelIo    
    {
        /// <summary>
        /// Transforms an xlsx file into a list of dictionaries where each dictionary represents a row.
        /// The first row is used as column headers (keys).
        /// </summary>
        /// <param name="filePath">Path to the xlsx file.</param>
        /// <param name="worksheetName">Optional worksheet name. Uses first worksheet if not specified.</param>
        /// <returns>List of dictionaries, each representing a row with column headers as keys.</returns>
        public static List<Dictionary<string, object?>> ToRowDictionaries(string filePath, string? worksheetName = null)
        {
            var result = new List<Dictionary<string, object?>>();

            using var workbook = new XLWorkbook(filePath);
            var worksheet = worksheetName is not null
                ? workbook.Worksheet(worksheetName)
                : workbook.Worksheets.First();

            var usedRange = worksheet.RangeUsed();
            if (usedRange is null)
                return result;

            var rows = usedRange.RowsUsed().ToList();
            if (rows.Count < 2)
                return result;

            // First row contains headers
            var headerRow = rows[0];
            var headers = headerRow.Cells()
                .Select(cell => cell.GetString())
                .ToList();

            // Process data rows
            for (int i = 1; i < rows.Count; i++)
            {
                var row = rows[i];
                var rowDict = new Dictionary<string, object?>();
                var cells = row.Cells().ToList();

                for (int j = 0; j < headers.Count; j++)
                {
                    var header = headers[j];
                    if (string.IsNullOrWhiteSpace(header))
                        continue;

                    object? value = j < cells.Count ? GetCellValue(cells[j]) : null;
                    rowDict[header] = value;
                }

                result.Add(rowDict);
            }

            return result;
        }

        /// <summary>
        /// Transforms an xlsx file into a dictionary where keys are column headers
        /// and values are lists of all values in that column.
        /// </summary>
        /// <param name="filePath">Path to the xlsx file.</param>
        /// <param name="worksheetName">Optional worksheet name. Uses first worksheet if not specified.</param>
        /// <returns>Dictionary with column headers as keys and column values as lists.</returns>
        public static Dictionary<string, List<object?>> ToColumnDictionary(string filePath, string? worksheetName = null)
        {
            var result = new Dictionary<string, List<object?>>();

            using var workbook = new XLWorkbook(filePath);
            var worksheet = worksheetName is not null
                ? workbook.Worksheet(worksheetName)
                : workbook.Worksheets.First();

            var usedRange = worksheet.RangeUsed();
            if (usedRange is null)
                return result;

            var rows = usedRange.RowsUsed().ToList();
            if (rows.Count < 1)
                return result;

            // First row contains headers
            var headerRow = rows[0];
            var headers = headerRow.Cells()
                .Select(cell => cell.GetString())
                .ToList();

            // Initialize result dictionary with empty lists
            foreach (var header in headers.Where(h => !string.IsNullOrWhiteSpace(h)))
            {
                result[header] = new List<object?>();
            }

            // Process data rows
            for (int i = 1; i < rows.Count; i++)
            {
                var row = rows[i];
                var cells = row.Cells().ToList();

                for (int j = 0; j < headers.Count; j++)
                {
                    var header = headers[j];
                    if (string.IsNullOrWhiteSpace(header))
                        continue;

                    object? value = j < cells.Count ? GetCellValue(cells[j]) : null;
                    result[header].Add(value);
                }
            }

            return result;
        }

        /// <summary>
        /// Writes a list of dictionaries to an xlsx file where each dictionary represents a row.
        /// The provided headers are used as column headers in the first row.
        /// </summary>
        /// <param name="filePath">Path to the xlsx file to create.</param>
        /// <param name="headers">List of column headers (also used as dictionary keys).</param>
        /// <param name="rows">List of dictionaries, each representing a row with column headers as keys.</param>
        /// <param name="worksheetName">Optional worksheet name. Defaults to "Sheet1" if not specified.</param>
        public static void FromRowDictionaries(string filePath, string[] headers, List<Dictionary<string, object?>> rows, string? worksheetName = null)
        {
            using var workbook = new XLWorkbook();
            WriteWorksheet(headers, rows, worksheetName, workbook);

            workbook.SaveAs(filePath);
        }

        public static void WriteWorksheet(string[] headers, List<Dictionary<string, object?>> rows, string? worksheetName, XLWorkbook workbook)
        {
            var worksheet = workbook.Worksheets.Add(worksheetName ?? "Sheet1");

            // Write headers
            for (int col = 0; col < headers.Length; col++)
            {
                worksheet.Cell(1, col + 1).Value = headers[col];
            }

            // Write data rows
            for (int rowIndex = 0; rowIndex < rows.Count; rowIndex++)
            {
                var rowDict = rows[rowIndex];
                for (int col = 0; col < headers.Length; col++)
                {
                    var header = headers[col];
                    if (rowDict.TryGetValue(header, out var value) && value is not null)
                    {
                        worksheet.Cell(rowIndex + 2, col + 1).Value = ConvertToXLCellValue(value);
                    }
                }
            }
        }

        /// <summary>
        /// Converts a CLR object to an XLCellValue for writing to a cell.
        /// </summary>
        private static XLCellValue ConvertToXLCellValue(object value)
        {
            return value switch
            {
                bool b => b,
                sbyte sb => sb,
                byte by => by,
                short s => s,
                ushort us => us,
                int i => i,
                uint ui => ui,
                long l => l,
                ulong ul => ul,
                float f => f,
                double d => d,
                decimal dec => dec,

                _ => value.ToString() ?? string.Empty
            };
        }

        /// <summary>
        /// Gets the typed value from a cell.
        /// </summary>
        private static object? GetCellValue(IXLCell cell)
        {
            if (cell.IsEmpty())
                return null;

            return cell.DataType switch
            {
                XLDataType.Boolean => cell.GetBoolean(),
                XLDataType.Number => cell.GetDouble(),
                XLDataType.DateTime => cell.GetDateTime(),
                XLDataType.TimeSpan => cell.GetTimeSpan(),
                _ => cell.GetString()
            };
        }
    }
}
