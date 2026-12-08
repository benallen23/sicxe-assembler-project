using sicxe_assembler.Exceptions;
using sicxe_assembler.Models;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sicxe_assembler.Processors
{
    internal static class ControlSectionProcessor
    {

        private static List<ControlSection> controlSections = null;

        public static List<ControlSection> Process(List<AssemblyLine> lines)
        {
            controlSections = new List<ControlSection>();
            var section = new ControlSection(false);
            controlSections.Add(section);

            if (!lines.Any(p => p.Instruction == "CSECT"))
            {
                // No control sections
                section.AssemblyLines = lines;
                return controlSections;
            }
            var sectionLines = new List<AssemblyLine>();

            foreach (var line in lines)
            {
                if (line.Instruction == "CSECT")
                {
                    if (line.Label.Length < 1 || line.Label.Length > 6)
                    {
                        throw new AssemblyException("ERROR: CSECT requires a label of 1 to 6 characters");
                    }

                    section = new ControlSection(true);
                    controlSections.Add(section);
                    section.Name = line.Label;
                }

                section.AssemblyLines.Add(line);
            }

            return controlSections;
        }
        
        public static ControlSection FirstControlSection()
        {
            return controlSections[0];
        }
    }
}
