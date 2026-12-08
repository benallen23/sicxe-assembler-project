using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sicxe_assembler.Models
{
    internal class Expression
    {
        public int Length { get; set; }
        public int Value { get; set; }
        public bool IsString { get; set; }
        public string StringVal { get; set; }
        public bool HasExternalRef { get; set; }

        public List<string> Symbols { get; set; } = new List<string>();
        public List<string> MinusSymbols { get; set; } = new List<string>();
    }
}
