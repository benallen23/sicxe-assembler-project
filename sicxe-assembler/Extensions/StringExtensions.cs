namespace sicxe_assembler.Extensions
{
    using System.Text;

    public static class StringExtensions
    {
        /// <summary>
        /// Expands tabs into spaces
        /// </summary>
        /// <param name="input"></param>
        /// <param name="tabSize"></param>
        /// <returns></returns>
        public static string ExpandTabs(this string input, int tabSize = 8)
        {
            if (string.IsNullOrEmpty(input)) return input;

            var sb = new StringBuilder(input.Length * 2);
            int column = 0;

            foreach (char c in input)
            {
                if (c == '\t')
                {
                    int spacesToAdd = tabSize - column % tabSize;
                    sb.Append(' ', spacesToAdd);
                    column += spacesToAdd;
                }
                else
                {
                    sb.Append(c);
                    if (c == '\r' || c == '\n')
                    {
                        column = 0;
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
