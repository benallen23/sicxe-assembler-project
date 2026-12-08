using sicxe_assembler.Exceptions;
using sicxe_assembler.Models;
using sicxe_assembler.Processors;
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
        private List<Symbol> SymbolTable;
        private List<Literal> LiteralTable;
        public string Name { get; set; } = "PROG";
        public List<AssemblyLine> AssemblyLines { get; set; }
        public ObjectBuilder ObjectBuilder { get; set; }
        private int StartAddress = 0;
        public int EndAddress = -1;
        private int locCtr = 0;
        private Expression LastExpression = null;
        private bool hasCSect = false;
        private AssemblyLine currentLine = null;

        private List<string> ExtDefSymbols;

        private readonly string[] byteInstructions = { "LDCH", "STCH", "RD", "TD", "WD" };
        
        public ControlSection(bool hasCSect) // Control section begins with CSECT instruction
        {
            ObjectBuilder = new ObjectBuilder();
            AssemblyLines = new List<AssemblyLine>();
            SymbolTable = new List<Symbol>();
            LiteralTable = new List<Literal>();
            ExtDefSymbols = new List<string>();
            this.hasCSect = hasCSect;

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
            
            if (!hasCSect)
            {
                if (EndAddress == -1)
                {
                    EndAddress = StartAddress;
                }

                ObjectBuilder.SetEndAddress(EndAddress);
            }

            if (ExtDefSymbols.Count > 0)
            {
                foreach (var label in ExtDefSymbols)
                {
                    var symbol = getSymbol(label);
                    ObjectBuilder.AddExtDefRecord(symbol);
                }
            }

            foreach (var symbol in SymbolTable)
            {
                if (symbol.IsExternal)
                {
                    ObjectBuilder.AddExtRefRecord(symbol);
                }
            }
        }

        public void PassOne()
        {
            locCtr = 0;
            int literalCount = 0;
            int lineIndex = 0;

            foreach (var line in AssemblyLines.ToList())
            {
                currentLine = line;

                lineIndex++;

                if (line.LineType == LineType.Empty)
                {
                    continue;
                }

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
                            throw new AssemblyException("ERROR: Invalid address given for START", currentLine);
                        }
                    }
                    else
                    {
                        throw new AssemblyException("ERROR: Invalid address given for START", currentLine);
                    }

                    SetStartAddress(locCtr, Name);
                }

                if (line.Label != "")
                {
                    Symbol symbol = new Symbol();
                    symbol.Label = line.Label;
                    SymbolTable.Add(symbol);

                    if (line.Instruction == "EQU")
                    {
                        symbol.Address = getWordValue(line.Operand1, out bool isLocation);
                        symbol.IsLocation = isLocation;
                    }
                    else
                    {
                        symbol.Address = locCtr;
                        symbol.IsLocation = true;
                    }
                }

                if (line.Instruction == "")
                {
                    continue;
                }

                if (line.LineType == LineType.Instruction && line.Operand1.StartsWith('='))
                {
                    // Is literal
                    var literal = LiteralTable.FirstOrDefault(p => p.Operand == line.Operand1);

                    if (literal == null)
                    {
                        literal = new Literal();
                        LiteralTable.Add(literal);

                        literal.Operand = line.Operand1;
                        literal.IsByte = byteInstructions.Contains(line.Instruction);
                        literal.Label = $"&LT{++literalCount}";

                        string litValue = line.Operand1.Substring(1); // Everything after '='

                        if (litValue.StartsWith("C'"))
                        {
                            litValue = litValue.Substring(2).TrimEnd('\'');
                            literal.IsByte = true;
                            literal.Length = litValue.Length;
                        }
                        else if (literal.IsByte)
                        {
                            literal.Length = 1;
                        }
                        else
                        {
                            literal.Length = 3;
                        }
                    }
                    line.Operand1 = literal.Label;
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
                                throw new AssemblyException("ERROR: Operand of RESW must be numeric ", currentLine);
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
                                throw new AssemblyException("ERROR: Operand of RESB must be numeric ", currentLine);
                            }
                            break;
                        case "ORG":
                            locCtr = getWordValue(line.Operand1);
                            break;
                        case "LTORG":
                            lineIndex += insertLiterals(lineIndex);
                            LiteralTable.Clear();
                            break;
                        case "EXTDEF":
                            ExtDefSymbols.AddRange(line.Operand1.Split(','));
                            break;
                        case "EXTREF":
                            foreach (var label in line.Operand1.Split(','))
                            {
                                Symbol symbol = new Symbol();
                                symbol.Label = label;
                                symbol.IsExternal = true;
                                symbol.IsLocation = true;
                                symbol.Address = 0;
                                SymbolTable.Add(symbol);
                            }
                            break;
                    }
                }
            }
            lineIndex += insertLiterals(lineIndex);
        }

        public void PassTwo()
        {
            locCtr = 0;
            bool format4 = false;
            int baseValue = -1;

            foreach (var line in AssemblyLines)
            {
                currentLine = line;

                if (line.LineType == LineType.Empty)
                {
                    continue;
                }

                if (line.Instruction == "START")
                {
                    if (line.Operand1 != "")
                    {
                        if (!int.TryParse(line.Operand1, out locCtr))
                        {
                            throw new AssemblyException("ERROR: Invalid address given for START", currentLine);
                        }
                    }
                    else
                    {
                        throw new AssemblyException("ERROR: Invalid address given for START", currentLine);
                    }
                    continue;
                }
                else if (line.Instruction == "BASE")
                {
                    if (String.IsNullOrEmpty(line.Operand1))
                    {
                        throw new AssemblyException("ERROR: Empty operand in BASE.", currentLine);
                    }
                    else
                    {
                        baseValue = getWordValue(line.Operand1);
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
                        case "WORD":
                            {
                                byte byte1;
                                byte byte2;
                                byte byte3;
                                
                                var wordValue = getWordValue(line.Operand1, out bool isLocation);

                                byte1 = (byte)(wordValue >> 16);
                                byte2 = (byte)(wordValue >> 8);
                                byte3 = (byte)(wordValue);

                                line.ObjectCode = new byte[3] { (byte)byte1, (byte)byte2, (byte)byte3 };
                                line.Address = locCtr;

                                addBytes(locCtr, line.ObjectCode);

                                if (LastExpression != null && LastExpression.HasExternalRef)
                                {
                                    AddExternalModRecords(locCtr, 6);
                                }

                                else if (isLocation)
                                {
                                    ObjectBuilder.AddModRecord(locCtr, 6, '+', Name);
                                }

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
                                        throw new AssemblyException("ERROR: BYTE Value out of bounds.", currentLine);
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
                                throw new AssemblyException("ERROR: Operand of RESW must be numeric ", currentLine);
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
                                throw new AssemblyException("ERROR: Operand of RESB must be numeric ", currentLine);
                            }
                            break;
                        case "END":
                            if (line.Operand1.Length > 0)
                            {
                                var firstSection = ControlSectionProcessor.FirstControlSection();
                                var symbol = firstSection.getSymbol(line.Operand1);
                                firstSection.ObjectBuilder.SetEndAddress(symbol.Address);
                            }
                            break;
                        case "ORG":
                            locCtr = getWordValue(line.Operand1);
                            break;
                    }
                }
            }

            Finalize(locCtr);
        }

        private void AddExternalModRecords(int startAddress, int length)
        {
            foreach (var label in LastExpression.Symbols)
            {
                var symbol = SymbolTable.FirstOrDefault(p => p.Label == label && p.IsExternal == true);
                if (symbol != null)
                {
                    ObjectBuilder.AddModRecord(startAddress, length, '+', label);
                }
            }

            foreach (var label in LastExpression.MinusSymbols)
            {
                var symbol = SymbolTable.FirstOrDefault(p => p.Label == label && p.IsExternal == true);
                if (symbol != null)
                {
                    ObjectBuilder.AddModRecord(startAddress, length, '-', label);
                }
            }
        }

        private void formatTwo(int locCtr, byte opCode, AssemblyLine line)
        {
            switch (line.Instruction)
            {
                case "SVC":
                    if (line.Operand2 != "")
                    {
                        throw new AssemblyException("ERROR: SVC requires one operand.", currentLine);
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
                        throw new AssemblyException("ERROR: Invalid operand.", currentLine);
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
                        throw new AssemblyException("ERROR: Invalid operand.", currentLine);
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
                throw new AssemblyException("ERROR: Missing operands.", currentLine);
            }

            if (line.Operand2 == "X")
            {
                bits.X = true;
            }
            else if (!String.IsNullOrEmpty(line.Operand2))
            {
                throw new AssemblyException("ERROR: Invalid operand.", currentLine);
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

            int opVal = getWordValue(op1, out bool isLocation);

            if (LastExpression != null && LastExpression.HasExternalRef == true)
            {
                throw new AssemblyException("ERROR: External references require format 4 instructions.", currentLine);
            }

            if (!isLocation && bits.I)
            {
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
                        throw new AssemblyException("ERROR: Displacement out of range.", line);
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
                throw new AssemblyException("ERROR: Missing operands.", line);
            }

            if (line.Operand2 == "X")
            {
                bits.X = true;
            }
            else if (!String.IsNullOrEmpty(line.Operand2))
            {
                throw new AssemblyException("ERROR: Invalid operand.", line);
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

            int opVal = getWordValue(op1, out bool isLocation);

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

            if (LastExpression != null && LastExpression.HasExternalRef)
            {
                AddExternalModRecords(locCtr + 1, 5);
            }
            else if (isLocation)
            {
                ObjectBuilder.AddModRecord(locCtr + 1, 5, '+', Name);
            }
        }

        private int insertLiterals(int lineIndex)
        {
            int count = 0;

            foreach (var literal in LiteralTable)
            {
                literal.Address = locCtr;
                locCtr += literal.Length;

                var newLine = new AssemblyLine();
                newLine.LineNumber = -1;
                newLine.LineType = LineType.Literal;
                newLine.Label = literal.Label;

                if (literal.IsByte)
                {
                    newLine.Instruction = "BYTE";
                }
                else
                {
                    newLine.Instruction = "WORD";
                }

                newLine.Operand1 = literal.Operand.Substring(1);
                newLine.Operand2 = "";
                newLine.Text = "*       " + newLine.Instruction + " " + newLine.Operand1 + "  . " + literal.Operand;
                AssemblyLines.Insert(lineIndex, newLine);
                lineIndex++;

                SymbolTable.Add(new Symbol() { Label = literal.Label, Address = literal.Address, IsLocation = true });

                count++;
            }
            return count;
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
                default: throw new AssemblyException($"ERROR: Invalid register {reg}.", currentLine);

            }
        }

        private int getWordValue(string op, out bool isLocation)
        {
            var expression = getExpression(op);

            if (expression.IsString)
            {
                throw new AssemblyException("ERROR: String value not supported.", currentLine);
            }

            isLocation = (expression.Symbols.Count > 0 && expression.Symbols.Count != expression.MinusSymbols.Count);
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
            LastExpression = expression;

            if (op == "")
            {
                throw new AssemblyException("ERROR: Missing operand.", currentLine);
            }

            if (op.StartsWith("C'"))
            {
                String ch = op.Substring(2).TrimEnd('\'');
                expression.IsString = true;
                expression.StringVal = ch;
                expression.Value = (byte)ch[0];

                return expression;
            }

            char nextPlusMinusChar = '+';

            while (op.Length > 0)
            {
                string term;
                int plusMinusPos = op.IndexOfAny(['+', '-']);
                int termValue = 0;
                char plusMinusChar = nextPlusMinusChar;

                if (plusMinusPos > 0)
                {
                    term = op.Substring(0, plusMinusPos);
                    nextPlusMinusChar = op[plusMinusPos];
                    op = op.Substring(plusMinusPos + 1);
                }
                else
                {
                    term = op;
                    op = "";
                }

                if (term == "*")
                {
                    termValue = locCtr;
                    if (plusMinusChar == '+')
                    {
                        expression.Symbols.Add(term);
                    }
                    else
                    {
                        expression.MinusSymbols.Add(term);
                    }
                }

                else if (int.TryParse(term, out opValue))
                {
                    termValue = opValue;
                }
                else if (term.StartsWith("X'"))
                {
                    String hex = term.Substring(2).TrimEnd('\'');
                    if (int.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int hexNumber))
                    {
                        termValue = hexNumber;
                    }
                    else
                    {
                        throw new AssemblyException("ERROR: Invalid hex operand.", currentLine);
                    }
                }
                else
                {
                    var symbol = getSymbol(term);
                    termValue = symbol.Address;

                    if (plusMinusChar == '+' && symbol.IsLocation)
                    {
                        expression.Symbols.Add(term);
                    }
                    else if (symbol.IsLocation)
                    {
                        expression.MinusSymbols.Add(term);
                    }

                    if (symbol.IsLocation && symbol.IsExternal)
                    {
                        expression.HasExternalRef = true;
                    }
                }

                if (plusMinusChar == '+')
                {
                    expression.Value += termValue;
                }
                else
                {
                    expression.Value -= termValue;
                }

            }

            return expression;
        }

        private Symbol getSymbol(string op)
        {
            var sym = SymbolTable.FirstOrDefault(s => s.Label == op);

            if (sym == null)
            {
                throw new AssemblyException($"ERROR: Invalid symbol {op}.", currentLine);
            }
            else
            {
                return sym;
            }
        }

        public void GenerateListing(string fileName, AssemblyLine errorLine, string errorMessage)
        {
            using (var writer = File.CreateText(fileName)) 
            {
                foreach (var line in AssemblyLines)
                {
                    writer.WriteLine(line);
                    if (line == errorLine)
                    {
                        writer.WriteLine("^" + new string('#', errorMessage.Length + 4));
                        writer.WriteLine(" # " + errorMessage + " #");
                        writer.WriteLine(" " + new string('#', errorMessage.Length + 4));
                    }
                }
            }
        }
    }
}
