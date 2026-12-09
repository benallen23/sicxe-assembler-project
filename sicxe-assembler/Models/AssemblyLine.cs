using sicxe_assembler.Extensions;

namespace sicxe_assembler.Models
{
    /// <summary>
    /// Rrepresents a line of assembly code
    /// </summary>

    internal class AssemblyLine
    {
        public string Text { get; set; } = ""; // The entire source line
        public int LineNumber { get; set; }
        public int Address { get; set; } = -1;
        public string Label { get; set; } = "";
        public string Instruction { get; set; } = "";

        public string Operand1 { get; set; } = "";
        public string Operand2 { get; set; } = "";

        public string[] MacroParams { get; set; } = [];
        public byte[] ObjectCode { get; set; } = null;

        public LineType LineType { get; set; }

        public AssemblyLine Copy()
        {
            return new AssemblyLine()
            {
                Text = Text,
                LineNumber = LineNumber,
                Address = Address,
                Label = Label,
                Instruction = Instruction,
                Operand1 = Operand1,
                Operand2 = Operand2,
                MacroParams = MacroParams,
                LineType = LineType,
                ObjectCode = null
            };
        }

        /// <summary>
        /// Builds a listing entry for the line
        /// </summary>
        /// <returns></returns>
        public override string ToString()
        {
            string text = Text.ExpandTabs();
            string objCode = "";

            if (text.Length < 60)
            {
                text = text + new string(' ', 60 - text.Length);
            }

            if (ObjectCode != null && ObjectCode.Length > 0)
            {
                foreach (var oc in ObjectCode)
                {
                    objCode += oc.ToString("X2");
                }
            }

            string lineNumberString;
            if (LineNumber == -1)
            {
                lineNumberString = "      ";
            }
            else
            {
                lineNumberString = LineNumber.ToString("D6");
            }

            string addressString;

            if (Address == -1)
            {
                addressString = "    ";
            }
            else
            {
                addressString = Address.ToString("X4");
            }

            return lineNumberString + " " + addressString + " " + text + " " + objCode;
        }
    }

    public enum LineType
    {
        Empty, Directive, Instruction, Literal, Label
    }

}
