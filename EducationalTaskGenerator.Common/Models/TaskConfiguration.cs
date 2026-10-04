using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EducationalTaskGenerator.Common.Models
{
    public class TaskConfiguration
    {
        public int Grade { get; set; }
        public string Subject { get; set; } = "";
        public string Topic { get; set; } = "";
        public string TaskType { get; set; } = "";
        public int VariantsCount { get; set; } = 1;
    }
}
