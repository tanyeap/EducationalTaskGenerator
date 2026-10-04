using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EducationalTaskGenerator.Common.Models
{
    public class Topic
    {
        public int Grade { get; set; }
        public string Subject { get; set; } = "";
        public string Name { get; set; } = "";

        public List<Term> Terms { get; set; } = new List<Term>();
    }
}
