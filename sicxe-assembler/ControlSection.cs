using sicxe_assembler.Exceptions;
using sicxe_assembler.Models;
using sicxe_assembler.Processors;
using System.Globalization;
using System.Text;

namespace sicxe_assembler
{
    /// <summary>
    /// Represents a control section and includes the logic for assembling
    /// </summary>
    internal class ControlSection
    {
        public static bool BaseBeforePC { get; set; } = false; // If true, format 3 instructions will check if base-relative is applicable first
        public string Name { get; set; } = "PROG"; // Control section name
        public List<AssemblyLine> AssemblyLines { get; set; } // List of the assembly lines included in this control section
        public ObjectBuilder ObjectBuilder { get; set; } // ObjectBuilder for this control section

        private List<Symbol> SymbolTable;
        private List<Literal> LiteralTable;
        private int StartAddress = 0;
        private int EndAddress = -1;
        private int locCtr = 0; // Location Counter for this control section
        private Expression LastExpression = null;
        private bool hasCSect = false; // Includes the CSECT directive
        private AssemblyLine currentLine = null; // Represents the current line being processed

        private List<string> ExtDefSymbols; // A list of symbols specified by EXTDEF defined in this control section

        private readonly string[] byteInstructions = { "LDCH", "STCH", "RD", "TD", "WD" }; // Instructions that require BYTE for literals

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
        /// <summary>
        /// Called after Pass 2 is completed
        /// </summary>
        /// <param name="lastAddress"></param>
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

            // Generate "D" records
            if (ExtDefSymbols.Count > 0)
            {
                foreach (var label in ExtDefSymbols)
                {
                    var symbol = getSymbol(label);
                    ObjectBuilder.AddExtDefRecord(symbol);
                }
            }

            // Generate "R" records
            foreach (var symbol in SymbolTable)
            {
                if (symbol.IsExternal)
                {
                    ObjectBuilder.AddExtRefRecord(symbol);
                }
            }
        }

        /// <summary>
        /// Pass one of the two-pass assembling process. Determines label addresses and builds a symbol table
        /// </summary>
        /// <exception cref="AssemblyException"></exception>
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
                    // Creating new symbol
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

                if (line.Instruction[0] == '+') // Format 4 instructions are prefixed with a '+'
                {
                    locCtr += 4;
                    continue;
                }

                if (OperationTable.OpTable.TryGetValue(line.Instruction, out var op))
                {
                    locCtr += op[1]; // Increments Location Counter by the number of bytes (format)
                }
                else
                {
                    switch (line.Instruction) // Handling directives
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

        /// <summary>
        /// Pass two of the two-pass assembling process. Builds object code
        /// </summary>
        /// <exception cref="AssemblyException"></exception>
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

                // Handles START, BASE, and NOBASE directives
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

                if (line.Instruction[0] == '+') // Checking if Format 4
                {
                    format4 = true;
                    line.Instruction = line.Instruction.Substring(1);
                }
                else
                {
                    format4 = false;
                }

                // Builds object code from OpTable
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
                    switch (line.Instruction) // Handling directives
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
                        case "LTORG":
                        case "EQU":
                        case "USE":
                        case "CSECT":
                        case "EXTDEF":
                        case "EXTREF":
                            break;
                        default:
                            throw new AssemblyException("ERROR: Invalid instruction", line);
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

        /// <summary>
        /// Building object code for lines with Format 2 instructions
        /// </summary>
        /// <param name="locCtr"></param>
        /// <param name="opCode"></param>
        /// <param name="line"></param>
        /// <exception cref="AssemblyException"></exception>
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

        /// <summary>
        /// Building object code for lines with Format 3 instructions
        /// </summary>
        /// <param name="locCtr"></param>
        /// <param name="opCode"></param>
        /// <param name="line"></param>
        /// <param name="baseValue"></param>
        /// <exception cref="AssemblyException"></exception>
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

            // Handling addressing modes

            if (line.Operand2 == "X") // Indexed
            {
                bits.X = true;
            }
            else if (!String.IsNullOrEmpty(line.Operand2))
            {
                throw new AssemblyException("ERROR: Invalid operand.", currentLine);
            }

            if (op1[0] == '#') // Immediate
            {
                bits.I = true;
                op1 = op1.Substring(1);
            }
            else if (op1[0] == '@') // Indirect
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
                if (BaseBeforePC)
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
                else
                {
                    disp = opVal - (locCtr + 3);
                    if (disp <= 2047 && disp >= -2048)
                    {
                        bits.P = true;
                    }
                    else if (baseValue != -1)
                    {
                        disp = opVal - baseValue;
                        if (disp <= 4096 && disp >= 0)
                        {
                            bits.B = true;
                        }
                    }
                    if (bits.P == false && bits.B == false)
                    {
                        throw new AssemblyException("ERROR: Displacement out of range.", line);
                    }
                }

            }

