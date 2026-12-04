using System;
using System.Globalization;

namespace sicxe_assembler
{
    class Program
    {
        static void Main(string[] args)
        {
            String fileName = @"C:\Users\sealb\Documents\sicxe-assembler\examples\basic.txt";
            OperationTable.Initialize();

            var readLines = SourceFileReader.ReadFile(fileName);
            MacroProcessor.ExpandMacros(readLines);
            Parser.Parse(readLines);

            foreach (var section in ControlSectionProcessor.Process(readLines))
            {
                ProgramBlockProcessor.Process(section);

                PassOne(section);
                PassTwo(section);

                string path = Path.GetDirectoryName(fileName);
                string objectFile = Path.Combine(path, section.Name + ".o.txt");
                section.ObjectBuilder.WriteToFile(objectFile);
            }

            //foreach (var symbol in symbolTable)
            //{
            //    Console.WriteLine($"{symbol.Address} .. {symbol.Label}");
            //}
        }

        static private void PassOne(ControlSection section)
        {
            int locCtr = 0;

            foreach (var line in section.AssemblyLines)
            {
                if (line.Instruction == "START")
                {
                    if (line.Label != "")
                    {
                        section.Name = line.Label;
                    }

                    if (line.Operand1 != "")
                    {
                        if (!int.TryParse(line.Operand1, out locCtr))
                        {
                            throw new Exception("Error: Invalid address given for START");
                        }
                    }
                    else
                    {
                        throw new Exception("Error: Invalid address given for START");
                    }

                    section.SetStartAddress(locCtr, section.Name);
                }

                if (line.Label != "")
                {
                    Symbol symbol = new Symbol();
                    symbol.Label = line.Label;
                    symbol.Address = locCtr;

                    section.SymbolTable.Add(symbol);
                }

                if (line.Instruction == "")
                {
                    continue;
                }

                if (line.Instruction[0] == '+')
                {
                    locCtr += 4;
                    continue;
                }

                if (OperationTable.OpTable.TryGetValue(line.Instruction, out var op))
                {
                    locCtr += op[1];
                }
                else
                {
                    switch (line.Instruction)
                    {
                        case "WORD":
                            locCtr += 3;
                            break;
                        case "BYTE":
                            if (line.Operand1.StartsWith("C'"))
                            {
                                locCtr += line.Operand1.Length - 3;
                            }
                            else
                            {
                                locCtr += 1;
                            }
                            break;
                        case "RESW":
                            int numWords;

                            if (int.TryParse(line.Operand1, out numWords))
                            {
                                locCtr += numWords * 3;
                            }
                            else
                            {
                                throw new Exception("Error: Operand of RESW must be numeric ");
                            }
                            break;
                        case "RESB":
                            int numBytes;

                            if (int.TryParse(line.Operand1, out numBytes))
                            {
                                locCtr += numBytes;
                            }
                            else
                            {
                                throw new Exception("Error: Operand of RESB must be numeric ");
                            }
                            break;
                    }

                }
            }
        }

        static private void PassTwo(ControlSection section)
        {
            int locCtr = 0;
            bool format4 = false;
            int baseValue = -1;

            foreach (var line in section.AssemblyLines)
            {
                if (line.Instruction == "START")
                {
                    if (line.Operand1 != "")
                    {
                        if (!int.TryParse(line.Operand1, out locCtr))
                        {
                            throw new Exception("Error: Invalid address given for START");
                        }
                    }
                    else
                    {
                        throw new Exception("Error: Invalid address given for START");
                    }
                    continue;
                }
                else if (line.Instruction == "BASE")
                {
                    if (String.IsNullOrEmpty(line.Operand1))
                    {
                        throw new Exception("Error: Empty operand in BASE.");
                    }
                    else
                    {
                        baseValue = getSymbol(line.Operand1, section);
                    }
                    continue;
                }
                else if (line.Instruction == "NOBASE")
                {
                    baseValue = -1;
                    continue;
                }

                if (line.Instruction == "")
                {
                    continue;
                }

                if (line.Instruction[0] == '+')
                {
                    format4 = true;
                    line.Instruction = line.Instruction.Substring(1);
                }
                else
                {
                    format4 = false;
                }

                if (OperationTable.OpTable.TryGetValue(line.Instruction, out var op))
                {
                    switch (op[1])
                    {
                        case 1:
                            line.ObjectCode = new byte[1] { op[0] };
                            line.Address = locCtr;

                            section.addBytes(locCtr, op[0]);
                            locCtr += 1;
                            break;
                        case 2:
                            formatTwo(locCtr, op[0], line, section);
                            locCtr += 2;
                            break;
                        case 3:
                            if (format4)
                            {
                                formatFour(locCtr, op[0], line, baseValue, section);
                                locCtr += 4;
                            }
                            else
                            {
                                formatThree(locCtr, op[0], line, baseValue, section);
                                locCtr += 3;
                            }
                            break;
                    }

                }
                else
                {
                    switch (line.Instruction)
                    {
                        // TODO: Add bytes to text record for these
                        case "WORD":
                            locCtr += 3;
                            break;
                        case "BYTE":
                            if (line.Operand1.StartsWith("C'"))
                            {
                                locCtr += line.Operand1.Length - 3;
                            }
                            else
                            {
                                locCtr += 1;
                            }
                            break;
                        case "RESW":
                            int numWords;

                            if (int.TryParse(line.Operand1, out numWords))
                            {
                                locCtr += numWords * 3;
                            }
                            else
                            {
                                throw new Exception("Error: Operand of RESW must be numeric ");
                            }
                            break;
                        case "RESB":
                            int numBytes;

                            if (int.TryParse(line.Operand1, out numBytes))
                            {
                                locCtr += numBytes;
                            }
                            else
                            {
                                throw new Exception("Error: Operand of RESB must be numeric ");
                            }
                            break;
                    }
                }
            }

            section.Finalize(locCtr);
        }

