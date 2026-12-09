namespace sicxe_assembler.Models
{
    /// <summary>
    /// Represents an expression
    /// </summary>
    internal class Expression
    {
        public int Length { get; set; } // # of bytes
        public int Value { get; set; } // Numeric value or symbol address
        public bool IsString { get; set; } // True if value is a string
        public string StringVal { get; set; } // Value if expression is a string
        public bool HasExternalRef { get; set; } // True if the expression references an external symbol

        public List<string> Symbols { get; set; } = new List<string>(); // List of symbols in the expression
        public List<string> MinusSymbols { get; set; } = new List<string>(); // List of symbols in the expression that are subtracted
    }
}
