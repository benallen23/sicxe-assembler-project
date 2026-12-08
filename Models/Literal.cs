using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sicxe_assembler.Models
{
    internal class Literal
    {
        public string Operand { get; set; }
        public string Label { get; set; }
        public int BlockNumber { get; set; }
        public int Address { get; set; }
        public int Length { get; set; }
        public bool IsByte { get; set; }
    }
}
