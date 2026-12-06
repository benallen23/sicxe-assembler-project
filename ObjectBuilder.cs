using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sicxe_assembler
{
    internal class ObjectBuilder
    {
        private List<TextRecord> textRecords = new List<TextRecord>();
        private List<ModificationRecord> modRecords = new List<ModificationRecord>();

        private TextRecord currentRecord = null;
        private int nextAddress;

        private HeaderRecord HeaderRecord = new HeaderRecord();
        private EndRecord EndRecord = new EndRecord();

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

        public void WriteToFile(string fileName)
        {
            using (var file = File.CreateText(fileName))
            {
                file.WriteLine(HeaderRecord);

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
    }
}
