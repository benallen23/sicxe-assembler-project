using sicxe_assembler.Exceptions;
using sicxe_assembler.Models;

namespace sicxe_assembler.Processors
{
    /// <summary>
    /// Splits assembly lines into a list of control sections, with each section having its own list of assembly lines
    /// </summary>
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
