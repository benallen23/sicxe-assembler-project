namespace sicxe_assembler.ObjectRecords
{
    internal class HeaderRecord
    {
        public string ProgramName { get; set; }
        public int StartAddress { get; set; }
        public int Length { get; set; }

        public override string ToString()
        {
            return "H" + (ProgramName + "      ").Substring(0, 6) + StartAddress.ToString("X6") + Length.ToString("X6");
        }
    }

}
