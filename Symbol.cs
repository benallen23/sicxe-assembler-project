using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sicxe_assembler
{
    internal class Symbol
    {
        public String Label { get; set; }
        public int Address { get; set; }
        public bool IsLocation { get; set; }
        public bool IsExternal { get; set; }
    }
}
