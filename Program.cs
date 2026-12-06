using System;
using System.Globalization;

namespace sicxe_assembler
{
    class Program
    {
        static void Main(string[] args)
        {
            String fileName = @"C:\Users\sealb\Documents\sicxe-assembler\examples\prog_blocks.txt";
            OperationTable.Initialize();

            var readLines = SourceFileReader.ReadFile(fileName);
            MacroProcessor.ExpandMacros(readLines);
            Parser.Parse(readLines);

            foreach (var section in ControlSectionProcessor.Process(readLines))
            {
                ProgramBlockProcessor.Process(section);

                section.PassOne();
                section.PassTwo();

                string path = Path.GetDirectoryName(fileName);
                string objectFile = Path.Combine(path, section.Name + ".o.txt");
                section.ObjectBuilder.WriteToFile(objectFile);

                string listingFile = Path.Combine(path, section.Name + ".list.txt");
                section.GenerateListing(listingFile);
            }
        }
    }
}