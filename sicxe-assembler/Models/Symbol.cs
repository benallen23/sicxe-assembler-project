namespace sicxe_assembler.Models
{
    /// <summary>
    /// Represents a symbol, or a label
    /// </summary>
    internal class Symbol
    {
        public string Label { get; set; }
        public int Address { get; set; }
        public bool IsLocation { get; set; } // True if symbol specifies an address
        public bool IsExternal { get; set; } // True if symbol references an external symbol
    }
}
