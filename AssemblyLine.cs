using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sicxe_assembler
{
    internal class AssemblyLine
    {
        public string Text { get; set; } = "";
        public int LineNumber { get; set; }
        public int Address { get; set; }
        public string Label { get; set; } = "";
        public string Instruction { get; set; } = "";
        public string Operand1 { get; set; } = "";
        public string Operand2 { get; set; } = "";
        public byte[] ObjectCode { get; set; } = null;
        public LineType LineType { get; set; }
    }

    public enum LineType
    {
        Empty, Directive, Instruction
    }
}