            // Building object code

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

        /// <summary>
        /// Builds object code for lines with Format 4 instructions
        /// </summary>
        /// <param name="locCtr"></param>
        /// <param name="opCode"></param>
        /// <param name="line"></param>
        /// <param name="baseValue"></param>
        /// <exception cref="AssemblyException"></exception>
        private void formatFour(int locCtr, byte opCode, AssemblyLine line, int baseValue)
        {
            FlagBits bits = new FlagBits();
            String op1 = line.Operand1;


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

            // Handling addressing modes

            if (line.Operand2 == "X") // Indexed
            {
                bits.X = true;
            }
            else if (!String.IsNullOrEmpty(line.Operand2))
            {
                throw new AssemblyException("ERROR: Invalid operand.", line);
            }

            if (op1[0] == '#') // Immediate
            {
                bits.I = true;

                op1 = op1.Substring(1);

            }
            else if (op1[0] == '@') // Indirect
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

            // Building object code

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

        /// <summary>
        /// Inserts the BYTE and WORD instructions for literals after an LTORG or at the end of the program
        /// </summary>
        /// <param name="lineIndex"></param>
        /// <returns></returns>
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

        /// <summary>
        /// Returns the register number given the representative string
        /// </summary>
        /// <param name="reg"></param>
        /// <returns></returns>
        /// <exception cref="AssemblyException"></exception>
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

        /// <summary>
        /// Gets an expression which must be a word value, generates an error if it's not
        /// </summary>
        /// <param name="op"></param>
        /// <param name="isLocation"></param>
        /// <returns></returns>
        /// <exception cref="AssemblyException"></exception>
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

        /// <summary>
        /// Gets an expression which must be a word value, generates an error if it's not
        /// </summary>
        /// <param name="op"></param>
        /// <returns></returns>
        private int getWordValue(string op)
        {
            return getWordValue(op, out bool _);
        }

        /// <summary>
        /// Parses an expression, which can be a character string (C'...') or one or more symbols or numbers seperated by + or -
        /// </summary>
        /// <param name="op"></param>
        /// <returns></returns>
        /// <exception cref="AssemblyException"></exception>
        private Expression getExpression(string op)
        {
            Expression expression = new Expression();
            int opValue = 0;
            LastExpression = expression;

            if (op == "")
            {
                throw new AssemblyException("ERROR: Missing operand.", currentLine);
            }

            if (op.StartsWith("C'")) // Character string
            {
                String ch = op.Substring(2).TrimEnd('\'');
                expression.IsString = true;
                expression.StringVal = ch;
                expression.Value = (byte)ch[0];

                return expression;
            }

            char nextPlusMinusChar = '+';

            // Loop until entire expression is parsed
            while (op.Length > 0)
            {
                string term;
                int plusMinusPos = op.IndexOfAny(['+', '-']); // Position of the first '+' or '-'
                int termValue = 0;
                char plusMinusChar = nextPlusMinusChar;

                // Set term to the left part of the expression, op will be the right part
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

                if (term == "*") // '*' = Current location counter
                {
                    termValue = locCtr; // Since this is a location, it has to be added to the Symbols or MinusSymbols list
                    if (plusMinusChar == '+')
                    {
                        expression.Symbols.Add(term);
                    }
                    else
                    {
                        expression.MinusSymbols.Add(term);
                    }
                }
                else if (int.TryParse(term, out opValue)) // If term is an integer
                {
                    termValue = opValue;
                }
                else if (term.StartsWith("X'")) // If term is a hex value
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
                else // Otherwise, assume term is a symbol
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

                // Handles addition and subtraction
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

        /// <summary>
        /// Returns the Symbol associated with an operand in the Symbol Table
        /// </summary>
        /// <param name="op"></param>
        /// <returns></returns>
        /// <exception cref="AssemblyException"></exception>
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

        /// <summary>
        /// Generates the listing file for this control section
        /// </summary>
        /// <param name="fileName"></param>
        /// <param name="errorLine"></param>
        /// <param name="errorMessage"></param>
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
