using sicxe_assembler.Exceptions;
using sicxe_assembler.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sicxe_assembler.Processors
{
    internal static class MacroProcessor
    {
        public static List<AssemblyLine> ExpandMacros(List<AssemblyLine> lines)
        {
            bool inMacro = false;
            string macroName = "";

            List<AssemblyLine> macroLines = new List<AssemblyLine>();
            List<AssemblyLine> processedLines = new List<AssemblyLine>();
            Dictionary<string, AssemblyLine[]> macros = new Dictionary<string, AssemblyLine[]>();

            foreach (AssemblyLine line in lines)
            {
                if (line.Instruction == "MACRO")
                {
                    inMacro = true;
                    macroName = line.Label;

                    if (macroName == "")
                    {
                        throw new AssemblyException("ERROR: Expected macro label.", line);
                    }
                    else if (macros.ContainsKey(macroName))
                    {
                        throw new AssemblyException("ERROR: Duplicate macro label.", line);
                    }
                }

                if (inMacro && line.Instruction != "MEND")
                {
                    macroLines.Add(line);
                }

                if (line.Instruction == "MEND")
                {
                    if (!inMacro)
                    {
                        throw new AssemblyException("ERROR: Unexpected MEND", line);
                    }

                    macros.Add(macroName, macroLines.ToArray());
                    macroLines.Clear();
                    inMacro = false;

                    continue;
                }

                if (!inMacro)
                {
                    if (macros.ContainsKey(line.Instruction))
                    {
                        line.Text = "." + line.Text;
                        line.LineType = LineType.Empty;
                        processedLines.Add(line);

                        string label = line.Label;
                        int lineCount = 0;
                        string[] macroParams = [];

                        foreach (AssemblyLine mline in macros[line.Instruction])
                        {
                            if (lineCount == 0)
                            {
                                macroParams = mline.MacroParams;
                                lineCount++;
                                continue;
                            }

                            if (mline.LineType == LineType.Empty)
                            {
                                lineCount++;
                                continue;
                            }

                            AssemblyLine xline = mline.Copy();

                            if (label != "")
                            {
                                xline.Label = label;
                                xline.Text = label + " " + xline.Text;
                                label = "";
                            }

                            // Parameter Expansion

                            for (int i = 0; i < macroParams.Length; i++)
                            {
                                if (i >= line.MacroParams.Length)
                                {
                                    throw new AssemblyException($"ERROR: Macro call expects {macroParams.Length} parameters.", line);
                                }

                                string paramName = macroParams[i];
                                string paramValue = line.MacroParams[i];

                                xline.Text = xline.Text.Replace(paramName, paramValue);
                                xline.Label = xline.Label.Replace(paramName, paramValue);
                                xline.Instruction = xline.Instruction.Replace(paramName, paramValue);
                                xline.Operand1 = xline.Operand1.Replace(paramName, paramValue);
                                xline.Operand2 = xline.Operand2.Replace(paramName, paramValue);
                            }

                            processedLines.Add(xline);
                            lineCount++;
                        }
                    }
                    else
                    {
                        processedLines.Add(line);
                    }
                }
            }

            return processedLines;
        }
    }
}
