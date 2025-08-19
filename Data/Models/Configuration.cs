using SBSL.EmailFilesProcessor.Data.Enums;

namespace SBSL.EmailFilesProcessor.Data.Models
{
    public class Configuration : BaseModel
    {
        public ConfigType ConfigType { get; set; }

        public string Key { get; set; } = string.Empty;

        public string Value { get; set; } = string.Empty;

        public ConfigValueType ValueType { get; set; }

        public string Description { get; set; } = string.Empty;
    }
}
