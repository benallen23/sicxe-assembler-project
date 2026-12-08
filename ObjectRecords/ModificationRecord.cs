using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace sicxe_assembler.ObjectRecords
{
    internal class ModificationRecord
    {
        public int StartAddress { get; set; }
        public int HalfByteLength { get; set; }
        public char ModificationFlag { get; set; } = '+';
        public string ExternalSymbol { get; set; } = "";

        public override string ToString()
        {
            return "M" + StartAddress.ToString("X6") + HalfByteLength.ToString("X2") + ModificationFlag.ToString() + ExternalSymbol;
        }
    }
}
