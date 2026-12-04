using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sicxe_assembler
{
    internal class EndRecord
    {
        public int FirstAddress { get; set; }

        public override string ToString()
        {
            return "E" + FirstAddress.ToString("X6");
        }
    }
}
