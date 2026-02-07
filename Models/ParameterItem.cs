namespace QueryGetter.Models
{
    public enum OracleDataType
    {
        String,
        Number,
        Date,
        DateTime
    }

    public class ParameterItem
    {
        public string Key { get; set; } = string.Empty;
        public string Value { get; set; } = string.Empty;
        public OracleDataType DataType { get; set; }
    }
} 

