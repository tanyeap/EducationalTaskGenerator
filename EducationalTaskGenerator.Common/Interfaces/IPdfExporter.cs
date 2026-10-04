using EducationalTaskGenerator.Common.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EducationalTaskGenerator.Common.Interfaces
{
    public interface IPdfExporter
    {
        void Export(GeneratedTask task, string filePath);
    }
}
