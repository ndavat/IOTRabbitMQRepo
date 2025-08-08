namespace TLM.Core.Models
{
    /// <summary>
    /// Defines the supported message formats
    /// </summary>
    public enum MessageFormat
    {
        /// <summary>
        /// Unknown or unspecified format
        /// </summary>
        Unknown = 0,

        /// <summary>
        /// JSON format
        /// </summary>
        Json = 1,

        /// <summary>
        /// Apache Avro format
        /// </summary>
        Avro = 2,

        /// <summary>
        /// Protocol Buffers format
        /// </summary>
        Protobuf = 3,

        /// <summary>
        /// XML format
        /// </summary>
        Xml = 4,

        /// <summary>
        /// Plain text format
        /// </summary>
        PlainText = 5,

        /// <summary>
        /// Binary format
        /// </summary>
        Binary = 6,

        /// <summary>
        /// CSV format
        /// </summary>
        Csv = 7
    }
}
