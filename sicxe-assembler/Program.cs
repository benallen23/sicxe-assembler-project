using sicxe_assembler.Exceptions;
using sicxe_assembler.Models;
using sicxe_assembler.Processors;

namespace sicxe_assembler
{
    // sicxe-assembler lines of code: 2155
    // AssemblerGUI lines of code   :  331
    // Total lines of code          : 2486

    public class Program
    {
        // Actions for GUI
        public static Action<string, string> OnError { get; set; } = DisplayError; // Called to display errors
        public static Action<string> OnFileOutput { get; set; } = FileOutput; // Called for each file output

        // Handlers for when running from command line
        private static void FileOutput(string path) { }
        private static void DisplayError(string message, string lineText)
        {
            Console.WriteLine(message);

            if (!String.IsNullOrEmpty(lineText))
            {
                Console.WriteLine(lineText);
            }
        }

        static public void Main(string[] args)
        {
            // String fileName = @"C:\Users\sealb\Documents\sicxe-assembler\examples\macros.txt";
            String fileName = "";

            // Parse command line arguments
            if (args != null && args.Length > 0)
            {
                fileName = args[0];
                if (args.Length > 1)
                {
                    if (args[1] == "-BaseBeforePC")
                    {
                        ControlSection.BaseBeforePC = true;
                    }
                }
            }

            // Loading assembly file -> Parses -> Expands macros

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
                OnError(ex.Message, ex.Line?.ToString());
            }
            catch (Exception ex)
            {
                OnError(ex.Message, null);
            }

            string path = Path.GetDirectoryName(fileName);
            string errorMessage = "";
            AssemblyLine errorLine = null;

            // Process as control seections

            foreach (var section in ControlSectionProcessor.Process(readLines))
            {
                try
                {
                    ProgramBlockProcessor.Process(section);

                    section.PassOne();
                    section.PassTwo();

                    string objectFile = Path.Combine(path, section.Name + ".o.txt");
                    section.ObjectBuilder.WriteToFile(objectFile);

                    OnFileOutput(objectFile);
                }
                catch (AssemblyException ex)
                {
                    errorMessage = ex.Message;
                    OnError(ex.Message, ex.Line?.ToString());

                    if (ex.Line != null)
                    {
                        errorLine = ex.Line;
                    }
                }
                catch (Exception ex)
                {
                    errorMessage = ex.Message;
                    OnError(ex.Message, null);
                }

                // Outputting listing file

                string listingFile = Path.Combine(path, section.Name + ".list.txt");
                section.GenerateListing(listingFile, errorLine, errorMessage);
                OnFileOutput(listingFile);
            }
        }
    }
}