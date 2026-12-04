using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sicxe_assembler
{
    internal static class ControlSectionProcessor
    {
        public static List<ControlSection> Process(List<AssemblyLine> lines)
        {
            List<ControlSection> controlSections = new List<ControlSection>();
            var section = new ControlSection();
            section.AssemblyLines = lines;

            section.SymbolTable = new List<Symbol>();
            controlSections.Add(section);

            return controlSections;
        }
    }
}
