using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sicxe_assembler
{
    internal class ControlSection
    {
        public List<Symbol> SymbolTable = new List<Symbol>();
        public string Name { get; set; } = "PROG";
        public List<AssemblyLine> AssemblyLines { get; set; }
        public ObjectBuilder ObjectBuilder { get; set; }
        private int StartAddress = 0;

        public ControlSection()
        {
            ObjectBuilder = new ObjectBuilder();
        }

        public void SetStartAddress(int startAddress, string ProgramName)
        {
            Name = ProgramName;
            StartAddress = startAddress;
        }

        public void addBytes(int address, params byte[] bytes)
        {
            ObjectBuilder.AddObjectCode(address, bytes);
        }

        public void Finalize(int lastAddress)
        {
            ObjectBuilder.SetStartAddress(StartAddress, Name);
            ObjectBuilder.SetObjectLength(lastAddress - StartAddress); 
        }

        public void PassOne()
        {
            int locCtr = 0;

            foreach (var line in AssemblyLines)
            {
                if (line.Instruction == "START")
                {
                    if (line.Label != "")
                    {
                        Name = line.Label;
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

                    SetStartAddress(locCtr, Name);
                }

                if (line.Label != "")
                {
                    Symbol symbol = new Symbol();
                    symbol.Label = line.Label;
                    symbol.Address = locCtr;

                    SymbolTable.Add(symbol);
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

        public void PassTwo()
        {
            int locCtr = 0;
            bool format4 = false;
            int baseValue = -1;

            foreach (var line in AssemblyLines)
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
                        baseValue = getSymbol(line.Operand1);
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

                            addBytes(locCtr, op[0]);
                            locCtr += 1;
                            break;
                        case 2:
                            formatTwo(locCtr, op[0], line);
                            locCtr += 2;
                            break;
                        case 3:
                            if (format4)
                            {
                                formatFour(locCtr, op[0], line, baseValue);
                                locCtr += 4;
                            }
                            else
                            {
                                formatThree(locCtr, op[0], line, baseValue);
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
                            {
                                byte byte1;
                                byte byte2;
                                byte byte3;
                                
                                var wordValue = getWordValue(line.Operand1, out bool isSymbol);

                                byte1 = (byte)(wordValue >> 16);
                                byte2 = (byte)(wordValue >> 8);
                                byte3 = (byte)(wordValue);

                                line.ObjectCode = new byte[3] { (byte)byte1, (byte)byte2, (byte)byte3 };
                                line.Address = locCtr;

                                addBytes(locCtr, line.ObjectCode);
                                ObjectBuilder.AddModRecord(locCtr, 6, '+', Name);

                                locCtr += 3;

                                break;
                            }                        
                        case "BYTE":
                            {
                                Expression expression = getExpression(line.Operand1);

                                if (expression.IsString)
                                {
                                    byte[] byteArray = Encoding.UTF8.GetBytes(expression.StringVal);
                                    line.ObjectCode = byteArray;

                                    line.Address = locCtr;

                                    addBytes(locCtr, byteArray);
                                    locCtr += byteArray.Length;
                                }
                                else
                                {
                                    if (expression.Value >= 255 || expression.Value <= -128)
                                    {
                                        throw new Exception("BYTE Value out of bounds.");
                                    }

                                    line.ObjectCode = new byte[1] { (byte)expression.Value };
                                    line.Address = locCtr;

                                    addBytes(locCtr, line.ObjectCode);
                                    locCtr++;
                                }

                                break;
                            }
                        case "RESW":
                            int numWords;

                            if (int.TryParse(line.Operand1, out numWords))
                            {
                                line.Address = locCtr;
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
                                line.Address = locCtr;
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

            Finalize(locCtr);
        }

        private void formatTwo(int locCtr, byte opCode, AssemblyLine line)
        {
            switch (line.Instruction)
            {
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

                        addBytes(locCtr, opCode, op1);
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

                    addBytes(locCtr, opCode, op1);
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

                        addBytes(locCtr, opCode, (byte)(op1));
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

                    addBytes(locCtr, opCode, (byte)(op1));
                    break;
            }
        }

        private void formatThree(int locCtr, byte opCode, AssemblyLine line, int baseValue)
        {
            FlagBits bits = new FlagBits();
            String op1 = line.Operand1;
            int disp = 0;

            if (line.Instruction == "RSUB")
            {
                line.ObjectCode = new byte[3] { 0x4c, 0, 0 };
                line.Address = locCtr;

                addBytes(locCtr, line.ObjectCode);

                return;
            }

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

            int opVal = getWordValue(op1);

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

            addBytes(locCtr, line.ObjectCode);
        }

        private void formatFour(int locCtr, byte opCode, AssemblyLine line, int baseValue)
        {
            FlagBits bits = new FlagBits();
            String op1 = line.Operand1;

            bool immediate = false;
            int disp = 0;

            if (line.Instruction == "RSUB")
            {
                line.ObjectCode = new byte[4] { 0x4c, 0, 0, 0 };
                line.Address = locCtr;

                addBytes(locCtr, line.ObjectCode);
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
                immediate = true;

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

            int opVal = getWordValue(op1);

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

            addBytes(locCtr, line.ObjectCode);

            if (!immediate)
            {
                ObjectBuilder.AddModRecord(locCtr + 1, 5, '+', Name);
            }
        }

        private byte getRegister(string reg)
        {
            switch (reg)
            {
                case "A": return 0;
                case "X": return 1;
                case "L": return 2;
                case "B": return 3;
                case "S": return 4;
                case "T": return 5;
                default: throw new Exception("Invalid register.");

            }
        }

        private int getWordValue(string op, out bool isSymbol)
        {
            var expression = getExpression(op);

            if (expression.IsString)
            {
                throw new Exception("String value not supported.");
            }

            isSymbol = expression.Symbols.Count > 0;
            return expression.Value;
        }

        private int getWordValue(string op)
        {
            return getWordValue(op, out bool _);
        }

        private Expression getExpression(string op)
        {
            Expression expression = new Expression();
            int opValue = 0;

            if (int.TryParse(op, out opValue))
            {
                expression.Value = opValue;
                return expression;
            }
            else if (op.StartsWith("X'"))
            {
                String hex = op.Substring(2).TrimEnd('\'');
                if (int.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int hexNumber))
                {
                    expression.Value = hexNumber;
                    return expression;
                }
                else
                {
                    throw new Exception("Invalid hex operand.");
                }
            }
            else if (op.StartsWith("C'"))
            {
                String ch = op.Substring(2).TrimEnd('\'');
                expression.IsString = true;
                expression.StringVal = ch;
                expression.Value = (byte)ch[0];

                return expression;
            }
            else
            {
                expression.Value = getSymbol(op);
                expression.Symbols.Add(op);
                return expression;
            }
        }

        private int getSymbol(string op)
        {
            var sym = SymbolTable.FirstOrDefault(s => s.Label == op);

            if (sym == null)
            {
                throw new Exception($"Invalid symbol {op}.");
            }
            else
            {
                return sym.Address;
            }
        }

        public void GenerateListing(string fileName)
        {
            using (var writer = File.CreateText(fileName)) 
            {
                foreach (var line in AssemblyLines)
                {
                    writer.WriteLine(line);
                }
            }
        }
    }
}
