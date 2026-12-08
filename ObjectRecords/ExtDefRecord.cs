using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sicxe_assembler.ObjectRecords
{
    internal class ExtDefRecord
    {
        public string[] Symbol { get; set; }
        public int[] Address { get; set; }
        public int Count { get; set; }
        public const int LIMIT = 6;

        public ExtDefRecord()
        {
            Symbol = new string[LIMIT];
            Address = new int[LIMIT];
            Count = 0;
        }

        public override string ToString()
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("D");

            for (int i = 0; i < Count; i++)
            {
                sb.Append((Symbol[i] + "      ").Substring(0, LIMIT));
                sb.Append(Address[i].ToString("X6"));
            }

            return sb.ToString();
        }
    }
}
