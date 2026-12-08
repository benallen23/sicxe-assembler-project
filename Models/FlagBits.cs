using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sicxe_assembler.Models
{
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
