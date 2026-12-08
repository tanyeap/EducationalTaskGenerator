using EducationalTaskGenerator.Common.Models;

namespace EducationalTaskGenerator.Common.Interfaces
{
    public interface IDataRepository : ITopicReader, ITopicFileStorage
    {
        void SaveTopic(Topic topic);
        void DeleteTopic(Topic topic);
    }
}
