using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sicxe_assembler.ObjectRecords
{
    internal class EndRecord
    {
        public int FirstAddress { get; set; } = -1;

        public override string ToString()
        {
            if (FirstAddress == -1)
            {
                return "E";
            }

            return "E" + FirstAddress.ToString("X6");
        }
    }
}
