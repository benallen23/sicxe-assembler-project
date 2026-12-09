using sicxe_assembler.Models;

namespace sicxe_assembler.Processors
{
    /// <summary>
    /// Re-arranges the assembly lines in a control section containing program blocks
    /// </summary>
    internal static class ProgramBlockProcessor
    {
        public static void Process(ControlSection section)
        {
            if (!section.AssemblyLines.Any(p => p.Instruction == "USE"))
            {
                return;
            }

            Dictionary<string, List<AssemblyLine>>
            blocks = new Dictionary<string, List<AssemblyLine>>();
            string currentBlock = "";

            blocks[""] = new List<AssemblyLine>();

            foreach (var line in section.AssemblyLines)
            {
                if (line.Instruction == "USE")
                {
                    currentBlock = line.Operand1;

                    if (!blocks.ContainsKey(currentBlock))
                    {
                        blocks[currentBlock] = new List<AssemblyLine>();
                    }

                    continue;
                }

                blocks[currentBlock].Add(line);
            }

            section.AssemblyLines = new List<AssemblyLine>();
            foreach (var entry in blocks.Values)
            {
                section.AssemblyLines.AddRange(entry);
            }
        }
    }
}
