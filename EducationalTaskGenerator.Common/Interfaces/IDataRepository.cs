using EducationalTaskGenerator.Common.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EducationalTaskGenerator.Common.Interfaces
{
    public interface IDataRepository
    {
        List<Topic> GetTopics(int grade, string subject);

        Topic LoadTopic(string path);
    }
}
