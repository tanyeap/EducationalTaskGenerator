using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EducationalTaskGenerator.Didactic
{
    public sealed class PlacedWord
    {
        public string Word { get; set; } = "";
        public string GridWord { get; set; } = ""; //верхний регистр(для сетки)
        public string Definition { get; set; } = "";
        public int Row { get; set; }
        public int Col { get; set; }
        public bool Horizontal { get; set; } //true - по горизонтали, false - по вертикали
        public int Number { get; set; }
    }
}