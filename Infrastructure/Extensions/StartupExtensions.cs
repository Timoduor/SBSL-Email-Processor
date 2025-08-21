using NpgsqlTypes;

using SBSL.EmailFilesProcessor.Infrastructure.ServiceManager;

using Serilog;
using Serilog.Sinks.PostgreSQL.ColumnWriters;

namespace SBSL.EmailFilesProcessor.Infrastructure.Extensions
{
    public static class StartupExtensions
    {
        public static IDictionary<string, ColumnWriterBase> GetColumnWriterBases()
        {
            IDictionary<string, ColumnWriterBase> columnWriters = new Dictionary<string, ColumnWriterBase>
            {
                {"Message", new RenderedMessageColumnWriter(NpgsqlDbType.Text) },
                {"MessageTemplate", new MessageTemplateColumnWriter(NpgsqlDbType.Text) },
                {"LogLevel", new LevelColumnWriter(true, NpgsqlDbType.Integer) },
                {"Timestamp", new TimestampColumnWriter(NpgsqlDbType.Timestamp) },
                {"Exception", new ExceptionColumnWriter(NpgsqlDbType.Text) },
                {"LogEvent", new LogEventSerializedColumnWriter(NpgsqlDbType.Jsonb) },
                {"Properties", new PropertiesColumnWriter(NpgsqlDbType.Jsonb) },
                {"Id", new IdAutoIncrementColumnWriter() }
            };

            return columnWriters;
        }

        public static string GetLoggingFilesPath()
        {
            string logsFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                "SBSL_Emails_ETL", "logs");

            string logPathFiles = Path.Combine(logsFolder, "log_files");

            _ = Directory.CreateDirectory(logPathFiles);

            return logPathFiles;
        }

        public static void ChangeServiceStartParams()
        {
            try
            {
                LocalServiceHelper.ChangeRevoveryOption(Program.AppName,
                    ServiceRecoveryOptionHelper.RecoverAction.Restart,
                    ServiceRecoveryOptionHelper.RecoverAction.Restart,
                    ServiceRecoveryOptionHelper.RecoverAction.None);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Problem setting service to restart automatically!");
            }
        }
    }
}
