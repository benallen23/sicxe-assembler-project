using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sicxe_assembler.Extensions
{
    using System;
    using System.Text;

    public static class StringExtensions
    {
        public static string ExpandTabs(this string input, int tabSize = 8)
        {
            if (string.IsNullOrEmpty(input)) return input;

            // Pre-allocate estimated size to reduce reallocations
            var sb = new StringBuilder(input.Length * 2);
            int column = 0;

            foreach (char c in input)
            {
                if (c == '\t')
                {
                    // Calculate spaces needed to reach the next tab stop
                    int spacesToAdd = tabSize - column % tabSize;
                    sb.Append(' ', spacesToAdd);
                    column += spacesToAdd;
                }
                else
                {
                    sb.Append(c);
                    if (c == '\r' || c == '\n')
                    {
                        column = 0; // Reset column tracker on a newline
                    }
                    else
                    {
                        column++;
                    }
                }
            }

            return sb.ToString();
        }
    }

}
