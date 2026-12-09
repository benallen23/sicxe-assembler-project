using System.Diagnostics;

namespace AssemblerGUI
{
    public partial class Form1 : Form
    {
        public Form1()
        {
            InitializeComponent();
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            sicxe_assembler.Program.OnError = ErrorHandler;
            sicxe_assembler.Program.OnFileOutput = FileOutputHandler;
        }

        private void ErrorHandler(string message, string lineText)
        {
            if (!string.IsNullOrEmpty(lineText))
            {
                message = message + Environment.NewLine + lineText;
                MessageBox.Show(message, "ERROR", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void FileOutputHandler(string fileName)
        {
            listBox1.Items.Add(fileName);
        }

        private void button1_Click(object sender, EventArgs e)
        {
            if (textBox1.Text.Length == 0)
            {
                return;
            }

            listBox1.Items.Clear();

            string baseBeforePC = checkBox1.Checked ? "-BaseBeforePC" : "";
            sicxe_assembler.Program.Main(new string[] { textBox1.Text, baseBeforePC });
        }

        private void button2_Click(object sender, EventArgs e)
        {
            var result = openFileDialog1.ShowDialog();

            if (result == DialogResult.OK)
            {
                textBox1.Text = openFileDialog1.FileName;
            }
        }

        private void listBox1_DoubleClick(object sender, EventArgs e)
        {
            string fileName = listBox1.SelectedItem?.ToString();
            if (!string.IsNullOrEmpty(fileName))
            {
                Process.Start("notepad.exe", fileName);
            }
        }

        private void button3_Click(object sender, EventArgs e)
        {
            MessageBox.Show("When checked, the assembler tries to use base-relative addressing mode first instead of PC-relative. However, base-relative is not used unless the BASE directive specifies an address. Will match object codes found in the textbook if left unchecked.",
                "Addressing Mode Info",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
    }
}
