namespace sicxe_assembler.Models
{
    /// <summary>
    /// Represents the addressing mode flags
    /// </summary>
    internal class FlagBits
    {
        public bool N { get; set; }
        public bool I { get; set; }
        public bool X { get; set; }
        public bool B { get; set; }
        public bool P { get; set; }
        public bool E { get; set; }

        public bool isImmediate()
        {
            return I == true && N == false;
        }
    }
}
