using sicxe_assembler.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sicxe_assembler.Processors
{
    internal static class SourceFileReader
    {
        public static List<AssemblyLine> ReadFile(string fileName)
        {
            var assemblyLines = new List<AssemblyLine>();
            int lineNumber = 1;

            foreach (string line in File.ReadAllLines(fileName))
            {
                assemblyLines.Add(new AssemblyLine() { Text = line, LineNumber = lineNumber});
                lineNumber++;
            }

            return assemblyLines;
        }
    }
}
