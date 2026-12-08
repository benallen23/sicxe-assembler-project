using sicxe_assembler.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sicxe_assembler.Exceptions
{
    internal class AssemblyException: Exception
    {
        public AssemblyException(string message): base(message)
        {
        }

        public AssemblyLine Line { get; }

        public AssemblyException(string message, AssemblyLine line): base(message)
        {
            Line = line; 
        }
    }
}
