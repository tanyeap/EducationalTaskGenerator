using EducationalTaskGenerator.Common.Models;

namespace EducationalTaskGenerator.Common.Interfaces
{
    public interface IDataRepository
    {
        List<Topic> GetTopics(int grade, string subject);

        void SaveTopic(Topic topic);
    }
}