        static private void formatTwo(int locCtr, byte opCode, AssemblyLine line, ControlSection section)
        {
            switch (line.Instruction) {
                case "SVC":
                    if (line.Operand2 != "")
                    {
                        throw new Exception("SVC requires one operand.");
                    }

                    if (byte.TryParse(line.Operand1, out byte op1))
                    {
                        op1 &= 0b1111; // Limits to bits 1-4
                        op1 = (byte)(op1 << 4); // Shifts 4 bits left

                        line.ObjectCode = new byte[2] { opCode, op1 };
                        line.Address = locCtr;

                        section.addBytes(locCtr, opCode, op1);
                    }
                    else
                    {
                        throw new Exception("Invalid operand.");
                    }
                    break;
                case "TIXR":
                case "CLEAR":
                    op1 = getRegister(line.Operand1);
                    op1 = (byte)(op1 << 4); // Shifts 4 bits left

                    line.ObjectCode = new byte[2] { opCode, op1 };
                    line.Address = locCtr;

                    section.addBytes(locCtr, opCode, op1);
                    break;
                case "SHIFTL":
                case "SHIFTR":
                    op1 = getRegister(line.Operand1);

                    if (byte.TryParse(line.Operand2, out byte op2))
                    {
                        op1 = (byte)(op1 << 4); // Shifts 4 bits left
                        op2 &= 0b1111; // Limits to bits 1-4
                        op1 |= op2;

                        line.ObjectCode = new byte[2] { opCode, op1 };
                        line.Address = locCtr;

                        section.addBytes(locCtr, opCode, (byte)(op1));
                    }
                    else
                    {
                        throw new Exception("Invalid operand.");
                    }
                    break;
                default:
                    op1 = getRegister(line.Operand1);
                    op2 = getRegister(line.Operand2);

                    op1 = (byte)(op1 << 4); // Shifts 4 bits left
                    op2 &= 0b1111; // Limits to bits 1-4
                    op1 |= op2;

                    line.ObjectCode = new byte[2] { opCode, op1 };
                    line.Address = locCtr;

                    section.addBytes(locCtr, opCode, (byte)(op1));
                    break;
            }
        }

