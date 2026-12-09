namespace sicxe_assembler.Models
{
    /// <summary>
    /// Represents a literal 
    /// </summary>
    internal class Literal
    {
        public string Operand { get; set; } // The literal expression, including =
        public string Label { get; set; } // Label created for the BYTE or WORD directive
        public int Address { get; set; }
        public int Length { get; set; } // Size in bytes for the value
        public bool IsByte { get; set; } // True if defined with a BYTE instruction
    }
}
