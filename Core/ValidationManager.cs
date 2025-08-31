using ExcelDataReader;

using SBSL.EmailFilesProcessor.Core.Interfaces;
using SBSL.EmailFilesProcessor.Data.Models;
using SBSL.EmailFilesProcessor.Data.ViewModels;

namespace SBSL.EmailFilesProcessor.Core;

public class ValidationManager : IValidationManager
{
    private static readonly Dictionary<string, Type> RequiredColumns = new()
    {
        { "INVOICE NO", typeof(string) },
        { "INVOICE DATE", typeof(DateTime) },
        { "PATIENT NAME", typeof(string) },
        { "SCHEME NAME", typeof(string) },
        { "INVOICE AMOUNT", typeof(decimal) }
    };

    public async Task<ValidationResult> ValidateEmailFile(EmailFile emailFile, CancellationToken cancellationToken = default)
    {
        ValidationResult result = new ValidationResult { IsValid = true, Errors = new List<string>() };

        if (emailFile.Content == null || emailFile.Content.Length == 0)
        {
            result.IsValid = false;
            result.Errors.Add("File content is empty.");
            return result;
        }

        // Register encoding provider for ExcelDataReader
        System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);

        using MemoryStream stream = new MemoryStream(emailFile.Content);
        using IExcelDataReader reader = ExcelReaderFactory.CreateReader(stream);

        System.Data.DataSet dataSet = reader.AsDataSet();

        if (dataSet.Tables.Count == 0)
        {
            result.IsValid = false;
            result.Errors.Add("No sheets found in the Excel file.");
            return result;
        }

        System.Data.DataTable table = dataSet.Tables[0];
        List<string> columnNames = table.Columns.Cast<System.Data.DataColumn>().Select(c => c.ColumnName).ToList();

        // Check for required columns
        foreach (string required in RequiredColumns.Keys)
        {
            if (!columnNames.Contains(required))
            {
                result.IsValid = false;
                result.Errors.Add($"Missing required column: {required}");
            }
        }

        if (!result.IsValid)
        {
            return result;
        }

        // Validate each row's data type
        for (int row = 0; row < table.Rows.Count; row++)
        {
            System.Data.DataRow dataRow = table.Rows[row];
            foreach (KeyValuePair<string, Type> col in RequiredColumns)
            {
                object value = dataRow[col.Key];
                if (value == null || value == DBNull.Value)
                {
                    result.IsValid = false;
                    result.Errors.Add($"Row {row + 1}: Column '{col.Key}' is empty.");
                    continue;
                }

                // Type check
                try
                {
                    if (col.Value == typeof(int) && !int.TryParse(value.ToString(), out _))
                    {
                        throw new Exception($"{col.Key} value failed validation check Type: Int");
                    }

                    if (col.Value == typeof(decimal) && !decimal.TryParse(value.ToString(), out _))
                    {
                        throw new Exception($"{col.Key} value failed validation check Type: Decimal");
                    }

                    if (col.Value == typeof(DateTime) && !DateTime.TryParse(value.ToString(), out _))
                    {
                        throw new Exception($"{col.Key} value failed validation check Type: DateTime");
                    }

                    if (col.Value == typeof(string) && string.IsNullOrWhiteSpace(value.ToString()))
                    {
                        throw new Exception($"{col.Key} value failed validation check Type: String");
                    }
                }
                catch
                {
                    result.IsValid = false;
                    result.Errors.Add($"Row {row + 1}: Column '{col.Key}' has invalid data type. Expected {col.Value.Name}");
                }
            }
        }

        return result;
    }
}