        static private void formatThree(int locCtr, byte opCode, AssemblyLine line, int baseValue, ControlSection section)
        {
            FlagBits bits = new FlagBits();
            String op1 = line.Operand1;
            int disp = 0;

            if (line.Instruction == "RSUB")
            {
                line.ObjectCode = new byte[3] { 0x4c, 0, 0 };
                line.Address = locCtr;

                section.addBytes(locCtr, line.ObjectCode);

                return;
            }

            if (String.IsNullOrEmpty(op1)) {
                throw new Exception("Missing operands.");
            }

            if (line.Operand2 == "X")
            {
                bits.X = true;
            }
            else if (!String.IsNullOrEmpty(line.Operand2))
            {
                throw new Exception("Invalid operand.");
            }

            if (op1[0] == '#')
            {
                bits.I = true;
                op1 = op1.Substring(1);
            }
            else if (op1[0] == '@')
            {
                bits.N = true;
                op1 = op1.Substring(1);
            }
            else
            {
                bits.N = true;
                bits.I = true;
            }

            int opVal = getOpValue(op1, section);

            if (bits.isImmediate()) {
                disp = opVal;
            }
            else
            {
                if (baseValue != -1)
                {
                    disp = opVal - baseValue;
                    if (disp <= 4096 && disp >= 0)
                    {
                        bits.B = true;
                    }
                }

                if (bits.B == false)
                {
                    disp = opVal - (locCtr + 3);
                    if (disp <= 2047 && disp >= -2048)
                    {
                        bits.P = true;
                    }
                    else
                    {
                        throw new Exception("Displacement out of range.");
                    }
                }
            }

            int byte1 = opCode;
            int byte2;
            int byte3;

            if (bits.N == true)
            {
                byte1 = byte1 | 0b0000_0010;
            }

            if (bits.I == true)
            {
                byte1 = byte1 | 0b0000_0001;
            }

            byte2 = disp >> 8;
            byte2 = byte2 & 0b1111;
            byte3 = disp & 0b11111111;
            
            if (bits.X == true)
            {
                byte2 = byte2 | 0b10000000;
            }

            if (bits.B == true)
            {
                byte2 = byte2 | 0b01000000;
            }

            if (bits.P == true)
            {
                byte2 = byte2 | 0b00100000;
            }

            line.ObjectCode = new byte[3] { (byte)byte1, (byte)byte2, (byte)byte3 };
            line.Address = locCtr;

            section.addBytes(locCtr, line.ObjectCode);
        }

        static private void formatFour(int locCtr, byte opCode, AssemblyLine line, int baseValue, ControlSection section)
        {
            FlagBits bits = new FlagBits();
            String op1 = line.Operand1;
            int disp = 0;

            if (line.Instruction == "RSUB")
            {
                line.ObjectCode = new byte[4] { 0x4c, 0, 0, 0 };
                line.Address = locCtr;

                section.addBytes(locCtr, line.ObjectCode);
                return;
            }

            bits.E = true;

            if (String.IsNullOrEmpty(op1))
            {
                throw new Exception("Missing operands.");
            }

            if (line.Operand2 == "X")
            {
                bits.X = true;
            }
            else if (!String.IsNullOrEmpty(line.Operand2))
            {
                throw new Exception("Invalid operand.");
            }

            if (op1[0] == '#')
            {
                bits.I = true;
                op1 = op1.Substring(1);
            }
            else if (op1[0] == '@')
            {
                bits.N = true;
                op1 = op1.Substring(1);
            }
            else
            {
                bits.N = true;
                bits.I = true;

            }

            int opVal = getOpValue(op1, section);

            disp = opVal;

            int byte1 = opCode;
            int byte2;
            int byte3;
            int byte4;

            if (bits.N == true)
            {
                byte1 = byte1 | 0b0000_0010;
            }

            if (bits.I == true)
            {
                byte1 = byte1 | 0b0000_0001;
            }

            byte2 = disp >> 16;
            byte2 = byte2 & 0b1111;
            byte3 = disp >> 8;
            byte3 = byte3 & 0b11111111;
            byte4 = disp & 0b11111111;

            if (bits.X == true)
            {
                byte2 = byte2 | 0b10000000;
            }

            byte2 = byte2 | 0b00010000;

            line.ObjectCode = new byte[4] { (byte)byte1, (byte)byte2, (byte)byte3, (byte)byte4 };
            line.Address = locCtr;

            section.addBytes(locCtr, line.ObjectCode);
        }

        static private byte getRegister(string reg)
        {
            switch (reg) {
                case "A": return 0;
                case "X": return 1;
                case "L": return 2;
                case "B": return 3;
                case "S": return 4;
                case "T": return 5;
                default: throw new Exception("Invalid register.");

            }
        }

        static private int getOpValue(string op, ControlSection section)
        {
            int opValue = 0;

            if (int.TryParse(op, out opValue))
            {
                return opValue;
            }
            else if (op.StartsWith("X'"))
            {
                String hex = op.Substring(1).TrimEnd('\'');
                if (int.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int hexNumber))
                {
                    return hexNumber;
                }
                else
                {
                    throw new Exception("Invalid hex operand.");
                }
            }
            else if (op.StartsWith("C'"))
            {
                String ch = op.Substring(1).TrimEnd('\'');
                if (ch.Length == 1)
                {
                    return (byte)ch[0];
                }
                else
                {
                    throw new Exception("Invalid character operand.");
                }
            }
            else
            {
                return getSymbol(op, section);
            }
        }

        private static int getSymbol(string op, ControlSection section)
        {
            var sym = section.SymbolTable.FirstOrDefault(s => s.Label == op);

            if (sym == null)
            {
                throw new Exception($"Invalid symbol {op}.");
            }
            else
            {
                return sym.Address;
            }
        }
    }
}