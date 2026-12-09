using sicxe_assembler.Models;

namespace sicxe_assembler.Exceptions
{
    /// <summary>
    /// A custom exception to handle assembly errors
    /// </summary>

    internal class AssemblyException : Exception
    {
        public AssemblyException(string message) : base(message)
        {
        }

        public AssemblyLine Line { get; }

        public AssemblyException(string message, AssemblyLine line) : base(message)
        {
            Line = line;
        }
    }
}
