using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sicxe_assembler.ObjectRecords
{
    internal class ExtRefRecord
    {
        public string[] Symbol { get; set; }
        public int Count { get; set; }
        public const int LIMIT = 12;

        public ExtRefRecord()
        {
            Symbol = new string[LIMIT];
            Count = 0;
        }

        public override string ToString()
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("R");

            for (int i = 0; i < Count; i++)
            {
                sb.Append((Symbol[i] + "      ").Substring(0, 6));
            }

            return sb.ToString();
        }
    }
}
