using EducationalTaskGenerator.Common.Models;
using EducationalTaskGenerator.Management;
using System.Text.Json;

namespace EducationalTaskGenerator.Tests;

[TestClass]
public class DataRepositoryTests
{
    private string _tempFolderPath;
    private DataRepository _repository;

    //Создаем временную папку перед каждым тестом
    [TestInitialize]
    public void Setup()
    {
        _tempFolderPath = Path.Combine(Path.GetTempPath(), "RepoTest_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempFolderPath);
        _repository = new DataRepository(_tempFolderPath);
    }

    [TestCleanup] //Удаление папки
    public void Cleanup()
    {
        if (Directory.Exists(_tempFolderPath))
        {
            Directory.Delete(_tempFolderPath, true);
        }
    }

    //Метод создает JSON-файл с темой на диске
    private void CreateTopicJsonFile(int grade, string subject, string fileName, string topicName, int termsCount)
    {
        string folder = Path.Combine(_tempFolderPath, $"{grade}_class", subject);
        Directory.CreateDirectory(folder);

        var topic = new Topic
        {
            Grade = grade,
            Subject = subject,
            Name = topicName,
            Terms = new List<Term>()
        };

        for (int i = 1; i <= termsCount; i++)
        {
            topic.Terms.Add(new Term { Word = $"Слово{i}", Definition = $"Определение{i}" });
        }

        string json = JsonSerializer.Serialize(topic, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(Path.Combine(folder, fileName + ".json"), json);
    }

    //Корректность чтения JSON, создание объектов Topic и получение списка понятий
    [TestMethod]
    public void GetTopics_ValidData_ReturnsTopicsWithTerms()
    {
        CreateTopicJsonFile(3, "Русский язык", "Части_речи", "Части речи", 5);

        var topics = _repository.GetTopics(3, "Русский язык");

        Assert.IsNotNull(topics);
        Assert.AreEqual(1, topics.Count);
        Assert.AreEqual("Части речи", topics[0].Name);
        Assert.AreEqual(3, topics[0].Grade);
        Assert.AreEqual(5, topics[0].Terms.Count); //Проверяем, что понятия загрузились
    }

    //Обработка отсутствующих папок
    [TestMethod]
    public void GetTopics_MissingDirectory_ReturnsEmptyList()
    {
        var topics = _repository.GetTopics(10, "Физика");

        Assert.IsNotNull(topics);
        Assert.AreEqual(0, topics.Count); // Пустой список
    }

    //Обработка некорректного (битого) JSON
    [TestMethod]
    public void GetTopics_BrokenJson_IgnoresBrokenFileAndReturnsValid()
    {
        //Создаем обычный файл
        CreateTopicJsonFile(3, "Русский язык", "Хорошая_тема", "Хорошая тема", 3);

        //Создаем битый файл (с ошибкой в JSON)
        string brokenFolder = Path.Combine(_tempFolderPath, "3_class", "Русский язык");
        string brokenJson = @"{ ""name"": ""Сломанная тема"", ""terms"": [ ";
        File.WriteAllText(Path.Combine(brokenFolder, "Сломанная_тема.json"), brokenJson);

        var topics = _repository.GetTopics(3, "Русский язык");

        Assert.AreEqual(1, topics.Count);
        Assert.AreEqual("Хорошая тема", topics[0].Name);
    }

    [TestMethod]
    public void SaveTopic_WithDifferentFileName_UpdatesExistingFile()
    {
        //создаем файл с именем "old_name.json", но внутри Name = "Новая тема"
        string folder = Path.Combine(_tempFolderPath, "3_class", "Математика");
        Directory.CreateDirectory(folder);
        string oldPath = Path.Combine(folder, "old_name.json");
        File.WriteAllText(oldPath, @"{ ""name"": ""Новая тема"", ""terms"": [] }");

        //пытаемся сохранить тему с таким же Name
        var topic = new Topic { Grade = 3, Subject = "Математика", Name = "Новая тема" };
        _repository.SaveTopic(topic);

        //проверяем, что старый файл перезаписался, а новый не создался
        Assert.IsTrue(File.Exists(oldPath), "Старый файл должен существовать");

        string newPath = Path.Combine(folder, "Новая тема.json");
        Assert.IsFalse(File.Exists(newPath), "Новый файл не должен создаваться");
    }

    // Обработка ошибки, если файл для удаления не найден
    [TestMethod]
    public void DeleteTopic_MissingTopic_ThrowsFileNotFoundException()
    {
        var topic = new Topic { Grade = 3, Subject = "Русский язык", Name = "Несуществующая тема" };
        Assert.ThrowsExactly<FileNotFoundException>(() => _repository.DeleteTopic(topic));
    }

    //Сохранение темы на диск (SaveTopic)
    [TestMethod]
    public void SaveTopic_ValidTopic_CreatesFileOnDisk()
    {
        var topic = new Topic
        {
            Grade = 4,
            Subject = "Окружающий мир",
            Name = "Растения",
            Terms = new List<Term> { new Term { Word = "Дуб", Definition = "Дерево" } }
        };

        _repository.SaveTopic(topic);

        string expectedPath = Path.Combine(_tempFolderPath, "4_class", "Окружающий мир", "Растения.json");
        Assert.IsTrue(File.Exists(expectedPath));  
    }

    // Сохранение темы с точкой на конце не должно перезаписывать существующую тему
    [TestMethod]
    public void SaveTopic_TrailingDotName_SavesSeparatelyWithoutOverwriting()
    {
        var firstTopic = new Topic
        {
            Grade = 3,
            Subject = "Русский язык",
            Name = "Тема",
            IsBuiltIn = false,
            Terms = new List<Term>
            {
                new Term { Word = "Слово1", Definition = "Определение1" },
                new Term { Word = "Слово2", Definition = "Определение2" }
            }
        };

        var secondTopic = new Topic
        {
            Grade = 3,
            Subject = "Русский язык",
            Name = "Тема.",
            IsBuiltIn = false,
            Terms = new List<Term>()
        };

        _repository.SaveTopic(firstTopic);
        _repository.SaveTopic(secondTopic);

        string folder = Path.Combine(_tempFolderPath, "3_class", "Русский язык");
        Assert.AreEqual(2, Directory.GetFiles(folder, "*.json").Length);

        var loadedFirst = _repository.GetTopic(3, "Русский язык", "Тема");
        var loadedSecond = _repository.GetTopic(3, "Русский язык", "Тема.");

        Assert.IsNotNull(loadedFirst);
        Assert.IsNotNull(loadedSecond);
        Assert.AreEqual(2, loadedFirst.Terms.Count);
        Assert.AreEqual(0, loadedSecond.Terms.Count);
    }
}