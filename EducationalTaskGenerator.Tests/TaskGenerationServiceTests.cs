using EducationalTaskGenerator.Common.Models;
using EducationalTaskGenerator.Didactic;
using EducationalTaskGenerator.Management;
using System.Text.Json;

namespace EducationalTaskGenerator.Tests;

[TestClass]
public class TaskGenerationServiceTests
{
    
    private string _tempFolderPath; //путь к временной папке(для кажд теста отдельная)
    private DataRepository _realRepository; //экземпляр репозитория файловой системы

    //создаем временную папку на диске, чтобы тесты не мешали друг другу
    [TestInitialize]
    public void Setup()
    {
        //формируем имя папки с помощью guid, чтобы избежать коллизий
        _tempFolderPath = Path.Combine(Path.GetTempPath(), "TaskGenTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempFolderPath); //создаем папку на диске
        _realRepository = new DataRepository(_tempFolderPath);
    }

    //метод обеспечивает очистку ресурсов
    [TestCleanup]
    public void Cleanup()
    {
        if (Directory.Exists(_tempFolderPath)) //сущ ли папка
        {
            Directory.Delete(_tempFolderPath, true);
        }
    }

    //метод создает json-файл с темой на диске
    private void CreateTopicJsonFile(string fileName, string topicName, int termsCount, string wordPrefix = "Слово")
    {
        //собираем путь до папки предмета внутри временной директории
        string folder = Path.Combine(_tempFolderPath, "3_class", "Русский язык");
        Directory.CreateDirectory(folder); //создаем папку
        var topic = new Topic
        {
            Grade = 3,                
            Subject = "Русский язык", 
            Name = topicName,         
            Terms = new List<Term>()  
        };

        //генер необх колво терминов
        for (int i = 1; i <= termsCount; i++)
        {
            topic.Terms.Add(new Term { Word = $"{wordPrefix}{i}", Definition = $"Определение{i}" });
        }
        //сериализуем объект темы в json
        string json = JsonSerializer.Serialize(topic, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(Path.Combine(folder, fileName + ".json"), json); //записываем фалй
    }

    //валидные данные = сервис возвр сгенерир задания
    [TestMethod]
    public void GenerateTasks_ValidData_ReturnsGeneratedTasks()
    {
        CreateTopicJsonFile("Части_речи", "Части речи", 5);
        var service = new TaskGenerationService(_realRepository, new Random(42));
        var config = new TaskConfiguration
        {
            Grade = 3,
            Subject = "Русский язык",
            Topic = "Части речи",
            TaskType = "Crossword",
            VariantsCount = 2
        };
        var tasks = service.GenerateTasks(config); //генер заданий
        Assert.IsNotNull(tasks);
        Assert.AreEqual(2, tasks.Count); //ожид 2 задания
        Assert.IsFalse(string.IsNullOrEmpty(tasks[0].Content));
        Assert.IsFalse(string.IsNullOrEmpty(tasks[0].Answers));
    }

    //недостаточно колво терминов = искл
    [TestMethod]
    public void GenerateTasks_NotEnoughTerms_ThrowsException()
    {
        CreateTopicJsonFile("Мало_слов", "Мало слов", 2); //миним 3
        var service = new TaskGenerationService(_realRepository);
        var config = new TaskConfiguration
        {
            Grade = 3,
            Subject = "Русский язык",
            Topic = "Мало слов",
            TaskType = "Crossword",
            VariantsCount = 1
        };

        Assert.ThrowsExactly<InvalidOperationException>(() => service.GenerateTasks(config));
    }

    //тема отсутствует в репозитории
    [TestMethod]
    public void GenerateTasks_TopicNotFound_ThrowsException()
    {
        CreateTopicJsonFile("Другая_тема", "Другая тема", 5);
        var service = new TaskGenerationService(_realRepository);
        var config = new TaskConfiguration
        {
            Grade = 3,
            Subject = "Русский язык",
            Topic = "Несуществующая тема",
            TaskType = "Crossword",
            VariantsCount = 1
        };
        var ex = Assert.ThrowsExactly<InvalidOperationException>(() => service.GenerateTasks(config));
        Assert.IsTrue(ex.Message.Contains("не найдена"));
    }

    //другие типы заданий(соотв, найди лишнее)
    [TestMethod]
    [DataRow("Matching")]
    [DataRow("OddOneOut")]
    public void GenerateTasks_OtherTaskTypes_ReturnsGeneratedTasks(string taskType)
    {
        CreateTopicJsonFile("Тестовая_тема_1", "Тестовая тема 1", 6, "Слово");
        CreateTopicJsonFile("Тестовая_тема_2", "Тестовая тема 2", 6, "ДругоеСлово");
        var service = new TaskGenerationService(_realRepository, new Random(42));
        var config = new TaskConfiguration
        {
            Grade = 3,
            Subject = "Русский язык",
            Topic = "Тестовая тема 1",
            TaskType = taskType, //попадает значение из datarow
            VariantsCount = 2
        };

        var tasks = service.GenerateTasks(config);
        Assert.IsNotNull(tasks);
        Assert.AreEqual(2, tasks.Count); //2 задан
        Assert.IsFalse(string.IsNullOrEmpty(tasks[0].Content));
        Assert.IsFalse(string.IsNullOrEmpty(tasks[0].Answers));
    }

    //защита от null-конфигурац
    [TestMethod]
    public void GenerateTasks_NullConfig_ThrowsArgumentNullException()
    {
        var service = new TaskGenerationService(_realRepository);
        Assert.ThrowsExactly<ArgumentNullException>(() => service.GenerateTasks(null!));
    }

    //при неизв типе задания notsupportedexception
    [TestMethod]
    public void GenerateTasks_UnknownTaskType_ThrowsException()
    {
        CreateTopicJsonFile("Тестовая_тема", "Тестовая тема", 5);
        var service = new TaskGenerationService(_realRepository);
        var config = new TaskConfiguration
        {
            Grade = 3,
            Subject = "Русский язык",
            Topic = "Тестовая тема",
            TaskType = "UnknownType", //некорректное знач
            VariantsCount = 1
        };
        Assert.ThrowsExactly<System.NotSupportedException>(() => service.GenerateTasks(config));
    }

    // Кроссворд со словом без пересечений ("швы") должен размещать всю связную тройку во всех вариантах
    [TestMethod]
    public void GenerateTasks_CrosswordWithIsolatedWord_PlacesConnectedTripleInAllVariants()
    {
        var topic = new Topic
        {
            Grade = 3,
            Subject = "Русский язык",
            Name = "Проверка кроссворда",
            Terms = new List<Term>
            {
                new Term { Word = "мак", Definition = "Полевой цветок" },
                new Term { Word = "кот", Definition = "Домашнее животное" },
                new Term { Word = "тур", Definition = "Поездка или этап" },
                new Term { Word = "швы", Definition = "Места соединения ткани" }
            }
        };
        _realRepository.SaveTopic(topic);

        var config = new TaskConfiguration
        {
            Grade = 3,
            Subject = "Русский язык",
            Topic = "Проверка кроссворда",
            TaskType = "Crossword",
            VariantsCount = 3
        };

        for (int seed = 0; seed < 10; seed++)
        {
            var service = new TaskGenerationService(_realRepository, new Random(seed));
            var tasks = service.GenerateTasks(config);

            Assert.AreEqual(3, tasks.Count);
            foreach (var task in tasks)
            {
                var crossword = task as CrosswordTask;
                Assert.IsNotNull(crossword);
                Assert.AreEqual(3, crossword.HorizontalClues.Count + crossword.VerticalClues.Count);
                Assert.IsTrue(crossword.Answers.Contains("мак"));
                Assert.IsTrue(crossword.Answers.Contains("кот"));
                Assert.IsTrue(crossword.Answers.Contains("тур"));
                Assert.IsFalse(crossword.Answers.Contains("швы"));
            }
        }
    }
}
