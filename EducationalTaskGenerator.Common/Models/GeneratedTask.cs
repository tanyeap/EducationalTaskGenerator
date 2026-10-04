using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EducationalTaskGenerator.Common.Models
{
    public class GeneratedTask
    {
        public string Title { get; set; } = "";
        public string Instructions { get; set; } = "";
        public string Content { get; set; } = "";
        public string Answers { get; set; } = "";
        public int VariantNumber { get; set; } = 1;
    }
}
