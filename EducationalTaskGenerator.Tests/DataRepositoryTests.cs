using EducationalTaskGenerator.Common.Models;
using EducationalTaskGenerator.Management;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.IO;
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

    //Обработка отсутствующих файлов при прямом вызове LoadTopic
    [TestMethod]
    public void LoadTopic_MissingFile_ThrowsFileNotFoundException()
    {
        string nonExistentPath = Path.Combine(_tempFolderPath, "no_such_file.json");

        Assert.ThrowsExactly<FileNotFoundException>(() => _repository.LoadTopic(nonExistentPath));
    }

    //Успешная загрузка одной темы через LoadTopic
    [TestMethod]
    public void LoadTopic_ValidPath_ReturnsTopic()
    {
        CreateTopicJsonFile(5, "Математика", "Дроби", "Дроби", 4);
        string filePath = Path.Combine(_tempFolderPath, "5_class", "Математика", "Дроби.json");

        var topic = _repository.LoadTopic(filePath);

        Assert.IsNotNull(topic);
        Assert.AreEqual("Дроби", topic.Name);
        Assert.AreEqual(4, topic.Terms.Count);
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
}