using sicxe_assembler.Exceptions;
using sicxe_assembler.Models;
using sicxe_assembler.Processors;
using System;
using System.Globalization;

namespace sicxe_assembler
{
    public class Program
    {
        static public void Main(string[] args)
        {
            String fileName = @"C:\Users\sealb\Documents\sicxe-assembler\examples\macros.txt";

            if (args != null && args.Length > 1)
            {
                fileName = args[1];
            }

            OperationTable.Initialize();
            List<AssemblyLine> readLines = null;

            try
            {
                readLines = SourceFileReader.ReadFile(fileName);
                Parser.Parse(readLines);
                readLines = MacroProcessor.ExpandMacros(readLines);
            }
            catch (AssemblyException ex)
            {
                Console.WriteLine(ex.Message);
                if (ex.Line != null)
                {
                    Console.WriteLine(ex.Line);
                }
            }      
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
            }

            string path = Path.GetDirectoryName(fileName);
            string errorMessage = "";
            AssemblyLine errorLine = null;

            foreach (var section in ControlSectionProcessor.Process(readLines))
            {
                try
                {
                    ProgramBlockProcessor.Process(section);

                    section.PassOne();
                    section.PassTwo();

                    string objectFile = Path.Combine(path, section.Name + ".o.txt");
                    section.ObjectBuilder.WriteToFile(objectFile);
                }
                catch (AssemblyException ex)
                {
                    errorMessage = ex.Message;
                    Console.WriteLine(errorMessage);
                    if (ex.Line != null)
                    {
                        Console.WriteLine(ex.Line);
                        errorLine = ex.Line;
                    }
                }
                catch (Exception ex)
                {
                    errorMessage = ex.Message;
                    Console.WriteLine(ex.Message);
                }

                string listingFile = Path.Combine(path, section.Name + ".list.txt");
                section.GenerateListing(listingFile, errorLine, errorMessage);
            }
        }
    }
}