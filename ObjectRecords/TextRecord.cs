using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sicxe_assembler.ObjectRecords
{
    internal class TextRecord
    {
        public int Address { get; set; }
        public int Length { get; set; }
        public byte[] Bytes { get; set; }

        public TextRecord()
        {
            Bytes = new byte[30];
            Length = 0;
        }

        public override string ToString()
        {
            var sb = new StringBuilder();
            sb.Append('T');
            sb.Append(Address.ToString("X6"));
            int recordLength = Length;
            sb.Append(recordLength.ToString("X2"));

            for (int i = 0; i < Length; i++)
            {
                byte b = Bytes[i];
                sb.Append(b.ToString("X2"));
            }
            
            return sb.ToString();
        }
    }
}
