using EducationalTaskGenerator.Common.Models;

namespace EducationalTaskGenerator.Common.Interfaces
{
    public interface ITopicReader
    {
        List<string> GetSubjects(int grade);
        List<Topic> GetTopics(int grade, string subject);
        Topic? GetTopic(int grade, string subject, string topicName);
    }
}
