using sicxe_assembler.Models;
using sicxe_assembler.ObjectRecords;

namespace sicxe_assembler.Processors
{
    /// <summary>
    /// Methods for building object code
    /// </summary>
    internal class ObjectBuilder
    {
        private List<TextRecord> textRecords = new List<TextRecord>();
        private List<ModificationRecord> modRecords = new List<ModificationRecord>();

        private TextRecord currentRecord = null;
        private int nextAddress;

        private HeaderRecord HeaderRecord = new HeaderRecord();
        private EndRecord EndRecord = new EndRecord();

        private List<ExtDefRecord> extDefRecords = new List<ExtDefRecord>();
        private ExtDefRecord currentExtDefRecord = null;

        private List<ExtRefRecord> extRefRecords = new List<ExtRefRecord>();
        private ExtRefRecord currentExtRefRecord = null;


        public void SetStartAddress(int startAddress, string ProgramName)
        {
            HeaderRecord.StartAddress = startAddress;
            HeaderRecord.ProgramName = ProgramName;
        }

        public void SetEndAddress(int endAddress)
        {
            EndRecord.FirstAddress = endAddress;
        }

        public void AddModRecord(int startAddress, int halfByteLength, char modificationFlag = '+', string externalSymbol = "")
        {
            ModificationRecord mod = new ModificationRecord() { StartAddress = startAddress, HalfByteLength = halfByteLength, ModificationFlag = modificationFlag, ExternalSymbol = externalSymbol };
            modRecords.Add(mod);

        }

        /// <summary>
        /// Add an array of bytes to the current text record
        /// </summary>
        /// <param name="address"></param>
        /// <param name="data"></param>
        public void AddObjectCode(int address, params byte[] data)
        {
            if (currentRecord == null || currentRecord.Length + data.Length >= 30 || address != nextAddress)
            {
                {
                    currentRecord = new TextRecord();
                    currentRecord.Address = address;
                    textRecords.Add(currentRecord);
                }
            }

            Array.Copy(data, 0, currentRecord.Bytes, currentRecord.Length, data.Length);
            currentRecord.Length += data.Length;
            nextAddress = address + data.Length;
        }

        /// <summary>
        /// Output all object code records to a file
        /// </summary>
        /// <param name="fileName"></param>
        public void WriteToFile(string fileName)
        {
            using (var file = File.CreateText(fileName))
            {
                file.WriteLine(HeaderRecord);

                foreach (var record in extDefRecords)
                {
                    file.WriteLine(record);
                }

                foreach (var record in extRefRecords)
                {
                    file.WriteLine(record);
                }

                foreach (var record in textRecords)
                {
                    file.WriteLine(record);
                }

                foreach (var record in modRecords)
                {
                    file.WriteLine(record);
                }

                file.WriteLine(EndRecord);
            }
        }

        public void SetObjectLength(int length)
        {
            HeaderRecord.Length = length;
        }

        public void AddExtDefRecord(Symbol symbol)
        {
            if (currentExtDefRecord == null || currentExtDefRecord.Count == ExtDefRecord.LIMIT)
            {
                currentExtDefRecord = new ExtDefRecord();
                extDefRecords.Add(currentExtDefRecord);
            }

            int idx = currentExtDefRecord.Count;

            currentExtDefRecord.Symbol[idx] = symbol.Label;
            currentExtDefRecord.Address[idx] = symbol.Address;
            currentExtDefRecord.Count++;
        }

        public void AddExtRefRecord(Symbol symbol)
        {
            if (currentExtRefRecord == null || currentExtRefRecord.Count == ExtRefRecord.LIMIT)
            {
                currentExtRefRecord = new ExtRefRecord();
                extRefRecords.Add(currentExtRefRecord);
            }

            int idx = currentExtRefRecord.Count;

            currentExtRefRecord.Symbol[idx] = symbol.Label;
            currentExtRefRecord.Count++;
        }
    }
}
