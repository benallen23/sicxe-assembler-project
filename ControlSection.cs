using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sicxe_assembler
{
    internal class ControlSection
    {
        public List<Symbol> SymbolTable = new List<Symbol>();
        public string Name { get; set; } = "PROG";
        public List<AssemblyLine> AssemblyLines { get; set; }
        public ObjectBuilder ObjectBuilder { get; set; }
        private int StartAddress = 0;

        public ControlSection()
        {
            ObjectBuilder = new ObjectBuilder();
        }

        public void SetStartAddress(int startAddress, string ProgramName)
        {
            Name = ProgramName;
            StartAddress = startAddress;
        }

        public void addBytes(int address, params byte[] bytes)
        {
            ObjectBuilder.AddObjectCode(address, bytes);
        }

        public void Finalize(int lastAddress)
        {
            ObjectBuilder.SetStartAddress(StartAddress, Name);
            ObjectBuilder.SetObjectLength(lastAddress - StartAddress); 
        }
    }
}
