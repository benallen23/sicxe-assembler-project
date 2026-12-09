using sicxe_assembler.Models;

namespace sicxe_assembler.Processors
{
    /// <summary>
    /// Reads an assembly file and builds a list of AssemblyLines
    /// </summary>
    internal static class SourceFileReader
    {
        public static List<AssemblyLine> ReadFile(string fileName)
        {
            var assemblyLines = new List<AssemblyLine>();
            int lineNumber = 1;

            foreach (string line in File.ReadAllLines(fileName))
            {
                assemblyLines.Add(new AssemblyLine() { Text = line, LineNumber = lineNumber });
                lineNumber++;
            }

            return assemblyLines;
        }
    }
}
