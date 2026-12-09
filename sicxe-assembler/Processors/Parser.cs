using sicxe_assembler.Models;

namespace sicxe_assembler.Processors
{
    /// <summary>
    /// Parses AssemblyLine text into individual fields: Label, Instruction, etc.
    /// </summary>
    internal static class Parser
    {
        private static string[] directives = ["BYTE", "WORD", "RESB", "RESW", "START",
            "END", "BASE", "LTORG", "EQU", "ORG", "USE", "CSECT", "EXTDEF", "EXTREF"];

        public static void Parse(List<AssemblyLine> lines)
        {

            foreach (var line in lines)
            {
                if (string.IsNullOrWhiteSpace(line.Text)) // Disregard blank lines
                {
                    line.LineType = LineType.Empty;
                    continue;
                }

                if (line.Text[0] == '.') // Disregard comment lines
                {
                    line.LineType = LineType.Empty;
                    continue;
                }

                string text = line.Text;
                string[] parts;

                // Parse the label
                if (!char.IsWhiteSpace(text[0]))
                {
                    parts = Split(text); // -> [label, the rest]

                    line.Label = parts[0].ToUpper();
                    line.LineType = LineType.Label;

                    text = parts[1];
                }
                else
                {
                    text = text.TrimStart();
                    line.Label = "";
                }

                // Parse the instruction

                if (string.IsNullOrEmpty(text) || text[0] == '.' || text[0] == ';')
                {
                    continue;
                }

                parts = Split(text); // -> [instruction, the rest]
                line.Instruction = parts[0].ToUpper();

                if (directives.Contains(line.Instruction))
                {
                    line.LineType = LineType.Directive;
                }
                else
                {
                    line.LineType = LineType.Instruction;
                }

                text = parts[1];

                if (string.IsNullOrEmpty(text) || text[0] == '.' || text[0] == ';')
                {
                    continue;
                }

                // Parsing the operand

                parts = Split(text); // -> [operand, the rest]

                if (line.Instruction == "EXTREF" || line.Instruction == "EXTDEF")
                {
                    line.Operand1 = parts[0];
                }
                else
                {
                    var operandParts = parts[0].Split(",");

                    line.Operand1 = operandParts[0];
                    line.MacroParams = operandParts;

                    if (operandParts.Length > 1)
                    {
                        line.Operand2 = operandParts[1];
                    }
                }
            }
        }
        /// <summary>
        /// Splits text at the first whitespace character, returns an array containing the first word and the rest of the text 
        /// </summary>
        /// <param name="text"></param>
        /// <returns></returns>
        private static string[] Split(string text)
        {
            var parts = new string[2];
            int i = 0;
            bool quote = false;

            for (i = 0; i < text.Length; i++)
            {
                if (text[i] == '\'')
                {
                    if (!quote)
                    {
                        quote = true;
                    }
                    else
                    {
                        quote = false;
                    }
                }
                if (!quote && char.IsWhiteSpace(text[i]))
                {
                    break;
                }
            }

            parts[0] = text.Substring(0, i);

            if (i < text.Length)
            {
                parts[1] = text.Substring(i).TrimStart();
            }
            else
            {
                parts[1] = "";
            }

            return parts;
        }
    }
}
